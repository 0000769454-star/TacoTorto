using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using TacoTorto.Core;

namespace TacoTorto.Gameplay
{
    public enum PowerType { Queijo = 0, Tremor = 1, Mira = 2, Pimenta = 3 }

    /// <summary>
    /// Poderes da partida. Teclas 1-4 armam um poder (apertar de novo desarma); só um poder por turno.
    /// O poder armado é gasto na tacada e entra em recarga (contada em turnos de quem o usou).
    ///
    ///  1 QUEIJO DERRETIDO  - poça pegajosa no meio do caminho da mira (a prévia aparece como um anel). Freia qualquer bolinha por 2 turnos.
    ///  2 TREMOR            - na vez do rival a mesa balança: tela treme e as bolinhas se mexem de leve.
    ///  3 MIRA GUACAMOLE    - a linha de mira mostra vários quiques nas bordas, só neste turno.
    ///  4 TACADA PIMENTA    - força extra e a branca deixa um rastro de fogo que empurra e queima bolinhas.
    ///
    /// O rival (IA) também usa Queijo, Tremor e Pimenta de vez em quando.
    /// </summary>
    [DefaultExecutionOrder(500)]
    public class PowerSystem : MonoBehaviour
    {
        public static PowerSystem Instance { get; private set; }

        public const int Count = 4;
        public static readonly string[] Names = { "QUEIJO DERRETIDO", "TREMOR", "MIRA GUACAMOLE", "TACADA PIMENTA" };
        static readonly string[] ShortNames = { "QUEIJO", "TREMOR", "GUACAMOLE", "PIMENTA" };
        static readonly string[] Descs =
        {
            "poça que freia as bolinhas",
            "sacode a mesa do rival",
            "mira com vários quiques",
            "força extra + rastro de fogo"
        };
        static readonly int[] Cooldowns = { 3, 4, 2, 3 };   // em turnos de quem usou
        static readonly Color[] Tints =
        {
            new Color(1f, 0.82f, 0.22f), new Color(0.82f, 0.62f, 0.38f), new Color(0.50f, 0.85f, 0.30f), new Color(1f, 0.38f, 0.18f)
        };

        const float PepperBoost = 1.4f;     // multiplicador da velocidade da tacada
        const float CheeseRadius = 0.2f;
        const int CheeseTurns = 3;          // tacada atual + 2 turnos
        const int GuacBounces = 4;
        const float Restitution = 0.755f;   // mesmo valor usado na linha de mira do PencilCue

        MatchController m;
        BoardTable board;
        PencilCue cue;
        PepperTrail trail;

        readonly int[,] cooldown = new int[2, Count];
        readonly int[] armed = { -1, -1 };
        readonly bool[] tremorPending = new bool[2];
        readonly List<CheesePuddle> puddles = new List<CheesePuddle>();

        float shakeTime, shakeDur, shakeAmp;
        Coroutine tremorRoutine;

        // auxílios de mira
        LineRenderer guacPath, guacTarget, guacCue, ring;
        readonly List<Vector3> pts = new List<Vector3>();
        readonly Vector3[] ringPts = new Vector3[36];
        readonly RaycastHit[] hits = new RaycastHit[16];

        // HUD
        TMP_FontAsset tmpFont;
        CanvasGroup panelGroup;
        readonly Image[] rowBg = new Image[Count];
        readonly TMP_Text[] rowName = new TMP_Text[Count];
        readonly TMP_Text[] rowStatus = new TMP_Text[Count];

        static readonly Color Wood = new Color(0.40f, 0.24f, 0.12f, 1f);
        static readonly Color Board = new Color(0.09f, 0.20f, 0.16f, 0.94f);
        static readonly Color RowBase = new Color(0.13f, 0.27f, 0.21f, 1f);
        static readonly Color Chalk = new Color(0.94f, 0.95f, 0.88f, 1f);
        static readonly Color Yellow = new Color(1f, 0.86f, 0.25f, 1f);

        int HudOwner => m.vsComputer ? 0 : m.current;

        public static PowerSystem Create(MatchController owner)
        {
            var go = new GameObject("PowerSystem");
            var p = go.AddComponent<PowerSystem>();
            p.Init(owner);
            return p;
        }

        void Init(MatchController owner)
        {
            Instance = this;
            m = owner;
            board = owner.board;
            cue = owner.cue;
            cue.Struck += OnStruck;

            trail = gameObject.AddComponent<PepperTrail>();
            trail.Init(board);

            guacPath = MakeLine("GuacamoleCaminho", new Color(0.55f, 0.95f, 0.30f, 0.95f));
            guacTarget = MakeLine("GuacamoleAlvo", new Color(1f, 0.85f, 0.3f, 0.95f));
            guacCue = MakeLine("GuacamoleBranca", new Color(0.8f, 1f, 0.6f, 0.8f));
            ring = MakeLine("QueijoPrevia", new Color(1f, 0.85f, 0.2f, 0.95f));
            ring.loop = true;

            BuildHud();
        }

        void OnDestroy()
        {
            if (cue != null) cue.Struck -= OnStruck;
            if (Instance == this) Instance = null;
        }

        LineRenderer MakeLine(string n, Color c)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var l = go.AddComponent<LineRenderer>();
            var src = cue.aimLine;
            if (src != null)
            {
                l.sharedMaterial = src.sharedMaterial;
                l.alignment = src.alignment;
                l.textureMode = src.textureMode;
            }
            l.useWorldSpace = true;
            l.numCapVertices = 2;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.receiveShadows = false;
            float w = src != null ? src.startWidth : 0.012f;
            l.startWidth = l.endWidth = w;
            l.startColor = l.endColor = c;
            l.positionCount = 0;
            go.SetActive(false);
            return l;
        }

        // ---------- estado dos poderes ----------
        public bool IsArmed(int player, PowerType t) { return armed[player] == (int)t; }
        public int CooldownOf(int player, PowerType t) { return cooldown[player, (int)t]; }

        /// <summary>Nova rodada / reinício: zera recargas, poças, fogo e tremor.</summary>
        public void ResetAll()
        {
            for (int p = 0; p < 2; p++)
            {
                armed[p] = -1;
                tremorPending[p] = false;
                for (int i = 0; i < Count; i++) cooldown[p, i] = 0;
            }
            foreach (var c in puddles) if (c != null) Destroy(c.gameObject);
            puddles.Clear();
            if (trail != null) trail.Clear();
            if (tremorRoutine != null) { StopCoroutine(tremorRoutine); tremorRoutine = null; }
            shakeTime = 0f;
            HideAids();
        }

        /// <summary>Chamado pela partida no começo de cada turno.</summary>
        public void OnTurnBegin(int p)
        {
            for (int i = 0; i < Count; i++) if (cooldown[p, i] > 0) cooldown[p, i]--;
            armed[0] = armed[1] = -1;

            for (int i = puddles.Count - 1; i >= 0; i--)
            {
                var c = puddles[i];
                if (c == null) { puddles.RemoveAt(i); continue; }
                c.TickTurn();
                if (c.Expired) puddles.RemoveAt(i);
            }

            // tremor armado pelo rival dispara agora, antes de quem joga mirar
            int other = 1 - p;
            if (tremorPending[other])
            {
                tremorPending[other] = false;
                if (tremorRoutine != null) StopCoroutine(tremorRoutine);
                tremorRoutine = StartCoroutine(TremorRoutine());
            }

            if (!m.IsHumanTurn) AIChoose(p);
        }

        public bool Toggle(int player, PowerType t)
        {
            int i = (int)t;
            if (armed[player] == i)
            {
                armed[player] = -1;
                AudioManager.Click();
                m.hud.Banner("PODER GUARDADO");
                return false;
            }
            int cd = cooldown[player, i];
            if (cd > 0)
            {
                m.hud.Banner(ShortNames[i] + " RECARREGANDO (" + cd + ")");
                return false;
            }
            armed[player] = i;
            AudioManager.Click();
            m.hud.Banner(ShortNames[i] + " ARMADO!");
            return true;
        }

        void HandleInput()
        {
            if (m.paused || !m.IsHumanTurn) return;
            if (m.phase != MatchPhase.Free && m.phase != MatchPhase.Aiming) return;
            if (cue.Striking) return;
            var kb = Keyboard.current;
            if (kb == null) return;
            int p = m.current;
            if (kb.digit1Key.wasPressedThisFrame) Toggle(p, PowerType.Queijo);
            else if (kb.digit2Key.wasPressedThisFrame) Toggle(p, PowerType.Tremor);
            else if (kb.digit3Key.wasPressedThisFrame) Toggle(p, PowerType.Mira);
            else if (kb.digit4Key.wasPressedThisFrame) Toggle(p, PowerType.Pimenta);
        }

        // ---------- IA ----------
        void AIChoose(int p)
        {
            armed[p] = -1;
            if (m.BallsRemaining <= 0) return;
            float chance;
            switch (MatchSetup.Difficulty)
            {
                case Difficulty.Easy: chance = 0.2f; break;
                case Difficulty.Hard: chance = 0.5f; break;
                default: chance = 0.35f; break;
            }
            if (Random.value > chance) return;
            var options = new List<int>();
            if (cooldown[p, (int)PowerType.Queijo] == 0) options.Add((int)PowerType.Queijo);
            if (cooldown[p, (int)PowerType.Tremor] == 0) options.Add((int)PowerType.Tremor);
            if (cooldown[p, (int)PowerType.Pimenta] == 0) options.Add((int)PowerType.Pimenta);
            if (options.Count == 0) return;
            armed[p] = options[Random.Range(0, options.Count)];
        }

        // ---------- uso na tacada ----------
        void OnStruck(float speed)
        {
            int owner = m.current;
            int i = armed[owner];
            if (i < 0) return;
            armed[owner] = -1;
            cooldown[owner, i] = Cooldowns[i];
            var t = (PowerType)i;
            bool ai = !m.IsHumanTurn;
            string who = ai ? "RIVAL USOU " : "";

            switch (t)
            {
                case PowerType.Pimenta:
                {
                    var body = cue.Target.Body;
                    // a IA calibra a força ao milímetro: limita o impulso extra para ela não passar do ponto
                    float k = ai ? Mathf.Clamp(6.5f / Mathf.Max(speed, 0.1f), 1f, PepperBoost) : PepperBoost;
                    // O impulso da tacada só vira velocidade no próximo passo da física, então não dá para multiplicar a velocidade aqui:
                    // soma-se um segundo impulso igual ao da tacada (mesmo ponto, 0,4R acima do centro, para continuar rolando).
                    Vector3 tipPoint = body.worldCenterOfMass + Vector3.up * (0.4f * PaperBall.Radius);
                    body.AddForceAtPosition(cue.AimDir * (speed * (k - 1f) * body.mass), tipPoint, ForceMode.Impulse);
                    trail.Begin(cue.Target);
                    m.hud.Banner(who + "PIMENTA!");
                    break;
                }
                case PowerType.Queijo:
                {
                    Vector3 spot = ai ? CheeseSpotAI() : CheeseSpotAimed();
                    puddles.Add(CheesePuddle.Spawn(board, spot, CheeseRadius, CheeseTurns));
                    m.hud.Banner(who + "QUEIJO DERRETIDO!");
                    break;
                }
                case PowerType.Tremor:
                    tremorPending[owner] = true;
                    m.hud.Banner(who + "TREMOR ARMADO!");
                    break;
                case PowerType.Mira:
                    // a linha de guacamole só vale para a tacada em que foi armada
                    break;
            }
        }

        // ---------- queijo ----------
        Vector3 ClampToBoard(Vector3 p)
        {
            p.x = Mathf.Clamp(p.x, -board.halfX + CheeseRadius + 0.02f, board.halfX - CheeseRadius - 0.02f);
            p.z = Mathf.Clamp(p.z, -board.halfZ + CheeseRadius + 0.02f, board.halfZ - CheeseRadius - 0.02f);
            p.y = board.surfaceY + 0.003f;
            return p;
        }

        /// <summary>Humano: o queijo cai no meio do caminho da mira (a prévia segue o mouse).</summary>
        Vector3 CheeseSpotAimed()
        {
            Vector3 o = cue.Target.transform.position;
            Vector3 dir = cue.AimDir;
            float dist = 2f;
            if (Physics.SphereCast(o, PaperBall.Radius * 0.96f, dir, out RaycastHit h, 6f, cue.aimMask, QueryTriggerInteraction.Ignore)) dist = h.distance;
            float d = Mathf.Max(0.32f, dist * 0.5f);
            return ClampToBoard(o + dir * d);
        }

        /// <summary>IA: derrama o queijo longe do próprio caminho e das caçapas.</summary>
        Vector3 CheeseSpotAI()
        {
            Vector3 o = cue.Target.transform.position; o.y = 0f;
            Vector3 dir = cue.AimDir;
            for (int i = 0; i < 30; i++)
            {
                Vector3 p = new Vector3(Random.Range(-board.halfX + 0.35f, board.halfX - 0.35f), 0f, Random.Range(-board.halfZ + 0.3f, board.halfZ - 0.3f));
                if (SegDist(p, o, o + dir * 4f) < 0.35f) continue;
                if (NearPocket(p, 0.35f)) continue;
                return ClampToBoard(p);
            }
            return ClampToBoard(board.Center);
        }

        static float SegDist(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            return (a + ab * t - p).magnitude;
        }

        bool NearPocket(Vector3 p, float r)
        {
            if (board.pockets == null) return false;
            foreach (var s in board.pockets)
            {
                if (s == null || s.mouth == null) continue;
                Vector3 d = s.mouth.position - p; d.y = 0f;
                if (d.magnitude < r) return true;
            }
            return false;
        }

        // ---------- tremor ----------
        IEnumerator TremorRoutine()
        {
            yield return null;   // um quadro depois, para o aviso aparecer por cima do "SUA VEZ / VEZ DO RIVAL"
            m.hud.Banner("TREMOR! A MESA BALANÇOU");
            shakeDur = shakeTime = 0.9f;
            shakeAmp = 0.03f;
            yield return new WaitForSeconds(0.15f);
            Jolt();
            ClassroomAmbience.PaperHit(board.Center, 0.8f);
            yield return new WaitForSeconds(0.25f);
            ClassroomAmbience.PaperHit(board.Center, 0.6f);
            yield return new WaitForSeconds(0.2f);
            Jolt();
            ClassroomAmbience.PaperHit(board.Center, 0.7f);
            tremorRoutine = null;
        }

        /// <summary>Empurrãozinho em cada bolinha (3 a 14 cm). Quem está perto de um tênis fica quieta, para ninguém cair de graça.</summary>
        void Jolt()
        {
            foreach (var b in board.ActiveBalls())
            {
                if (NearPocket(b.transform.position, 0.3f)) continue;
                float a = Random.value * Mathf.PI * 2f;
                Vector3 v = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Random.Range(0.12f, 0.2f);
                b.Body.linearVelocity += v;
                b.Body.angularVelocity += Vector3.Cross(Vector3.up, v) / PaperBall.Radius;   // continua rolando, sem deslizar
            }
        }

        void LateUpdate()
        {
            // roda depois da câmera (DefaultExecutionOrder) para somar o tremor por cima da pose dela
            if (shakeTime <= 0f || m == null || m.paused || m.rig == null) return;
            shakeTime -= Time.deltaTime;
            float k = Mathf.Clamp01(shakeTime / shakeDur);
            float t = Time.time * 38f;
            Vector3 off = new Vector3(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(t, 7.1f) - 0.5f, Mathf.PerlinNoise(t, 13.7f) - 0.5f) * (2f * shakeAmp * k);
            var tr = m.rig.transform;
            tr.position += off;
            tr.rotation = Quaternion.AngleAxis((Mathf.PerlinNoise(t, 21.3f) - 0.5f) * 3f * k, tr.forward) * tr.rotation;
        }

        // ---------- mira guacamole + prévia do queijo ----------
        void Update()
        {
            if (m == null || cue == null) return;
            HandleInput();
            UpdateAids();
            UpdateHud();
        }

        void UpdateAids()
        {
            int owner = HudOwner;
            bool aiming = !m.paused && m.phase == MatchPhase.Aiming && m.IsHumanTurn && cue.Visible && !cue.Striking && cue.Target != null;
            if (aiming && armed[owner] == (int)PowerType.Mira) DrawGuac(); else HideGuac();
            if (aiming && armed[owner] == (int)PowerType.Queijo) DrawRing(CheeseSpotAimed()); else if (ring.gameObject.activeSelf) ring.gameObject.SetActive(false);
        }

        void HideGuac()
        {
            if (guacPath.gameObject.activeSelf) guacPath.gameObject.SetActive(false);
            if (guacTarget.gameObject.activeSelf) guacTarget.gameObject.SetActive(false);
            if (guacCue.gameObject.activeSelf) guacCue.gameObject.SetActive(false);
        }

        void HideAids()
        {
            if (guacPath == null) return;
            HideGuac();
            ring.gameObject.SetActive(false);
        }

        void DrawRing(Vector3 c)
        {
            ring.gameObject.SetActive(true);
            for (int i = 0; i < ringPts.Length; i++)
            {
                float a = i * Mathf.PI * 2f / ringPts.Length;
                ringPts[i] = new Vector3(c.x + Mathf.Cos(a) * CheeseRadius, board.surfaceY + 0.006f, c.z + Mathf.Sin(a) * CheeseRadius);
            }
            ring.positionCount = ringPts.Length;
            ring.SetPositions(ringPts);
        }

        bool NearestHit(Vector3 p, float r, Vector3 dir, float maxDist, out RaycastHit best, Rigidbody ignore = null)
        {
            best = default(RaycastHit);
            float bd = float.MaxValue;
            bool found = false;
            int n = Physics.SphereCastNonAlloc(p, r, dir, hits, maxDist, cue.aimMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var h = hits[i];
                if (h.distance <= 0.0001f) continue;                                   // já começava encostado
                if (h.rigidbody != null && h.rigidbody == cue.Target.Body) continue;   // a própria branca (no ponto de partida)
                if (ignore != null && h.rigidbody == ignore) continue;                 // a bolinha que está sendo projetada
                if (h.distance < bd) { bd = h.distance; best = h; found = true; }
            }
            return found;
        }

        void DrawGuac()
        {
            float R = PaperBall.Radius * 0.96f;
            Vector3 o = cue.Target.transform.position;
            float y = o.y + 0.002f;
            Vector3 dir = cue.AimDir; dir.y = 0f; dir.Normalize();

            pts.Clear();
            pts.Add(new Vector3(o.x, y, o.z));
            Vector3 p = o;
            float remaining = 7f;
            bool endedOnBall = false;

            for (int bounce = 0; bounce <= GuacBounces && remaining > 0.02f; bounce++)
            {
                if (!NearestHit(p, R, dir, remaining, out RaycastHit h))
                {
                    Vector3 e = p + dir * remaining;
                    pts.Add(new Vector3(e.x, y, e.z));
                    break;
                }
                Vector3 end = p + dir * h.distance;
                pts.Add(new Vector3(end.x, y, end.z));

                PaperBall other = h.collider.attachedRigidbody != null ? h.collider.attachedRigidbody.GetComponent<PaperBall>() : null;
                if (other != null)
                {
                    ShowBallHit(end, dir, other, y);
                    endedOnBall = true;
                    break;
                }

                remaining -= h.distance;
                Vector3 n = h.normal; n.y = 0f;
                if (n.sqrMagnitude < 0.25f) break;
                n.Normalize();
                dir = Vector3.Reflect(dir, n); dir.y = 0f; dir.Normalize();
                p = end + n * 0.003f;
            }

            guacPath.gameObject.SetActive(true);
            guacPath.positionCount = pts.Count;
            for (int i = 0; i < pts.Count; i++) guacPath.SetPosition(i, pts[i]);

            if (!endedOnBall)
            {
                guacTarget.gameObject.SetActive(false);
                guacCue.gameObject.SetActive(false);
            }
        }

        void ShowBallHit(Vector3 end, Vector3 dir, PaperBall other, float y)
        {
            guacTarget.gameObject.SetActive(false);
            guacCue.gameObject.SetActive(false);
            Vector3 oc = other.transform.position;
            Vector3 n = oc - end; n.y = 0f;
            if (n.sqrMagnitude < 1e-6f) return;
            n.Normalize();
            float along = Vector3.Dot(dir, n);
            if (along <= 0.02f) return;
            Vector3 tangent = dir - n * along;
            float kT = (1f + Restitution) * 0.5f * along;
            Vector3 cueV = tangent + n * ((1f - Restitution) * 0.5f * along);

            Vector3 a = new Vector3(oc.x, y, oc.z);
            TraceTarget(a, n, Mathf.Clamp01(kT), other, y);
            if (cueV.sqrMagnitude > 0.0025f)
            {
                Vector3 b = new Vector3(end.x, y, end.z);
                SetSeg(guacCue, b, b + cueV.normalized * (0.45f * Mathf.Clamp01(cueV.magnitude)));
            }
        }

        readonly List<Vector3> tpts = new List<Vector3>();

        /// <summary>Projeta o caminho da bolinha atingida: quica nas bordas e para na caçapa ou em outra bolinha.</summary>
        void TraceTarget(Vector3 start, Vector3 dir, float power, PaperBall ball, float y)
        {
            float R = PaperBall.Radius * 0.96f;
            float remaining = 0.7f + 2.6f * power;   // tacada mais forte = bolinha vai mais longe
            tpts.Clear();
            tpts.Add(start);
            Vector3 p = new Vector3(start.x, ball.transform.position.y, start.z);
            for (int b = 0; b <= GuacBounces && remaining > 0.02f; b++)
            {
                bool hit = NearestHit(p, R, dir, remaining, out RaycastHit h, ball.Body);
                float dist = hit ? h.distance : remaining;

                float pk = PocketDistance(p, dir, dist);
                if (pk >= 0f)
                {
                    Vector3 e = p + dir * pk;
                    tpts.Add(new Vector3(e.x, y, e.z));   // cai no tênis
                    break;
                }

                Vector3 end = p + dir * dist;
                tpts.Add(new Vector3(end.x, y, end.z));
                if (!hit) break;

                PaperBall o = h.collider.attachedRigidbody != null ? h.collider.attachedRigidbody.GetComponent<PaperBall>() : null;
                if (o != null) break;                      // bateu em outra bolinha

                remaining -= dist;
                Vector3 n = h.normal; n.y = 0f;
                if (n.sqrMagnitude < 0.25f) break;
                n.Normalize();
                dir = Vector3.Reflect(dir, n); dir.y = 0f; dir.Normalize();
                p = end + n * 0.003f;
            }
            guacTarget.gameObject.SetActive(true);
            guacTarget.positionCount = tpts.Count;
            for (int i = 0; i < tpts.Count; i++) guacTarget.SetPosition(i, tpts[i]);
        }

        /// <summary>Distância até a caçapa que o trecho p→p+dir*len atravessa (ou -1 se nenhuma).</summary>
        float PocketDistance(Vector3 p, Vector3 dir, float len)
        {
            if (board.pockets == null) return -1f;
            float best = -1f;
            foreach (var sp in board.pockets)
            {
                if (sp == null || sp.mouth == null) continue;
                Vector3 m0 = sp.mouth.position; m0.y = p.y;
                float along = Vector3.Dot(m0 - p, dir);
                if (along < 0f || along > len + 0.1f) continue;
                if (SegDist(m0, p, p + dir * len) > 0.14f) continue;
                if (best < 0f || along < best) best = Mathf.Min(along, len);
            }
            return best;
        }

        static void SetSeg(LineRenderer l, Vector3 a, Vector3 b)
        {
            l.gameObject.SetActive(true);
            l.positionCount = 2;
            l.SetPosition(0, a);
            l.SetPosition(1, b);
        }

        // ---------- HUD (painel de poderes, à direita) ----------
        const float PanelW = 440f, RowH = 68f, RowStep = 74f, HeaderH = 58f, FooterH = 44f;

        RectTransform BoxRT(string n, Transform parent, Color c, Vector2 anchor, Vector2 pivot, Vector2 size, Vector2 pos)
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            var img = go.GetComponent<Image>();
            img.color = c;
            img.raycastTarget = false;
            return rt;
        }

        TMP_Text Label(string n, Transform parent, string s, int size, TextAnchor al, Color c, Vector2 anchor, Vector2 size2, Vector2 pos, bool bold = true)
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size2;
            rt.anchoredPosition = pos;
            var t = go.GetComponent<TextMeshProUGUI>();
            t.font = tmpFont;
            t.fontSize = size;
            t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            t.alignment = al == TextAnchor.MiddleLeft ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Midline;
            t.color = c;
            t.text = s;
            t.richText = false;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.enableAutoSizing = true;                 // se não couber, encolhe em vez de quebrar linha
            t.fontSizeMax = size;
            t.fontSizeMin = Mathf.Max(10, size - 8);
            t.outlineWidth = 0.14f;                    // contorno escuro fino: contraste com a lousa verde
            t.outlineColor = new Color32(0, 0, 0, 200);
            t.raycastTarget = false;
            return t;
        }

        void BuildHud()
        {
            tmpFont = TMP_Settings.defaultFontAsset;   // TextMeshPro (SDF): texto nítido em qualquer resolução
            var go = new GameObject("PoderesHUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 49;   // abaixo da HUD principal (50): pausa e resultado cobrem o painel
            canvas.pixelPerfect = true; // texto e quadros em pixels inteiros: letras nítidas, sem borrão
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.matchWidthOrHeight = 0.5f;
            panelGroup = go.GetComponent<CanvasGroup>();
            panelGroup.alpha = 0f;
            panelGroup.interactable = false;
            panelGroup.blocksRaycasts = false;

            float panelH = HeaderH + Count * RowStep + FooterH;
            Vector2 mid = new Vector2(0.5f, 0.5f);
            var frame = BoxRT("Painel", go.transform, Wood, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(PanelW, panelH), new Vector2(-16f, -10f));
            BoxRT("Lousa", frame, Board, mid, mid, new Vector2(PanelW - 16f, panelH - 16f), Vector2.zero);
            Label("Titulo", frame, "PODERES", 30, TextAnchor.MiddleCenter, Yellow, new Vector2(0.5f, 1f), new Vector2(PanelW - 40f, 38f), new Vector2(0f, -34f));

            for (int i = 0; i < Count; i++)
            {
                float y = -(HeaderH + i * RowStep);
                var row = BoxRT("Poder_" + i, frame, RowBase, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(PanelW - 28f, RowH), new Vector2(0f, y));
                rowBg[i] = row.GetComponent<Image>();

                var badge = BoxRT("Tecla", row, Wood, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(44f, 44f), new Vector2(32f, 0f));
                Label("N", badge, (i + 1).ToString(), 32, TextAnchor.MiddleCenter, Chalk, mid, new Vector2(44f, 44f), Vector2.zero);

                rowName[i] = Label("Nome", row, Names[i], 24, TextAnchor.MiddleLeft, Chalk, new Vector2(0f, 0.5f), new Vector2(236f, 30f), new Vector2(180f, 14f));
                Label("Desc", row, Descs[i], 18, TextAnchor.MiddleLeft, new Color(Chalk.r, Chalk.g, Chalk.b, 0.92f), new Vector2(0f, 0.5f), new Vector2(236f, 24f), new Vector2(180f, -16f), false);
                rowStatus[i] = Label("Estado", row, "PRONTO", 20, TextAnchor.MiddleCenter, Chalk, new Vector2(1f, 0.5f), new Vector2(112f, 32f), new Vector2(-62f, 0f));
            }

            Label("Rodape", frame, "Teclas 1-4  •  um poder por turno", 18, TextAnchor.MiddleCenter, new Color(Chalk.r, Chalk.g, Chalk.b, 0.92f), new Vector2(0.5f, 0f), new Vector2(PanelW - 40f, 26f), new Vector2(0f, 26f), false);
        }

        void UpdateHud()
        {
            if (panelGroup == null) return;
            // o painel só aparece enquanto o jogador escolhe o poder (andando, fase Free).
            // Ao apertar E para jogar na mesa (Aiming), tacar e esperar as bolinhas, ele some para não atrapalhar a visão.
            bool show = !m.paused && m.IsHumanTurn && m.phase == MatchPhase.Free;
            panelGroup.alpha = Mathf.MoveTowards(panelGroup.alpha, show ? 1f : 0f, Time.unscaledDeltaTime * (show ? 6f : 16f));
            if (panelGroup.alpha <= 0f) return;

            int owner = HudOwner;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
            for (int i = 0; i < Count; i++)
            {
                int cd = cooldown[owner, i];
                bool isArmed = armed[owner] == i;
                bool pending = i == (int)PowerType.Tremor && tremorPending[owner];

                if (isArmed)
                {
                    rowBg[i].color = Color.Lerp(RowBase, Tints[i], 0.45f + 0.2f * pulse);
                    rowName[i].color = Color.white;
                    rowStatus[i].text = "ARMADO";
                    rowStatus[i].color = Yellow;
                }
                else if (pending)
                {
                    rowBg[i].color = Color.Lerp(RowBase, Tints[i], 0.25f);
                    rowName[i].color = Chalk;
                    rowStatus[i].text = "NA ESPERA";
                    rowStatus[i].color = Tints[i];
                }
                else if (cd > 0)
                {
                    rowBg[i].color = new Color(0.08f, 0.14f, 0.12f, 1f);
                    rowName[i].color = new Color(Chalk.r, Chalk.g, Chalk.b, 0.45f);
                    rowStatus[i].text = cd + (cd == 1 ? " TURNO" : " TURNOS");
                    rowStatus[i].color = new Color(Chalk.r, Chalk.g, Chalk.b, 0.55f);
                }
                else
                {
                    rowBg[i].color = RowBase;
                    rowName[i].color = Chalk;
                    rowStatus[i].text = "PRONTO";
                    rowStatus[i].color = new Color(0.55f, 0.92f, 0.5f);
                }
            }
        }
    }
}
