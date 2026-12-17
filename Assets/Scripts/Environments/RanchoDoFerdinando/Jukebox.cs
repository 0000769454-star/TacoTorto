using UnityEngine;
using UnityEngine.InputSystem;
using TacoTorto.Core;

namespace Rancho
{
    /// <summary>
    /// Jukebox da varanda. Interacao por proximidade (tecla F), interface IMGUI com faixa atual,
    /// tocar/pausar, anterior/proxima, escolha direta e volume.
    /// Usa o AudioManager do jogo quando existe (veio do menu); caso contrario toca por um AudioSource proprio.
    /// O volume e o mesmo de Opcoes (GameSettings.Music).
    /// Enquanto aberta bloqueia exploracao e mira (veja PlayerWalker).
    /// </summary>
    public class Jukebox : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        [Header("Faixas")]
        public AudioClip[] tracks;
        public string[] titles;

        [Header("Interacao")]
        public float useRadius = 2.2f;
        public Key interactKey = Key.F;

        [Header("Visual")]
        public Transform vinyl;
        public Light glow;
        public float vinylSpeed = 140f;

        public bool Playing { get; private set; }
        public bool Paused { get; private set; }
        public int Index { get; private set; }
        public bool Near { get; private set; }

        PlayerWalker player;
        AudioSource local;
        bool restoreMenuMusic;
        float glowBase = 1f;
        GUIStyle title, label, small;

        void Start()
        {
            player = FindFirstObjectByType<PlayerWalker>();
            if (glow != null) glowBase = glow.intensity;

            // O Rancho fica em silencio ate alguem ligar a jukebox.
            var am = AudioManager.Instance;
            if (am != null && am.MusicPlaying) { am.StopMusic(); restoreMenuMusic = true; }
            GameSettings.Changed += ApplyLocalVolume;
        }

        void OnDestroy()
        {
            IsOpen = false;
            GameSettings.Changed -= ApplyLocalVolume;
            var am = AudioManager.Instance;
            if (am != null && (Playing || restoreMenuMusic))
            {
                am.StopMusic();
                if (restoreMenuMusic && am.menuMusic != null) am.PlayMusic(am.menuMusic);
            }
        }

        string TitleOf(int i)
        {
            if (titles != null && i >= 0 && i < titles.Length && !string.IsNullOrEmpty(titles[i])) return titles[i];
            return (tracks != null && i >= 0 && i < tracks.Length && tracks[i] != null) ? tracks[i].name : "—";
        }

        // ---------------- audio ----------------
        void EnsureLocal()
        {
            if (local != null) return;
            local = gameObject.AddComponent<AudioSource>();
            local.playOnAwake = false; local.loop = true; local.spatialBlend = 0f;
        }

        void ApplyLocalVolume()
        {
            if (local != null) local.volume = GameSettings.Master * GameSettings.Music;
        }

        public void PlayIndex(int i)
        {
            if (tracks == null || tracks.Length == 0) return;
            Index = (i % tracks.Length + tracks.Length) % tracks.Length;
            var clip = tracks[Index];
            if (clip == null) return;
            var am = AudioManager.Instance;
            if (am != null) am.PlayMusic(clip);
            else { EnsureLocal(); local.clip = clip; ApplyLocalVolume(); local.Play(); }
            Playing = true; Paused = false;
        }

        public void TogglePlay()
        {
            if (!Playing) { PlayIndex(Index); return; }
            var am = AudioManager.Instance;
            if (Paused) { if (am != null) am.ResumeMusic(); else if (local != null) local.UnPause(); Paused = false; }
            else { if (am != null) am.PauseMusic(); else if (local != null) local.Pause(); Paused = true; }
        }

        public void Next() { PlayIndex(Index + 1); }
        public void Previous() { PlayIndex(Index - 1); }

        void ChangeVolume(float v)
        {
            GameSettings.SetMusic(Mathf.Clamp01(v));
        }

        // ---------------- update ----------------
        void Update()
        {
            Near = player != null && Vector3.Distance(player.transform.position, transform.position) <= useRadius;
            var kb = Keyboard.current;

            if (kb != null)
            {
                if (IsOpen)
                {
                    if (kb.escapeKey.wasPressedThisFrame || kb[interactKey].wasPressedThisFrame || !Near) Close();
                    else
                    {
                        if (kb.spaceKey.wasPressedThisFrame) TogglePlay();
                        if (kb.rightArrowKey.wasPressedThisFrame) Next();
                        if (kb.leftArrowKey.wasPressedThisFrame) Previous();
                        if (kb.upArrowKey.wasPressedThisFrame) ChangeVolume(GameSettings.Music + 0.05f);
                        if (kb.downArrowKey.wasPressedThisFrame) ChangeVolume(GameSettings.Music - 0.05f);
                    }
                }
                else if (Near && !HelpGuide.IsOpen && kb[interactKey].wasPressedThisFrame) Open();
            }

            // animacao
            bool spinning = Playing && !Paused;
            if (vinyl != null && spinning) vinyl.Rotate(0f, vinylSpeed * Time.deltaTime, 0f, Space.Self);
            if (glow != null)
            {
                float target = spinning ? glowBase * (0.9f + 0.1f * Mathf.Sin(Time.time * 6f)) : glowBase * 0.45f;
                glow.intensity = Mathf.Lerp(glow.intensity, target, 1f - Mathf.Exp(-8f * Time.deltaTime));
            }
        }

        void Open() { IsOpen = true; }
        void Close() { IsOpen = false; GameSettings.Save(); }

        // ---------------- ui ----------------
        void OnGUI()
        {
            if (!Near && !IsOpen) return;
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                label = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleCenter };
                small = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.MiddleCenter };
            }
            float s = Screen.height / 720f;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));
            float W = Screen.width / s, H = Screen.height / s;
            Color old = GUI.color;

            if (!IsOpen)
            {
                GUI.color = new Color(0.08f, 0.05f, 0.03f, 0.65f);
                GUI.DrawTexture(new Rect(W * 0.5f - 130f, H - 70f, 260f, 34f), Texture2D.whiteTexture);
                GUI.color = new Color(1f, 0.9f, 0.6f, 1f);
                GUI.Label(new Rect(W * 0.5f - 130f, H - 70f, 260f, 34f), "[F] Jukebox", label);
                GUI.color = old;
                return;
            }

            Rect box = new Rect(W * 0.5f - 230f, H * 0.5f - 190f, 460f, 380f);
            GUI.color = new Color(0.1f, 0.06f, 0.03f, 0.94f);
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUILayout.BeginArea(new Rect(box.x + 20f, box.y + 12f, box.width - 40f, box.height - 24f));
            GUILayout.Label("JUKEBOX", title);
            string state = !Playing ? "Parada" : (Paused ? "Pausada" : "Tocando");
            GUILayout.Label(TitleOf(Index) + "  ·  " + state, label);
            GUILayout.Space(8f);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("<< Anterior", GUILayout.Height(34f))) Previous();
            if (GUILayout.Button(!Playing ? "Tocar" : (Paused ? "Continuar" : "Pausar"), GUILayout.Height(34f))) TogglePlay();
            if (GUILayout.Button("Próxima >>", GUILayout.Height(34f))) Next();
            GUILayout.EndHorizontal();

            GUILayout.Space(10f);
            GUILayout.Label("Volume da música: " + Mathf.RoundToInt(GameSettings.Music * 100f) + "%", label);
            float v = GUILayout.HorizontalSlider(GameSettings.Music, 0f, 1f);
            if (!Mathf.Approximately(v, GameSettings.Music)) ChangeVolume(v);

            GUILayout.Space(10f);
            GUILayout.Label("Faixas", label);
            if (tracks != null)
                for (int i = 0; i < tracks.Length; i++)
                {
                    string t = (i == Index && Playing ? "> " : "   ") + TitleOf(i);
                    if (GUILayout.Button(t, GUILayout.Height(26f))) PlayIndex(i);
                }

            GUILayout.FlexibleSpace();
            GUILayout.Label("Espaço: tocar/pausar  •  ← →: faixa  •  ↑ ↓: volume  •  F/Esc: fechar", small);
            GUILayout.EndArea();
            GUI.color = old;
        }
    }
}
