using UnityEngine;

namespace TacoTorto.Classroom
{
    /// <summary>
    /// Caçapa representada por um tênis escolar posicionado na lateral/canto da carteira.
    /// Possui um trigger na abertura do cano do tênis.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ShoePocket : MonoBehaviour
    {
        [Header("Posição de Sucção/Queda")]
        public Transform pocketDropPoint;

        public event System.Action<PaperBall, ShoePocket> BallPocketed;

        void OnTriggerEnter(Collider other)
        {
            var paperBall = other.GetComponent<PaperBall>();
            if (paperBall != null && !paperBall.isPocketed)
            {
                Vector3 dropPos = pocketDropPoint != null ? pocketDropPoint.position : transform.position;
                paperBall.PocketInShoe(dropPos, () =>
                {
                    BallPocketed?.Invoke(paperBall, this);
                });
            }
        }
    }
}
