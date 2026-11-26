using System.Collections;
using TMPro;
using UnityEngine;
using TacoTorto.UI;

namespace TacoTorto.Menu
{
    /// <summary>
    /// Linha de texto sob os botões: alterna frases aleatórias e, ao passar o mouse
    /// em um botão, mostra a descrição engraçada dele.
    /// </summary>
    public class MenuHintLabel : MonoBehaviour
    {
        [SerializeField] TMP_Text text;
        [SerializeField] CanvasGroup group;
        [SerializeField] float tagInterval = 6.5f;
        [SerializeField, TextArea] string[] taglines =
        {
            "Aqui nem o taco é reto.",
            "Mesa perfeita. Jogador em desenvolvimento.",
            "Giz azul não conserta mira torta.",
            "Cuidado: as bolas têm vida própria.",
            "Primeiro a gente erra. Depois culpa o taco.",
            "Sua tacada é original. Ninguém nunca errou assim.",
            "Qualquer semelhança com um taco reto é mera coincidência.",
            "A caçapa não é o problema. É a pontaria.",
            "100% dos tacos já foram quebrados por alguém."
        };

        string hoverText;
        float timer;
        int lastIndex = -1;
        string shown;
        Coroutine fade;

        void OnEnable()
        {
            AnimatedButton.HoverStarted += OnHover;
            AnimatedButton.HoverEnded += OnHoverEnd;
        }

        void OnDisable()
        {
            AnimatedButton.HoverStarted -= OnHover;
            AnimatedButton.HoverEnded -= OnHoverEnd;
        }

        void Start() { ShowRandomTagline(true); }

        void OnHover(AnimatedButton b)
        {
            if (string.IsNullOrEmpty(b.hint)) return;
            hoverText = b.hint;
            SetText(hoverText);
        }

        void OnHoverEnd(AnimatedButton b)
        {
            if (hoverText == null) return;
            hoverText = null;
            timer = 0f;
            ShowRandomTagline(false);
        }

        void Update()
        {
            if (hoverText != null || taglines.Length == 0) return;
            timer += Time.unscaledDeltaTime;
            if (timer >= tagInterval) { timer = 0f; ShowRandomTagline(false); }
        }

        void ShowRandomTagline(bool instant)
        {
            if (taglines.Length == 0) return;
            int i;
            do { i = Random.Range(0, taglines.Length); } while (i == lastIndex && taglines.Length > 1);
            lastIndex = i;
            if (instant) { text.text = taglines[i]; shown = taglines[i]; group.alpha = 1f; }
            else SetText(taglines[i]);
        }

        void SetText(string value)
        {
            if (value == shown) return;
            shown = value;
            if (fade != null) StopCoroutine(fade);
            fade = StartCoroutine(Swap(value));
        }

        IEnumerator Swap(string value)
        {
            float a = group.alpha;
            while (a > 0f) { a -= Time.unscaledDeltaTime * 6f; group.alpha = Mathf.Max(0f, a); yield return null; }
            text.text = value;
            while (a < 1f) { a += Time.unscaledDeltaTime * 4f; group.alpha = Mathf.Min(1f, a); yield return null; }
        }
    }
}
