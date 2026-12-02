using TMPro;
using UnityEngine;

namespace TacoTorto.UI
{
    /// <summary>
    /// Animação orgânica por letra nos textos de um botão: cada caractere "respira"
    /// (escala + leve deslocamento vertical/horizontal) com ruído Perlin próprio,
    /// dando sensação de profundidade. Atua nos vértices do TMP, então funciona em
    /// todas as camadas 3D (texto original + cópias de profundidade) de forma idêntica,
    /// sem alterar texto, layout, cliques ou hierarquia. Independente de FPS.
    /// </summary>
    [DefaultExecutionOrder(200)]
    [DisallowMultipleComponent]
    public class LetterBreathing : MonoBehaviour
    {
        [Header("Amplitude (limites seguros p/ legibilidade)")]
        [SerializeField, Range(0f, 0.15f)] float scaleAmount = 0.075f;
        [SerializeField, Range(0f, 0.1f)] float liftAmount = 0.045f;   // fração da altura da linha
        [SerializeField, Range(0f, 0.03f)] float driftAmount = 0.01f;  // fração da altura da linha

        [Header("Ritmo")]
        [SerializeField] float baseSpeed = 0.45f;
        [SerializeField] float hoverIntensity = 1.7f;
        [SerializeField] float hoverEase = 3.5f;

        AnimatedButton owner;
        TMP_Text[] labels;
        CanvasGroup group;
        bool hover;
        float blend;          // 0 = normal, 1 = hover (suavizado)
        float clock;
        float seed;

        void Awake()
        {
            owner = GetComponentInParent<AnimatedButton>();
            group = GetComponentInParent<CanvasGroup>();
            seed = (Mathf.Abs((owner != null ? owner.name : name).GetHashCode()) % 997) * 0.37f;
        }

        void OnEnable()
        {
            labels = GetComponentsInChildren<TMP_Text>(true);
            AnimatedButton.HoverStarted += OnHoverStarted;
            AnimatedButton.HoverEnded += OnHoverEnded;
            hover = false;
            blend = 0f;
        }

        void OnDisable()
        {
            AnimatedButton.HoverStarted -= OnHoverStarted;
            AnimatedButton.HoverEnded -= OnHoverEnded;
        }

        void OnHoverStarted(AnimatedButton b) { if (b == owner) hover = true; }
        void OnHoverEnded(AnimatedButton b) { if (b == owner) hover = false; }

        static float Hash01(int n)
        {
            unchecked
            {
                uint x = (uint)n * 747796405u + 2891336453u;
                x = ((x >> (int)((x >> 28) + 4u)) ^ x) * 277803737u;
                x = (x >> 22) ^ x;
                return (x & 0xFFFFFF) / (float)0x1000000;
            }
        }

        void LateUpdate()
        {
            if (labels == null || labels.Length == 0) return;
            if (group != null && group.alpha < 0.01f) return;

            float dt = Time.unscaledDeltaTime;
            blend = Mathf.Lerp(blend, hover ? 1f : 0f, 1f - Mathf.Exp(-hoverEase * dt));
            float intensity = Mathf.Lerp(1f, hoverIntensity, blend);
            clock += dt * Mathf.Lerp(1f, 1.35f, blend);

            for (int l = 0; l < labels.Length; l++)
            {
                var tmp = labels[l];
                if (tmp == null || !tmp.gameObject.activeInHierarchy || string.IsNullOrEmpty(tmp.text)) continue;
                Animate(tmp, intensity);
            }
        }

        void Animate(TMP_Text tmp, float intensity)
        {
            tmp.ForceMeshUpdate();
            var info = tmp.textInfo;
            int count = info.characterCount;
            if (count == 0) return;

            for (int i = 0; i < count; i++)
            {
                var ch = info.characterInfo[i];
                if (!ch.isVisible) continue;

                // Ruído independente por letra: velocidade e fase próprias => ritmo orgânico.
                float speed = baseSpeed * (0.65f + 0.7f * Hash01(i * 13 + 5));
                float t = clock * speed;
                float nDepth = Mathf.PerlinNoise(seed + i * 1.73f, t) * 2f - 1f;           // -1..1 (perto/longe)
                float nLift = Mathf.PerlinNoise(seed + 40f + i * 2.11f, t * 0.8f + 9f) * 2f - 1f;
                float nDrift = Mathf.PerlinNoise(seed + 80f + i * 0.91f, t * 0.6f + 21f) * 2f - 1f;

                float scale = 1f + scaleAmount * intensity * nDepth;
                scale = Mathf.Clamp(scale, 0.9f, 1.13f);
                float lineH = Mathf.Max(1f, ch.ascender - ch.descender);
                float dy = lineH * liftAmount * intensity * (nLift * 0.6f + nDepth * 0.4f);
                float dx = lineH * driftAmount * intensity * nDrift;

                int mi = ch.materialReferenceIndex;
                int vi = ch.vertexIndex;
                var verts = info.meshInfo[mi].vertices;

                Vector3 center = (verts[vi] + verts[vi + 2]) * 0.5f;
                Vector3 offset = new Vector3(dx, dy, 0f);
                for (int v = 0; v < 4; v++)
                    verts[vi + v] = center + (verts[vi + v] - center) * scale + offset;
            }

            for (int m = 0; m < info.meshInfo.Length; m++)
            {
                info.meshInfo[m].mesh.vertices = info.meshInfo[m].vertices;
                tmp.UpdateGeometry(info.meshInfo[m].mesh, m);
            }
        }
    }
}
