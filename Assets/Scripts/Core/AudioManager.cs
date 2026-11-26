using UnityEngine;

namespace TacoTorto.Core
{
    /// <summary>
    /// Gerencia música e efeitos sonoros e aplica os volumes de GameSettings.
    /// Persiste entre cenas.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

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

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            GameSettings.Load();
            GameSettings.Changed += Apply;
            Apply();

            if (menuMusic != null) PlayMusic(menuMusic);
        }

        void OnDestroy()
        {
            if (Instance == this) GameSettings.Changed -= Apply;
        }

        void Apply()
        {
            AudioListener.volume = GameSettings.Master;
            if (musicSource != null) musicSource.volume = GameSettings.Music * musicBaseVolume;
            if (sfxSource != null) sfxSource.volume = GameSettings.Sfx;
        }

        public void PauseMusic() { if (musicSource != null) musicSource.Pause(); }
        public void ResumeMusic() { if (musicSource != null) musicSource.UnPause(); }
        public void StopMusic() { if (musicSource != null) musicSource.Stop(); }
        public bool MusicPlaying => musicSource != null && musicSource.isPlaying;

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
