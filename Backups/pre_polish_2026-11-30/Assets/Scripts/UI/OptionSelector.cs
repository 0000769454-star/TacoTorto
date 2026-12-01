using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TacoTorto.UI
{
    /// <summary>
    /// Seletor de opções com setas (&lt; valor &gt;). Usado na tela de preparação de partida.
    /// </summary>
    public class OptionSelector : MonoBehaviour
    {
        [SerializeField] Button previous;
        [SerializeField] Button next;
        [SerializeField] TMP_Text valueLabel;
        [SerializeField] CanvasGroup group;
        [SerializeField] string[] options = { "-" };
        [SerializeField] int index;

        public event Action<int> Changed;

        public int Index => index;
        public string Value => options != null && options.Length > 0 ? options[index] : string.Empty;
        public int Count => options != null ? options.Length : 0;

        void Awake()
        {
            previous.onClick.AddListener(() => Step(-1));
            next.onClick.AddListener(() => Step(1));
            Refresh();
        }

        public void SetOptions(string[] values, int startIndex = 0)
        {
            options = values != null && values.Length > 0 ? values : new[] { "-" };
            index = Mathf.Clamp(startIndex, 0, options.Length - 1);
            Refresh();
        }

        public void SetIndex(int value, bool notify = false)
        {
            if (options == null || options.Length == 0) return;
            index = Mathf.Clamp(value, 0, options.Length - 1);
            Refresh();
            if (notify) Changed?.Invoke(index);
        }

        public void SetInteractable(bool value)
        {
            if (previous != null) previous.interactable = value;
            if (next != null) next.interactable = value;
            if (group != null) { group.alpha = value ? 1f : 0.4f; }
        }

        public void Step(int direction)
        {
            if (options == null || options.Length == 0) return;
            index = (index + direction + options.Length) % options.Length;
            Refresh();
            Changed?.Invoke(index);
        }

        void Refresh()
        {
            if (valueLabel != null && options != null && options.Length > 0)
                valueLabel.text = options[Mathf.Clamp(index, 0, options.Length - 1)];
        }
    }
}
