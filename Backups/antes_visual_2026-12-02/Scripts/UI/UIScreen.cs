using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TacoTorto.UI
{
    /// <summary>
    /// Tela de interface com fade + deslize. Fica sempre ativa na hierarquia
    /// (controlada por CanvasGroup) para que as transições funcionem sem recriar nada.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class UIScreen : MonoBehaviour
    {
        [SerializeField] float duration = 0.38f;
        [SerializeField] Vector2 hiddenOffset = new Vector2(-70f, 0f);
        [SerializeField] bool startVisible;
        [Tooltip("Elemento que recebe o foco ao abrir (teclado/controle).")]
        [SerializeField] Selectable firstSelected;

        CanvasGroup group;
        RectTransform rect;
        Vector2 home;
        Coroutine routine;
        bool initialised;

        public bool IsVisible { get; private set; }

        void Awake() => Init();

        void Init()
        {
            if (initialised) return;
            initialised = true;
            group = GetComponent<CanvasGroup>();
            rect = (RectTransform)transform;
            home = rect.anchoredPosition;
            if (startVisible) ApplyState(1f, true); else ApplyState(0f, false);
        }

        void ApplyState(float t, bool visible)
        {
            IsVisible = visible;
            group.alpha = t;
            group.interactable = visible;
            group.blocksRaycasts = visible;
            rect.anchoredPosition = Vector2.LerpUnclamped(home + hiddenOffset, home, t);
        }

        public void Show()
        {
            Init();
            IsVisible = true;
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Animate(true));
        }

        public void Hide()
        {
            Init();
            IsVisible = false;
            group.interactable = false;
            group.blocksRaycasts = false;
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Animate(false));
        }

        public void ShowInstant() { Init(); ApplyState(1f, true); }
        public void HideInstant() { Init(); ApplyState(0f, false); }

        IEnumerator Animate(bool show)
        {
            float start = group.alpha;
            float end = show ? 1f : 0f;
            float t = 0f;
            float d = Mathf.Max(0.01f, duration * Mathf.Abs(end - start));
            while (t < d)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / d);
                float eased = 1f - Mathf.Pow(1f - k, 3f); // ease-out cúbico
                float a = Mathf.Lerp(start, end, eased);
                group.alpha = a;
                rect.anchoredPosition = Vector2.LerpUnclamped(home + hiddenOffset, home, a);
                yield return null;
            }
            ApplyState(end, show);
        }
    }
}
