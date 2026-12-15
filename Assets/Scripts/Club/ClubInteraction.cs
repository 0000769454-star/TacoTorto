using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TacoTorto.Game;
using TacoTorto.UI;

namespace TacoTorto.Club
{
    /// <summary>Um ponto do salão com o qual o jogador pode interagir.</summary>
    public class Spot
    {
        public string Id;
        public Func<Vector3> Position;
        public float Radius = 1.4f;
        public Func<string> Label;
        public Action Use;
        public Func<bool> Enabled;
        /// <summary>Tecla normal (andando). Sentado, E é "levantar", então os demais usam F.</summary>
        public bool SeatedAllowed;
    }

    /// <summary>
    /// Sistema central de interação: escolhe o ponto mais próximo que o jogador está olhando e mostra um aviso
    /// discreto "[E] ...". Sentado, E levanta e F usa o que estiver ao alcance.
    /// </summary>
    [DefaultExecutionOrder(40)]
    public class ClubInteraction : MonoBehaviour
    {
        public static ClubInteraction Instance { get; private set; }
        public readonly List<Spot> Spots = new List<Spot>();
        public Spot Current { get; private set; }

        CanvasGroup group;
        TextMeshProUGUI label;
        int usedFrame = -1;

        void Awake()
        {
            Instance = this;
            var canvas = ClubUI.NewCanvas("Aviso_Interacao", 22, transform);
            var box = ClubUI.Rect("Caixa", canvas.transform, new Vector2(0f, 150f), new Vector2(620f, 46f), new Vector2(0.5f, 0f));
            group = box.gameObject.AddComponent<CanvasGroup>(); group.alpha = 0f; group.blocksRaycasts = false;
            PremiumUI.Layer(box, "Penumbra", "fade", new Color(0.03f, 0.02f, 0.015f, 0.82f), 0f, false);
            label = ClubUI.Text(box, "", 24f, Vector2.zero, new Vector2(620f, 46f), TextAlignmentOptions.Center, PremiumUI.BrassLight, ClubUI.LabelFont);
            label.characterSpacing = 3f;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            var pc = PlayerController.Instance;
            Current = null;
            bool free = pc != null && Time.timeScale > 0f && !pc.UiOpen && !ClubUI.AnyOpen && !Jukebox.IsOpen && !Jukebox.ClosedThisFrame
                        && (pc.State == PlayerState.Roam || pc.State == PlayerState.Seated) && !pc.SitTransition;
            string text = "";
            if (free)
            {
                bool seated = pc.State == PlayerState.Seated;
                Vector3 eye = pc.ViewPosition, fwd = pc.LookForward;
                Vector3 flat = new Vector3(fwd.x, 0f, fwd.z).normalized;
                float best = float.MaxValue;
                foreach (var s in Spots)
                {
                    if (seated && !s.SeatedAllowed) continue;
                    if (s.Enabled != null && !s.Enabled()) continue;
                    Vector3 p = s.Position();
                    Vector3 d = p - (seated ? eye : pc.transform.position); d.y = 0f;
                    float dist = d.magnitude;
                    if (dist > s.Radius) continue;
                    float ang = dist > 0.35f ? Vector3.Angle(flat, d) : 0f;
                    if (ang > 65f) continue;
                    float score = dist + ang / 60f;
                    if (score < best) { best = score; Current = s; }
                }
                var kb = Keyboard.current;
                if (seated)
                {
                    text = "[E]  LEVANTAR" + (Current != null ? "        [F]  " + Current.Label() : "");
                    if (kb != null && usedFrame != Time.frameCount)
                    {
                        if (kb.eKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) { usedFrame = Time.frameCount; pc.StandUp(); }
                        else if (Current != null && kb.fKey.wasPressedThisFrame) { usedFrame = Time.frameCount; Current.Use(); }
                    }
                }
                else if (Current != null)
                {
                    text = "[E]  " + Current.Label();
                    if (kb != null && kb.eKey.wasPressedThisFrame && usedFrame != Time.frameCount) { usedFrame = Time.frameCount; Current.Use(); }
                }
            }
            if (text.Length > 0) label.text = text;
            group.alpha = Mathf.MoveTowards(group.alpha, text.Length > 0 ? 1f : 0f, Time.unscaledDeltaTime * 6f);
        }
    }
}
