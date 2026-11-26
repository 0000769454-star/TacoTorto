using UnityEngine;

namespace TacoTorto.Classroom
{
    /// <summary>
    /// Gerenciador de efeitos sonoros temáticos escolares (gerados proceduralmente para garantir funcionamento autônomo).
    /// </summary>
    public class ClassroomAudioManager : MonoBehaviour
    {
        public static ClassroomAudioManager Instance { get; private set; }

        AudioSource sfxSource;
        AudioClip pencilHitClip;
        AudioClip paperRollClip;
        AudioClip paperCollideClip;
        AudioClip shoePocketClip;
        AudioClip celebrateClip;
        AudioClip booClip;
        AudioClip schoolBellClip;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;

            GenerateProceduralSounds();
        }

        void GenerateProceduralSounds()
        {
            pencilHitClip = CreatePencilTapSound();
            paperCollideClip = CreatePaperCollideSound();
            shoePocketClip = CreateShoePocketSound();
            celebrateClip = CreateCelebrateSound();
            booClip = CreateDisapprovalSound();
            schoolBellClip = CreateBellSound();
        }

        public void PlayPencilHit(float volume = 1f) => Play(pencilHitClip, volume, Random.Range(0.95f, 1.05f));
        public void PlayPaperCollide(float volume = 1f) => Play(paperCollideClip, volume, Random.Range(0.9f, 1.1f));
        public void PlayShoePocket(float volume = 1f) => Play(shoePocketClip, volume, 1f);
        public void PlayCelebrate() => Play(celebrateClip, 0.85f, 1f);
        public void PlayDisapproval() => Play(booClip, 0.7f, 1f);
        public void PlaySchoolBell() => Play(schoolBellClip, 0.6f, 1f);

        void Play(AudioClip clip, float volume, float pitch)
        {
            if (clip == null || sfxSource == null) return;
            sfxSource.pitch = pitch;
            sfxSource.PlayOneShot(clip, volume);
        }

        // --- Geradores de áudio sintético em C# ---

        AudioClip CreatePencilTapSound()
        {
            int sampleRate = 44100;
            int samples = (int)(sampleRate * 0.12f);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Exp(-t * 60f);
                float wave = Mathf.Sin(2f * Mathf.PI * 850f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 1700f * t) * 0.4f;
                float noise = (Random.value * 2f - 1f) * 0.25f;
                data[i] = (wave + noise) * env;
            }
            var clip = AudioClip.Create("PencilTap", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        AudioClip CreatePaperCollideSound()
        {
            int sampleRate = 44100;
            int samples = (int)(sampleRate * 0.18f);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Exp(-t * 30f);
                float noise = (Random.value * 2f - 1f) * 0.7f;
                float lowHum = Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.3f;
                data[i] = (noise + lowHum) * env;
            }
            var clip = AudioClip.Create("PaperCollide", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        AudioClip CreateShoePocketSound()
        {
            int sampleRate = 44100;
            int samples = (int)(sampleRate * 0.35f);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Exp(-t * 14f);
                // Som de "thump" macio dentro do tênis + roçar de tecido/lona
                float freq = Mathf.Lerp(300f, 90f, t / 0.35f);
                float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.7f;
                float rustle = (Random.value * 2f - 1f) * 0.3f * Mathf.Exp(-t * 20f);
                data[i] = (wave + rustle) * env;
            }
            var clip = AudioClip.Create("ShoePocket", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        AudioClip CreateCelebrateSound()
        {
            int sampleRate = 44100;
            int samples = (int)(sampleRate * 0.8f);
            float[] data = new float[samples];
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f }; // C5, E5, G5, C6 (fanfarra alegre)
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                int noteIndex = Mathf.Clamp((int)(t * 6f), 0, notes.Length - 1);
                float f = notes[noteIndex];
                float noteT = t % 0.16f;
                float env = Mathf.Exp(-noteT * 12f);
                float wave = Mathf.Sin(2f * Mathf.PI * f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * f * 2f * t) * 0.25f;
                data[i] = wave * env;
            }
            var clip = AudioClip.Create("Celebrate", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        AudioClip CreateDisapprovalSound()
        {
            int sampleRate = 44100;
            int samples = (int)(sampleRate * 0.5f);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Exp(-t * 5f);
                float f = Mathf.Lerp(240f, 160f, t / 0.5f); // "wah-wah" descendente
                float wave = Mathf.Sin(2f * Mathf.PI * f * t) * 0.5f;
                data[i] = wave * env;
            }
            var clip = AudioClip.Create("Boo", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        AudioClip CreateBellSound()
        {
            int sampleRate = 44100;
            int samples = (int)(sampleRate * 1.2f);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Exp(-t * 4f);
                float wave = Mathf.Sin(2f * Mathf.PI * 1200f * t) * 0.4f + Mathf.Sin(2f * Mathf.PI * 2400f * t) * 0.3f;
                data[i] = wave * env;
            }
            var clip = AudioClip.Create("Bell", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
