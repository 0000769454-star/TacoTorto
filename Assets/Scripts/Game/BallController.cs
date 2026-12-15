using System;
using System.Collections;
using UnityEngine;

namespace TacoTorto.Game
{
    public enum BallKind { Cue, Colored }
    public enum BallState { OnTable, Pocketing, Pocketed }

    /// <summary>
    /// Bola de sinuca: física via Rigidbody + desaceleração de rolamento, detecção de contatos
    /// (bola x bola, bola x tabela) e animação de queda na caçapa.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class BallController : MonoBehaviour
    {
        [Header("Identidade")]
        public BallKind kind = BallKind.Colored;
        public int number;

        [Header("Física")]
        [SerializeField] float mass = 0.17f;
        [SerializeField] float linearDamping = 0.55f;
        [SerializeField] float angularDamping = 0.6f;
        [Tooltip("Resistência de rolamento constante do feltro (m/s²).")]
        [SerializeField] float rollingDeceleration = 0.28f;
        [Tooltip("Abaixo desta velocidade (m/s) a bola é considerada parada.")]
        [SerializeField] float stopSpeed = 0.035f;

        /// <summary>(bolaA, bolaB, velocidade relativa) — disparado uma vez por contato.</summary>
        public static event Action<BallController, BallController, float> BallHitBall;
        /// <summary>(bola, velocidade relativa) ao bater numa tabela.</summary>
        public static event Action<BallController, float> BallHitCushion;
        /// <summary>Disparado assim que a bola é capturada por uma caçapa.</summary>
        public static event Action<BallController, PocketController> BallPocketed;

        public static int FailsafeHits;
        public BallState State { get; private set; } = BallState.OnTable;
        public Rigidbody Body { get; private set; }
        public Vector3 SpawnPosition { get; set; }
        public bool IsMoving { get; private set; }
        public bool IsOnTable => State == BallState.OnTable;
        /// <summary>true durante a queda livre da quarta bola (a física normal de rolamento fica suspensa).</summary>
        public bool Dropping { get; private set; }
        PhysicsMaterial originalMaterial;
        /// <summary>Parâmetros reais de desaceleração (usados pela previsão da linha de mira).</summary>
        public float LinearDamping => linearDamping;
        public float RollingDeceleration => rollingDeceleration;
        public float StopSpeed => stopSpeed;
        /// <summary>Raio real da bola no mundo (collider esférico x escala).</summary>
        public float WorldRadius
        {
            get
            {
                var sc = GetComponent<SphereCollider>();
                if (sc == null) return TableLayout.BallRadius;
                var s = transform.lossyScale;
                return sc.radius * Mathf.Max(s.x, Mathf.Max(s.y, s.z));
            }
        }

        /// <summary>Ganhos do efeito (ponto de impacto -1..1 -> rotação em relação ao rolamento natural).</summary>
        public const float FollowGain = 1.15f, DrawGain = 2.95f, SideGain = 0.7f;
        /// <summary>Deslizamento (m/s) entre a bola e o feltro acima do qual ela ainda tem efeito para gastar.</summary>
        const float SpinHoldSlip = 0.12f;

        Collider col;
        static int nextSerial;
        int serial;
        Vector3 baseScale;

        void Awake()
        {
            Body = GetComponent<Rigidbody>();
            col = GetComponent<Collider>();
            serial = nextSerial++;
            baseScale = transform.localScale;
            ConfigureBody();
        }

        void ConfigureBody()
        {
            Body.mass = mass;
            Body.linearDamping = linearDamping;
            Body.angularDamping = angularDamping;
            Body.maxAngularVelocity = 200f;
            Body.useGravity = true;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.sleepThreshold = 0.005f;
            Body.solverIterations = 12;
            Body.solverVelocityIterations = 8;
            Body.maxDepenetrationVelocity = 6f;
        }

        void FixedUpdate()
        {
            if (State != BallState.OnTable) { IsMoving = false; return; }
            if (Dropping) { IsMoving = true; return; }

            if (TableLayout.IsOutOfBounds(Body.position)) { Pocket(PocketController.Nearest(Body.position)); return; }

            // além da borracha só é possível pela boca de uma caçapa: captura na caçapa mais próxima
            Vector3 bp = Body.position;
            // o centro da bola passou da linha da borracha dentro da boca de uma caçapa: ela caiu
            bool beyondX = Mathf.Abs(bp.x) > TableLayout.HalfX + 0.012f;
            bool beyondZ = Mathf.Abs(bp.z) > TableLayout.HalfZ + 0.012f;
            if ((beyondX || beyondZ) && TableGeometry.NearMouth(new Vector2(bp.x, bp.z), 0f))
            {
                var pk = PocketController.Nearest(bp);
                if (pk != null) { Pocket(pk); return; }
            }
            else if (bp.y < TableLayout.BallY - 0.012f)
            {
                // anti-atravessamento: a bola nunca pode afundar no feltro dentro da área jogável
                Body.position = new Vector3(bp.x, TableLayout.BallY, bp.z);
                Body.linearVelocity = new Vector3(Body.linearVelocity.x, 0f, Body.linearVelocity.z);
            }

            // rede de segurança: bola que passou da borracha fora de uma boca de caçapa volta para dentro (nunca fica presa/escapa)
            {
                float mx = TableLayout.HalfX - TableLayout.BallRadius, mz = TableLayout.HalfZ - TableLayout.BallRadius;
                if ((Mathf.Abs(bp.x) > mx + 0.004f || Mathf.Abs(bp.z) > mz + 0.004f) && !TableGeometry.NearMouth(new Vector2(bp.x, bp.z), 0f))
                {
                    Vector3 fix = new Vector3(Mathf.Clamp(bp.x, -mx, mx), bp.y, Mathf.Clamp(bp.z, -mz, mz));
                    FailsafeHits++;
                    Body.position = fix;
                    Vector3 vv = Body.linearVelocity;
                    if (Mathf.Abs(bp.x) > mx) vv.x = -Mathf.Sign(bp.x) * Mathf.Abs(vv.x) * 0.6f;
                    if (Mathf.Abs(bp.z) > mz) vv.z = -Mathf.Sign(bp.z) * Mathf.Abs(vv.z) * 0.6f;
                    Body.linearVelocity = vv;
                }
            }

            Vector3 v = Body.linearVelocity;
            // a bola nunca deve saltar (o atrito entre bolas girando empurra para cima): descarta velocidade vertical positiva,
            // inclusive quando ela está só girando no lugar
            if (v.y > 0f) { v.y = 0f; Body.linearVelocity = v; }
            Vector3 flat = new Vector3(v.x, 0f, v.z);
            float speed = flat.magnitude;

            // rotação que ainda vai virar movimento (avanço/retorno): enquanto ela "patina" no feltro a bola NÃO está parada,
            // mesmo que o choque tenha zerado a velocidade. Rolando normalmente este valor é ~0 e nada muda.
            Vector3 w = Body.angularVelocity;
            float slip = (flat + Vector3.Cross(w, Vector3.down * TableLayout.BallRadius)).magnitude;
            if (speed < stopSpeed && slip < SpinHoldSlip)
            {
                if (v.sqrMagnitude > 0f || Body.angularVelocity.sqrMagnitude > 0f)
                {
                    Body.linearVelocity = Vector3.zero;
                    Body.angularVelocity = Vector3.zero;
                }
                IsMoving = false;
                return;
            }

            IsMoving = true;
            if (speed < 1e-4f) return; // girando no lugar: o atrito do feltro acelera a bola no próximo passo
            float newSpeed = Mathf.Max(0f, speed - rollingDeceleration * Time.fixedDeltaTime);
            // a bola nunca deve saltar: descarta velocidade vertical positiva
            Body.linearVelocity = flat * (newSpeed / speed) + new Vector3(0f, Mathf.Min(v.y, 0f), 0f);
        }

        void OnCollisionEnter(Collision c)
        {
            if (State != BallState.OnTable) return;
            float rel = c.relativeVelocity.magnitude;

            BallController other = c.collider.GetComponentInParent<BallController>();
            if (other != null)
            {
                // cada par dispara um único evento
                if (serial < other.serial) BallHitBall?.Invoke(this, other, rel);
                return;
            }

            TableSurface surface = c.collider.GetComponent<TableSurface>();
            if (surface != null && surface.kind == TableSurfaceKind.Cushion) BallHitCushion?.Invoke(this, rel);
        }

        /// <summary>Solta a bola em queda livre com material quicante (poder Quarta Bola).</summary>
        public void BeginDrop(PhysicsMaterial bouncy)
        {
            Dropping = true; IsMoving = true;
            originalMaterial = col.sharedMaterial;
            if (bouncy != null) col.sharedMaterial = bouncy;
            Body.isKinematic = false;
            Body.linearVelocity = Vector3.down * 0.1f;
            Body.angularVelocity = Vector3.zero;
        }

        /// <summary>Encerra a queda: restaura o material, assenta a bola no feltro e devolve a física normal.</summary>
        public void EndDrop()
        {
            if (!Dropping) return;
            Dropping = false;
            col.sharedMaterial = originalMaterial;
            Vector3 p = Body.position; p.y = TableLayout.BallY;
            Body.position = p; transform.position = p;
            Body.linearVelocity = Vector3.zero; Body.angularVelocity = Vector3.zero;
            IsMoving = false;
        }

        /// <summary>Define a velocidade da bola (usado pela tacada).</summary>
        public void Launch(Vector3 direction, float speed) => Launch(direction, speed, Vector2.zero);

        /// <summary>Define velocidade e rotação inicial (ponto de impacto: x = lateral, y = topo/baixo -1..1).</summary>
        public void Launch(Vector3 direction, float speed, Vector2 spinOffset)
        {
            if (State != BallState.OnTable) return;
            direction.y = 0f;
            Vector3 d = direction.normalized;
            Body.linearVelocity = d * speed;
            // rolamento natural + efeito aplicado pelo ponto de impacto na bola branca
            Vector3 rollAxis = Vector3.Cross(Vector3.up, d);
            float baseOmega = speed / TableLayout.BallRadius;
            float sy = Mathf.Clamp(spinOffset.y, -1f, 1f), sx = Mathf.Clamp(spinOffset.x, -1f, 1f);
            float followFactor = 1f + sy * (sy >= 0f ? FollowGain : DrawGain); // centro = rolamento natural; + = seguidinha; - = puxadinha (gira para trás)
            float sideSpin = -sx * baseOmega * SideGain; // bater à direita do centro faz a bola girar para a direita (horário visto de cima)
            Body.angularVelocity = rollAxis * (baseOmega * followFactor) + Vector3.up * sideSpin;
            IsMoving = true;
        }

[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            BallHitBall = null;
            BallHitCushion = null;
            BallPocketed = null;
            nextSerial = 0;
            FailsafeHits = 0;
        }


        public void Pocket(PocketController pocket)
        {
            if (State != BallState.OnTable) return;
            State = BallState.Pocketing;
            IsMoving = false;
            BallPocketed?.Invoke(this, pocket);
            StartCoroutine(DropRoutine(pocket));
        }

        IEnumerator DropRoutine(PocketController pocket)
        {
            col.enabled = false;
            Body.interpolation = RigidbodyInterpolation.None;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Body.isKinematic = true;

            Vector3 start = transform.position;
            Vector3 target = pocket != null ? new Vector3(pocket.Center.x, start.y, pocket.Center.z) : start;
            const float duration = 0.45f;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / duration);
                Vector3 p = Vector3.Lerp(start, target, 1f - (1f - k) * (1f - k));
                p.y = start.y - 0.2f * k * k;
                transform.position = p;
                float shrink = Mathf.InverseLerp(0.55f, 1f, k);
                transform.localScale = baseScale * (1f - shrink);
                yield return null;
            }

            State = BallState.Pocketed;
            gameObject.SetActive(false);
        }

        /// <summary>Coloca a bola (de volta) na mesa, parada, na posição pedida.</summary>
        public void PlaceAt(Vector3 position)
        {
            StopAllCoroutines();
            gameObject.SetActive(true);
            transform.localScale = baseScale;
            col.enabled = true;
            Body.isKinematic = false;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            transform.position = position;
            Body.position = position;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            State = BallState.OnTable;
            IsMoving = false;
        }

        public void ResetToSpawn() => PlaceAt(SpawnPosition);
    }
}
