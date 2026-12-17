using UnityEngine;
using System.Collections;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace TacoTorto.Core
{
    /// <summary>
    /// Gerencia música e efeitos sonoros. Os três volumes de GameSettings (geral, música e efeitos)
    /// são aplicados no AudioMixer (parâmetros expostos MasterVolume, MusicVolume e SfxVolume, em dB).
    /// Sem mixer atribuído, cai para o volume das AudioSources. Persiste entre cenas.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public const string MasterParam = "MasterVolume";
        public const string MusicParam = "MusicVolume";
        public const string SfxParam = "SfxVolume";

        public static AudioManager Instance { get; private set; }

        [Header("Mixer")]
        [SerializeField] AudioMixer mixer;
        [SerializeField] AudioMixerGroup musicGroup;
        [SerializeField] AudioMixerGroup sfxGroup;

        [Header("Fontes")]
        [SerializeField] AudioSource musicSource;
        [SerializeField] AudioSource sfxSource;

        [Header("Clipes")]
        public AudioClip menuMusic;
        public AudioClip hoverClip;
        public AudioClip clickClip;
        public AudioClip backClip;
        public AudioClip whooshClip;
        public AudioClip ballClickClip;
        [Tooltip("Música ambiente do salão durante a partida (a jukebox abaixa esta música ao tocar).")]
        public AudioClip gameMusic;
        public AudioClip powerUpCollectClip;
        public AudioClip powerUpActivateClip;
        public AudioClip blindClip;
        public AudioClip impactClip;
        public AudioClip notifyClip;
        public string gameSceneName = "Game";

        [SerializeField, Range(0f, 1f)] float musicBaseVolume = 0.55f;
        float duck = 1f;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (musicSource != null && musicGroup != null) musicSource.outputAudioMixerGroup = musicGroup;
            if (sfxSource != null && sfxGroup != null) sfxSource.outputAudioMixerGroup = sfxGroup;

            GameSettings.Load();
            GameSettings.Changed += Apply;
            Apply();

            SceneManager.sceneLoaded += OnSceneLoaded;
            PlayMusicForScene(SceneManager.GetActiveScene().name, true);
        }

        void OnSceneLoaded(Scene sc, LoadSceneMode mode) { PlayMusicForScene(sc.name, false); }

        void PlayMusicForScene(string sceneName, bool immediate)
        {
            AudioClip want = (sceneName == gameSceneName || ScenarioCatalog.IsScenarioScene(sceneName)) && gameMusic != null ? gameMusic : menuMusic;
            if (want == null) return;
            if (immediate) PlayMusic(want); else CrossfadeTo(want, 0.8f);
        }

        Coroutine fadeRoutine;
        float musicFade = 1f;

        /// <summary>Troca a música com fade (não reinicia se já for a mesma faixa).</summary>
        public void CrossfadeTo(AudioClip clip, float seconds)
        {
            if (musicSource == null || clip == null) return;
            if (musicSource.clip == clip && musicSource.isPlaying) return;
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            fadeRoutine = StartCoroutine(FadeSwap(clip, seconds));
        }

        IEnumerator FadeSwap(AudioClip clip, float seconds)
        {
            float t = 0f;
            while (t < seconds * 0.5f) { t += Time.unscaledDeltaTime; musicFade = 1f - t / (seconds * 0.5f); Apply(); yield return null; }
            musicFade = 0f; Apply();
            musicSource.clip = clip; musicSource.loop = true; musicSource.Play();
            t = 0f;
            while (t < seconds * 0.5f) { t += Time.unscaledDeltaTime; musicFade = t / (seconds * 0.5f); Apply(); yield return null; }
            musicFade = 1f; Apply(); fadeRoutine = null;
        }

        void Start() { Apply(); } // o mixer só aceita valores depois do primeiro frame em algumas versões

        void OnDestroy()
        {
            if (Instance == this) { GameSettings.Changed -= Apply; SceneManager.sceneLoaded -= OnSceneLoaded; }
        }

        void OnApplicationPause(bool paused) { if (paused) GameSettings.Save(); }
        void OnApplicationQuit() { GameSettings.Save(); }

        /// <summary>Converte volume linear (0..1) para decibéis do mixer.</summary>
        public static float ToDecibels(float linear) => linear <= 0.0001f ? -80f : Mathf.Clamp(20f * Mathf.Log10(linear), -80f, 0f);

        void Apply()
        {
            if (mixer != null)
            {
                AudioListener.volume = 1f;
                mixer.SetFloat(MasterParam, ToDecibels(GameSettings.Master));
                mixer.SetFloat(MusicParam, ToDecibels(GameSettings.Music));
                mixer.SetFloat(SfxParam, ToDecibels(GameSettings.Sfx));
                if (musicSource != null) musicSource.volume = musicBaseVolume * duck * musicFade;
                if (sfxSource != null) sfxSource.volume = 1f;
            }
            else
            {
                AudioListener.volume = GameSettings.Master;
                if (musicSource != null) musicSource.volume = GameSettings.Music * musicBaseVolume * duck * musicFade;
                if (sfxSource != null) sfxSource.volume = GameSettings.Sfx;
            }
        }

        /// <summary>Abaixa a música ambiente (0 = muda, 1 = normal), p.ex. enquanto a jukebox toca.</summary>
        public void SetDuck(float d) { duck = Mathf.Clamp01(d); Apply(); }

        // Usados pelas jukeboxes dos cenários (Rancho e Sala de Aula).
        public void PauseMusic() { if (musicSource != null) musicSource.Pause(); }
        public void ResumeMusic() { if (musicSource != null) musicSource.UnPause(); }
        public void StopMusic() { if (musicSource != null) musicSource.Stop(); }
        public bool MusicPlaying => musicSource != null && musicSource.isPlaying;

        public void PlayMusic(AudioClip clip)
        {
            if (musicSource == null || clip == null) return;
            if (musicSource.clip == clip && musicSource.isPlaying) return;
            musicSource.clip = clip;
            musicSource.loop = true;
            musicSource.Play();
        }

        public void PlaySfx(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (sfxSource == null || clip == null) return;
            sfxSource.pitch = pitch;
            sfxSource.PlayOneShot(clip, volume);
        }

        // Atalhos estáticos seguros (não quebram se não houver AudioManager na cena)
        public static void Hover() { if (Instance) Instance.PlaySfx(Instance.hoverClip, 0.5f, Random.Range(0.96f, 1.06f)); }
        public static void Click() { if (Instance) Instance.PlaySfx(Instance.clickClip, 0.9f, Random.Range(0.97f, 1.03f)); }
        public static void Back() { if (Instance) Instance.PlaySfx(Instance.backClip, 0.8f); }
        public static void Whoosh() { if (Instance) Instance.PlaySfx(Instance.whooshClip, 0.5f); }
        public static void PowerUpCollect() { if (Instance) Instance.PlaySfx(Instance.powerUpCollectClip, 0.9f); }
        public static void PowerUpActivate() { if (Instance) Instance.PlaySfx(Instance.powerUpActivateClip, 0.95f); }
        public static void Blind() { if (Instance) Instance.PlaySfx(Instance.blindClip, 0.9f); }
        public static void Impact() { if (Instance) Instance.PlaySfx(Instance.impactClip, 1f); }
        public static void Notify() { if (Instance) Instance.PlaySfx(Instance.notifyClip, 0.7f); }
        public static void BallClick(float volume = 0.5f) { if (Instance) Instance.PlaySfx(Instance.ballClickClip, volume, Random.Range(0.9f, 1.15f)); }
    }
}
