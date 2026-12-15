using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace TacoTorto.Game
{
    /// <summary>
    /// Mira, força e execução das tacadas.
    /// Controles do jogador (mouse):
    ///   - SEGURAR o botão direito: entra no modo de mira e gira a direção com o mouse (SHIFT = ajuste fino).
    ///     Ao soltar, a direção escolhida fica guardada.
    ///   - SEGURAR o botão esquerdo: a força sobe de forma contínua (de minPower a 1). Ao soltar, a tacada é executada.
    /// A IA usa ExecuteShot / Fire. Nada disso responde durante cutscenes, no turno do adversário,
    /// com bolas em movimento ou com a interface da jukebox aberta.
    ///
    /// A linha de projeção vem de ShotPrediction (mesma física das bolas) e é desenhada por AimGuide.
    /// </summary>
    [DefaultExecutionOrder(40)]
    public class ShotController : MonoBehaviour
    {
        public static ShotController Instance { get; private set; }

        [SerializeField] CueStick cueStick;
        [SerializeField] Material aimMaterial;
        [SerializeField] float mouseDegPerPixel = 0.12f;
        [SerializeField] float fineFactor = 0.25f;
        [Tooltip("Tempo (s) segurando o botão esquerdo até a força máxima.")]
        [SerializeField] float secondsToMaxPower = 1.8f;
        [SerializeField, Range(0.02f, 0.3f)] float minPower = 0.06f;
        [SerializeField] float maxPull = 0.28f;

        [Header("Linha de projeção")]
        [Tooltip("Comprimento máximo (m) da linha de mira da bola branca. Curto de propósito: a mesa tem 2,54 m.")]
        [SerializeField, Range(0.3f, 3f)] float previewLength = 1.6f;
        [Tooltip("Quantas reflexões em bordas a linha mostra (0 = a linha termina no contato com a borda).")]
        [SerializeField, Range(0, 3)] int previewBounces = 2;
        [Tooltip("Força usada na previsão enquanto o botão esquerdo não está pressionado (ao carregar, vale a força real).")]
        [SerializeField, Range(0.1f, 1f)] float previewPower = 0.55f;
        [Tooltip("Comprimento máximo (m) do traço da bola alvo após o choque.")]
        [SerializeField, Range(0.05f, 0.8f)] float objectPathLength = 0.40f;
        [Tooltip("Comprimento máximo (m) do traço da bola branca após o choque.")]
        [SerializeField, Range(0.05f, 0.6f)] float deflectPathLength = 0.28f;
        [SerializeField, Range(0.006f, 0.06f)] float lineThickness = 0.032f;
        [Tooltip("Duração (s) do fade out da linha quando a tacada do jogador termina.")]
        [SerializeField, Range(0.1f, 3f)] float lineFadeSeconds = 0.8f;

        public bool Aiming { get; private set; }
        public bool Charging { get; private set; }
        /// <summary>true enquanto o botão direito está sendo segurado (modo de mira ativo).</summary>
        public bool AimHeld { get; private set; }
        public float Power01 { get; private set; }
        public float MinPower => minPower;
        /// <summary>Ponto de impacto na bola branca (-1..1): x = efeito lateral, y = top/draw.</summary>
        public Vector2 SpinOffset { get; private set; }
        /// <summary>Balanço externo da mira em radianos (embriaguez do clube). A linha e a tacada usam a mesma direção.</summary>
        public static System.Func<float> AimSway;
        public Vector3 AimDirection { get { float a = aimAngle + (AimSway != null ? AimSway() : 0f); return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); } }
        public CueStick Cue => cueStick;
        public bool Shooting => shooting;
        /// <summary>Última previsão calculada (para testes e depuração).</summary>
        public ShotPath LastPrediction => path;
        public AimGuide Guide => guide;

        float aimAngle;
        AimGuide guide;
        readonly ShotPath path = new ShotPath();
        MatchManager mm;
        bool shooting;
        bool hasAngle;
        bool turnStarted;

        void Awake()
        {
            Instance = this;
            if (cueStick == null) cueStick = GetComponent<CueStick>();
            guide = new AimGuide(transform, aimMaterial);
            SetLinesVisible(false);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            mm = MatchManager.Instance;
            var tm = TurnManager.Instance;
            if (tm != null)
            {
                tm.TurnStarted += OnTurnStarted;
                tm.MatchWon += _ => { Aiming = false; Charging = false; AimHeld = false; FadeLines(); cueStick.Hide(); };
            }
            StartCoroutine(LateInit());
        }

        // o TurnManager pode ter iniciado a primeira vez antes de nos inscrevermos
        IEnumerator LateInit()
        {
            yield return null; yield return null;
            var tm = TurnManager.Instance;
            if (!turnStarted && tm != null && tm.Phase == TurnPhase.Waiting) OnTurnStarted(tm.CurrentPlayer);
        }

        void SetLinesVisible(bool v) { if (guide != null) guide.SetVisible(v); }
        void FadeLines() { if (guide != null) guide.FadeOut(lineFadeSeconds); }

        void OnTurnStarted(int player)
        {
            turnStarted = true;
            var tm = TurnManager.Instance;
            Charging = false; AimHeld = false; Power01 = 0f; shooting = false; hasAngle = false;
            Aiming = false; SetLinesVisible(false);
            if (tm.IsCpuTurn) return;
            cueStick.Hide();
            var pc = PlayerController.Instance;
            if (pc != null) pc.BeginShotSequence(BeginAiming);
            else BeginAiming();
        }

        /// <summary>Direção inicial da mira (bola colorida mais próxima); mantém o ângulo já escolhido.</summary>
        public Vector3 PrepareAim()
        {
            if (!hasAngle) { aimAngle = AngleToNearestBall(); hasAngle = true; }
            return AimDirection;
        }

        public void BeginAiming()
        {
            var tm = TurnManager.Instance;
            if (tm == null || !tm.IsHumanTurn) return;
            PrepareAim();
            Aiming = true; shooting = false; Charging = false; AimHeld = false; Power01 = 0f;
            SpinOffset = Vector2.zero;
            cueStick.Show();
            Refresh();
        }

        /// <summary>Sai da mira (o jogador foi andar); a mira volta com BeginShotSequence.</summary>
        public void SuspendAiming()
        {
            Aiming = false; Charging = false; AimHeld = false; Power01 = 0f;
            SetLinesVisible(false);
            if (!shooting) cueStick.Hide();
        }

        float AngleToNearestBall()
        {
            Vector3 c = mm.CueBall.Body.position;
            float best = float.MaxValue; Vector3 d = Vector3.right;
            foreach (var b in mm.ColoredBalls)
            {
                if (b == null || !b.IsOnTable) continue;
                Vector3 v = b.Body.position - c; v.y = 0f;
                if (v.sqrMagnitude < best) { best = v.sqrMagnitude; d = v; }
            }
            return Mathf.Atan2(d.z, d.x);
        }

        /// <summary>Usado pela IA: define a direção de mira (em radianos pela direção).</summary>
        public void SetAimDirection(Vector3 dir) { aimAngle = Mathf.Atan2(dir.z, dir.x); }

        /// <summary>O jogador pode mirar/tacar agora? (turno dele, mesa parada, sem cutscene nem interface aberta)</summary>
        public bool CanPlayerAct
        {
            get
            {
                if (!Aiming || shooting || mm == null || !mm.CueBall.IsOnTable || PowerUpManager.Busy) return false;
                if (Time.timeScale == 0f) return false;
                var tm = TurnManager.Instance;
                if (tm == null || !tm.IsHumanTurn || tm.Phase != TurnPhase.Waiting) return false;
                if (mm.ShotInProgress || mm.AnyBallMoving()) return false;
                var pc = PlayerController.Instance;
                if (pc != null && (pc.UiOpen || pc.State != PlayerState.Aim)) return false;
                return true;
            }
        }

        void Update()
        {
            if (guide != null) guide.Tick(Time.unscaledDeltaTime);
            // poderes: durante a cinemática da quarta bola e a cegueira não existe linha de mira
            if (PowerUpManager.HideAim) { if (guide != null && guide.Visible) SetLinesVisible(false); return; }
            if (!CanPlayerAct)
            {
                // perdeu a permissão no meio do carregamento (pausa, jukebox...): cancela sem atirar
                if (Charging) { Charging = false; Power01 = 0f; }
                AimHeld = false;
                return;
            }

            var ms = Mouse.current; var kb = Keyboard.current;
            if (ms == null) return;
            bool fine = kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed);

            // ---- botão direito (segurar): mira ----
            AimHeld = ms.rightButton.isPressed;
            if (AimHeld)
            {
                float dx = ms.delta.ReadValue().x;
                float k = mouseDegPerPixel * (fine ? fineFactor : 1f) * (Charging ? 0.35f : 1f);
                aimAngle -= dx * k * Mathf.Deg2Rad;
            }

            // ---- setas do teclado: ponto de impacto na bola (efeito lateral e top/draw), R centraliza ----
            if (kb != null && !Charging)
            {
                float sx = (kb.rightArrowKey.isPressed ? 1f : 0f) - (kb.leftArrowKey.isPressed ? 1f : 0f);
                float sy = (kb.upArrowKey.isPressed ? 1f : 0f) - (kb.downArrowKey.isPressed ? 1f : 0f);
                if (sx != 0f || sy != 0f)
                {
                    Vector2 sp = SpinOffset + new Vector2(sx, sy) * Time.deltaTime * 1.4f;
                    if (sp.magnitude > 0.85f) sp = sp.normalized * 0.85f;
                    SpinOffset = sp;
                }
                if (kb.rKey.wasPressedThisFrame) SpinOffset = Vector2.zero;
            }

            // ---- botão esquerdo (segurar): força crescente; soltar: tacada ----
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (!Charging && ms.leftButton.wasPressedThisFrame && !overUi)
            {
                Charging = true; Power01 = minPower;
            }
            if (Charging)
            {
                if (kb != null && kb.escapeKey.wasPressedThisFrame) { Charging = false; Power01 = 0f; }
                else if (ms.leftButton.isPressed)
                    Power01 = Mathf.Min(1f, Power01 + Time.deltaTime / Mathf.Max(0.2f, secondsToMaxPower));
                else
                {
                    float p = Mathf.Clamp(Power01, minPower, 1f);
                    Charging = false;
                    Fire(AimDirection, p);
                }
            }

            Refresh();
        }

        void LateUpdate()
        {
            if (Aiming && !shooting && cueStick != null && mm != null && mm.CueBall.IsOnTable)
                cueStick.Pose(mm.CueBall.Body.position, AimDirection, 0.03f + Power01 * maxPull, SpinOffset);
        }

        /// <summary>Executa a tacada com animação do taco (humano ou IA).</summary>
        public void Fire(Vector3 dir, float power01)
        {
            if (shooting || mm == null) return;
            shooting = true; Charging = false; Aiming = false; AimHeld = false;
            // a linha continua cheia durante a animação do taco e só começa a sumir no instante do contato (callback abaixo)
            dir.y = 0f; dir.Normalize();
            float pull = 0.03f + power01 * maxPull;
            Vector3 ballPos = mm.CueBall.Body.position;
            Vector2 usedSpin = SpinOffset;
            // poderes (Quarta Bola 50% / Tacada Invertida): o resultado é sorteado UMA vez aqui e vale para esta tacada inteira
            Vector3 shotDir = dir;
            var pum = PowerUpManager.Instance;
            var tmm = TurnManager.Instance;
            if (pum != null && tmm != null) shotDir = pum.ModifyShot(tmm.CurrentPlayer, dir, ReferenceDirection());
            StartCoroutine(cueStick.Strike(ballPos, dir, pull, 0.04f, () =>
            {
                FadeLines(); // taco encostou na bola branca: a linha começa a sumir já
                if (!mm.Shoot(shotDir, power01, usedSpin)) Debug.LogWarning("[ShotController] Tacada recusada.");
                Power01 = 0f;
                SpinOffset = Vector2.zero;
            }, usedSpin));
        }

        /// <summary>Direção de referência da mira (da branca até a bola mais próxima): a Tacada Invertida espelha o desvio em relação a ela.</summary>
        public Vector3 ReferenceDirection()
        {
            if (mm == null || mm.CueBall == null) return Vector3.right;
            float a = AngleToNearestBall();
            return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
        }

        /// <summary>Versão da IA: o taco se posiciona e atira sem input.</summary>
        public void ExecuteShot(Vector3 dir, float power01) { Fire(dir, power01); }

        public void ShowCueForAI(Vector3 dir, float power01)
        {
            if (mm == null || cueStick == null) return;
            cueStick.Show();
            cueStick.Pose(mm.CueBall.Body.position, dir, 0.03f + power01 * maxPull);
        }

        /// <summary>Força usada na previsão: a real enquanto carrega, a de referência enquanto só mira.</summary>
        float PreviewPower { get { return Charging ? Mathf.Clamp(Power01, minPower, 1f) : previewPower; } }

        /// <summary>Calcula a previsão para uma direção/força quaisquer (não desenha). Usa os mesmos limites da linha da mira.</summary>
        public ShotPath Predict(Vector3 origin, Vector3 dir, float power01, ShotPath into = null)
        {
            var res = into ?? new ShotPath();
            ShotPrediction.Predict(mm != null ? mm : MatchManager.Instance, origin, dir, power01, previewLength, previewBounces, objectPathLength, deflectPathLength, res, SpinOffset);
            return res;
        }

        void Refresh()
        {
            if (mm == null || !mm.CueBall.IsOnTable) { SetLinesVisible(false); return; }
            ShotPrediction.Predict(mm, mm.CueBall.Body.position, AimDirection, PreviewPower, previewLength, previewBounces, objectPathLength, deflectPathLength, path, SpinOffset);
            guide.Draw(path, lineThickness);
        }
    }
}
