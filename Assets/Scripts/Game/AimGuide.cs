using System.Collections.Generic;
using UnityEngine;

namespace TacoTorto.Game
{
    /// <summary>
    /// Desenha a previsão da tacada (ShotPath) como traços neon vermelhos finos, deitados sobre o feltro em coordenadas de MUNDO
    /// (LineRenderer com alinhamento TransformZ: a fita acompanha a perspectiva da câmera e a geometria da mesa).
    /// Linha principal = trajeto da bola branca (com reflexões); bola fantasma no choque; traço curto da bola alvo e da branca depois do
    /// choque; anel na caçapa quando a bola vai cair.
    /// </summary>
    public class AimGuide
    {
        const float LineLift = 0.0035f;   // altura sobre o feltro (evita z-fighting)
        const float RingY = 0.897f;       // anel da caçapa: logo acima do aro dourado
        const float Step = 0.025f;        // espaçamento dos pontos (gradiente uniforme ao longo do traço)

        readonly LineRenderer main, objLine, defLine, ghostRing, pocketRing, objPocketRing;
        readonly List<Vector3> dense = new List<Vector3>(160);
        readonly Gradient grad = new Gradient();
        readonly GradientColorKey[] colorKeys = { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) };
        readonly GradientAlphaKey[] alphaKeys = new GradientAlphaKey[3];

        static readonly int FadeId = Shader.PropertyToID("_Fade");
        readonly MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        float fadeT = -1f, fadeDur = 0.5f;
        bool fadeApplied;

        public bool Visible { get; private set; }
        public bool Fading { get { return fadeT >= 0f; } }
        public LineRenderer Main { get { return main; } }

        public AimGuide(Transform parent, Material mat)
        {
            if (mat == null)
            {
                var sh = Shader.Find("TacoTorto/NeonLine");
                if (sh != null) mat = new Material(sh) { name = "mat_aim_runtime" };
            }
            main = Make(parent, "MiraLinha", mat, false, 24);
            objLine = Make(parent, "MiraAlvo", mat, false, 4);
            defLine = Make(parent, "MiraBrancaDepois", mat, false, 4);
            ghostRing = Make(parent, "MiraBolaFantasma", mat, true, 0);
            pocketRing = Make(parent, "MiraCacapa", mat, true, 0);
            objPocketRing = Make(parent, "MiraCacapaAlvo", mat, true, 0);
            ghostRing.positionCount = 32; pocketRing.positionCount = 40; objPocketRing.positionCount = 40;
            SetVisible(false);
        }

        static LineRenderer Make(Transform parent, string name, Material mat, bool loop, int caps)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.useWorldSpace = true;
            lr.loop = loop;
            lr.alignment = LineAlignment.TransformZ;
            lr.textureMode = LineTextureMode.Stretch;
            lr.numCapVertices = loop ? 0 : 4;
            lr.numCornerVertices = 4;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            lr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            lr.allowOcclusionWhenDynamic = false;
            if (mat != null) lr.sharedMaterial = mat;
            return lr;
        }

        public void SetVisible(bool v)
        {
            Visible = v; fadeT = -1f; if (fadeApplied) ApplyFade(1f);
            main.enabled = v; objLine.enabled = v; defLine.enabled = v;
            ghostRing.enabled = v; pocketRing.enabled = v; objPocketRing.enabled = v;
        }

        /// <summary>Faz a linha sumir suavemente (fade out) em 'duration' segundos; depois desliga.</summary>
        public void FadeOut(float duration)
        {
            if (!Visible || fadeT >= 0f) return;
            fadeDur = Mathf.Max(0.05f, duration); fadeT = 0f;
        }

        /// <summary>Chamar todo frame (ShotController.Update) para animar o fade.</summary>
        public void Tick(float dt)
        {
            if (fadeT < 0f) return;
            fadeT += dt;
            float k = Mathf.Clamp01(fadeT / fadeDur);
            ApplyFade(1f - k); // linear: some de forma contínua e perceptível
            if (k >= 1f) SetVisible(false);
        }

        void ApplyFade(float f)
        {
            fadeApplied = f < 0.999f;
            Apply(main, f); Apply(objLine, f); Apply(defLine, f);
            Apply(ghostRing, f); Apply(pocketRing, f); Apply(objPocketRing, f);
        }

        void Apply(LineRenderer lr, float f)
        {
            lr.GetPropertyBlock(mpb);
            mpb.SetFloat(FadeId, f);
            lr.SetPropertyBlock(mpb);
        }

        // ------------------------------------------------------------------ desenho

        public void Draw(ShotPath p, float width)
        {
            Visible = true; fadeT = -1f; if (fadeApplied) ApplyFade(1f);
            float y = TableLayout.FeltY + LineLift;

            // trajeto da bola branca: cheio até o choque; some suavemente quando termina por alcance
            float total = Mathf.Max(0.01f, p.cueLength);
            float fadeLen = Mathf.Min(0.6f, total * 0.65f);
            float fadeStart = p.cueFades ? Mathf.Clamp01(1f - fadeLen / total) : 1f;
            Fill(main, p.cue, y, width, 0.95f, p.cueFades ? 0f : 0.95f, fadeStart);

            // choque com outra bola: bola fantasma + direção da bola alvo + desvio da branca
            bool hit = p.hitsBall && p.cue.Count > 0;
            if (hit)
            {
                Circle(ghostRing, p.ghost, p.radius, y, width * 0.55f, 0.85f);
                Fill(objLine, p.objectPath, y, width * 0.8f, 0.9f, 0f, 0.35f);
                Fill(defLine, p.deflectPath, y, width * 0.6f, 0.55f, 0f, 0.3f);
            }
            else { ghostRing.enabled = false; objLine.enabled = false; defLine.enabled = false; }

            // caçapas
            RingAtPocket(pocketRing, p.cuePocket, width);
            RingAtPocket(objPocketRing, hit ? p.objectPocket : null, width);
        }

        void RingAtPocket(LineRenderer lr, PocketInfo pk, float width)
        {
            if (pk == null) { lr.enabled = false; return; }
            Circle(lr, new Vector3(pk.center.x, 0f, pk.center.y), pk.capture * 0.85f, RingY, width * 0.55f, 0.9f);
        }

        void Fill(LineRenderer lr, List<Vector3> pts, float y, float width, float a0, float a1, float fadeStart)
        {
            if (pts.Count < 2) { lr.enabled = false; return; }
            dense.Clear();
            Vector3 first = pts[0]; first.y = y; dense.Add(first);
            for (int i = 1; i < pts.Count; i++)
            {
                Vector3 a = pts[i - 1]; a.y = y;
                Vector3 b = pts[i]; b.y = y;
                float len = Vector3.Distance(a, b);
                int n = Mathf.Max(1, Mathf.CeilToInt(len / Step));
                for (int j = 1; j <= n; j++) dense.Add(Vector3.Lerp(a, b, j / (float)n));
            }
            lr.positionCount = dense.Count;
            for (int i = 0; i < dense.Count; i++) lr.SetPosition(i, dense[i]);
            lr.widthMultiplier = width;
            lr.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.6f));
            SetAlpha(lr, a0, a1, fadeStart);
            lr.enabled = true;
        }

        void Circle(LineRenderer lr, Vector3 center, float radius, float y, float width, float alpha)
        {
            int n = lr.positionCount;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                lr.SetPosition(i, new Vector3(center.x + Mathf.Cos(a) * radius, y, center.z + Mathf.Sin(a) * radius));
            }
            lr.widthMultiplier = width;
            lr.widthCurve = AnimationCurve.Constant(0f, 1f, 1f);
            SetAlpha(lr, alpha, alpha, 0.999f);
            lr.enabled = true;
        }

        void SetAlpha(LineRenderer lr, float a0, float a1, float fadeStart)
        {
            fadeStart = Mathf.Clamp(fadeStart, 0.01f, 0.999f);
            alphaKeys[0] = new GradientAlphaKey(a0, 0f);
            alphaKeys[1] = new GradientAlphaKey(a0, fadeStart);
            alphaKeys[2] = new GradientAlphaKey(a1, 1f);
            grad.SetKeys(colorKeys, alphaKeys);
            lr.colorGradient = grad;
        }
    }
}
