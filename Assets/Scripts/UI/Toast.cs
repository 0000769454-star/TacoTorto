using System.Collections;
using TMPro;
using UnityEngine;

namespace TacoTorto.UI
{
    /// <summary>Aviso rápido no rodapé da tela (ex.: "Em breve").</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class Toast : MonoBehaviour
    {
        public static Toast Instance { get; private set; }

        [SerializeField] TMP_Text text;
        [SerializeField] float visibleSeconds = 2.4f;

        CanvasGroup group;
        RectTransform rect;
        Vector2 home;
        Coroutine routine;

        void Awake()
        {
            Instance = this;
            group = GetComponent<CanvasGroup>();
            rect = (RectTransform)transform;
            home = rect.anchoredPosition;
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
        }

        public static void Show(string message)
        {
            if (Instance != null) Instance.Display(message);
        }

        void Display(string message)
        {
            text.text = message;
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            float t = 0f;
            while (t < 0.25f)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / 0.25f);
                group.alpha = k;
                rect.anchoredPosition = home + new Vector2(0f, Mathf.Lerp(-24f, 0f, 1f - (1f - k) * (1f - k)));
                yield return null;
            }
            yield return new WaitForSecondsRealtime(visibleSeconds);
            t = 0f;
            while (t < 0.4f)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = 1f - Mathf.Clamp01(t / 0.4f);
                yield return null;
            }
            group.alpha = 0f;
        }
    }
}
