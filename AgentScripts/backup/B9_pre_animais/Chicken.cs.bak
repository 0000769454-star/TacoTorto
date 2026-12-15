using UnityEngine;

namespace Rancho
{
    /// <summary>Galinha que bota ovos de tempos em tempos.</summary>
    public class Chicken : MonoBehaviour
    {
        public Pickup eggPrefab;
        public Vector2 firstEggSeconds = new Vector2(4f, 10f);
        public Vector2 eggSeconds = new Vector2(18f, 35f);
        public int maxEggsOnGround = 8;

        float timer;

        void Start() { timer = Random.Range(firstEggSeconds.x, firstEggSeconds.y); }

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = Random.Range(eggSeconds.x, eggSeconds.y);
            LayEgg();
        }

        public void LayEgg()
        {
            int eggs = 0;
            foreach (var p in Pickup.OnGround) if (p.kind == Pickup.Kind.Egg) eggs++;
            if (eggPrefab == null || eggs >= maxEggsOnGround) return;
            Vector3 pos = transform.position - transform.forward * 0.28f;
            pos.y = transform.position.y + 0.06f;
            Instantiate(eggPrefab, pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        }
    }
}
