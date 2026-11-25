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

        public BallState State { get; private set; } = BallState.OnTable;
        public Rigidbody Body { get; private set; }
        public Vector3 SpawnPosition { get; set; }
        public bool IsMoving { get; private set; }
        public bool IsOnTable => State == BallState.OnTable;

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
        }

        void FixedUpdate()
        {
            if (State != BallState.OnTable) { IsMoving = false; return; }

            if (TableLayout.IsOutOfBounds(Body.position)) { Pocket(PocketController.Nearest(Body.position)); return; }

            // além da borracha só é possível pela boca de uma caçapa: captura na caçapa mais próxima
            Vector3 bp = Body.position;
            bool beyondX = Mathf.Abs(bp.x) > TableLayout.HalfX + 0.045f;
            bool beyondZ = Mathf.Abs(bp.z) > TableLayout.HalfZ + 0.045f;
            if (beyondX || beyondZ)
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

            Vector3 v = Body.linearVelocity;
            Vector3 flat = new Vector3(v.x, 0f, v.z);
            float speed = flat.magnitude;

            if (speed < stopSpeed)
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

        /// <summary>Define a velocidade da bola (usado pela tacada).</summary>
public void Launch(Vector3 direction, float speed)
        {
            if (State != BallState.OnTable) return;
            direction.y = 0f;
            Vector3 d = direction.normalized;
            Body.linearVelocity = d * speed;
            // sai rolando (sem deslizar), para a força escolhida ser a velocidade real do impacto
            Body.angularVelocity = Vector3.Cross(Vector3.up, d) * (speed / TableLayout.BallRadius);
            IsMoving = true;
        }

[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            BallHitBall = null;
            BallHitCushion = null;
            BallPocketed = null;
            nextSerial = 0;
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
