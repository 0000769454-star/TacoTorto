using System.Collections.Generic;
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

        public static readonly List<PocketController> All = new List<PocketController>();
        public Vector3 Center => transform.position;

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); }

        /// <summary>Caçapa mais próxima de um ponto (no plano).</summary>
        public static PocketController Nearest(Vector3 p)
        {
            PocketController best = null; float bd = float.MaxValue;
            foreach (var pk in All)
            {
                Vector3 d = pk.Center - p; d.y = 0f;
                if (d.sqrMagnitude < bd) { bd = d.sqrMagnitude; best = pk; }
            }
            return best;
        }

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
