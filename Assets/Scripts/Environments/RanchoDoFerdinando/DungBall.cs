using UnityEngine;

namespace Rancho
{
    /// <summary>
    /// Bola de estrume seco. Fisicamente e uma bola de sinuca convencional
    /// (Rigidbody + SphereCollider); a aparencia fica em um filho "Visual".
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public class DungBall : MonoBehaviour
    {
        public const float Radius = 0.0286f; // bola de sinuca padrao (diametro 57.2 mm)

        public bool isCue;

        [Tooltip("Resistencia de rolamento do feltro (m/s2, constante). Soma-se ao linearDamping do Rigidbody.")]
        public float rollingDecel = 0f;

        [Tooltip("Velocidade linear maxima de rolamento puro suportada (m/s). maxAngularVelocity = isto / raio. A bola sai da tacada sem spin e so rola de verdade a ~5/7 da velocidade (5,5 m/s -> ~3,9 m/s = 137 rad/s); 6 m/s da ~1,5x de folga. O valor antigo (50 rad/s) limitava o rolamento a 1,43 m/s.")]
        public float maxRollingSpeed = 6f;

        [Tooltip("Distancia de deteccao de contato do collider (m). Menor = angulos de colisao mais fieis.")]
        public float contactOffset = 0.002f;
        [Tooltip("Cancela o impulso vertical que o atrito da face da borda (vertical) aplica na bola girando. Nao altera a velocidade horizontal.")]
        public bool suppressCushionHop = true;
        float preStepY;
        public int index;

        // Efeito aplicado pelo jogador. So enquanto ativo a rotacao residual e preservada com a bola quase parada.
        const float SlipSpeed = 0.05f;
        public bool SpinActive { get; private set; }
        bool Slipping => SpinActive && Body != null && new Vector2(Body.angularVelocity.x, Body.angularVelocity.z).magnitude * Radius > SlipSpeed;

        /// <summary>Topo (+1) ou recuo (-1) em relacao a direcao da tacada. 0 nao altera nada.</summary>
        public void ApplySpin(float spin, Vector3 direction, float speed)
        {
            SpinActive = Mathf.Abs(spin) > 0.001f;
            if (SpinActive) Body.angularVelocity = Vector3.Cross(Vector3.up, direction.normalized) * (Mathf.Clamp(spin, -1f, 1f) * speed / Radius);
        }

        // Abaixo desta velocidade a bola e considerada parada (evita "rastejar").
        const float StopSpeedSqr = 0.0012f;
        // Velocidade acima da qual a bola e considerada em movimento.
        const float MovingSpeedSqr = 0.0009f;

        public Rigidbody Body { get; private set; }
        public bool Pocketed { get; private set; }
        public Vector3 Position => transform.position;
        public float KillY { get; set; } = -100f;

        public bool IsMoving => !Pocketed && Body != null && (Body.linearVelocity.sqrMagnitude > MovingSpeedSqr || Slipping);

        void Awake()
        {
            Body = GetComponent<Rigidbody>();
            // Teto de rotacao derivado do raio (o valor serializado no Rigidbody, 50 rad/s, impedia o rolamento puro acima de 1,43 m/s).
            Body.maxAngularVelocity = maxRollingSpeed / Radius;
            // O contactOffset padrao (1 cm) e grande para uma bola de raio 2,86 cm: o contato e detectado
            // antes da hora e o angulo do choque fecha ~5-8 graus. Com 2 mm o corte de meia bola sai a 29 graus (teorico 30).
            var sc = GetComponent<SphereCollider>();
            if (sc != null) sc.contactOffset = contactOffset;
        }

        void FixedUpdate()
        {
            if (Body != null) preStepY = Body.position.y;
            if (Pocketed || Body == null || Body.isKinematic) return;

            // Resistencia de rolamento: desaceleracao constante no plano (como o feltro real),
            // em vez de so o arrasto exponencial, que faz a bola "rastejar" no final.
            if (rollingDecel > 0f)
            {
                Vector3 v = Body.linearVelocity;
                if (Mathf.Abs(v.y) < 0.2f)
                {
                    float sp = Mathf.Sqrt(v.x * v.x + v.z * v.z);
                    if (sp > 1e-4f)
                    {
                        float ns = Mathf.Max(0f, sp - rollingDecel * Time.fixedDeltaTime);
                        float k = ns / sp;
                        Body.linearVelocity = new Vector3(v.x * k, v.y, v.z * k);
                    }
                }
            }

            if (Body.linearVelocity.sqrMagnitude < StopSpeedSqr && !Slipping)
            {
                SpinActive = false;
                Body.linearVelocity = Vector3.zero;
                Body.angularVelocity = Vector3.zero;
            }
        }

        void OnCollisionEnter(Collision c) => SuppressCushionHop(c);
        void OnCollisionStay(Collision c) => SuppressCushionHop(c);

        // Contato lateral com collider estatico = borda (o feltro tem normal vertical; bolas tem Rigidbody).
        void SuppressCushionHop(Collision c)
        {
            if (!suppressCushionHop || Pocketed || Body == null || Body.isKinematic) return;
            if (c.rigidbody != null || c.contactCount == 0 || Mathf.Abs(c.GetContact(0).normal.y) > 0.5f) return;
            Vector3 v = Body.linearVelocity;
            if (v.y <= 0f) return;
            Body.linearVelocity = new Vector3(v.x, 0f, v.z);
            Vector3 pos = Body.position;
            if (pos.y > preStepY) { pos.y = preStepY; Body.position = pos; }
        }

        /// <summary>Tira a bola de jogo (caiu na cacapa).</summary>
        public void Pocket()
        {
            if (Pocketed) return;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Body.isKinematic = true;
            Pocketed = true;
            SpinActive = false;
            gameObject.SetActive(false);
        }

        /// <summary>Coloca a bola de volta em jogo em uma posicao.</summary>
        public void Respawn(Vector3 position)
        {
            gameObject.SetActive(true);
            Pocketed = false;
            SpinActive = false;
            Body.isKinematic = false;
            transform.position = position;
            transform.rotation = Random.rotation;
            Body.position = position;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
        }
    }
}
