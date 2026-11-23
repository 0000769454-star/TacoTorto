using System.Collections;
using UnityEngine;
using TacoTorto.Core;

namespace TacoTorto.Menu
{
    /// <summary>
    /// Anima a logo: entrada com letras "caindo" tortas, movimento ocioso sutil
    /// e transição entre o modo destaque (menu principal) e o modo compacto (submenus).
    /// </summary>
    public class LogoController : MonoBehaviour
    {
        [Header("Estrutura")]
        [SerializeField] RectTransform root;
        [SerializeField] RectTransform[] letters;
        [SerializeField] RectTransform subtitle;
        [SerializeField] CanvasGroup subtitleGroup;

        [Header("Poses")]
        [SerializeField] Vector2 heroPosition = new Vector2(0f, -40f);
        [SerializeField] float heroScale = 1f;
        [SerializeField] Vector2 compactPosition = new Vector2(0f, 20f);
        [SerializeField] float compactScale = 0.55f;

        [Header("Ocioso")]
        [SerializeField] float idleWobbleDegrees = 0.8f;
        [SerializeField] float idleBobPixels = 3f;

        Vector2 targetPos;
        float targetScale;
        Vector3[] baseScale;
        float[] baseRot;
        Vector2[] basePos;
        float[] letterEntrance;
        bool introDone;

        void Awake()
        {
            int n = letters.Length;
            baseScale = new Vector3[n];
            baseRot = new float[n];
            basePos = new Vector2[n];
            letterEntrance = new float[n];
            for (int i = 0; i < n; i++)
            {
                baseScale[i] = letters[i].localScale;
                baseRot[i] = letters[i].localEulerAngles.z;
                if (baseRot[i] > 180f) baseRot[i] -= 360f;
                letterEntrance[i] = 0f;
            }
            targetPos = heroPosition; targetScale = heroScale;
            root.anchoredPosition = heroPosition;
            root.localScale = Vector3.one * heroScale;
            if (subtitleGroup) subtitleGroup.alpha = 0f;
        }

        void Start()
        {
            // posições base dos filhos só existem depois do primeiro layout
            StartCoroutine(CaptureThenIntro());
        }

        IEnumerator CaptureThenIntro()
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            yield return null;
            for (int i = 0; i < letters.Length; i++) basePos[i] = letters[i].anchoredPosition;
            for (int i = 0; i < letters.Length; i++) letters[i].localScale = Vector3.zero;
            PlayIntro();
        }

        public void PlayIntro() { StartCoroutine(Intro()); }

        IEnumerator Intro()
        {
            AudioManager.Whoosh();
            float stagger = 0.075f, dur = 0.7f;
            float total = stagger * letters.Length + dur;
            float t = 0f;
            while (t < total)
            {
                t += Time.unscaledDeltaTime;
                for (int i = 0; i < letters.Length; i++)
                    letterEntrance[i] = Mathf.Clamp01((t - i * stagger) / dur);
                yield return null;
            }
            for (int i = 0; i < letters.Length; i++) letterEntrance[i] = 1f;
            introDone = true;
        }

        public IEnumerator WaitForIntro() { while (!introDone) yield return null; }

        public void SetHero() { targetPos = heroPosition; targetScale = heroScale; if (subtitleGroup) StartCoroutine(FadeSubtitle(1f)); }
        public void SetCompact() { targetPos = compactPosition; targetScale = compactScale; if (subtitleGroup) StartCoroutine(FadeSubtitle(0f)); }

        IEnumerator FadeSubtitle(float to)
        {
            while (!Mathf.Approximately(subtitleGroup.alpha, to))
            {
                subtitleGroup.alpha = Mathf.MoveTowards(subtitleGroup.alpha, to, Time.unscaledDeltaTime * 3f);
                yield return null;
            }
        }

        static float EaseOutBack(float x)
        {
            const float c1 = 1.9f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float k = 1f - Mathf.Exp(-6f * dt);
            root.anchoredPosition = Vector2.Lerp(root.anchoredPosition, targetPos, k);
            root.localScale = Vector3.Lerp(root.localScale, Vector3.one * targetScale, k);

            float time = Time.unscaledTime;
            for (int i = 0; i < letters.Length; i++)
            {
                float e = letterEntrance[i];
                float s = e <= 0f ? 0f : EaseOutBack(e);
                letters[i].localScale = baseScale[i] * s;

                float drop = (1f - Mathf.Clamp01(e * 1.4f)) * 220f;
                float spin = (1f - e) * (i % 2 == 0 ? 25f : -25f);
                float wob = introDone ? Mathf.Sin(time * 0.9f + i * 0.8f) * idleWobbleDegrees : 0f;
                float bob = introDone ? Mathf.Sin(time * 1.1f + i * 0.6f) * idleBobPixels : 0f;
                letters[i].anchoredPosition = basePos[i] + new Vector2(0f, drop + bob);
                letters[i].localRotation = Quaternion.Euler(0f, 0f, baseRot[i] + spin + wob);
            }
        }
    }
}
