using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TacoTorto.Game;
using TacoTorto.UI;

namespace TacoTorto.Club
{
    /// <summary>
    /// Conversa com a convidada: ela olha para o jogador, deixa a taça na mesinha, fala com gestos e expressões,
    /// comenta a partida e reage às jogadas. As falas não se repetem até o assunto esgotar.
    /// </summary>
    [DefaultExecutionOrder(70)]
    public class GuestTalk : MonoBehaviour
    {
        public const string Name = "HELENA";
        public static GuestTalk Instance { get; private set; }
        /// <summary>Tempo mínimo para ela falar de novo do mesmo assunto sem reclamar.</summary>
        public const float TopicCooldown = 20f;

        ClubGuest guest;
        SkinnedMeshRenderer face;
        ArmIK holding, free;
        Transform glass, glassParent; Vector3 glassLocalPos; Quaternion glassLocalRot; Vector3 glassScale;
        Vector3 tableTop;
        int jaw = -1, smileL = -1, smileR = -1, brow = -1;
        float smile = 8f, smileGoal = 8f, raise, raiseGoal, mouth, reach, reachGoal, gesture, nextRest;
        bool talking, glassDown, moving;

        Canvas canvas;
        TextMeshProUGUI line;
        Coroutine typing;
        float lastReaction = -99f, streakGood, streakBad;
        int scored, fouls, repeats;

        readonly Dictionary<string, List<int>> used = new Dictionary<string, List<int>>();
        readonly Dictionary<string, float> askedAt = new Dictionary<string, float>();
        public string LastLine { get; private set; }
        public bool IsOpen => canvas != null && canvas.gameObject.activeSelf;
        public bool GlassOnTable => glassDown;

        void Awake() { Instance = this; }

        void Start()
        {
            guest = Object.FindAnyObjectByType<ClubGuest>();
            if (guest == null) { enabled = false; return; }
            face = guest.face; glass = guest.glass;
            if (face != null)
                for (int i = 0; i < face.sharedMesh.blendShapeCount; i++)
                {
                    string n = face.sharedMesh.GetBlendShapeName(i);
                    if (n.EndsWith("JawOpen")) jaw = i; else if (n.EndsWith("MouthSmileLeft")) smileL = i;
                    else if (n.EndsWith("MouthSmileRight")) smileR = i; else if (n.EndsWith("BrowInnerUp")) brow = i;
                }
            bool left = false;
            for (var t = glass; t != null; t = t.parent) if (t.name.StartsWith("Bip01 L")) { left = true; break; }
            holding = new ArmIK(guest.transform, left); free = new ArmIK(guest.transform, !left);
            BuildTable(left);

            ClubInteraction.Instance.Spots.Add(new Spot
            {
                Id = "convidada", Radius = 1.7f, SeatedAllowed = true,
                Position = () => guest.transform.position,
                Label = () => "CONVERSAR COM " + Name,
                Use = Open
            });
            var tm = TurnManager.Instance;
            if (tm != null) { tm.BallScored += OnScored; tm.FoulCommitted += OnFoul; tm.MatchWon += OnWon; }
            nextRest = Time.time + 25f;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            var tm = TurnManager.Instance;
            if (tm != null) { tm.BallScored -= OnScored; tm.FoulCommitted -= OnFoul; tm.MatchWon -= OnWon; }
        }

        /// <summary>Mesinha alta ao lado dela, onde a taça descansa.</summary>
        void BuildTable(bool left)
        {
            var g = guest.transform;
            Vector3 at = g.position + g.right * (left ? -0.46f : 0.46f) + g.forward * 0.2f; at.y = 0f;
            var root = new GameObject("Mesinha_Da_Convidada"); root.transform.SetParent(transform, false); root.transform.position = at;
            var wood = ClubProps.Solid("#3A2012", 0.6f); var brass = ClubProps.Metal("#B58A45", 0.7f);
            ClubProps.Part(root.transform, "Base", ClubProps.Lathe("table_base", new[] { new Vector2(0f, 0f), new Vector2(0.15f, 0f), new Vector2(0.14f, 0.025f), new Vector2(0.025f, 0.05f), new Vector2(0.018f, 0.98f) }), brass);
            ClubProps.Part(root.transform, "Tampo", ClubProps.Lathe("table_top", new[] { new Vector2(0f, 0.98f), new Vector2(0.17f, 0.98f), new Vector2(0.175f, 1.005f), new Vector2(0f, 1.005f) }), wood);
            var col = root.AddComponent<CapsuleCollider>(); col.radius = 0.17f; col.height = 1.02f; col.center = new Vector3(0f, 0.51f, 0f);
            tableTop = at + Vector3.up * 1.006f;
        }

        // ------------------------------------------------------------------ corpo e rosto
        void Update()
        {
            if (!IsOpen) return;
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) Close();
        }

        void LateUpdate()
        {
            if (guest == null || Time.deltaTime <= 0f) return;
            float dt = Time.deltaTime;

            // de vez em quando ela descansa a taça sozinha, e depois pega de novo
            if (!IsOpen && !moving && !guest.IsDrinking && Time.time >= nextRest) { StartCoroutine(glassDown ? PickUp() : PutDown()); nextRest = Time.time + Random.Range(18f, 40f); }

            reach = Mathf.MoveTowards(reach, reachGoal, dt / 0.9f);
            if (holding.Valid && reach > 0.001f)
            {
                Vector3 fingers = holding.CurrentFingers, palm = holding.CurrentPalm, grip = holding.Grip;
                // desloca a mão para que a base da taça (na mão ou já na mesa) coincida com o tampo
                Vector3 baseInHand = glassParent != null && glass.parent != glassParent ? glassParent.TransformPoint(glassLocalPos) : glass.position;
                float k = Mathf.SmoothStep(0f, 1f, reach);
                holding.target = grip + (tableTop - baseInHand); holding.fingersDir = fingers; holding.palmDir = palm; holding.weight = k; holding.curl = 0f;
                holding.Apply(guest.transform);
                if (glass.parent != null && glass.parent != transform)
                    glass.rotation = Quaternion.Slerp(glass.rotation, Quaternion.Euler(0f, glass.eulerAngles.y, 0f), k);
            }

            // gesto com a mão livre enquanto fala
            gesture = Mathf.MoveTowards(gesture, talking ? 1f : 0f, dt * 1.6f);
            if (free.Valid && gesture > 0.001f)
            {
                var g = guest.transform; float t = Time.time;
                free.fingersDir = Vector3.Slerp(free.CurrentFingers, (g.forward + Vector3.up * 0.25f).normalized, 0.6f * gesture);
                free.palmDir = Vector3.Slerp(free.CurrentPalm, (Vector3.up * 0.6f - g.forward * 0.2f).normalized, 0.6f * gesture);
                free.target = free.Grip + g.forward * (0.12f + 0.03f * Mathf.Sin(t * 1.7f)) + Vector3.up * (0.17f + 0.04f * Mathf.Sin(t * 2.6f)) + g.right * (0.03f * Mathf.Sin(t * 1.1f));
                free.weight = gesture * 0.75f; free.curl = 0.1f;
                free.Apply(g);
            }

            if (face == null) return;
            smile = Mathf.MoveTowards(smile, smileGoal, dt * 90f); raise = Mathf.MoveTowards(raise, raiseGoal, dt * 120f);
            mouth = Mathf.MoveTowards(mouth, talking ? Mathf.PerlinNoise(Time.time * 8.5f, 4.2f) * 30f : 0f, dt * 260f);
            if (smileL >= 0) { face.SetBlendShapeWeight(smileL, smile); face.SetBlendShapeWeight(smileR, smile); }
            if (brow >= 0) face.SetBlendShapeWeight(brow, raise);
            if (jaw >= 0 && (talking || mouth > 0.01f)) face.SetBlendShapeWeight(jaw, mouth);
        }

        IEnumerator PutDown()
        {
            if (glassDown || glass == null || glass.parent == null) yield break;
            moving = true; guest.holdDrink = true;
            while (guest.IsDrinking) yield return null;
            glassParent = glass.parent; glassLocalPos = glass.localPosition; glassLocalRot = glass.localRotation; glassScale = glass.localScale;
            reachGoal = 1f;
            while (reach < 0.999f) yield return null;
            glass.SetParent(transform, true);
            Vector3 from = glass.position; Quaternion r0 = glass.rotation, r1 = Quaternion.Euler(0f, r0.eulerAngles.y, 0f);
            for (float t = 0f; t < 0.25f; t += Time.deltaTime) { glass.position = Vector3.Lerp(from, tableTop, t / 0.25f); glass.rotation = Quaternion.Slerp(r0, r1, t / 0.25f); yield return null; }
            glass.position = tableTop; glass.rotation = r1; glassDown = true;
            reachGoal = 0f;
            while (reach > 0.001f) yield return null;
            moving = false;
        }

        IEnumerator PickUp()
        {
            if (!glassDown) yield break;
            moving = true; reachGoal = 1f;
            while (reach < 0.999f) yield return null;
            glass.SetParent(glassParent, true);
            Vector3 p0 = glass.localPosition; Quaternion r0 = glass.localRotation;
            for (float t = 0f; t < 0.25f; t += Time.deltaTime) { glass.localPosition = Vector3.Lerp(p0, glassLocalPos, t / 0.25f); glass.localRotation = Quaternion.Slerp(r0, glassLocalRot, t / 0.25f); yield return null; }
            glass.localPosition = glassLocalPos; glass.localRotation = glassLocalRot; glass.localScale = glassScale;
            glassDown = false; reachGoal = 0f;
            while (reach > 0.001f) yield return null;
            moving = false; guest.holdDrink = false;
        }

        // ------------------------------------------------------------------ conversa
        static readonly string[] Topics = { "partida", "jogo", "bebidas", "clube", "poderes", "curiosidade" };
        static readonly string[] TopicLabels = { "A PARTIDA", "O MEU JOGO", "AS BEBIDAS", "ESTE CLUBE", "OS PODERES", "UMA CURIOSIDADE" };

        void Build()
        {
            canvas = ClubUI.NewCanvas("Conversa_Convidada", 38, transform);
            var box = ClubUI.Rect("Caixa", canvas.transform, new Vector2(0f, 34f), new Vector2(1160f, 330f), new Vector2(0.5f, 0f));
            PremiumUI.Plate(box, 0.97f);
            var who = ClubUI.Title(box, Name, 30f, new Vector2(0f, 126f), new Vector2(600f, 40f));
            who.characterSpacing = 8f;
            PremiumUI.Rule(box, new Vector2(0.5f, 0.5f), new Vector2(0f, 98f), 520f);
            line = ClubUI.Text(box, "", 26f, new Vector2(0f, 34f), new Vector2(1060f, 104f), TextAlignmentOptions.Center, PremiumUI.Cream);
            line.enableAutoSizing = true; line.fontSizeMin = 18f; line.fontSizeMax = 26f;
            for (int i = 0; i < Topics.Length; i++)
            {
                string topic = Topics[i];
                ClubUI.Button(box, TopicLabels[i], new Vector2(-345f + (i % 4) * 230f, -55f - (i / 4) * 62f), new Vector2(214f, 50f), () => Ask(topic), 18f);
            }
            ClubUI.Button(box, "ATÉ LOGO", new Vector2(345f, -117f), new Vector2(214f, 50f), Close, 18f);
            canvas.gameObject.SetActive(false);
        }

        public void Open()
        {
            if (guest == null) return;
            if (canvas == null) Build();
            ClubUI.Open(canvas.gameObject);
            var cam = Camera.main;
            guest.lookTarget = cam != null ? cam.transform : null;
            if (!moving && !glassDown) StartCoroutine(PutDown());
            var cd = CameraDirector.Instance;
            if (cd != null && cam != null && guest.head != null)
            {
                Vector3 eye = cam.transform.position, at = guest.head.position + Vector3.down * 0.22f;
                Vector3 flat = eye - at; flat.y = 0f;
                // de frente para ela (no máximo 40° para o lado em que o jogador está), sem entrar em parede ou móvel
                Vector3 front = guest.transform.forward; front.y = 0f; front.Normalize();
                Vector3 side = Quaternion.AngleAxis(Mathf.Clamp(Vector3.SignedAngle(front, flat, Vector3.up), -40f, 40f), Vector3.up) * front;
                var pc = PlayerController.Instance;
                float dist = Mathf.Min(1.3f, Mathf.Max(0.8f, CameraDirector.ClipDistance(at, side, 1.3f, 0.12f, pc != null ? pc.transform : null)));
                eye = at + side * dist + Vector3.up * 0.18f;
                cd.BeginCinematic(); cd.SetCinematicPose(eye, Quaternion.LookRotation(at - eye), 48f);
                if (GameHud.Instance != null) GameHud.Instance.SetVisible(false);
            }
            repeats = 0;
            Speak(Pick("ola", Hello), 16f, 0f);
        }

        public void Close()
        {
            if (!IsOpen) return;
            if (typing != null) StopCoroutine(typing);
            typing = null; talking = false; smileGoal = 8f; raiseGoal = 0f;
            guest.lookTarget = null;
            var cd = CameraDirector.Instance; if (cd != null) cd.EndCinematic();
            if (GameHud.Instance != null) GameHud.Instance.SetVisible(true);
            ClubUI.Close(canvas.gameObject);
            nextRest = Time.time + 6f;
        }

        public void Ask(string topic)
        {
            float last;
            bool tooSoon = askedAt.TryGetValue(topic, out last) && Time.time - last < TopicCooldown;
            askedAt[topic] = Time.time;
            if (tooSoon)
            {
                repeats++;
                Speak(Pick("repetido", Again), 6f, 40f);
                return;
            }
            string[] pool;
            switch (topic)
            {
                case "partida": pool = MatchLines(); break;
                case "jogo": pool = SkillLines(); break;
                case "bebidas": pool = DrinkLines(); break;
                case "clube": pool = Room; break;
                case "poderes": pool = PowerLines(); break;
                default: pool = Trivia; break;
            }
            Speak(Pick(topic + pool.Length, pool), topic == "curiosidade" ? 4f : 18f, topic == "curiosidade" ? 45f : 0f);
        }

        string Pick(string key, string[] pool)
        {
            List<int> u;
            if (!used.TryGetValue(key, out u)) used[key] = u = new List<int>();
            if (u.Count >= pool.Length) { int keep = u[u.Count - 1]; u.Clear(); if (pool.Length > 1) u.Add(keep); }
            int i;
            do { i = Random.Range(0, pool.Length); } while (u.Contains(i));
            u.Add(i);
            return pool[i];
        }

        void Speak(string text, float happy, float surprise)
        {
            LastLine = text; smileGoal = happy; raiseGoal = surprise;
            if (typing != null) StopCoroutine(typing);
            typing = StartCoroutine(Type(text));
        }

        IEnumerator Type(string text)
        {
            line.text = text; line.maxVisibleCharacters = 0; talking = true;
            float n = 0f;
            while (n < text.Length) { n += Time.unscaledDeltaTime * 45f; line.maxVisibleCharacters = (int)n; yield return null; }
            line.maxVisibleCharacters = 99999;
            yield return new WaitForSecondsRealtime(0.4f);
            talking = false; raiseGoal = 0f; typing = null;
        }

        // ------------------------------------------------------------------ reações
        void React(string text)
        {
            if (IsOpen || ClubUI.AnyOpen || Time.time - lastReaction < 28f || Random.value > 0.5f || GameHud.Instance == null) return;
            lastReaction = Time.time;
            GameHud.Instance.ShowDialogue(Name, text, 2.8f);
        }

        void OnScored(int player, BallController b)
        {
            if (player == 0) { scored++; streakGood++; streakBad = 0; React(Pick("boa", GoodShot)); }
            else React(Pick("ze_boa", RivalShot));
        }
        void OnFoul(int player, string reason)
        {
            if (player == 0) { fouls++; streakBad++; streakGood = 0; React(Pick("falta", Foul)); }
            else React(Pick("ze_falta", RivalFoul));
        }
        void OnWon(int winner) { lastReaction = -99f; React(winner == 0 ? "Partida sua! Eu sabia. Quer dizer, torci." : "Fica para a próxima. A revanche sempre tem outro gosto."); }

        // ------------------------------------------------------------------ falas
        static readonly string[] Hello =
        {
            "Oi. Deixa eu pousar a taça, que conversa boa pede as mãos livres.",
            "Veio descansar do taco ou fugir do Zé?",
            "Boa noite. Puxa assunto, o salão está devagar hoje.",
            "Você de novo. Começo a achar que gosta da companhia."
        };
        static readonly string[] Again =
        {
            "Acabei de falar disso. Me dá um tempinho para ter opinião nova.",
            "De novo? Muda de assunto que eu te acompanho.",
            "Calma, detetive. Minha resposta não mudou em vinte segundos."
        };
        static readonly string[] Room =
        {
            "Gosto da luz baixa. Todo mundo parece mais esperto do que é.",
            "A vitrola no canto é a melhor coisa da casa. Vai lá escolher um disco.",
            "O barman conhece a história de cada drinque. Pergunta, ele adora.",
            "Essas poltronas já ouviram mais desculpas de tacada errada do que eu.",
            "Senta um pouco. A mesa não vai fugir.",
            "Reparou no lustre? Foi feito para a mesa ser o palco da sala."
        };
        static readonly string[] GoodShot = { "Bonita!", "Essa entrou redondinha.", "Olha aí, o Zé engoliu seco.", "Gostei. Faz de novo." };
        static readonly string[] RivalShot = { "O Zé acertou. Até relógio parado acerta.", "Cuidado, ele esquentou.", "Ele vai se gabar disso a noite toda." };
        static readonly string[] Foul = { "Essa doeu daqui.", "Acontece. Respira.", "A branca tinha outros planos." };
        static readonly string[] RivalFoul = { "Falta do Zé. Aproveita!", "Ele vai culpar o giz.", "Presente para você." };
        static readonly string[] Trivia =
        {
            "Maria Stuart, rainha da Escócia, tinha uma mesa de bilhar. Presa, reclamou quando lhe tiraram a mesa.",
            "Shakespeare já falava em bilhar: em 'Antônio e Cleópatra', a rainha chama alguém para uma partida.",
            "O bilhar nasceu de jogos de gramado e subiu para a mesa. O pano verde é uma lembrança da grama.",
            "Bolas de bilhar já foram de marfim. Na procura por um substituto, John Wesley Hyatt patenteou em 1869 um falso marfim à base de nitrocelulose.",
            "O giz na ponta do taco não é enfeite: aumenta o atrito e evita que a ponteira escorregue na bola.",
            "Nos Estados Unidos, o efeito lateral se chama 'english', que quer dizer \"inglês\".",
            "Bata embaixo da branca e ela volta depois do choque: é a puxada. Em cima, ela segue em frente."
        };

        string[] MatchLines()
        {
            var tm = TurnManager.Instance;
            var l = new List<string>();
            if (tm == null) return new[] { "Ainda nem começou direito." };
            int me = tm.Scores[0], ze = tm.Scores[1];
            string rival = tm.PlayerName(1);
            if (me > ze) l.Add("Você está na frente, " + me + " a " + ze + ". Não relaxa agora.");
            else if (ze > me) l.Add(rival + " abriu " + ze + " a " + me + ". Ainda dá, hein.");
            else l.Add("Empatado em " + me + " a " + ze + ". É agora que aparece quem tem nervo.");
            l.Add("Rodada " + tm.Round + ". Rodadas: você " + tm.RoundWins[0] + ", " + rival + " " + tm.RoundWins[1] + ".");
            l.Add(tm.IsHumanTurn ? "É a sua vez, sabia? Ele está contando os segundos." : "Deixa ele jogar. Vê onde a branca vai parar e planeja a sua.");
            l.Add("Já saíram " + tm.ShotCount + " tacadas. Eu conto porque o vinho dura mais assim.");
            return l.ToArray();
        }

        string[] SkillLines()
        {
            var l = new List<string>();
            if (scored == 0 && fouls == 0) l.Add("Ainda não vi o bastante para julgar. Encaçapa uma e conversamos.");
            else l.Add("Pela minha conta: " + scored + " bola(s) suas e " + fouls + " falta(s).");
            if (streakGood >= 2) l.Add("Você está embalado. Só não se apaixone pela força máxima.");
            if (streakBad >= 2) l.Add("Duas faltas seguidas. Mira com calma e usa o SHIFT para o ajuste fino.");
            l.Add("Força demais é o erro de todo mundo. A branca precisa parar em algum lugar.");
            l.Add("Experimenta o efeito com as setas: a puxada salva muita bola branca.");
            l.Add("Olha a visão de cima, na tecla C. De longe o ângulo aparece.");
            return l.ToArray();
        }

        string[] DrinkLines()
        {
            var ds = DrunkSystem.Instance;
            if (ds != null && ds.Active)
                return new[] { "Seu olhar está fazendo curva. Espera uns " + Mathf.CeilToInt(ds.TimeLeft) + " segundos.",
                               "Com esse balanço " + DrunkSystem.LevelName(ds.Intensity).ToLowerInvariant() + ", eu jogaria devagar.",
                               "Bebeu e quer mirar? Coragem não falta." };
            return new[] { "Fico no vinho tinto. Devagar ele acompanha a noite inteira.",
                           "Caipirinha é traiçoeira: doce na boca e brava na mira.",
                           "Quanto mais forte o drinque, mais a sua mira dança. O barman avisa antes.",
                           "Peça um mojito. Só o preparo já vale o passeio até o balcão." };
        }

        string[] PowerLines()
        {
            var l = new List<string>
            {
                "Os orbes aparecem na mesa. Encosta a branca neles e o poder é seu.",
                "Guardado o poder, é ESPAÇO na sua vez. Só dá para carregar um.",
                "Cegueira deixa o adversário vendo só a branca e o taco. Cruel.",
                "A quarta bola muda a rodada inteira. Lê o manual de poderes antes de usar."
            };
            var pm = PowerUpManager.Instance;
            if (pm != null && pm.Held(0) != null) l.Add("Você está com " + PowerUpHud.NameOf(pm.Held(0).Value) + ". Eu esperaria a jogada certa.");
            if (pm != null && pm.Held(1) != null) l.Add("Atenção: o Zé está guardando " + PowerUpHud.NameOf(pm.Held(1).Value) + ".");
            return l.ToArray();
        }
    }
}
