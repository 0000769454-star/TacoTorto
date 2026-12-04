using System.Collections.Generic;
using UnityEngine;

namespace TacoTorto.Gameplay
{
    /// <summary>
    /// Rastro de fogo da TACADA PIMENTA. Enquanto a branca rola rápido, deixa chamas no quadro.
    /// Cada chama empurra para longe as bolinhas que estiverem perto e as "queima": a bolinha pega fogo
    /// por um instante (chama em cima) e escurece (chamuscada) antes de voltar ao normal.
    /// </summary>
    public class PepperTrail : MonoBehaviour
    {
        const int MaxFlames = 90;
        const float FlameLife = 1.5f;     // duração de cada chama do rastro
        const float PushRadius = 0.13f;   // alcance do empurrão
        const float PushAccel = 2.6f;     // aceleração do empurrão (m/s²)
        const float Spacing = 0.065f;     // distância entre chamas ao longo do caminho
        const float MinSpeed = 0.5f;      // só deixa fogo se a branca estiver acima disso

        class Flame
        {
            public Transform t;
            public MeshRenderer r;
            public float life, max, size, seed;
            public Vector3 pos;
            public PaperBall follow;      // chama presa a uma bolinha (pegou fogo)
        }

        BoardTable board;
        PaperBall ball;
        bool active;
        float graceUntil;   // o impulso da tacada só vira velocidade no próximo passo da física
        Vector3 lastSpawn;

        readonly List<Flame> live = new List<Flame>();
        readonly Stack<Flame> pool = new Stack<Flame>();
        readonly Dictionary<PaperBall, Flame> burning = new Dictionary<PaperBall, Flame>();
        readonly Dictionary<PaperBall, float> scorch = new Dictionary<PaperBall, float>();
        readonly Dictionary<PaperBall, Renderer> rends = new Dictionary<PaperBall, Renderer>();
        readonly List<PaperBall> tmp = new List<PaperBall>();
        MaterialPropertyBlock flameBlock, scorchBlock;
        static Material flameMat;

        public void Init(BoardTable b)
        {
            board = b;
            flameBlock = new MaterialPropertyBlock();
            scorchBlock = new MaterialPropertyBlock();
        }

        static Material FlameMat()
        {
            if (flameMat == null)
            {
                flameMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                flameMat.SetColor("_BaseColor", new Color(1f, 0.55f, 0.1f));
                flameMat.SetFloat("_Smoothness", 0f);
                flameMat.EnableKeyword("_EMISSION");
                flameMat.SetColor("_EmissionColor", new Color(1f, 0.5f, 0.1f) * 2f);
            }
            return flameMat;
        }

        /// <summary>Começa o rastro: chamado logo após a tacada com pimenta.</summary>
        public void Begin(PaperBall cueBall)
        {
            ball = cueBall;
            active = ball != null;
            graceUntil = Time.time + 0.3f;
            if (active) lastSpawn = ball.transform.position;
        }

        /// <summary>Apaga tudo (nova rodada / reinício).</summary>
        public void Clear()
        {
            active = false;
            for (int i = live.Count - 1; i >= 0; i--) Release(live[i]);
            live.Clear();
            burning.Clear();
            tmp.Clear();
            tmp.AddRange(scorch.Keys);
            foreach (var b in tmp) ApplyScorch(b, 0f);
            scorch.Clear();
        }

        Flame Obtain()
        {
            Flame f;
            if (pool.Count > 0)
            {
                f = pool.Pop();
                f.t.gameObject.SetActive(true);
            }
            else
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "Chama";
                DestroyImmediate(go.GetComponent<Collider>());   // só visual
                go.transform.SetParent(transform, false);
                var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterial = FlameMat();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                f = new Flame { t = go.transform, r = r };
            }
            f.follow = null;
            f.seed = Random.value * 100f;
            return f;
        }

        void Release(Flame f)
        {
            if (f.follow != null) burning.Remove(f.follow);
            f.follow = null;
            f.t.gameObject.SetActive(false);
            pool.Push(f);
        }

        void SpawnFlame(Vector3 p)
        {
            if (live.Count >= MaxFlames)
            {
                // recicla a chama mais antiga que não esteja presa a uma bolinha
                for (int i = 0; i < live.Count; i++)
                    if (live[i].follow == null) { Release(live[i]); live.RemoveAt(i); break; }
                if (live.Count >= MaxFlames) return;
            }
            var f = Obtain();
            f.pos = new Vector3(p.x, board.surfaceY + 0.012f, p.z);
            f.max = f.life = FlameLife * Random.Range(0.85f, 1.15f);
            f.size = Random.Range(0.075f, 0.115f);
            live.Add(f);
        }

        void Ignite(PaperBall b, bool doScorch, float life)
        {
            if (b == null || b.Pocketed) return;
            if (!burning.TryGetValue(b, out var f) || f == null || !live.Contains(f))
            {
                f = Obtain();
                f.follow = b;
                f.size = 0.085f;
                f.max = f.life = life;
                live.Add(f);
                burning[b] = f;
            }
            else f.life = Mathf.Max(f.life, life);
            if (doScorch) scorch[b] = 5f;
        }

        void FixedUpdate()
        {
            if (board == null) return;

            // 1) a branca em chamas deixa o rastro
            if (active)
            {
                if (ball == null || ball.Pocketed || (Time.time > graceUntil && !ball.IsMoving)) active = false;
                else
                {
                    Vector3 v = ball.Body.linearVelocity; v.y = 0f;
                    if (v.magnitude > MinSpeed)
                    {
                        Vector3 p = ball.transform.position;
                        Vector3 d = p - lastSpawn; d.y = 0f;
                        if (d.magnitude >= Spacing) { SpawnFlame(p); lastSpawn = p; }
                        Ignite(ball, false, 0.35f);   // a própria branca fica pegando fogo (sem chamuscar)
                    }
                }
            }

            // 2) as chamas do rastro empurram e queimam as outras bolinhas
            if (live.Count == 0) return;
            var cueBall = board.cueBall;
            foreach (var b in board.ActiveBalls())
            {
                if (b == cueBall) continue;
                Vector3 bp = b.transform.position;
                bool touched = false;
                for (int i = 0; i < live.Count; i++)
                {
                    var f = live[i];
                    if (f.follow != null || f.life / f.max < 0.2f) continue;
                    Vector3 d = bp - f.pos; d.y = 0f;
                    float dist = d.magnitude;
                    if (dist > PushRadius) continue;
                    Vector3 dir = dist > 0.001f ? d / dist : new Vector3(Random.value - 0.5f, 0f, Random.value - 0.5f).normalized;
                    float fall = 1f - dist / PushRadius;
                    b.Body.AddForce(dir * (PushAccel * (0.4f + 0.6f * fall)), ForceMode.Acceleration);
                    touched = true;
                }
                if (touched) Ignite(b, true, 1.2f);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;

            for (int i = live.Count - 1; i >= 0; i--)
            {
                var f = live[i];
                f.life -= dt;
                if (f.life <= 0f || (f.follow != null && f.follow.Pocketed))
                {
                    Release(f);
                    live.RemoveAt(i);
                    continue;
                }

                float flick = 0.85f + 0.3f * Mathf.PerlinNoise(Time.time * 18f, f.seed);
                float k, size;
                Vector3 pos;
                if (f.follow != null)
                {
                    k = Mathf.Clamp01(f.life / 0.4f);
                    size = f.size * flick * (0.4f + 0.6f * k);
                    pos = f.follow.transform.position + Vector3.up * (PaperBall.Radius * 0.9f);
                }
                else
                {
                    k = Mathf.Clamp01(f.life / f.max);
                    size = f.size * flick * Mathf.Pow(k, 0.7f);
                    pos = f.pos + Vector3.up * ((1f - k) * 0.05f);   // sobe um pouco enquanto apaga
                }
                f.t.position = pos;
                f.t.localScale = new Vector3(size, size * 1.35f, size);

                Color c = Color.Lerp(new Color(0.9f, 0.14f, 0.04f), new Color(1f, 0.88f, 0.35f), k);
                flameBlock.SetColor("_BaseColor", c);
                flameBlock.SetColor("_EmissionColor", c * (1.2f + 1.3f * k));
                f.r.SetPropertyBlock(flameBlock);
            }

            // chamuscado: escurece rápido, mantém um pouco e volta ao normal
            if (scorch.Count > 0)
            {
                tmp.Clear();
                tmp.AddRange(scorch.Keys);
                foreach (var b in tmp)
                {
                    float t = scorch[b] - dt;
                    if (t <= 0f) { scorch.Remove(b); ApplyScorch(b, 0f); }
                    else { scorch[b] = t; ApplyScorch(b, Mathf.Clamp01(t / 2.5f)); }
                }
            }
        }

        void ApplyScorch(PaperBall b, float s)
        {
            if (b == null) return;
            if (!rends.TryGetValue(b, out var r) || r == null)
            {
                r = b.GetComponentInChildren<Renderer>();
                rends[b] = r;
            }
            if (r == null) return;
            if (s <= 0f) { r.SetPropertyBlock(null); return; }
            var mat = r.sharedMaterial;
            if (mat == null) return;
            string prop = mat.HasProperty("_BaseColor") ? "_BaseColor" : (mat.HasProperty("_Color") ? "_Color" : null);
            if (prop == null) return;
            Color c = Color.Lerp(mat.GetColor(prop), new Color(0.12f, 0.08f, 0.06f), 0.85f * s);
            scorchBlock.Clear();
            scorchBlock.SetColor(prop, c);
            r.SetPropertyBlock(scorchBlock);
        }
    }
}
