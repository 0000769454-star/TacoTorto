using UnityEngine;
using UnityEngine.Audio;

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

            if (menuMusic != null) PlayMusic(menuMusic);
        }

        void Start() { Apply(); } // o mixer só aceita valores depois do primeiro frame em algumas versões

        void OnDestroy()
        {
            if (Instance == this) GameSettings.Changed -= Apply;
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
                if (musicSource != null) musicSource.volume = musicBaseVolume * duck;
                if (sfxSource != null) sfxSource.volume = 1f;
            }
            else
            {
                AudioListener.volume = GameSettings.Master;
                if (musicSource != null) musicSource.volume = GameSettings.Music * musicBaseVolume * duck;
                if (sfxSource != null) sfxSource.volume = GameSettings.Sfx;
            }
        }

        /// <summary>Abaixa a música ambiente (0 = muda, 1 = normal), p.ex. enquanto a jukebox toca.</summary>
        public void SetDuck(float d) { duck = Mathf.Clamp01(d); Apply(); }

        public void PlayMusic(AudioClip clip)
        {
            if (musicSource == null || clip == null) return;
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
        public static void BallClick(float volume = 0.5f) { if (Instance) Instance.PlaySfx(Instance.ballClickClip, volume, Random.Range(0.9f, 1.15f)); }
    }
}
