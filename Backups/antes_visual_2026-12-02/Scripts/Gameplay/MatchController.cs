using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TacoTorto.Core;

namespace TacoTorto.Gameplay
{
    public enum MatchPhase { Free, Aiming, Shooting, Resolving, GameOver }

    /// <summary>
    /// Orquestra a partida: cria personagens, HUD, câmera e IA; controla turnos, pontos,
    /// rodadas, pausa, vitória/derrota e reinício. Usa a física existente (PaperBall/PencilCue/ShoePocket).
    /// Regra: GANHA QUEM ENCAÇAPAR A ÚLTIMA BOLINHA PRIMEIRO. A rodada só termina quando não resta nenhuma bolinha de jogo
    /// na mesa; quem encaçapou a última vence (jogador e IA seguem o mesmo caminho: Resolve). Acertou, joga de novo.
    /// </summary>
    public class MatchController : MonoBehaviour
    {
        public static MatchController Instance { get; private set; }
        /// <summary>Quantas bolinhas de jogo a mesa tem no início de cada rodada.</summary>
        public int TotalGameBalls => board != null && board.gameBalls != null ? board.gameBalls.Length : 0;
        /// <summary>Quantas bolinhas de jogo ainda estão na mesa (a branca não conta).</summary>
        public int BallsRemaining => board != null && board.gameBalls != null ? board.RemainingGameBalls() : 0;

        public BoardTable board;
        public PencilCue cue;
        public CartoonActor chaves, girafales;
        public PlayerController human;
        public ProfessorAI ai;
        public GameCameraRig rig;
        public GameHUD hud;

        public MatchPhase phase { get; private set; }
        public bool paused { get; private set; }
        public int current { get; private set; }
        public int round { get; private set; } = 1;
        public int[] score = new int[2];
        public int[] roundWins = new int[2];
        public int lastWinner { get; private set; } = -1;

        public bool vsComputer => MatchSetup.Opponent != MatchType.LocalTwoPlayers;
        public bool IsHumanTurn => current == 0 || !vsComputer;
        public CartoonActor ControlledActor => vsComputer ? chaves : (current == 0 ? chaves : girafales);
        public CartoonActor ActorOf(int i) => i == 0 ? chaves : girafales;
        public string NameOf(int i) => i == 0 ? "CHAVES" : "PROF. GIRAFALES";
        public int RoundsToWin => Mathf.Max(1, MatchSetup.BestOf / 2 + 1);

        bool pottedThisShot, scratchThisShot;
        readonly List<PaperBall> lostBalls = new List<PaperBall>();
        Coroutine waitRoutine, nextRoutine;
        Vector3 posChaves = new Vector3(-1.9f, 0f, -1.6f), posGirafales = new Vector3(1.9f, 0f, 1.6f);
        float lastQuote;

        static readonly string[] IdleLines =
        {
            "Vai logo, que a bolinha não anda sozinha!",
            "Tá pensando em quê, hein? Já cansei de esperar!",
            "Se demorar mais, eu faço a lição de casa!",
            "Bora, bora! Meu estômago tá roncando!"
        };
        static readonly string[] PotLines =
        {
            "Boa! Caiu direitinho no tênis!",
            "Isso! Fedido, mas valeu!",
            "Ha! Essa foi de mestre!"
        };
        static readonly string[] ScratchLines =
        {
            "Ih! A branca foi parar no tênis!",
            "Opa... essa não era pra cair!"
        };
        static readonly string[] OpponentPotLines =
        {
            "Ai, não! O professor acertou de novo!",
            "Tá de brincadeira! Ele fez de olho fechado!"
        };

        static string Pick(string[] a) => a[Random.Range(0, a.Length)];

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
        }

        void Start()
        {
            board = BoardTable.Instance != null ? BoardTable.Instance : FindAnyObjectByType<BoardTable>();
            cue = FindAnyObjectByType<PencilCue>();
            if (board == null || cue == null)
            {
                Debug.LogError("[MatchController] BoardTable ou PencilCue não encontrados na cena.");
                enabled = false;
                return;
            }

            GameObject parent = GameObject.Find("Personagens");
            Transform pc = parent != null ? parent.transform.Find("Ponto_Chaves") : null;
            Transform pg = parent != null ? parent.transform.Find("Ponto_Girafales") : null;
            if (pc != null) posChaves = new Vector3(pc.position.x, 0f, pc.position.z);
            if (pg != null) posGirafales = new Vector3(pg.position.x, 0f, pg.position.z);

            chaves = CartoonActor.Spawn(CartoonActor.Kind.Chaves, "Chaves", posChaves, FaceTable(posChaves), parent != null ? parent.transform : null);
            girafales = CartoonActor.Spawn(CartoonActor.Kind.Girafales, "Professor Girafales", posGirafales, FaceTable(posGirafales), parent != null ? parent.transform : null);

            Camera cam = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
            rig = cam.GetComponent<GameCameraRig>();
            if (rig == null) rig = cam.gameObject.AddComponent<GameCameraRig>();
            human = gameObject.AddComponent<PlayerController>();
            ai = gameObject.AddComponent<ProfessorAI>();
            hud = GameHUD.Create(this);

            ShoePocket.BallCaptured += OnCaptured;
            BoardTable.BallLost += OnLost;
            cue.Struck += OnStruck;

            StartRound(true);
        }

        void OnDestroy()
        {
            ShoePocket.BallCaptured -= OnCaptured;
            BoardTable.BallLost -= OnLost;
            if (cue != null) cue.Struck -= OnStruck;
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        static Quaternion FaceTable(Vector3 from)
        {
            Vector3 d = -from; d.y = 0f;
            return d.sqrMagnitude < 0.01f ? Quaternion.identity : Quaternion.LookRotation(d.normalized);
        }

        // ---------- ciclo da partida ----------
        public void Restart() { StartRound(true); }

        void StartRound(bool fresh)
        {
            if (waitRoutine != null) StopCoroutine(waitRoutine);
            if (nextRoutine != null) StopCoroutine(nextRoutine);
            waitRoutine = nextRoutine = null;
            ai.Stop();
            cue.Hide();

            if (fresh)
            {
                roundWins[0] = roundWins[1] = 0;
                round = 1;
                lastWinner = -1;
                chaves.Warp(posChaves, FaceTable(posChaves));
                girafales.Warp(posGirafales, FaceTable(posGirafales));
            }
            chaves.ResetMood();
            girafales.ResetMood();
            score[0] = score[1] = 0;
            board.RackBalls();
            SetPaused(false);
            hud.HideOverlays();
            BeginTurn((round - 1) % 2);
        }

        void BeginTurn(int p)
        {
            current = p;
            phase = MatchPhase.Free;
            pottedThisShot = scratchThisShot = false;
            lostBalls.Clear();
            chaves.SetCueStance(false);
            girafales.SetCueStance(false);
            if (human != null) human.TouchInput();
            hud.Banner(vsComputer ? (p == 0 ? "SUA VEZ" : "VEZ DO PROFESSOR") : "VEZ DE " + NameOf(p));
            if (!IsHumanTurn) ai.Begin();
        }

        public void EnterAim() { phase = MatchPhase.Aiming; }

        public void CancelAim()
        {
            if (phase != MatchPhase.Aiming) return;
            cue.Hide();
            ActorOf(current).SetCueStance(false);
            phase = MatchPhase.Free;
        }

        void OnStruck(float speed)
        {
            if (phase != MatchPhase.Aiming) return;
            phase = MatchPhase.Shooting;
            ActorOf(current).PlayStrike();
            waitRoutine = StartCoroutine(WaitForStop());
        }

        void OnCaptured(PaperBall ball, ShoePocket pocket)
        {
            if (phase != MatchPhase.Shooting && phase != MatchPhase.Resolving) return;
            if (ball == board.cueBall)
            {
                scratchThisShot = true;
                if (current == 0) hud.Say(Pick(ScratchLines));
                return;
            }
            score[current]++;
            pottedThisShot = true;
            if (current == 0) { hud.Say(Pick(PotLines)); chaves.Celebrate(false); }
            else { hud.Say(Pick(OpponentPotLines)); girafales.Celebrate(false); chaves.Sulk(false); }
        }

        void OnLost(PaperBall ball)
        {
            if (ball == board.cueBall) scratchThisShot = true;
            lostBalls.Add(ball);
        }

        IEnumerator WaitForStop()
        {
            yield return new WaitForSeconds(0.5f);
            float still = 0f;
            while (still < 0.45f)
            {
                if (board.AnyMoving()) still = 0f; else still += Time.deltaTime;
                yield return null;
            }
            Resolve();
        }

        void Resolve()
        {
            phase = MatchPhase.Resolving;
            cue.Hide();
            ActorOf(current).SetCueStance(false);

            foreach (var b in lostBalls)
                if (b != board.cueBall) b.Respawn(board.FindFreeSpot(board.BallPos(0.45f, 0f)));
            lostBalls.Clear();
            if (board.cueBall.Pocketed) board.cueBall.Respawn(board.FindFreeSpot(board.FootSpot));

            // Fim da rodada: a última bolinha válida acabou de ser encaçapada (as que caíram da mesa já foram recolocadas acima).
            // Quem tacou nesta jogada é o responsável e vence, seja o jogador ou a IA.
            if (BallsRemaining == 0) { EndRound(current); return; }

            bool keep = pottedThisShot && !scratchThisShot;
            if (scratchThisShot) hud.Banner("FALTA! A BRANCA CAIU");
            int next = keep ? current : 1 - current;
            nextRoutine = StartCoroutine(NextTurn(next, scratchThisShot ? 1.6f : 0.9f));
        }

        IEnumerator NextTurn(int p, float delay)
        {
            yield return new WaitForSeconds(delay);
            BeginTurn(p);
        }

        void EndRound(int winner)
        {
            lastWinner = winner;
            roundWins[winner]++;
            if (roundWins[winner] >= RoundsToWin)
            {
                GameOver(winner);
                return;
            }
            round++;
            hud.Banner("RODADA PARA " + NameOf(winner));
            ActorOf(winner).Celebrate(false);
            ActorOf(1 - winner).Sulk(false);
            nextRoutine = StartCoroutine(NextRound());
        }

        IEnumerator NextRound()
        {
            yield return new WaitForSeconds(2.2f);
            StartRound(false);
        }

        void GameOver(int winner)
        {
            phase = MatchPhase.GameOver;
            ai.Stop();
            cue.Hide();
            ActorOf(winner).Celebrate(true);
            ActorOf(1 - winner).Sulk(true);
            hud.ShowResult(winner);
        }

        // ---------- pausa / menu ----------
        public void SetPaused(bool p)
        {
            paused = p;
            Time.timeScale = p ? 0f : 1f;
            if (hud != null) hud.ShowPause(p);
        }

        public void BackToMenu()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene("MainMenu");
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame && phase != MatchPhase.GameOver) SetPaused(!paused);

            bool lockCursor = !paused && phase != MatchPhase.GameOver;
            Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockCursor;

            if (!paused && phase == MatchPhase.Free && IsHumanTurn && human != null &&
                Time.time - human.LastInputTime > 13f && Time.time - lastQuote > 13f)
            {
                lastQuote = Time.time;
                hud.Say(Pick(IdleLines));
            }
        }

void LateUpdate()
        {
            if (paused || chaves == null || girafales == null) return;
            if (phase != MatchPhase.Aiming && phase != MatchPhase.Shooting) return;
            // quem não está tacando sai da frente de quem está tacando (evita personagens sobrepostos)
            CartoonActor shooter = ActorOf(current), other = ActorOf(1 - current);
            Vector3 d = other.transform.position - shooter.transform.position; d.y = 0f;
            if (d.magnitude >= 0.9f) return;
            Vector3 away = d.sqrMagnitude < 0.0004f ? shooter.transform.right : d.normalized;
            other.Controller.Move(away * 2.4f * Time.deltaTime);
        }

    }
}
