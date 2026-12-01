using UnityEngine;
using UnityEngine.InputSystem;
using TacoTorto.Core;

namespace TacoTorto.Game
{
    /// <summary>
    /// Jukebox do salão. Perto dela aparece "[E] Jukebox"; E abre a lista de músicas (cursor liberado, o jogador
    /// fica parado). Dá para tocar/trocar, pausar, avançar/voltar e ajustar o volume. A música sai de um AudioSource
    /// 3D na própria jukebox e as luzes dela pulsam no ritmo. Cliques na interface nunca viram tacada.
    /// </summary>
    public class Jukebox : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        static int closedFrame = -1;
        public static bool ClosedThisFrame => closedFrame == Time.frameCount;
        public static Jukebox Instance { get; private set; }

        [SerializeField] AudioClip[] songs;
        [SerializeField] string[] titles;
        [SerializeField] string[] artists;
        [SerializeField] float useDistance = 1.9f;
        [SerializeField] Light glow;
        [SerializeField] Renderer[] neon;
        [SerializeField, Range(0f, 1f)] float volume = 0.8f;

        AudioSource src;
        int current = -1;
        bool paused;
        bool near;
        float[] spectrum = new float[64];
        float level;
        Color[] neonBase;
        float glowBase;
        Vector2 scroll;

        GUIStyle titleStyle, rowStyle, rowOn, btn, small, hintStyle;
        Texture2D texPanel, texRow, texRowOn, texBtn, texBtnHot, texDark;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        void Awake()
        {
            Instance = this;
            src = GetComponent<AudioSource>();
            if (src == null) src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false; src.loop = true; src.spatialBlend = 0.75f;
            src.minDistance = 1.5f; src.maxDistance = 14f; src.rolloffMode = AudioRolloffMode.Linear;
            if (glow != null) glowBase = glow.intensity;
            if (neon != null)
            {
                neonBase = new Color[neon.Length];
                for (int i = 0; i < neon.Length; i++)
                    if (neon[i] != null) neonBase[i] = neon[i].material.HasProperty(EmissionId) ? neon[i].material.GetColor(EmissionId) : Color.white;
            }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (IsOpen) { IsOpen = false; var pc = PlayerController.Instance; if (pc != null) pc.UiOpen = false; }
            if (AudioManager.Instance != null) AudioManager.Instance.SetDuck(1f);
        }

        public bool IsPlaying => src != null && src.isPlaying;

        void Update()
        {
            var pc = PlayerController.Instance;
            var kb = Keyboard.current;
            near = false;
            if (pc != null)
            {
                Vector3 d = transform.position - pc.transform.position; d.y = 0f;
                near = d.magnitude < useDistance && pc.State == PlayerState.Roam && Time.timeScale > 0f;
            }

            if (kb != null)
            {
                if (!IsOpen && near && kb.eKey.wasPressedThisFrame) Open();
                else if (IsOpen && (kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)) Close();
            }
            if (IsOpen && !near) Close(); // o jogador foi afastado (turno começou, pausa...)

            src.volume = volume * GameSettings.Music;
            UpdateVisuals();
        }

        void Open()
        {
            IsOpen = true;
            var pc = PlayerController.Instance; if (pc != null) pc.UiOpen = true;
            AudioManager.Click();
        }

        void Close()
        {
            IsOpen = false; closedFrame = Time.frameCount;
            var pc = PlayerController.Instance; if (pc != null) pc.UiOpen = false;
            AudioManager.Back();
        }

        // ------------------------------------------------------------------ tocar
        void Play(int index)
        {
            if (songs == null || songs.Length == 0) return;
            current = (index % songs.Length + songs.Length) % songs.Length;
            src.clip = songs[current];
            src.Play(); paused = false;
            if (AudioManager.Instance != null) AudioManager.Instance.SetDuck(0f);
        }

        void TogglePause()
        {
            if (current < 0) { Play(0); return; }
            if (src.isPlaying) { src.Pause(); paused = true; }
            else { src.UnPause(); paused = false; }
            if (AudioManager.Instance != null) AudioManager.Instance.SetDuck(src.isPlaying && !paused ? 0f : 1f);
        }

        void Next(int dir) { Play(current < 0 ? 0 : current + dir); }

        void UpdateVisuals()
        {
            float target = 0f;
            if (src.isPlaying)
            {
                src.GetSpectrumData(spectrum, 0, FFTWindow.Hanning);
                float sum = 0f; for (int i = 0; i < 12; i++) sum += spectrum[i];
                target = Mathf.Clamp01(sum * 6f);
            }
            level = Mathf.Lerp(level, target, 1f - Mathf.Exp(-12f * Time.deltaTime));
            float idle = 0.35f + Mathf.Sin(Time.time * 1.5f) * 0.08f;
            float k = src.isPlaying ? 0.7f + level * 1.4f : idle;
            if (glow != null) glow.intensity = glowBase * (src.isPlaying ? 0.8f + level * 1.2f : 0.55f);
            if (neon != null && neonBase != null)
                for (int i = 0; i < neon.Length; i++)
                    if (neon[i] != null) neon[i].material.SetColor(EmissionId, neonBase[i] * k);
        }

        // ------------------------------------------------------------------ interface (IMGUI)
        static Texture2D Tex(Color c) { var t = new Texture2D(2, 2); var px = new Color[4]; for (int i = 0; i < 4; i++) px[i] = c; t.SetPixels(px); t.Apply(); t.hideFlags = HideFlags.HideAndDontSave; return t; }

        void BuildStyles()
        {
            if (titleStyle != null) return;
            texPanel = Tex(new Color(0.07f, 0.05f, 0.04f, 0.94f));
            texRow = Tex(new Color(0.16f, 0.11f, 0.08f, 0.95f));
            texRowOn = Tex(new Color(0.55f, 0.36f, 0.12f, 0.98f));
            texBtn = Tex(new Color(0.22f, 0.15f, 0.10f, 1f));
            texBtnHot = Tex(new Color(0.40f, 0.27f, 0.12f, 1f));
            texDark = Tex(new Color(0f, 0f, 0f, 0.6f));
            var cream = new Color(0.96f, 0.91f, 0.78f);
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            titleStyle.normal.textColor = new Color(0.98f, 0.78f, 0.35f);
            rowStyle = new GUIStyle(GUI.skin.button) { fontSize = 17, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(16, 8, 4, 4) };
            rowStyle.normal.background = texRow; rowStyle.hover.background = texBtnHot; rowStyle.active.background = texRowOn;
            rowStyle.normal.textColor = cream; rowStyle.hover.textColor = Color.white;
            rowOn = new GUIStyle(rowStyle); rowOn.normal.background = texRowOn; rowOn.hover.background = texRowOn; rowOn.normal.textColor = Color.white;
            btn = new GUIStyle(GUI.skin.button) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            btn.normal.background = texBtn; btn.hover.background = texBtnHot; btn.active.background = texRowOn;
            btn.normal.textColor = cream; btn.hover.textColor = Color.white;
            small = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleLeft };
            small.normal.textColor = new Color(0.8f, 0.72f, 0.58f);
            hintStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            hintStyle.normal.textColor = new Color(1f, 0.93f, 0.75f);
        }

        void OnGUI()
        {
            if (!near && !IsOpen) return;
            BuildStyles();
            float s = Mathf.Clamp(Screen.height / 900f, 0.8f, 1.6f);
            var oldM = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));
            float W = Screen.width / s, H = Screen.height / s;

            if (!IsOpen)
            {
                var r = new Rect(W * 0.5f - 160f, H - 190f, 320f, 44f);
                GUI.DrawTexture(r, texDark);
                GUI.Label(r, "[E]  JUKEBOX", hintStyle);
                GUI.matrix = oldM; return;
            }

            var panel = new Rect(W * 0.5f - 270f, H * 0.5f - 250f, 540f, 500f);
            GUI.DrawTexture(panel, texPanel);
            GUI.Label(new Rect(panel.x, panel.y + 10f, panel.width, 40f), "JUKEBOX  •  TACO TORTO", titleStyle);

            float y = panel.y + 66f;
            string now = current >= 0 && titles != null && current < titles.Length ? titles[current] : "nenhuma música";
            string state = current < 0 ? "escolha uma música" : (src.isPlaying ? "tocando" : "em pausa");
            GUI.Label(new Rect(panel.x + 24f, y, panel.width - 48f, 24f), "Agora: " + now + "  (" + state + ")", small);
            y += 32f;

            int n = songs != null ? songs.Length : 0;
            for (int i = 0; i < n; i++)
            {
                string t = (titles != null && i < titles.Length ? titles[i] : "Faixa " + (i + 1));
                string a = artists != null && i < artists.Length ? artists[i] : "";
                var style = i == current ? rowOn : rowStyle;
                string label = (i == current && src.isPlaying ? ">  " : "     ") + t + (a.Length > 0 ? "   —   " + a : "");
                if (GUI.Button(new Rect(panel.x + 24f, y, panel.width - 48f, 44f), label, style)) { AudioManager.Click(); Play(i); }
                y += 50f;
            }

            y = panel.y + panel.height - 150f;
            float bx = panel.x + 24f, bw = (panel.width - 48f - 3f * 10f) / 4f;
            if (GUI.Button(new Rect(bx, y, bw, 48f), "|<<", btn)) { AudioManager.Click(); Next(-1); }
            if (GUI.Button(new Rect(bx + (bw + 10f), y, bw, 48f), (src.isPlaying ? "PAUSAR" : "TOCAR"), btn)) { AudioManager.Click(); TogglePause(); }
            if (GUI.Button(new Rect(bx + 2f * (bw + 10f), y, bw, 48f), ">>|", btn)) { AudioManager.Click(); Next(1); }
            if (GUI.Button(new Rect(bx + 3f * (bw + 10f), y, bw, 48f), "FECHAR", btn)) Close();

            y += 66f;
            GUI.Label(new Rect(panel.x + 24f, y, 80f, 28f), "Volume", small);
            volume = GUI.HorizontalSlider(new Rect(panel.x + 100f, y + 8f, panel.width - 190f, 20f), volume, 0f, 1f);
            GUI.Label(new Rect(panel.x + panel.width - 80f, y, 60f, 28f), Mathf.RoundToInt(volume * 100f) + "%", small);
            GUI.Label(new Rect(panel.x + 24f, y + 30f, panel.width - 48f, 24f), "E ou ESC fecham a jukebox", small);

            GUI.matrix = oldM;
        }
    }
}
