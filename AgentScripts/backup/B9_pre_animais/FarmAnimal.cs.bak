using UnityEngine;

namespace Rancho
{
    /// <summary>Animal que passeia dentro de um retangulo do gramado e para quando o jogador esta na frente.</summary>
    public class FarmAnimal : MonoBehaviour
    {
        public Vector2 zoneMin, zoneMax;   // x,z
        public float speed = 0.6f;
        public float turnSpeed = 180f;
        public float personalSpace = 0.9f;
        public Vector2 idleSeconds = new Vector2(1f, 4f);
        public Transform[] legs;
        public Transform head;
        public float legSwing = 28f;
        public float peckDegrees = 0f;

        /// <summary>Quando verdadeiro o animal fica parado (ex.: sendo ordenhado).</summary>
        [HideInInspector] public bool hold;

        Vector3 target;
        float idle, phase;
        bool walking;
        Transform player;
        Quaternion headRest;

        void Start()
        {
            var p = FindAnyObjectByType<PlayerWalker>();
            if (p != null) player = p.transform;
            if (head != null) headRest = head.localRotation;
            idle = Random.Range(0f, idleSeconds.y);
            FindObstacles();
        }

        // x,z = centro; z do vetor = raio
        readonly System.Collections.Generic.List<Vector3> obstacles = new System.Collections.Generic.List<Vector3>();

        void FindObstacles()
        {
            var veg = GameObject.Find("Ambiente/Vegetacao");
            if (veg == null) return;
            foreach (Transform t in veg.transform)
            {
                bool tree = t.name.StartsWith("Arvore");
                if (!tree && !t.name.StartsWith("Arbusto") && !t.name.StartsWith("Pedra")) continue;
                var r = t.GetComponentInChildren<Renderer>();
                if (r == null) continue;
                float radius = tree ? 0.4f : Mathf.Max(r.bounds.extents.x, r.bounds.extents.z);
                obstacles.Add(new Vector3(r.bounds.center.x, r.bounds.center.z, radius));
            }
        }

        void Update()
        {
            walking = false;
            if (!hold)
            {
                if (idle > 0f)
                {
                    idle -= Time.deltaTime;
                    if (idle <= 0f)
                        target = new Vector3(Random.Range(zoneMin.x, zoneMax.x), transform.position.y, Random.Range(zoneMin.y, zoneMax.y));
                }
                else Walk();
            }
            Animate();
        }

        void Walk()
        {
            Vector3 to = target - transform.position;
            to.y = 0f;
            if (to.magnitude < 0.1f) { idle = Random.Range(idleSeconds.x, idleSeconds.y); return; }

            // Nao empurra o jogador: espera um pouco e escolhe outro destino.
            if (player != null)
            {
                Vector3 pl = player.position - transform.position;
                pl.y = 0f;
                if (pl.magnitude < personalSpace && Vector3.Dot(pl, to) > 0f) { idle = Random.Range(idleSeconds.x, idleSeconds.y); return; }
            }

            Quaternion want = Quaternion.LookRotation(to);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, want, turnSpeed * Time.deltaTime);
            if (Quaternion.Angle(transform.rotation, want) > 35f) return;

            Vector3 np = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
            // Desvia de arvores, moitas e pedras: escolhe outro destino.
            foreach (var ob in obstacles)
            {
                Vector3 d = new Vector3(ob.x - np.x, 0f, ob.y - np.z);
                if (d.magnitude < ob.z + personalSpace * 0.5f && Vector3.Dot(d, to) > 0f)
                {
                    idle = Random.Range(0.2f, 1f);
                    return;
                }
            }
            // Nao atravessa outros animais.
            foreach (var other in FindObjectsByType<FarmAnimal>())
            {
                if (other == this) continue;
                Vector3 d = other.transform.position - np;
                if (d.magnitude < (personalSpace + other.personalSpace) * 0.7f && Vector3.Dot(d, to) > 0f)
                {
                    idle = Random.Range(idleSeconds.x, idleSeconds.y);
                    return;
                }
            }
            transform.position = np;
            walking = true;
        }

        void Animate()
        {
            if (walking) phase += Time.deltaTime * speed * 12f;
            float s = walking ? Mathf.Sin(phase) * legSwing : 0f;
            if (legs != null)
                for (int i = 0; i < legs.Length; i++)
                    if (legs[i] != null) legs[i].localRotation = Quaternion.Euler(i % 2 == 0 ? s : -s, 0f, 0f);

            if (head != null && peckDegrees != 0f)
            {
                float peck = (!walking && !hold) ? Mathf.Max(0f, Mathf.Sin(Time.time * 5f + GetHashCode() % 10)) * peckDegrees : 0f;
                head.localRotation = headRest * Quaternion.Euler(peck, 0f, 0f);
            }
        }
    }
}
