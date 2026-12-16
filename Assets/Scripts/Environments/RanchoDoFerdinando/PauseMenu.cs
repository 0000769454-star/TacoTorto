using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TacoTorto.Core;

namespace Rancho
{
    /// <summary>
    /// Menu de pausa da partida: Esc abre/fecha (Continuar, Reiniciar partida, Voltar ao menu).
    /// No fim da partida mostra os botoes "Jogar de novo" (R) e "Voltar ao menu" (M).
    /// E criado automaticamente pelo BilliardGame.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        [Tooltip("Nome da cena do menu principal (precisa estar nos Build Settings).")]
        public string menuSceneName = "MainMenu";

        bool prevJukebox, prevHelp;
        float prevTimeScale = 1f;
        GUIStyle titleStyle, buttonStyle, hintStyle;

        bool GameOver
        {
            get
            {
                var g = BilliardGame.Instance;
                return g != null && g.Phase == BilliardGame.State.GameOver;
            }
        }

        void Update()
        {
            var kb = Keyboard.current;
            bool jb = Jukebox.IsOpen;

            if (kb != null)
            {
                if (GameOver)
                {
                    if (kb.mKey.wasPressedThisFrame) GoToMenu();
                }
                else if (kb.escapeKey.wasPressedThisFrame && !jb && !prevJukebox && !HelpGuide.IsOpen && !prevHelp)
                {
                    // (a jukebox tambem fecha com Esc: ignora esse mesmo toque)
                    if (IsOpen) Close(); else Open();
                }
            }
            prevJukebox = jb;
            prevHelp = HelpGuide.IsOpen;
        }

        void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            prevTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            Time.timeScale = prevTimeScale;
            GameSettings.Save();
        }

        void Restart()
        {
            Close();
            var g = BilliardGame.Instance;
            if (g != null) g.ResetGame();
        }

        void GoToMenu()
        {
            GameSettings.Save();
            IsOpen = false;
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (Application.CanStreamedLevelBeLoaded(menuSceneName))
                SceneManager.LoadScene(menuSceneName);
            else
                Debug.LogWarning("PauseMenu: a cena '" + menuSceneName + "' nao esta nos Build Settings.");
        }

        void OnDisable()
        {
            if (IsOpen)
            {
                IsOpen = false;
                Time.timeScale = 1f;
            }
        }

        // ------------------------------------------------------------------
        void EnsureStyles()
        {
            if (titleStyle != null) return;
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 20, fontStyle = FontStyle.Bold };
            hintStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.MiddleCenter };
        }

        static void Fill(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        static void Label(Rect r, string text, GUIStyle style, Color color)
        {
            Color old = style.normal.textColor;
            style.normal.textColor = color;
            GUI.Label(r, text, style);
            style.normal.textColor = old;
        }

        void OnGUI()
        {
            bool over = GameOver;
            if (!IsOpen && !over) return;

            EnsureStyles();
            GUI.depth = -100; // por cima do HUD

            float s = Screen.height / 720f;
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float W = Screen.width / s;
            const float H = 720f;

            Color gold = new Color(1f, 0.82f, 0.3f);

            if (IsOpen)
            {
                Fill(new Rect(0f, 0f, W, H), new Color(0f, 0f, 0f, 0.55f));

                Rect panel = new Rect(W / 2f - 190f, H / 2f - 225f, 380f, 450f);
                Fill(panel, new Color(0.08f, 0.05f, 0.03f, 0.92f));
                Label(new Rect(panel.x, panel.y + 14f, panel.width, 50f), "PAUSADO", titleStyle, gold);

                float bx = panel.x + 40f, bw = panel.width - 80f;
                if (GUI.Button(new Rect(bx, panel.y + 80f, bw, 44f), "Continuar", buttonStyle)) Close();
                if (GUI.Button(new Rect(bx, panel.y + 136f, bw, 44f), "Reiniciar partida", buttonStyle)) Restart();
                if (GUI.Button(new Rect(bx, panel.y + 192f, bw, 44f), "Voltar ao menu", buttonStyle)) GoToMenu();

                // Volumes (os mesmos de Opcoes; salvos automaticamente)
                GameSettings.Load();
                Label(new Rect(bx, panel.y + 250f, bw, 22f), "Música: " + Mathf.RoundToInt(GameSettings.Music * 100f) + "%", hintStyle, Color.white);
                float mv = GUI.HorizontalSlider(new Rect(bx, panel.y + 274f, bw, 18f), GameSettings.Music, 0f, 1f);
                if (!Mathf.Approximately(mv, GameSettings.Music)) GameSettings.SetMusic(mv);

                Label(new Rect(bx, panel.y + 298f, bw, 22f), "Animais: " + Mathf.RoundToInt(GameSettings.Animals * 100f) + "%", hintStyle, Color.white);
                float av = GUI.HorizontalSlider(new Rect(bx, panel.y + 322f, bw, 18f), GameSettings.Animals, 0f, 1f);
                if (!Mathf.Approximately(av, GameSettings.Animals)) GameSettings.SetAnimals(av);

                // Camera ao andar (tambem alterna com V durante a exploracao)
                string camText = "Câmera ao andar: " + (GameSettings.FirstPerson ? "1ª pessoa" : "3ª pessoa");
                if (GUI.Button(new Rect(bx, panel.y + 354f, bw, 36f), camText, buttonStyle)) { GameSettings.SetFirstPerson(!GameSettings.FirstPerson); GameSettings.Save(); }

                Label(new Rect(panel.x, panel.yMax - 36f, panel.width, 24f), "Esc: continuar", hintStyle, new Color(1f, 1f, 1f, 0.7f));
            }
            else
            {
                // Fim de partida: botoes logo abaixo do painel de resultado.
                float y = H / 2f + 112f;
                if (GUI.Button(new Rect(W / 2f - 280f, y, 270f, 44f), "Jogar de novo (R)", buttonStyle)) Restart();
                if (GUI.Button(new Rect(W / 2f + 10f, y, 270f, 44f), "Voltar ao menu (M)", buttonStyle)) GoToMenu();
            }

            GUI.matrix = old;
        }
    }
}
