using System.Collections.Generic;
using UnityEngine;

namespace TacoTorto.Game
{
    /// <summary>
    /// Desenha a previsão da tacada (ShotPath) como fios finos deitados sobre o feltro em coordenadas de MUNDO
    /// (LineRenderer com alinhamento TransformZ: a fita acompanha a perspectiva da câmera e a geometria da mesa):
    /// marfim para a branca, azul-gelo para a bola alvo, tracejado para o desvio e latão no anel da caçapa.
    /// A transparência é ajustável (GameSettings.AimOpacity). Só desenha: não entra em nenhum cálculo de física.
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

        static readonly Color Ivory = new Color(0.97f, 0.94f, 0.86f, 1f);
        static readonly Color Ice = new Color(0.66f, 0.89f, 1f, 1f);
        static readonly Color Brass = new Color(0.93f, 0.76f, 0.42f, 1f);
        static readonly int OpacityId = Shader.PropertyToID("_TT_AimOpacity");

        public AimGuide(Transform parent, Material fallback)
        {
            var sh = Resources.Load<Shader>("Club/TT_AimLine");
            System.Func<string, Color, float, float, float, Material> make = (name, color, core, dash, flow) =>
            {
                if (sh == null) return fallback;
                var m = new Material(sh) { name = name };
                m.SetColor("_Color", color); m.SetFloat("_Core", core); m.SetFloat("_Dash", dash); m.SetFloat("_Flow", flow);
                return m;
            };
            var ring = make("mat_mira_anel", Ivory, 0.45f, 0f, 0f);
            var pocket = make("mat_mira_cacapa", Brass, 0.5f, 0f, 0f);
            main = Make(parent, "MiraLinha", make("mat_mira", Ivory, 0.42f, 0f, 1f), false, 24);
            objLine = Make(parent, "MiraAlvo", make("mat_mira_alvo", Ice, 0.45f, 0f, 0f), false, 4);
            defLine = Make(parent, "MiraBrancaDepois", make("mat_mira_desvio", Ivory, 0.45f, 0.045f, 0f), false, 4);
            ghostRing = Make(parent, "MiraBolaFantasma", ring, true, 0);
            pocketRing = Make(parent, "MiraCacapa", pocket, true, 0);
            objPocketRing = Make(parent, "MiraCacapaAlvo", pocket, true, 0);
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
            lr.textureMode = LineTextureMode.Tile;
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
            Shader.SetGlobalFloat(OpacityId, TacoTorto.Core.GameSettings.AimOpacity);
            width *= 0.62f;

            // trajeto da bola branca: cheio até o choque; some suavemente quando termina por alcance
            float total = Mathf.Max(0.01f, p.cueLength);
            float fadeLen = Mathf.Min(0.6f, total * 0.65f);
            float fadeStart = p.cueFades ? Mathf.Clamp01(1f - fadeLen / total) : 1f;
            Fill(main, p.cue, y, width, 0.95f, p.cueFades ? 0f : 0.95f, fadeStart);

            // choque com outra bola: bola fantasma + direção da bola alvo + desvio da branca
            bool hit = p.hitsBall && p.cue.Count > 0;
            if (hit)
            {
                Circle(ghostRing, p.ghost, p.radius, y, width * 0.75f, 0.95f);
                Fill(objLine, p.objectPath, y, width * 1.1f, 1f, 0f, 0.6f);
                Fill(defLine, p.deflectPath, y, width * 0.85f, 0.75f, 0f, 0.5f);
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
