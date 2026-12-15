using UnityEngine;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using TacoTorto.Core;
using TacoTorto.Club;

namespace TacoTorto.Game
{
    /// <summary>
    /// Jukebox do salão: o som. O aviso "[E]" vem da interação central do clube e o painel e o móvel detalhado vêm do
    /// JukeboxPanel. Liga/desliga, escolher, pausar, continuar, pular, parar e volume. A música sai de um AudioSource
    /// 3D na própria jukebox e as luzes dela pulsam no ritmo. Cliques na interface nunca viram tacada.
    /// </summary>
    public class Jukebox : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        static int closedFrame = -1;
        int openedFrame = -1;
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
        bool powered;
        float[] spectrum = new float[64];
        float level;
        Color[] neonBase;
        float glowBase;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        void Awake()
        {
            Instance = this;
            src = GetComponent<AudioSource>();
            if (src == null) src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false; src.loop = false; src.spatialBlend = 0.75f;
            src.minDistance = 1.5f; src.maxDistance = 14f; src.rolloffMode = AudioRolloffMode.Linear;
            if (glow != null) glowBase = glow.intensity;
            SetNeon(neon);
            AddLibrary();
        }

        /// <summary>Discos licenciados (CC BY 4.0) somados às músicas próprias do jogo.</summary>
        void AddLibrary()
        {
            string[] files = { "lobby_time", "bossa_antigua", "smooth_lovin", "george_street_shuffle" };
            string[] names = { "Lobby Time", "Bossa Antigua", "Smooth Lovin", "George Street Shuffle" };
            var s = new List<AudioClip>(songs ?? new AudioClip[0]);
            var t = new List<string>(titles ?? new string[0]); var a = new List<string>(artists ?? new string[0]);
            while (t.Count < s.Count) t.Add("Faixa " + (t.Count + 1));
            while (a.Count < s.Count) a.Add("");
            for (int i = 0; i < files.Length; i++)
            {
                var clip = Resources.Load<AudioClip>("Club/Music/" + files[i]);
                if (clip == null) continue;
                s.Add(clip); t.Add(names[i]); a.Add("Kevin MacLeod");
            }
            songs = s.ToArray(); titles = t.ToArray(); artists = a.ToArray();
        }

        public void SetNeon(Renderer[] tubes)
        {
            neon = tubes;
            if (neon == null) return;
            neonBase = new Color[neon.Length];
            for (int i = 0; i < neon.Length; i++)
                if (neon[i] != null) neonBase[i] = neon[i].material.HasProperty(EmissionId) ? neon[i].material.GetColor(EmissionId) : Color.white;
        }

        public int Count => songs != null ? songs.Length : 0;
        public string Title(int i) => titles != null && i >= 0 && i < titles.Length ? titles[i] : "";
        public string Artist(int i) => artists != null && i >= 0 && i < artists.Length ? artists[i] : "";
        public int Current => current;
        public bool Paused => paused;
        public bool Powered => powered;
        public float Level => level;
        public float Volume { get { return volume; } set { volume = Mathf.Clamp01(value); } }

        public void SetPower(bool on)
        {
            if (on == powered) return;
            powered = on;
            if (!on) Stop();
        }

        public void Stop()
        {
            src.Stop(); paused = false; current = -1;
            if (AudioManager.Instance != null) AudioManager.Instance.SetDuck(1f);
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
                near = d.magnitude < useDistance + 0.3f && (pc.State == PlayerState.Roam || pc.State == PlayerState.Seated) && Time.timeScale > 0f;
            }

            if (kb != null)
            {
                if (IsOpen && openedFrame != Time.frameCount && (kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)) Close();
            }
            if (IsOpen && !near) Close(); // o jogador foi afastado (turno começou, pausa...)

            src.volume = volume * GameSettings.Music;
            // acabou o disco: vai para o próximo
            if (powered && current >= 0 && !paused && !src.isPlaying && Application.isFocused && !AudioListener.pause) Next(1);
            UpdateVisuals();
        }

        public void Open()
        {
            IsOpen = true; openedFrame = Time.frameCount;
            if (JukeboxPanel.Instance != null) JukeboxPanel.Instance.Show();
            var pc = PlayerController.Instance; if (pc != null) pc.UiOpen = true;
            AudioManager.Click();
        }

        public void Close()
        {
            if (JukeboxPanel.Instance != null) JukeboxPanel.Instance.Hide();
            IsOpen = false; closedFrame = Time.frameCount;
            var pc = PlayerController.Instance; if (pc != null) pc.UiOpen = false;
            AudioManager.Back();
        }

        // ------------------------------------------------------------------ tocar
        public void Play(int index)
        {
            if (!powered || songs == null || songs.Length == 0) return;
            current = (index % songs.Length + songs.Length) % songs.Length;
            src.clip = songs[current];
            src.Play(); paused = false;
            if (AudioManager.Instance != null) AudioManager.Instance.SetDuck(0f);
        }

        public void TogglePause()
        {
            if (!powered) return;
            if (current < 0) { Play(0); return; }
            if (src.isPlaying) { src.Pause(); paused = true; }
            else { src.UnPause(); paused = false; }
            if (AudioManager.Instance != null) AudioManager.Instance.SetDuck(src.isPlaying && !paused ? 0f : 1f);
        }

        public void Next(int dir) { Play(current < 0 ? 0 : current + dir); }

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
            float k = !powered ? 0.04f : src.isPlaying ? 0.7f + level * 1.4f : idle + 0.3f;
            if (glow != null) glow.intensity = glowBase * (!powered ? 0.1f : src.isPlaying ? 0.6f + level * 0.9f : 0.4f);
            if (neon != null && neonBase != null)
                for (int i = 0; i < neon.Length; i++)
                    if (neon[i] != null) neon[i].material.SetColor(EmissionId, neonBase[i] * k);
        }
    }
}
