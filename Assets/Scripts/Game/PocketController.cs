using UnityEngine;

namespace TacoTorto.Game
{
    /// <summary>
    /// Caçapa. Um trigger maior detecta bolas por perto; a bola só é capturada quando o centro
    /// dela chega dentro de captureRadius (boca da caçapa), então bolas que raspam na quina não caem.
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public class PocketController : MonoBehaviour
    {
        public float captureRadius = 0.075f;
        public bool isSide;

        public Vector3 Center => transform.position;

        void Awake()
        {
            var sc = GetComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = captureRadius * 1.6f;
        }

        void OnTriggerStay(Collider other)
        {
            BallController ball = other.attachedRigidbody != null ? other.attachedRigidbody.GetComponent<BallController>() : null;
            if (ball == null || !ball.IsOnTable) return;

            Vector3 d = ball.transform.position - Center;
            d.y = 0f;
            if (d.sqrMagnitude <= captureRadius * captureRadius) ball.Pocket(this);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, captureRadius);
        }
    }
}
