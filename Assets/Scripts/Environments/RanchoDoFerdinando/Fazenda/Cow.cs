using UnityEngine;

namespace Rancho
{
    /// <summary>Vaca que pode ser ordenhada; ao terminar aparece uma garrafa de leite ao lado dela.</summary>
    [RequireComponent(typeof(FarmAnimal))]
    public class Cow : MonoBehaviour
    {
        public Pickup milkPrefab;
        public float milkingSeconds = 2f;
        public float cooldownSeconds = 20f;

        public bool Milking { get; private set; }
        public float Progress => Milking ? Mathf.Clamp01(t / milkingSeconds) : 0f;
        public bool CanMilk => !Milking && Time.time >= readyAt;
        public float SecondsToReady => Mathf.Max(0f, readyAt - Time.time);

        float t, readyAt, side = 1f;

        public bool StartMilking(Vector3 from)
        {
            if (!CanMilk) return false;
            side = Vector3.Dot(from - transform.position, transform.right) >= 0f ? 1f : -1f;
            Milking = true;
            t = 0f;
            GetComponent<FarmAnimal>().hold = true;
            return true;
        }

        void Update()
        {
            if (!Milking) return;
            t += Time.deltaTime;
            if (t < milkingSeconds) return;

            Milking = false;
            readyAt = Time.time + cooldownSeconds;
            GetComponent<FarmAnimal>().hold = false;
            if (milkPrefab != null)
            {
                Vector3 pos = transform.position + transform.right * (side * 0.7f) - transform.forward * 0.2f;
                pos.y = transform.position.y;
                Instantiate(milkPrefab, pos, Quaternion.identity);
            }
        }
    }
}
