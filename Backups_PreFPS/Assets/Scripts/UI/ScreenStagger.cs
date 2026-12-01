using System.Collections;
using UnityEngine;

namespace TacoTorto.UI
{
    /// <summary>
    /// Entrada escalonada dos elementos de uma tela: cada item desliza e aparece em sequência
    /// toda vez que a UIScreen associada se torna visível.
    /// </summary>
    public class ScreenStagger : MonoBehaviour
    {
        [SerializeField] UIScreen screen;
        [SerializeField] RectTransform[] items;
        [SerializeField] float startDelay = 0.14f;
        [SerializeField] float delay = 0.075f;
        [SerializeField] float duration = 0.55f;
        [SerializeField] Vector2 offset = new Vector2(-110f, 0f);

        CanvasGroup[] groups;
        Vector2[] home;
        bool wasVisible;
        Coroutine routine;

        void Awake()
        {
            int n = items.Length;
            groups = new CanvasGroup[n];
            home = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                home[i] = items[i].anchoredPosition;
                var g = items[i].GetComponent<CanvasGroup>();
                if (g == null) g = items[i].gameObject.AddComponent<CanvasGroup>();
                groups[i] = g;
                g.alpha = 0f;
                items[i].anchoredPosition = home[i] + offset;
            }
        }

        void Update()
        {
            bool visible = screen != null && screen.IsVisible;
            if (visible && !wasVisible)
            {
                if (routine != null) StopCoroutine(routine);
                routine = StartCoroutine(Play());
            }
            wasVisible = visible;
        }

        static float EaseOutBack(float x)
        {
            const float c1 = 1.5f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }

        IEnumerator Play()
        {
            for (int i = 0; i < items.Length; i++)
            {
                groups[i].alpha = 0f;
                items[i].anchoredPosition = home[i] + offset;
            }
            yield return new WaitForSecondsRealtime(startDelay);

            float total = delay * (items.Length - 1) + duration;
            float t = 0f;
            while (t < total)
            {
                t += Time.unscaledDeltaTime;
                for (int i = 0; i < items.Length; i++)
                {
                    float k = Mathf.Clamp01((t - i * delay) / duration);
                    groups[i].alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k * 1.6f));
                    items[i].anchoredPosition = Vector2.LerpUnclamped(home[i] + offset, home[i], EaseOutBack(k));
                }
                yield return null;
            }
            for (int i = 0; i < items.Length; i++)
            {
                groups[i].alpha = 1f;
                items[i].anchoredPosition = home[i];
            }
        }
    }
}
