using System.Collections;
using UnityEngine;

namespace TacoTorto.Gameplay
{
    /// <summary>
    /// Poder QUEIJO DERRETIDO: poça pegajosa no quadro. Toda bolinha que passa por dentro é freada com força
    /// e, se ficar lenta demais, gruda e para. Dura alguns turnos e depois derrete (encolhe) e some.
    /// </summary>
    public class CheesePuddle : MonoBehaviour
    {
        const float Brake = 4.5f;        // freio exponencial (1/s) aplicado à velocidade e ao giro da bolinha
        const float StickSpeed = 0.2f;   // abaixo disso a bolinha gruda

        public float Radius { get; private set; }
        /// <summary>True quando a poça já está derretendo/sumindo.</summary>
        public bool Expired => dying;

        int turnsLeft;
        bool dying, grown;
        BoardTable board;
        static Material cheeseMat, bubbleMat;

        public static CheesePuddle Spawn(BoardTable b, Vector3 pos, float radius, int turns)
        {
            var go = new GameObject("QueijoDerretido");
            go.transform.position = pos;
            var c = go.AddComponent<CheesePuddle>();
            c.board = b;
            c.Radius = radius;
            c.turnsLeft = turns;
            c.Build();
            c.StartCoroutine(c.Grow());
            return c;
        }

        static Material CheeseMat()
        {
            if (cheeseMat == null)
            {
                cheeseMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                cheeseMat.SetColor("_BaseColor", new Color(1f, 0.80f, 0.18f));
                cheeseMat.SetFloat("_Smoothness", 0.7f);
                cheeseMat.EnableKeyword("_EMISSION");
                cheeseMat.SetColor("_EmissionColor", new Color(0.35f, 0.22f, 0.02f));
            }
            return cheeseMat;
        }

        static Material BubbleMat()
        {
            if (bubbleMat == null)
            {
                bubbleMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                bubbleMat.SetColor("_BaseColor", new Color(1f, 0.93f, 0.55f));
                bubbleMat.SetFloat("_Smoothness", 0.9f);
            }
            return bubbleMat;
        }

        Transform Shape(PrimitiveType type, string n, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = n;
            DestroyImmediate(go.GetComponent<Collider>());   // só visual: a poça age por código, sem colisor
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go.transform;
        }

        void Build()
        {
            transform.localScale = Vector3.zero;
            float thick = 0.002f;   // o cilindro tem altura 2: fica com ~4 mm de espessura
            Shape(PrimitiveType.Cylinder, "Base", Vector3.zero, new Vector3(Radius * 1.6f, thick, Radius * 1.6f), CheeseMat());

            var rnd = new System.Random(Mathf.RoundToInt(transform.position.x * 1000f) * 31 + Mathf.RoundToInt(transform.position.z * 1000f));
            const int lobes = 7;
            for (int i = 0; i < lobes; i++)
            {
                float a = (i + (float)rnd.NextDouble() * 0.6f) * Mathf.PI * 2f / lobes;
                float d = Radius * (0.45f + (float)rnd.NextDouble() * 0.15f);
                float s = Radius * (0.5f + (float)rnd.NextDouble() * 0.3f);
                Shape(PrimitiveType.Cylinder, "Lobulo", new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d), new Vector3(s, thick, s), CheeseMat());
            }

            for (int i = 0; i < 5; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
                float d = Radius * (float)rnd.NextDouble() * 0.6f;
                float s = 0.02f + (float)rnd.NextDouble() * 0.015f;
                Shape(PrimitiveType.Sphere, "Bolha", new Vector3(Mathf.Cos(a) * d, 0.0025f, Mathf.Sin(a) * d), new Vector3(s, s * 0.5f, s), BubbleMat());
            }
        }

        IEnumerator Grow()
        {
            const float dur = 0.35f;
            for (float t = 0f; t < dur; t += Time.deltaTime)
            {
                float x = t / dur - 1f;
                float e = 1f + 2.2f * x * x * x + 1.2f * x * x;   // easeOutBack
                transform.localScale = Vector3.one * Mathf.Max(0f, e);
                yield return null;
            }
            transform.localScale = Vector3.one;
            grown = true;
        }

        void Update()
        {
            // respira de leve: queijo quente
            if (grown && !dying) transform.localScale = Vector3.one * (1f + 0.015f * Mathf.Sin(Time.time * 2.2f));
        }

        /// <summary>Chamado a cada início de turno; quando acaba a vida, a poça derrete.</summary>
        public void TickTurn()
        {
            turnsLeft--;
            if (turnsLeft <= 0) Dismiss();
        }

        public void Dismiss()
        {
            if (dying) return;
            dying = true;
            StartCoroutine(Vanish());
        }

        IEnumerator Vanish()
        {
            const float dur = 0.45f;
            Vector3 from = transform.localScale;
            for (float t = 0f; t < dur; t += Time.deltaTime)
            {
                float k = 1f - t / dur;
                transform.localScale = from * (k * k);
                yield return null;
            }
            Destroy(gameObject);
        }

        void FixedUpdate()
        {
            if (dying || board == null) return;
            float k = Mathf.Exp(-Brake * Time.fixedDeltaTime);
            Vector3 c = transform.position;
            foreach (var b in board.ActiveBalls())
            {
                Vector3 d = b.transform.position - c; d.y = 0f;
                if (d.sqrMagnitude > Radius * Radius) continue;
                var rb = b.Body;
                Vector3 v = rb.linearVelocity;
                float hs = Mathf.Sqrt(v.x * v.x + v.z * v.z);
                if (hs < StickSpeed)
                {
                    // grudou: para de vez
                    rb.linearVelocity = new Vector3(0f, v.y, 0f);
                    rb.angularVelocity = Vector3.zero;
                    continue;
                }
                rb.linearVelocity = new Vector3(v.x * k, v.y, v.z * k);
                rb.angularVelocity *= k;
            }
        }
    }
}
