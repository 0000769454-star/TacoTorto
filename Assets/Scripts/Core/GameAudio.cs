using UnityEngine;

namespace TacoTorto.Core
{
    public enum Sfx { CueHit, BallHit, Pocket, Step, PencilPickup, Win, Lose }

    /// <summary>
    /// Áudio da partida: música ambiente em loop e efeitos sonoros com limite de vozes e recarga por tipo,
    /// para que nada se sobreponha de forma exagerada. Respeita os volumes de GameSettings (Master/Music/Sfx).
    /// Todos os atalhos estáticos são seguros: sem GameAudio na cena simplesmente não fazem nada.
    /// </summary>
    public class GameAudio : MonoBehaviour
    {
        public static GameAudio Instance { get; private set; }

        [Header("Música")]
        public AudioClip music;
        [Range(0f, 1f)] public float musicBaseVolume = 0.45f;

        [Header("Efeitos")]
        public AudioClip cueHit;
        public AudioClip[] ballHits;
        public AudioClip pocket;
        public AudioClip[] steps;
        public AudioClip pencilPickup;
        public AudioClip win;
        public AudioClip lose;
        [Range(0f, 1f)] public float sfxBaseVolume = 1f;

        const int Voices = 10;
        static readonly float[] Cooldown = { 0.05f, 0.035f, 0.08f, 0.10f, 0.12f, 0.6f, 0.6f };
        static readonly int[] MaxSame = { 1, 3, 2, 3, 1, 1, 1 };
        static readonly int[] Priority = { 2, 1, 2, 0, 2, 3, 3 };

        AudioSource musicSrc;
        AudioSource[] voices;
        float[] voiceStart;
        Sfx[] voiceKind;
        readonly float[] lastPlay = new float[7];
        float duck = 1f, duckUntil;
        bool wasPaused;
        AudioClip menuMusic;
        static bool quitting;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Application.quitting += () => quitting = true;

            musicSrc = gameObject.AddComponent<AudioSource>();
            musicSrc.playOnAwake = false;
            musicSrc.loop = true;
            musicSrc.spatialBlend = 0f;

            voices = new AudioSource[Voices];
            voiceStart = new float[Voices];
            voiceKind = new Sfx[Voices];
            for (int i = 0; i < Voices; i++)
            {
                var go = new GameObject("Voz" + i);
                go.transform.SetParent(transform, false);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0.45f;
                s.rolloffMode = AudioRolloffMode.Linear;
                s.minDistance = 2f;
                s.maxDistance = 14f;
                voices[i] = s;
            }
            for (int i = 0; i < lastPlay.Length; i++) lastPlay[i] = -10f;
        }

        void Start()
        {
            GameSettings.Load();
            GameSettings.Changed += Apply;
            Apply();

            // a música do menu (AudioManager persistente) dá lugar à música da partida
            var am = AudioManager.Instance;
            if (am != null) { menuMusic = am.menuMusic; am.StopMusic(); }
            if (music != null) { musicSrc.clip = music; musicSrc.Play(); }
        }

        void OnDestroy()
        {
            GameSettings.Changed -= Apply;
            if (Instance == this)
            {
                Instance = null;
                if (!quitting && AudioManager.Instance != null && menuMusic != null) AudioManager.Instance.PlayMusic(menuMusic);
            }
        }

        void Apply()
        {
            AudioListener.volume = GameSettings.Master;
            ApplyMusicVolume();
        }

        void ApplyMusicVolume()
        {
            if (musicSrc != null) musicSrc.volume = GameSettings.Music * musicBaseVolume * duck;
        }

        void Update()
        {
            var m = TacoTorto.Gameplay.MatchController.Instance;
            bool paused = m != null && m.paused;
            if (paused != wasPaused)
            {
                wasPaused = paused;
                if (paused) { if (musicSrc.isPlaying) musicSrc.Pause(); foreach (var v in voices) v.Pause(); }
                else { musicSrc.UnPause(); foreach (var v in voices) v.UnPause(); }
            }
            // garante a música em loop (o Play inicial pode falhar se o áudio ainda não estava pronto)
            if (!paused && music != null && musicSrc.clip != null && !musicSrc.isPlaying) musicSrc.Play();
            float target = Time.unscaledTime < duckUntil ? 0.45f : 1f;
            if (!Mathf.Approximately(duck, target))
            {
                duck = Mathf.MoveTowards(duck, target, Time.unscaledDeltaTime * 1.5f);
                ApplyMusicVolume();
            }
        }

        // ---------- efeitos ----------
        AudioClip ClipFor(Sfx k)
        {
            switch (k)
            {
                case Sfx.CueHit: return cueHit;
                case Sfx.BallHit: return Pick(ballHits);
                case Sfx.Pocket: return pocket;
                case Sfx.Step: return Pick(steps);
                case Sfx.PencilPickup: return pencilPickup;
                case Sfx.Win: return win;
                default: return lose;
            }
        }

        static AudioClip Pick(AudioClip[] a) => a == null || a.Length == 0 ? null : a[Random.Range(0, a.Length)];

        /// <summary>Toca um efeito (com recarga, limite por tipo e roubo de voz por prioridade). Retorna se tocou.</summary>
        public static bool Play(Sfx kind, Vector3 pos, float volume = 1f, float pitchJitter = 0.06f)
        {
            return Instance != null && Instance.PlayInternal(kind, pos, volume, pitchJitter);
        }

        bool PlayInternal(Sfx kind, Vector3 pos, float volume, float jitter)
        {
            int k = (int)kind;
            float now = Time.unscaledTime;
            if (now - lastPlay[k] < Cooldown[k]) return false;
            var clip = ClipFor(kind);
            if (clip == null) return false;

            int same = 0, idle = -1, steal = -1;
            for (int i = 0; i < Voices; i++)
            {
                if (!voices[i].isPlaying) { if (idle < 0) idle = i; continue; }
                if (voiceKind[i] == kind) same++;
                if (Priority[(int)voiceKind[i]] <= Priority[k] && (steal < 0 || Priority[(int)voiceKind[i]] < Priority[(int)voiceKind[steal]]
                    || (Priority[(int)voiceKind[i]] == Priority[(int)voiceKind[steal]] && voiceStart[i] < voiceStart[steal]))) steal = i;
            }
            if (same >= MaxSame[k]) return false;
            int v = idle >= 0 ? idle : steal;
            if (v < 0) return false;

            var s = voices[v];
            s.Stop();
            s.transform.position = pos;
            s.clip = clip;
            s.volume = Mathf.Clamp01(volume) * sfxBaseVolume * GameSettings.Sfx;
            s.pitch = 1f + Random.Range(-jitter, jitter);
            s.Play();
            voiceStart[v] = now;
            voiceKind[v] = kind;
            lastPlay[k] = now;
            return true;
        }

        /// <summary>Comemoração ou derrota: abaixa a música por um instante para o efeito aparecer.</summary>
        public static void PlayResult(bool victory, float volume = 1f)
        {
            if (Instance == null) return;
            Vector3 at = Camera.main != null ? Camera.main.transform.position : Instance.transform.position;
            if (Play(victory ? Sfx.Win : Sfx.Lose, at, volume, 0f))
                Instance.duckUntil = Time.unscaledTime + 2.2f;
        }
    }
}
