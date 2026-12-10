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
        public int index;

        // Abaixo desta velocidade a bola e considerada parada (evita "rastejar").
        const float StopSpeedSqr = 0.0012f;
        // Velocidade acima da qual a bola e considerada em movimento.
        const float MovingSpeedSqr = 0.0009f;

        public Rigidbody Body { get; private set; }
        public bool Pocketed { get; private set; }
        public Vector3 Position => transform.position;
        public float KillY { get; set; } = -100f;

        public bool IsMoving => !Pocketed && Body != null && Body.linearVelocity.sqrMagnitude > MovingSpeedSqr;

        void Awake()
        {
            Body = GetComponent<Rigidbody>();
        }

        void FixedUpdate()
        {
            if (Pocketed || Body == null || Body.isKinematic) return;

            if (Body.linearVelocity.sqrMagnitude < StopSpeedSqr)
            {
                Body.linearVelocity = Vector3.zero;
                Body.angularVelocity = Vector3.zero;
            }
        }

        /// <summary>Tira a bola de jogo (caiu na cacapa).</summary>
        public void Pocket()
        {
            if (Pocketed) return;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Body.isKinematic = true;
            Pocketed = true;
            gameObject.SetActive(false);
        }

        /// <summary>Coloca a bola de volta em jogo em uma posicao.</summary>
        public void Respawn(Vector3 position)
        {
            gameObject.SetActive(true);
            Pocketed = false;
            Body.isKinematic = false;
            transform.position = position;
            transform.rotation = Random.rotation;
            Body.position = position;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
        }
    }
}
