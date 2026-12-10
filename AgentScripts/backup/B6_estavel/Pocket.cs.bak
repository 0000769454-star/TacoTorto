using UnityEngine;

namespace Rancho
{
    /// <summary>
    /// Cacapa da mesa. A deteccao e feita pelo centro da bola (distancia horizontal),
    /// evitando que uma bola apenas encostando na borda seja contada.
    /// </summary>
    public class Pocket : MonoBehaviour
    {
        public float radius = 0.075f;

        public bool Contains(Vector3 worldPoint)
        {
            Vector3 d = worldPoint - transform.position;
            d.y = 0f;
            return d.sqrMagnitude <= radius * radius;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
