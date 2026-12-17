using UnityEngine;

namespace Rancho
{
    /// <summary>Ovo atirado: quebra no primeiro impacto e deixa uma mancha.</summary>
    public class ThrownEgg : MonoBehaviour
    {
        public GameObject splatPrefab;
        bool broken;

        void Start() { Destroy(gameObject, 6f); }

        void OnCollisionEnter(Collision c)
        {
            if (broken) return;
            broken = true;

            // Caiu no feltro: chance de virar uma bola a mais.
            var game = BilliardGame.Instance;
            if (game != null && c.contactCount > 0 && game.IsOnFelt(c.GetContact(0).point)
                && game.TryEggBall(c.GetContact(0).point))
            {
                Destroy(gameObject);
                return;
            }
            if (splatPrefab != null && c.contactCount > 0)
            {
                var hit = c.GetContact(0);
                var splat = Instantiate(splatPrefab, hit.point + hit.normal * 0.012f,
                    Quaternion.FromToRotation(Vector3.up, hit.normal));
                // Se acertou um animal, a mancha acompanha ele.
                if (c.collider.GetComponentInParent<FarmAnimal>() != null) splat.transform.SetParent(c.collider.transform, true);
                Destroy(splat, 12f);
            }
            Destroy(gameObject);
        }
    }
}
