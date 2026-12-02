using UnityEngine;

namespace TacoTorto.UI
{
    /// <summary>
    /// Entrada suave do emblema da logo (losango, tacos cruzados e bola 8):
    /// aparece com fade + leve escala enquanto as letras caem. Só visual.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class LogoEmblem : MonoBehaviour
    {
        [SerializeField] float delay = 0.15f;
        [SerializeField] float duration = 0.9f;

        CanvasGroup group;
        RectTransform rect;
        float t;

        void OnEnable()
        {
            group = GetComponent<CanvasGroup>();
            rect = (RectTransform)transform;
            t = 0f;
            group.alpha = 0f;
            rect.localScale = Vector3.one * 0.92f;
        }

        void Update()
        {
            if (t > delay + duration) return;
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01((t - delay) / duration);
            float e = 1f - Mathf.Pow(1f - k, 3f);
            group.alpha = e;
            rect.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, e);
        }
    }
}
