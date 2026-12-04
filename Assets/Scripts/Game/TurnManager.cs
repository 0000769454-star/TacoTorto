using System;
using System.Collections.Generic;
using UnityEngine;
using TacoTorto.Core;

namespace TacoTorto.Game
{
    public enum TurnPhase { Waiting, ShotRunning, Resolving, RoundOver, MatchOver }

    /// <summary>
    /// Regras do Bolinho (bolão + 3 bolas de jogo) e controle de turnos.
    /// - Encaçapar uma colorida em jogada limpa mantém a vez.
    /// - Falta = branca encaçapada ou branca que não tocou em nenhuma bola. A vez passa,
    ///   coloridas encaçapadas na falta voltam à mesa e a branca é reposicionada.
    /// - Vence a rodada quem encaçapar a última colorida numa jogada limpa.
    /// </summary>
    public class TurnManager : MonoBehaviour
    {
        public static TurnManager Instance { get; private set; }

        public int CurrentPlayer { get; private set; }
        public TurnPhase Phase { get; private set; } = TurnPhase.Waiting;
        public readonly int[] Scores = new int[2];
        public readonly int[] RoundWins = new int[2];
        public int Round { get; private set; } = 1;
        public int ShotCount { get; private set; }

        public bool VsComputer => MatchSetup.Opponent == MatchType.VsComputer;
        public bool IsCpuTurn => VsComputer && CurrentPlayer == 1;
        public bool IsHumanTurn => Phase == TurnPhase.Waiting && !IsCpuTurn;
        public int RoundsToWin => MatchSetup.BestOf / 2 + 1;

        public event Action<int> TurnStarted;                 // jogador da vez
        public event Action<int, string> FoulCommitted;       // jogador, motivo
        public event Action<int, BallController> BallScored;  // jogador, bola
        public event Action<int> RoundWon;                    // vencedor da rodada
        public event Action<int> MatchWon;                    // vencedor da partida
        public event Action ShotTaken;
        public event Action RoundStarted;                     // rack novo (início da partida, rodada ou revanche)
        public event Action Changed;                          // qualquer mudança de placar/fase

        MatchManager mm;
        BallController firstHit;
        bool cuePocketed;
        readonly List<BallController> pocketedThisShot = new List<BallController>();
        bool subscribed;

        public string PlayerName(int i)
        {
            if (i == 0) return "VOCÊ";
            return VsComputer ? "ZÉ DO TACO" : "JOGADOR 2";
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            mm = MatchManager.Instance;
            Subscribe();
            StartRound(true);
        }

        void OnDestroy()
        {
            Unsubscribe();
            if (Instance == this) Instance = null;
        }

        void Subscribe()
        {
            if (subscribed || mm == null) return;
            subscribed = true;
            BallController.BallHitBall += OnBallHitBall;
            BallController.BallPocketed += OnBallPocketed;
            mm.ShotStarted += OnShotStarted;
            mm.ShotSettled += OnShotSettled;
        }

        void Unsubscribe()
        {
            if (!subscribed) return;
            subscribed = false;
            BallController.BallHitBall -= OnBallHitBall;
            BallController.BallPocketed -= OnBallPocketed;
            if (mm != null) { mm.ShotStarted -= OnShotStarted; mm.ShotSettled -= OnShotSettled; }
        }

        public void StartRound(bool firstRound)
        {
            Scores[0] = Scores[1] = 0;
            if (firstRound) { RoundWins[0] = RoundWins[1] = 0; Round = 1; CurrentPlayer = 0; }
            mm.RackBalls();
            RoundStarted?.Invoke();
            BeginTurn(CurrentPlayer);
        }

        /// <summary>Reinicia a partida inteira (revanche).</summary>
        public void Rematch()
        {
            StopAllCoroutines();
            StartRound(true);
        }

        void BeginTurn(int player)
        {
            CurrentPlayer = player;
            Phase = TurnPhase.Waiting;
            firstHit = null;
            cuePocketed = false;
            pocketedThisShot.Clear();
            TurnStarted?.Invoke(player);
            Changed?.Invoke();
        }

        void OnShotStarted(float power)
        {
            Phase = TurnPhase.ShotRunning;
            ShotCount++;
            firstHit = null;
            cuePocketed = false;
            pocketedThisShot.Clear();
            ShotTaken?.Invoke();
            Changed?.Invoke();
        }

        void OnBallHitBall(BallController a, BallController b, float v)
        {
            if (Phase != TurnPhase.ShotRunning || firstHit != null) return;
            if (a.kind == BallKind.Cue) firstHit = b;
            else if (b.kind == BallKind.Cue) firstHit = a;
        }

        void OnBallPocketed(BallController ball, PocketController pocket)
        {
            if (Phase != TurnPhase.ShotRunning) return;
            if (ball.kind == BallKind.Cue) cuePocketed = true;
            else pocketedThisShot.Add(ball);
        }

        void OnShotSettled()
        {
            if (Phase != TurnPhase.ShotRunning) return;
            Phase = TurnPhase.Resolving;

            int shooter = CurrentPlayer;
            string foul = null;
            if (cuePocketed) foul = "Branca encaçapada";
            else if (firstHit == null) foul = "A branca não tocou em nenhuma bola";

            if (foul != null)
            {
                foreach (var b in pocketedThisShot)
                {
                    int si = 0; for (int k = 0; k < mm.ColoredBalls.Count; k++) if (mm.ColoredBalls[k] == b) si = k;
                    Respot(b, TableLayout.ColoredSpots[Mathf.Clamp(si, 0, TableLayout.ColoredSpots.Length - 1)]);
                }
                if (cuePocketed || mm.CueBall.State != BallState.OnTable) Respot(mm.CueBall, TableLayout.CueSpot);
                FoulCommitted?.Invoke(shooter, foul);
                BeginTurn(1 - shooter);
                return;
            }

            foreach (var b in pocketedThisShot) { Scores[shooter]++; BallScored?.Invoke(shooter, b); }

            int remaining = 0;
            foreach (var b in mm.ColoredBalls) if (b != null && b.IsOnTable) remaining++;

            if (pocketedThisShot.Count > 0 && remaining == 0) { FinishRound(shooter); return; }

            BeginTurn(pocketedThisShot.Count > 0 ? shooter : 1 - shooter);
        }

        void FinishRound(int winner)
        {
            RoundWins[winner]++;
            RoundWon?.Invoke(winner);
            if (RoundWins[winner] >= RoundsToWin)
            {
                Phase = TurnPhase.MatchOver;
                if (GameManager.Instance != null) GameManager.Instance.SetState(GameState.MatchOver);
                MatchWon?.Invoke(winner);
                Changed?.Invoke();
                return;
            }
            Phase = TurnPhase.RoundOver;
            Changed?.Invoke();
            Round++;
            StartCoroutine(NextRoundRoutine(1 - winner));
        }

        System.Collections.IEnumerator NextRoundRoutine(int firstPlayer)
        {
            yield return new WaitForSeconds(2.5f);
            Scores[0] = Scores[1] = 0;
            mm.RackBalls();
            RoundStarted?.Invoke();
            BeginTurn(firstPlayer);
        }

        // ---------- reposicionamento ----------
        void Respot(BallController ball, Vector3 preferred)
        {
            ball.PlaceAt(FindFreeSpot(ball, preferred));
        }

        Vector3 FindFreeSpot(BallController self, Vector3 preferred)
        {
            float need = TableLayout.BallRadius * 2.1f;
            for (int ring = 0; ring < 12; ring++)
            {
                int steps = ring == 0 ? 1 : ring * 8;
                for (int i = 0; i < steps; i++)
                {
                    float ang = i * Mathf.PI * 2f / steps;
                    Vector3 p = preferred + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * (ring * need);
                    p = TableLayout.ClampInside(p);
                    if (IsFree(self, p, need)) return p;
                }
            }
            return preferred;
        }

        bool IsFree(BallController self, Vector3 p, float need)
        {
            if (mm.CueBall != self && mm.CueBall.IsOnTable && Flat(mm.CueBall.Body.position, p) < need) return false;
            foreach (var b in mm.ColoredBalls)
                if (b != self && b.IsOnTable && Flat(b.Body.position, p) < need) return false;
            return true;
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b); }
    }
}
