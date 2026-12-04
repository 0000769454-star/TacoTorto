using System;
using System.Collections.Generic;
using UnityEngine;

namespace TacoTorto.Game
{
    /// <summary>
    /// Dono das bolas da partida: monta a mesa, aplica tacadas e informa quando tudo parou.
    /// As regras (BolinhoRules) e os turnos (TurnManager) entram por cima deste núcleo.
    /// </summary>
    public class MatchManager : MonoBehaviour
    {
        public static MatchManager Instance { get; private set; }

        [SerializeField] BallController cueBall;
        [SerializeField] List<BallController> coloredBalls = new List<BallController>();
        [Tooltip("Velocidade máxima da bola branca com 100% de força (m/s).")]
        [SerializeField] float maxShotSpeed = 7.5f;
        [Tooltip("Tempo parado necessário para considerar a jogada encerrada (s).")]
        [SerializeField] float settleTime = 0.35f;

        public BallController CueBall => cueBall;
        public IReadOnlyList<BallController> ColoredBalls => coloredBalls;
        public float MaxShotSpeed => maxShotSpeed;

        /// <summary>true entre o momento da tacada e a mesa ficar totalmente parada.</summary>
        public bool ShotInProgress { get; private set; }

        public event Action<float> ShotStarted;   // força normalizada 0..1
        public event Action ShotSettled;          // todas as bolas paradas

        float stillTimer;
        readonly List<BallController> extraBalls = new List<BallController>();
        public bool HasExtraBall => extraBalls.Count > 0;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            RackBalls();
            if (GameManager.Instance != null) GameManager.Instance.SetState(GameState.Playing);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Posiciona as 4 bolas do Bolinho: o bolão (branca) no fundo e as 3 bolas de jogo à frente.</summary>
        public void RackBalls()
        {
            ShotInProgress = false;
            stillTimer = 0f;
            RemoveExtraBalls();
            Vector3[] spots = TableLayout.ColoredSpots;

            if (cueBall != null)
            {
                cueBall.SpawnPosition = TableLayout.CueSpot;
                cueBall.ResetToSpawn();
            }
            for (int i = 0; i < coloredBalls.Count && i < spots.Length; i++)
            {
                if (coloredBalls[i] == null) continue;
                coloredBalls[i].SpawnPosition = spots[i];
                coloredBalls[i].ResetToSpawn();
            }
        }

        /// <summary>Quarta bola (poder): passa a fazer parte da partida até o fim da rodada.</summary>
        public void AddExtraBall(BallController b)
        {
            if (b == null || coloredBalls.Contains(b)) return;
            coloredBalls.Add(b); extraBalls.Add(b);
        }

        void RemoveExtraBalls()
        {
            foreach (var b in extraBalls) { coloredBalls.Remove(b); if (b != null) Destroy(b.gameObject); }
            extraBalls.Clear();
        }

        public bool AnyBallMoving()
        {
            if (cueBall != null && (cueBall.IsMoving || cueBall.State == BallState.Pocketing)) return true;
            foreach (var b in coloredBalls)
                if (b != null && (b.IsMoving || b.State == BallState.Pocketing)) return true;
            return false;
        }

        /// <summary>Executa a tacada: só é aceita com a mesa parada.</summary>
        public bool Shoot(Vector3 direction, float power01) => Shoot(direction, power01, Vector2.zero);

        /// <summary>Executa a tacada com deslocamento de impacto (x = efeito lateral, y = top/draw -1..1).</summary>
        public bool Shoot(Vector3 direction, float power01, Vector2 spinOffset)
        {
            if (ShotInProgress || cueBall == null || !cueBall.IsOnTable || AnyBallMoving()) return false;

            power01 = Mathf.Clamp01(power01);
            cueBall.Launch(direction, Mathf.Lerp(0.4f, maxShotSpeed, power01), spinOffset);
            ShotInProgress = true;
            stillTimer = 0f;
            ShotStarted?.Invoke(power01);
            return true;
        }

        void FixedUpdate()
        {
            if (!ShotInProgress) return;

            if (AnyBallMoving()) { stillTimer = 0f; return; }

            stillTimer += Time.fixedDeltaTime;
            if (stillTimer >= settleTime)
            {
                ShotInProgress = false;
                ShotSettled?.Invoke();
            }
        }
    }
}
