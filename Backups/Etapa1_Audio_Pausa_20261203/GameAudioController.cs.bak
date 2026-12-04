using UnityEngine;
using TacoTorto.Core;

namespace TacoTorto.Game
{
    /// <summary>
    /// Conecta os eventos da sinuca e interações aos efeitos sonoros (taco, colisão entre bolas,
    /// batida na tabela, queda na caçapa e esbarrão no Zé do Taco), respeitando o volume de SFX.
    /// </summary>
    public class GameAudioController : MonoBehaviour
    {
        public static GameAudioController Instance { get; private set; }

        [SerializeField] AudioClip cueHitClip;
        [SerializeField] AudioClip ballHitClip;
        [SerializeField] AudioClip cushionHitClip;
        [SerializeField] AudioClip pocketClip;
        [SerializeField] AudioClip zeBumpClip;

        AudioSource src;
        float lastBallTime = -1f, lastCushionTime = -1f;

        void Awake()
        {
            Instance = this;
            src = GetComponent<AudioSource>();
            if (src == null)
            {
                src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
            }
        }

        void OnEnable()
        {
            BallController.BallHitBall += OnBallHitBall;
            BallController.BallHitCushion += OnBallHitCushion;
            BallController.BallPocketed += OnBallPocketed;
            var mm = MatchManager.Instance;
            if (mm != null) mm.ShotStarted += OnShotStarted;
        }

        void Start()
        {
            var mm = MatchManager.Instance;
            if (mm != null)
            {
                mm.ShotStarted -= OnShotStarted;
                mm.ShotStarted += OnShotStarted;
            }
        }

        void OnDisable()
        {
            BallController.BallHitBall -= OnBallHitBall;
            BallController.BallHitCushion -= OnBallHitCushion;
            BallController.BallPocketed -= OnBallPocketed;
            var mm = MatchManager.Instance;
            if (mm != null) mm.ShotStarted -= OnShotStarted;
            if (Instance == this) Instance = null;
        }

        void Play(AudioClip clip, float vol, float pitchMin = 0.94f, float pitchMax = 1.06f)
        {
            if (clip == null || src == null) return;
            float v = Mathf.Clamp01(vol) * GameSettings.Sfx;
            if (v <= 0.005f) return;
            src.pitch = Random.Range(pitchMin, pitchMax);
            src.PlayOneShot(clip, v);
        }

        void OnShotStarted(float power01)
        {
            Play(cueHitClip != null ? cueHitClip : ballHitClip, Mathf.Lerp(0.35f, 0.95f, power01), 0.95f, 1.05f);
        }

        void OnBallHitBall(BallController a, BallController b, float relVel)
        {
            if (Time.time - lastBallTime < 0.025f) return;
            lastBallTime = Time.time;
            float vol = Mathf.Clamp01(relVel / 5.0f) * 0.9f;
            if (vol < 0.05f) return;
            if (ballHitClip != null) Play(ballHitClip, vol, 0.92f, 1.12f);
            else AudioManager.BallClick(vol);
        }

        void OnBallHitCushion(BallController b, float relVel)
        {
            if (Time.time - lastCushionTime < 0.03f) return;
            lastCushionTime = Time.time;
            float vol = Mathf.Clamp01(relVel / 5.0f) * 0.7f;
            if (vol < 0.05f) return;
            Play(cushionHitClip != null ? cushionHitClip : ballHitClip, vol, 0.85f, 1.05f);
        }

        void OnBallPocketed(BallController b, PocketController pk)
        {
            Play(pocketClip, 0.85f, 0.95f, 1.08f);
        }

        public static void PlayZeBump(Vector3 pos)
        {
            if (Instance != null && Instance.zeBumpClip != null)
                Instance.Play(Instance.zeBumpClip, 0.85f, 0.96f, 1.04f);
            else
                AudioManager.Back();
        }
    }
}
