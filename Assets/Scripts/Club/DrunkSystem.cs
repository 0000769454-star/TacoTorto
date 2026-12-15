using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TacoTorto.Game;
using TacoTorto.UI;

namespace TacoTorto.Club
{
    /// <summary>
    /// Embriaguez fictícia do jogo: 120 s reais (o relógio para junto com a pausa), balanço da mira proporcional ao teor
    /// e volta gradual nos últimos 30 s. Só a mira de quem bebeu balança; a física das bolas não muda.
    /// </summary>
    public class DrunkSystem : MonoBehaviour
    {
        public static DrunkSystem Instance { get; private set; }
        public const float Duration = 120f, RecoverySeconds = 30f, MaxSwayDegrees = 4.5f;

        public float TimeLeft { get; private set; }
        public float PeakIntensity { get; private set; }
        public int Player { get; private set; }
        public bool Active => TimeLeft > 0f;
        /// <summary>Intensidade atual (0..1), já com a recuperação gradual.</summary>
        public float Intensity => Active ? PeakIntensity * Mathf.SmoothStep(0f, 1f, TimeLeft / RecoverySeconds) : 0f;

        CanvasGroup group; TextMeshProUGUI label; Image fill;
        float phaseA, phaseB;

        /// <summary>Teor -> intensidade: 10% é leve, ~32% é o máximo.</summary>
        public static float IntensityFor(float abv) => Mathf.Lerp(0.22f, 0.85f, Mathf.InverseLerp(8f, 32f, abv));
        public static string LevelName(float i) => i < 0.4f ? "LEVE" : i < 0.66f ? "MODERADO" : "INTENSO";

        /// <summary>Outra bebida: fica a mais forte somada a parte da outra, com teto em 1, e o relógio volta a 120 s.</summary>
        public static float Combine(float current, float added) => Mathf.Min(1f, Mathf.Max(current, added) + 0.35f * Mathf.Min(current, added));

        public void Drink(float abv, int player)
        {
            float cur = Player == player ? Intensity : 0f;
            PeakIntensity = Combine(cur, IntensityFor(abv));
            Player = player; TimeLeft = Duration;
            phaseA = Random.value * 6.28f; phaseB = Random.value * 6.28f;
        }

        public void Clear() { TimeLeft = 0f; PeakIntensity = 0f; }

        /// <summary>Desvio (radianos) somado à mira neste instante.</summary>
        public float SwayRadians()
        {
            var tm = TurnManager.Instance;
            if (!Active || tm == null || !tm.IsHumanTurn || tm.CurrentPlayer != Player) return 0f;
            float i = Intensity, t = Time.time;
            // duas ondas lentas e um ruído: quanto mais bêbado, maior, mais rápido e mais irregular
            float w = 0.62f * Mathf.Sin(t * (1.1f + i) + phaseA)
                    + 0.26f * Mathf.Sin(t * (2.3f + 1.6f * i) + phaseB)
                    + (Mathf.PerlinNoise(t * (0.8f + 2.2f * i), phaseA) - 0.5f) * 1.2f * i;
            return w * MaxSwayDegrees * i * Mathf.Deg2Rad;
        }

        void Awake()
        {
            Instance = this;
            ShotController.AimSway = SwayRadians;
            var canvas = ClubUI.NewCanvas("HUD_Embriaguez", 21, transform);
            var box = ClubUI.Rect("Caixa", canvas.transform, new Vector2(36f, -150f), new Vector2(372f, 62f), new Vector2(0f, 1f));
            group = box.gameObject.AddComponent<CanvasGroup>(); group.alpha = 0f; group.blocksRaycasts = false;
            PremiumUI.Plate(box, 0.92f, true, "frame_thin");
            label = ClubUI.Text(box, "", 20f, new Vector2(0f, 7f), new Vector2(340f, 30f), TextAlignmentOptions.Center, PremiumUI.Cream, ClubUI.LabelFont);
            label.characterSpacing = 3f;
            var bar = ClubUI.Rect("Barra", box, new Vector2(0f, -17f), new Vector2(320f, 5f));
            ClubUI.Fill(bar, new Color(0f, 0f, 0f, 0.6f));
            var f = ClubUI.Rect("Preench", bar, Vector2.zero, Vector2.zero, new Vector2(0f, 0.5f));
            f.anchorMin = Vector2.zero; f.anchorMax = Vector2.one; f.offsetMin = f.offsetMax = Vector2.zero;
            fill = ClubUI.Fill(f, PremiumUI.Brass);
        }

        void Start()
        {
            var tm = TurnManager.Instance;
            if (tm != null) tm.MatchWon += OnMatchWon;
        }

        void OnMatchWon(int w) { Clear(); }

        void OnDestroy()
        {
            if (Instance == this) { Instance = null; ShotController.AimSway = null; }
            var tm = TurnManager.Instance; if (tm != null) tm.MatchWon -= OnMatchWon;
        }

        void Update()
        {
            if (Active) TimeLeft = Mathf.Max(0f, TimeLeft - Time.deltaTime);
            bool show = Active && Time.timeScale > 0f && !PowerUpManager.HideAim;
            group.alpha = Mathf.MoveTowards(group.alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            if (!Active) return;
            int s = Mathf.CeilToInt(TimeLeft);
            label.text = "BÊBADO " + LevelName(Intensity) + "   " + (s / 60) + ":" + (s % 60).ToString("00");
            float k = TimeLeft / Duration;
            fill.rectTransform.anchorMax = new Vector2(k, 1f);
            fill.color = Color.Lerp(PremiumUI.Brass, PremiumUI.Garnet, Intensity);
        }
    }
}
