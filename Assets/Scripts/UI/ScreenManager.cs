using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using TacoTorto.Core;

namespace TacoTorto.UI
{
    /// <summary>
    /// Controla qual tela está aberta e o histórico de navegação (botão Voltar / Esc).
    /// Cada troca passa pela transição do taco (CueSmashTransition).
    /// </summary>
    public class ScreenManager : MonoBehaviour
    {
        [SerializeField] UIScreen initialScreen;

        readonly Stack<UIScreen> history = new Stack<UIScreen>();
        UIScreen current;
        bool busy;

        public UIScreen Current => current;
        public bool CanGoBack => history.Count > 0;
        public bool Busy => busy;

        /// <summary>Disparado depois de uma troca. Parâmetros: (nova tela, é a tela inicial?)</summary>
        public event Action<UIScreen, bool> ScreenChanged;

        void Start()
        {
            current = initialScreen;
        }

        public void Open(UIScreen screen)
        {
            if (screen == null || screen == current || busy) return;
            StartCoroutine(Run(() =>
            {
                if (current != null) { history.Push(current); current.Hide(); }
                current = screen;
                current.Show();
                ScreenChanged?.Invoke(current, current == initialScreen);
            }));
        }

        public void Back()
        {
            if (history.Count == 0 || busy) return;
            AudioManager.Back();
            StartCoroutine(Run(() =>
            {
                current.Hide();
                current = history.Pop();
                current.Show();
                ScreenChanged?.Invoke(current, current == initialScreen);
            }));
        }

        IEnumerator Run(Action change)
        {
            busy = true;
            yield return CueSmashTransition.Instance.Play(change);
            busy = false;
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) Back();
        }
    }
}
