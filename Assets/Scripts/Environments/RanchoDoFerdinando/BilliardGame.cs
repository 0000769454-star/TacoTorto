using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rancho
{
    /// <summary>
    /// Partida do Rancho do Ferdinando: 1 bola branca + 3 bolas de jogo.
    /// Cuida de turnos, caçapas, pontuação, IA do adversario e HUD.
    ///
    /// Regras:
    ///  - Cada bola de jogo encaçapada vale 1 ponto e o jogador continua a jogar.
    ///  - Se errar (nao encaçapar nada), a vez passa.
    ///  - Falta (bola branca encaçapada): -1 ponto, a vez passa e a branca volta a mesa.
    ///  - A partida acaba quando as 3 bolas de jogo forem encaçapadas; vence quem tiver mais pontos.
    /// </summary>
    public class BilliardGame : MonoBehaviour
    {
        public static BilliardGame Instance { get; private set; }

        [Header("Referencias")]
        public Transform felt;
        public DungBall cueBall;
        public DungBall[] objectBalls;
        public Pocket[] pockets;
        public CueController cue;
        public GameCameraRig cameraRig;

        [Header("Jogadores")]
        public string humanName = "Você";
        public string opponentName = "Ferdinando";

        [Header("Ferdinando (IA)")]
        [Range(0f, 6f)] public float aimErrorDegrees = 1.2f;
        public float thinkTime = 1.1f;

        [Header("Habilidade do ovo")]
        [Tooltip("A cada N ovos que caem no feltro, um vira uma bola jogavel.")]
        [Min(1)] public int eggsPerBall = 5;
        int eggsOnTable;
        DungBall[] originalBalls;

        public enum State { Aiming, Shooting, Resolving, GameOver }

        public State Phase { get; private set; } = State.Resolving;
        public int Current { get; private set; }
        public readonly int[] Scores = new int[2];
        public event System.Action<DungBall> BallPotted;
        /// <summary>Fim de cada tacada: (jogador, bolas encaçapadas, houve falta).</summary>
        public event System.Action<int, int, bool> ShotResolved;
        /// <summary>Fim da partida: vencedor (0 = humano, 1 = Ferdinando, -1 = empate).</summary>
        public event System.Action<int> GameEnded;

        /// <summary>Opcional: o personagem do adversario informa quando ja esta posicionado para a tacada.</summary>
        public System.Func<bool> opponentReady;


        readonly List<DungBall> allBalls = new List<DungBall>();
        readonly List<DungBall> pottedThisShot = new List<DungBall>();
        bool scratch;
        float stillTimer;
        string message = "";
        float messageUntil;
        string winnerText = "";

        float R => DungBall.Radius;
        float HalfX => felt.lossyScale.x * 0.5f;
        float HalfZ => felt.lossyScale.z * 0.5f;
        float BallY => felt.position.y + felt.lossyScale.y * 0.5f + R + 0.0005f;
        Vector3 BallPos(float x, float z) => new Vector3(x, BallY, z);

        string NameOf(int player) => player == 0 ? humanName : opponentName;

        // ------------------------------------------------------------------
        void Awake()
        {
            Instance = this;
            if (GetComponent<PauseMenu>() == null) gameObject.AddComponent<PauseMenu>();
            if (GetComponent<HelpGuide>() == null) gameObject.AddComponent<HelpGuide>();
            if (GetComponent<CausosController>() == null) gameObject.AddComponent<CausosController>();

            // Fisica mais precisa para bolas pequenas e rapidas (so em tempo de execucao).
            Time.fixedDeltaTime = 0.01f;
            Physics.defaultSolverIterations = 12;
            Physics.defaultSolverVelocityIterations = 4;
            Physics.bounceThreshold = 0.15f;
        }

        void Start()
        {
            originalBalls = objectBalls;
            allBalls.Clear();
            allBalls.Add(cueBall);
            allBalls.AddRange(objectBalls);
            foreach (var b in allBalls) b.KillY = felt.position.y - 0.5f;

            cue.ShotFired += OnShotFired;
            ResetGame();
            if (cameraRig != null) cameraRig.Snap();
        }

        void OnDestroy()
        {
            if (cue != null) cue.ShotFired -= OnShotFired;
            if (Instance == this) Instance = null;
        }

        // ------------------------------------------------------------------
        public void ResetGame()
        {
            StopAllCoroutines();
            cue.Cancel();

            RemoveExtraBalls();
            eggsOnTable = 0;
            Scores[0] = Scores[1] = 0;
            Current = 0;
            winnerText = "";

            float headX = felt.position.x - HalfX * 0.5f;
            float footX = felt.position.x + HalfX * 0.5f;
            float cz = felt.position.z;
            float d = 2f * R + 0.002f;

            cueBall.Respawn(BallPos(headX, cz));

            Vector3[] rack =
            {
                BallPos(footX, cz),
                BallPos(footX + d * 0.866f, cz + d * 0.5f),
                BallPos(footX + d * 0.866f, cz - d * 0.5f),
            };
            for (int i = 0; i < objectBalls.Length; i++)
                objectBalls[i].Respawn(rack[Mathf.Min(i, rack.Length - 1)]);

            Phase = State.Resolving;
            StartCoroutine(BeginTurnAfter(0.3f));
        }

        // ------------------------------------------------------------------
        // Habilidade do ovo: pode virar uma bola a mais na partida
        // ------------------------------------------------------------------
        /// <summary>O ponto esta sobre o feltro (e nao nas bordas, que sao mais altas)?</summary>
        public bool IsOnFelt(Vector3 point)
        {
            float top = felt.position.y + felt.lossyScale.y * 0.5f;
            return InsidePlayfield(point) && Mathf.Abs(point.y - top) < 0.05f;
        }

public bool TryEggBall(Vector3 point)
        {
            if (Phase == State.GameOver) return false;

            // Conta o ovo que caiu no feltro; so o N-esimo (padrao: 5o) vira bola.
            eggsOnTable++;
            if (eggsOnTable < eggsPerBall)
            {
                ShowMessage("Ovos na mesa: " + eggsOnTable + "/" + eggsPerBall, 1.5f);
                return false;
            }

            // Procura um lugar livre no feltro, o mais perto possivel de onde o ovo caiu.
            float mx = HalfX - 3f * R, mz = HalfZ - 3f * R;
            for (int ring = 0; ring < 12; ring++)
                for (int a = 0; a < 8; a++)
                {
                    Vector3 off = Quaternion.Euler(0f, a * 45f, 0f) * Vector3.forward * (ring * R * 2.4f);
                    Vector3 p = BallPos(Mathf.Clamp(point.x + off.x, felt.position.x - mx, felt.position.x + mx),
                                        Mathf.Clamp(point.z + off.z, felt.position.z - mz, felt.position.z + mz));
                    bool free = true;
                    foreach (var b in allBalls)
                        if (!b.Pocketed && Flat(b.Position - p).magnitude < R * 2.3f) { free = false; break; }
                    if (!free) continue;

                    AddBall(p);
                    eggsOnTable = 0;
                    return true;
                }

            // Sem espaco livre: mantem o ovo "pendente" para tentar de novo no proximo.
            eggsOnTable = eggsPerBall - 1;
            return false;
        }

        void AddBall(Vector3 position)
        {
            var source = originalBalls[Random.Range(0, originalBalls.Length)];
            var ball = Instantiate(source, source.transform.parent);
            ball.name = "Bola_Ovo_" + (objectBalls.Length + 1);
            ball.index = objectBalls.Length + 1;
            ball.KillY = felt.position.y - 0.5f;
            ball.Respawn(position);

            var list = new List<DungBall>(objectBalls) { ball };
            objectBalls = list.ToArray();
            allBalls.Add(ball);
            ShowMessage("O ovo virou uma bola!", 2.5f);
        }

        void RemoveExtraBalls()
        {
            if (originalBalls == null) return;
            foreach (var b in objectBalls)
                if (b != null && System.Array.IndexOf(originalBalls, b) < 0)
                {
                    allBalls.Remove(b);
                    b.gameObject.SetActive(false);
                    Destroy(b.gameObject);
                }
            objectBalls = originalBalls;
        }

        IEnumerator BeginTurnAfter(float delay)
        {
            yield return new WaitForSeconds(delay);
            BeginTurn();
        }

        void BeginTurn()
        {
            Phase = State.Aiming;
            if (cameraRig != null) cameraRig.SetMode(GameCameraRig.Mode.Aim);

            bool human = Current == 0;

            // Mira inicial: na direcao do centro das bolas que restam.
            Vector3 c = cueBall.Position;
            Vector3 target = c + Vector3.right;
            int n = 0;
            Vector3 sum = Vector3.zero;
            foreach (var b in objectBalls)
            {
                if (b.Pocketed) continue;
                sum += b.Position;
                n++;
            }
            if (n > 0) target = sum / n;
            Vector3 dir = target - c;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;

            cue.Begin(cueBall, human, yaw);
            ShowMessage(human ? "Sua vez!" : "Vez do " + opponentName, 2f);

            if (!human) StartCoroutine(AITurn());
        }

        void OnShotFired()
        {
            Phase = State.Shooting;
            stillTimer = 0f;
            pottedThisShot.Clear();
            scratch = false;
            if (cameraRig != null) cameraRig.SetMode(GameCameraRig.Mode.Overview);
        }

        // ------------------------------------------------------------------
        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.rKey.wasPressedThisFrame && Phase == State.GameOver)
                ResetGame();
        }

        void FixedUpdate()
        {
            if (Phase != State.Shooting) return;

            // Caçapas e seguranca contra bolas que saem da mesa.
            for (int i = 0; i < allBalls.Count; i++)
            {
                var b = allBalls[i];
                if (b.Pocketed) continue;

                if (b.Position.y < b.KillY)
                {
                    if (b.isCue) Pot(b);
                    else b.Respawn(BallPos(felt.position.x + HalfX * 0.5f, felt.position.z));
                    continue;
                }

                for (int p = 0; p < pockets.Length; p++)
                {
                    if (pockets[p].Contains(b.Position))
                    {
                        Pot(b);
                        break;
                    }
                }
            }

            // Tudo parado por um instante -> resolve a jogada.
            bool anyMoving = false;
            for (int i = 0; i < allBalls.Count; i++)
                if (allBalls[i].IsMoving) { anyMoving = true; break; }

            stillTimer = anyMoving ? 0f : stillTimer + Time.fixedDeltaTime;
            if (stillTimer > 0.4f) ResolveShot();
        }

        void Pot(DungBall b)
        {
            b.Pocket();
            if (b.isCue) scratch = true;
            else pottedThisShot.Add(b);
            BallPotted?.Invoke(b);
        }

        void ResolveShot()
        {
            Phase = State.Resolving;

            int potted = pottedThisShot.Count;
            Scores[Current] += potted;
            int shooter = Current;
            bool wasScratch = scratch;

            bool keepTurn = false;
            string msg;

            if (scratch)
            {
                Scores[Current] = Mathf.Max(0, Scores[Current] - 1);
                msg = "Falta! A bola branca caiu (-1)";
                cueBall.Respawn(FindCueSpot());
            }
            else if (potted > 0)
            {
                keepTurn = true;
                msg = potted == 1 ? "Encaçapou! +1" : "Encaçapou " + potted + "! +" + potted;
            }
            else
            {
                msg = "Errou! Passa a vez";
            }

            ShotResolved?.Invoke(shooter, potted, wasScratch);

            // Fim de jogo?
            bool allPotted = true;
            foreach (var b in objectBalls) if (!b.Pocketed) { allPotted = false; break; }

            if (allPotted)
            {
                EndGame();
                return;
            }

            ShowMessage(msg, 2.2f);
            if (!keepTurn) Current = 1 - Current;
            StartCoroutine(BeginTurnAfter(1.4f));
        }

        void EndGame()
        {
            Phase = State.GameOver;
            cue.Cancel();
            if (cameraRig != null) cameraRig.SetMode(GameCameraRig.Mode.Overview);

            if (Scores[0] == Scores[1]) winnerText = "Empate!";
            else winnerText = (Scores[0] > Scores[1] ? humanName : opponentName) + " venceu!";
            if (Scores[0] > Scores[1] && humanName == "Você") winnerText = "Você venceu!";
            GameEnded?.Invoke(Scores[0] == Scores[1] ? -1 : (Scores[0] > Scores[1] ? 0 : 1));
        }

        Vector3 FindCueSpot()
        {
            float headX = felt.position.x - HalfX * 0.5f;
            float cz = felt.position.z;
            float[] dx = { 0f, -0.12f, 0.12f, -0.24f, 0.24f };
            float[] dz = { 0f, 0.15f, -0.15f, 0.3f, -0.3f };
            foreach (float ox in dx)
            {
                foreach (float oz in dz)
                {
                    Vector3 p = BallPos(headX + ox, cz + oz);
                    bool free = true;
                    foreach (var b in objectBalls)
                    {
                        if (b.Pocketed) continue;
                        if (Flat(b.Position - p).magnitude < R * 2.3f) { free = false; break; }
                    }
                    if (free) return p;
                }
            }
            return BallPos(headX, cz);
        }

        // ------------------------------------------------------------------
        // IA do Ferdinando
        // ------------------------------------------------------------------
        IEnumerator AITurn()
        {
            yield return new WaitForSeconds(thinkTime);
            if (Phase != State.Aiming || Current != 1) yield break;

            // Espera o Ferdinando caminhar ate a posicao de tacada (timeout evita travar a partida).
            if (opponentReady != null)
            {
                float waited = 0f;
                while (!opponentReady() && waited < 8f)
                {
                    waited += Time.deltaTime;
                    yield return null;
                    if (Phase != State.Aiming || Current != 1) yield break;
                }
            }

            ChooseShot(out float yaw, out float power);

            while (Mathf.Abs(Mathf.DeltaAngle(cue.Yaw, yaw)) > 0.4f)
            {
                cue.SetYaw(Mathf.MoveTowardsAngle(cue.Yaw, yaw, 70f * Time.deltaTime));
                yield return null;
            }
            cue.SetYaw(yaw);

            yield return new WaitForSeconds(0.45f);
            cue.Shoot(power);
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        bool InsidePlayfield(Vector3 p)
        {
            return Mathf.Abs(p.x - felt.position.x) < HalfX - R && Mathf.Abs(p.z - felt.position.z) < HalfZ - R;
        }

        // Alguma bola (exceto as ignoradas) bloqueia o segmento a-b?
        bool Blocked(Vector3 a, Vector3 b, DungBall ignore1, DungBall ignore2)
        {
            a = Flat(a); b = Flat(b);
            Vector3 ab = b - a;
            float len2 = ab.sqrMagnitude;
            foreach (var ball in allBalls)
            {
                if (ball.Pocketed || ball == ignore1 || ball == ignore2) continue;
                Vector3 p = Flat(ball.Position);
                float t = len2 > 1e-6f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / len2) : 0f;
                Vector3 closest = a + ab * t;
                if ((p - closest).magnitude < R * 1.9f) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------
        // Forca da IA: modelo da fisica real da bola (fase de deslize ate rolar, depois
        // resistencia de rolamento). Ajustado com AgentScripts/Cal.cs; recalibrar se o feltro mudar.
        // Verificacao: distancia ate parar prevista/medida = 2,15/2,18 m (2 m/s), 3,68/3,66 m (3 m/s), 5,29/5,33 m (4 m/s).
        // ------------------------------------------------------------------
        const float SlideDecel = 2.9f;    // m/s2: atrito de deslizamento da bola sem spin no feltro
        const float BallTransfer = 0.93f; // fracao da componente da velocidade da branca que vai para a bola alvo (medido 0,91-0,95)
        const float PotMargin = 0.15f;    // folga (m) alem da distancia centro-da-bola ate centro-da-cacapa

        // Simula uma bola saindo da tacada (sem spin) a v0. Devolve a velocidade apos 'dist' metros (0 se parar antes) e a distancia ate parar.
        static void SimBall(float v0, float dist, float damping, float rollDecel, out float speedAtDist, out float stopDist)
        {
            const float dt = 0.01f;
            float v = v0, w = 0f, x = 0f;
            bool sliding = true;
            speedAtDist = -1f;
            for (int i = 0; i < 3000 && v > 0.035f; i++)
            {
                float vPrev = v, xPrev = x;
                if (sliding)
                {
                    v -= SlideDecel * dt;
                    w += 2.5f * SlideDecel * dt;
                    if (w >= v) { w = v; sliding = false; }
                }
                v -= (damping * v + rollDecel) * dt;
                if (v <= 0f) { v = 0f; }
                x += 0.5f * (vPrev + v) * dt;
                if (speedAtDist < 0f && x >= dist)
                {
                    float f = (dist - xPrev) / Mathf.Max(1e-6f, x - xPrev);
                    speedAtDist = Mathf.Lerp(vPrev, v, f);
                }
            }
            if (speedAtDist < 0f) speedAtDist = 0f;
            stopDist = x;
        }

        // Potencia (0-1) para a branca percorrer dCG ate a bola fantasma, empurrar a bola alvo (corte 'cutDeg') e ela alcancar a cacapa a dBP.
        float ShotPower(float dCG, float dBP, float cutDeg)
        {
            float k = cueBall.Body != null ? cueBall.Body.linearDamping : 0.4f;
            float a = cueBall.rollingDecel;
            float dummy, stop;
            const float vMax = 14f;

            // 1) velocidade inicial que a bola alvo precisa para chegar a cacapa
            float S = dBP + PotMargin;
            float lo = 0.1f, hi = vMax;
            for (int i = 0; i < 28; i++)
            {
                float mid = 0.5f * (lo + hi);
                SimBall(mid, 0f, k, a, out dummy, out stop);
                if (stop >= S) hi = mid; else lo = mid;
            }
            float vo = hi;

            // 2) velocidade da branca no impacto (so a componente na linha dos centros passa a bola alvo)
            float cos = Mathf.Max(0.34f, Mathf.Cos(cutDeg * Mathf.Deg2Rad));
            float vg = vo / (BallTransfer * cos);

            // 3) velocidade da tacada para a branca chegar ao fantasma com vg
            lo = 0.1f; hi = vMax;
            for (int i = 0; i < 28; i++)
            {
                float mid = 0.5f * (lo + hi);
                float sp;
                SimBall(mid, dCG, k, a, out sp, out stop);
                if (sp >= vg) hi = mid; else lo = mid;
            }
            float v0 = hi;
            return Mathf.Clamp(v0 / cue.maxSpeed, Mathf.Max(0.12f, cue.minShotPower), 1f);
        }

        void ChooseShot(out float yaw, out float power)
        {
            Vector3 c = cueBall.Position;
            float bestScore = float.MaxValue;
            Vector3 bestDir = Vector3.right;
            float bestCut = 0f, bestDCG = 1f, bestDBP = 0.6f;

            foreach (var b in objectBalls)
            {
                if (b.Pocketed) continue;
                foreach (var p in pockets)
                {
                    Vector3 bp = Flat(p.transform.position - b.Position);
                    float dBP = bp.magnitude;
                    if (dBP < 0.01f) continue;
                    Vector3 uBP = bp / dBP;

                    Vector3 ghost = b.Position - uBP * (2f * R);
                    Vector3 cg = Flat(ghost - c);
                    float dCG = cg.magnitude;
                    if (dCG < 0.02f) continue;
                    Vector3 uCG = cg / dCG;

                    float cut = Vector3.Angle(uCG, uBP);
                    if (cut > 70f) continue;
                    if (!InsidePlayfield(ghost)) continue;

                    float penalty = 0f;
                    if (Blocked(c, ghost, cueBall, b)) penalty += 100f;
                    if (Blocked(b.Position, p.transform.position, b, null)) penalty += 100f;

                    float score = cut * 0.8f + (dCG + dBP) * 15f + penalty;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestDir = uCG;
                        bestCut = cut; bestDCG = dCG; bestDBP = dBP;
                    }
                }
            }

            // Sem tacada boa: acerta a bola de jogo mais proxima.
            if (bestScore == float.MaxValue)
            {
                DungBall nearest = null;
                float nd = float.MaxValue;
                foreach (var b in objectBalls)
                {
                    if (b.Pocketed) continue;
                    float d = Flat(b.Position - c).magnitude;
                    if (d < nd) { nd = d; nearest = b; }
                }
                if (nearest != null)
                {
                    bestDir = Flat(nearest.Position - c).normalized;
                    bestCut = 0f; bestDCG = nd; bestDBP = 0.6f;
                }
            }

            // Erro de mira (soma de 3 uniformes ~ gaussiana) + chance de tacada ruim.
            float err = (Random.value + Random.value + Random.value - 1.5f) / 1.5f * aimErrorDegrees;
            if (Random.value < 0.08f) err += Random.value < 0.5f ? -3f : 3f;

            yaw = Mathf.Atan2(bestDir.x, bestDir.z) * Mathf.Rad2Deg + err;

            power = ShotPower(bestDCG, bestDBP, bestCut);
        }

        // ------------------------------------------------------------------
        // HUD
        // ------------------------------------------------------------------
        void ShowMessage(string text, float seconds)
        {
            message = text;
            messageUntil = Time.time + seconds;
        }

        GUIStyle styleName, styleScore, styleMsg, styleSmall, styleBig;

        void EnsureStyles()
        {
            if (styleName != null) return;
            styleName = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            styleScore = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            styleMsg = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            styleSmall = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleCenter };
            styleBig = new GUIStyle(GUI.skin.label) { fontSize = 44, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        }

        static void Fill(Rect r, Color c)
        {
            Color old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        static void Label(Rect r, string text, GUIStyle style, Color color)
        {
            Color old = style.normal.textColor;
            style.normal.textColor = color;
            GUI.Label(r, text, style);
            style.normal.textColor = old;
        }

        void OnGUI()
        {
            if (felt == null || cue == null) return;
            EnsureStyles();

            float s = Screen.height / 720f;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));
            float W = Screen.width / s;
            const float H = 720f;

            Color gold = new Color(1f, 0.82f, 0.3f);
            Color white = new Color(1f, 1f, 1f, 0.95f);

            // Placar
            Rect panel = new Rect(W / 2f - 280f, 10f, 560f, 78f);
            Fill(panel, new Color(0.08f, 0.05f, 0.03f, 0.72f));
            bool humanTurn = Current == 0 && Phase != State.GameOver;
            bool oppTurn = Current == 1 && Phase != State.GameOver;

            Label(new Rect(panel.x + 10f, panel.y + 4f, 230f, 30f), humanName, styleName, humanTurn ? gold : white);
            Label(new Rect(panel.x + 10f, panel.y + 32f, 230f, 40f), Scores[0].ToString(), styleScore, humanTurn ? gold : white);
            Label(new Rect(panel.x + 230f, panel.y + 20f, 100f, 40f), "×", styleScore, white);
            Label(new Rect(panel.x + 320f, panel.y + 4f, 230f, 30f), opponentName, styleName, oppTurn ? gold : white);
            Label(new Rect(panel.x + 320f, panel.y + 32f, 230f, 40f), Scores[1].ToString(), styleScore, oppTurn ? gold : white);

            // Bolas restantes
            int left = 0;
            foreach (var b in objectBalls) if (b != null && !b.Pocketed) left++;
            Label(new Rect(W / 2f - 150f, panel.yMax + 2f, 300f, 22f), "Bolas restantes: " + left + "   •   Ovos na mesa: " + eggsOnTable + "/" + eggsPerBall, styleSmall, white);

            // Mensagem
            if (Time.time < messageUntil && Phase != State.GameOver)
            {
                Rect mr = new Rect(W / 2f - 260f, panel.yMax + 30f, 520f, 44f);
                Fill(mr, new Color(0f, 0f, 0f, 0.55f));
                Label(mr, message, styleMsg, gold);
            }

            // Barra de forca
            if (Phase == State.Aiming && cue.HumanControl && cue.State == CueController.CueState.Aiming)
            {
                Rect pb = new Rect(W / 2f - 190f, H - 70f, 380f, 22f);
                Fill(new Rect(pb.x - 3f, pb.y - 3f, pb.width + 6f, pb.height + 6f), new Color(0f, 0f, 0f, 0.6f));
                Fill(pb, new Color(0.2f, 0.15f, 0.1f, 1f));
                Color fc = Color.Lerp(new Color(0.4f, 0.85f, 0.3f), new Color(0.95f, 0.25f, 0.15f), cue.Power);
                Fill(new Rect(pb.x, pb.y, pb.width * cue.Power, pb.height), fc);
                Label(new Rect(pb.x, pb.y - 24f, pb.width, 20f), "FORÇA", styleSmall, white);
            }

            // Fim de jogo
            if (Phase == State.GameOver)
            {
                Rect go = new Rect(W / 2f - 280f, H / 2f - 100f, 560f, 200f);
                Fill(go, new Color(0.08f, 0.05f, 0.03f, 0.85f));
                Label(new Rect(go.x, go.y + 20f, go.width, 70f), winnerText, styleBig, gold);
                Label(new Rect(go.x, go.y + 95f, go.width, 40f), humanName + " " + Scores[0] + "  ×  " + Scores[1] + " " + opponentName, styleMsg, white);
                Label(new Rect(go.x, go.y + 145f, go.width, 30f), "R: jogar de novo   •   M: voltar ao menu", styleSmall, white);
            }
        }
    }
}
