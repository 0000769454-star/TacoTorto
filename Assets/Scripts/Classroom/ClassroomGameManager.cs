using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TacoTorto.Classroom
{
    public enum GameState
    {
        Aiming,         // Jogador mirando com o lápis
        ChargingPower,  // Puxando o lápis/carregando força
        Shooting,       // Lápis desferindo a tacada
        BallsRolling,   // Bolinhas se movimentando na mesa
        TurnEvaluation, // Avaliando se encaçapou ou errou
        GameOverWin,    // Todas as bolinhas alvo encaçapadas
        Foul            // Branca encaçapada
    }

    /// <summary>
    /// Gerenciador central da partida de Sinuca Escolar 3D.
    /// Controla as 3 bolinhas de papel amassado, fluxo de turnos, reações dos personagens e pontuação.
    /// </summary>
    public class ClassroomGameManager : MonoBehaviour
    {
        public static ClassroomGameManager Instance { get; private set; }

        [Header("Bolinhas de Papel (Exatamente 3)")]
        public PaperBall cueBall;           // Bolinha branca
        public PaperBall targetBall1;       // Bolinha alvo 1
        public PaperBall targetBall2;       // Bolinha alvo 2

        [Header("Posições")]
        public Transform cueBallSpawnPoint;

        [Header("Caçapas Tênis")]
        public List<ShoePocket> shoePockets = new List<ShoePocket>();

        [Header("Personagens")]
        public MaluquinhoCharacter maluquinho;
        public EinsteinProfessor einstein;

        [Header("Interface")]
        public ClassroomUI classroomUI;

        [Header("Controle do Taco (Lápis)")]
        public PencilCueController pencilCue;

        public GameState CurrentState { get; private set; } = GameState.Aiming;
        public int TargetBallsRemaining { get; private set; } = 2;
        public int TotalShots { get; private set; } = 0;

        bool ballPocketedThisTurn = false;
        bool cueBallPocketedThisTurn = false;

        public event Action<GameState> StateChanged;
        public event Action<int> RemainingBallsChanged;

        void Awake()
        {
            Instance = this;
        }

        void Start()
        {
            foreach (var pocket in shoePockets)
            {
                if (pocket != null) pocket.BallPocketed += OnBallPocketed;
            }

            ResetMatch();
        }

        public void ResetMatch()
        {
            TargetBallsRemaining = 2;
            TotalShots = 0;
            ballPocketedThisTurn = false;
            cueBallPocketedThisTurn = false;

            if (cueBall != null) cueBall.ResetToInitial();
            if (targetBall1 != null) targetBall1.ResetToInitial();
            if (targetBall2 != null) targetBall2.ResetToInitial();

            RemainingBallsChanged?.Invoke(TargetBallsRemaining);
            classroomUI?.UpdateRemaining(TargetBallsRemaining);
            classroomUI?.ShowDialogue("Mire com o Mouse e solte a tacada!", 3.5f);

            SetState(GameState.Aiming);
            maluquinho?.PlayAimIdle();
            einstein?.PlayNeutralIdle();
        }

        public void SetState(GameState newState)
        {
            CurrentState = newState;
            StateChanged?.Invoke(newState);

            if (pencilCue != null)
            {
                pencilCue.gameObject.SetActive(newState == GameState.Aiming || newState == GameState.ChargingPower || newState == GameState.Shooting);
            }
        }

        public void OnShotFired()
        {
            TotalShots++;
            ballPocketedThisTurn = false;
            cueBallPocketedThisTurn = false;

            SetState(GameState.BallsRolling);
            maluquinho?.PlayShoot();
            einstein?.PlayObserving();

            StartCoroutine(WaitForBallsToStop());
        }

        void OnBallPocketed(PaperBall ball, ShoePocket pocket)
        {
            if (ball.ballType == PaperBallType.CueBall)
            {
                cueBallPocketedThisTurn = true;
                classroomUI?.ShowDialogue("Falta! A bolinha branca entrou no tênis!", 2.5f);
            }
            else
            {
                ballPocketedThisTurn = true;
                TargetBallsRemaining--;
                RemainingBallsChanged?.Invoke(TargetBallsRemaining);
                classroomUI?.UpdateRemaining(TargetBallsRemaining);
                classroomUI?.ShowDialogue("Cesta! Bolinha no tênis!", 2f);
            }
        }

        IEnumerator WaitForBallsToStop()
        {
            // Dá um instante para as bolinhas ganharem velocidade
            yield return new WaitForSeconds(0.4f);

            while (AnyBallMoving())
            {
                yield return new WaitForSeconds(0.1f);
            }

            // Aguarda meio segundo adicional para estabilidade
            yield return new WaitForSeconds(0.4f);

            EvaluateTurn();
        }

        bool AnyBallMoving()
        {
            if (cueBall != null && cueBall.IsMoving) return true;
            if (targetBall1 != null && targetBall1.IsMoving) return true;
            if (targetBall2 != null && targetBall2.IsMoving) return true;
            return false;
        }

        void EvaluateTurn()
        {
            SetState(GameState.TurnEvaluation);

            if (cueBallPocketedThisTurn)
            {
                // Penalidade: repõe a branca no ponto de spawn
                Vector3 spawn = cueBallSpawnPoint != null ? cueBallSpawnPoint.position : new Vector3(0, 0.85f, -0.6f);
                cueBall.RespawnCueBall(spawn);
                ClassroomAudioManager.Instance?.PlayDisapproval();
                maluquinho?.PlayFrustration();
                einstein?.PlayDisapproval("Falta gravíssima! Menos 1 ponto!");
                StartCoroutine(ResumeAfterEvaluation(1.8f));
                return;
            }

            if (TargetBallsRemaining <= 0)
            {
                // Vitória!
                SetState(GameState.GameOverWin);
                ClassroomAudioManager.Instance?.PlayCelebrate();
                ClassroomAudioManager.Instance?.PlaySchoolBell();
                maluquinho?.PlayVictory();
                einstein?.PlayApproval("Brilhante! Nota 10 com louvor! E=mc²!");
                classroomUI?.ShowWinScreen(TotalShots);
                return;
            }

            if (ballPocketedThisTurn)
            {
                ClassroomAudioManager.Instance?.PlayCelebrate();
                maluquinho?.PlayCelebrate();
                einstein?.PlayApproval("Boa tacada, garoto!");
            }
            else
            {
                maluquinho?.PlayFrustration();
                einstein?.PlayDisapproval("Quase! Mire melhor na próxima.");
            }

            StartCoroutine(ResumeAfterEvaluation(1.6f));
        }

        IEnumerator ResumeAfterEvaluation(float delay)
        {
            yield return new WaitForSeconds(delay);

            if (CurrentState != GameState.GameOverWin)
            {
                SetState(GameState.Aiming);
                maluquinho?.PlayAimIdle();
                einstein?.PlayNeutralIdle();
            }
        }
    }
}
