using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rancho
{
    /// <summary>
    /// Faz o Ferdinando contar causos e piadas de roça mineira durante a partida.
    ///  - Tecla T: pede um causo (T de novo: completa a fala / passa para a próxima).
    ///  - Reage às jogadas (encaçapou, errou, falta) e ao fim da partida.
    ///  - Na vez dele, de vez em quando, puxa um causo por conta própria.
    /// Os textos ficam em CausosData. A fala aparece num balão na parte de baixo da tela.
    /// </summary>
    [DisallowMultipleComponent]
    public class CausosController : MonoBehaviour
    {
        public static bool IsTelling { get; private set; }

        [Header("Controles")]
        public Key tellKey = Key.T;

        [Header("Ritmo")]
        [Tooltip("Letras reveladas por segundo (efeito de digitação).")]
        public float charsPerSecond = 55f;
        [Tooltip("Pausa mínima com a fala completa na tela (s).")]
        public float minHold = 1.8f;
        [Tooltip("Pausa extra por letra (s), para dar tempo de ler falas longas.")]
        public float holdPerChar = 0.022f;

        [Header("Comportamento")]
        [Range(0f, 1f)] public float reactChance = 0.7f;
        [Tooltip("Tempo mínimo entre duas reações às jogadas (s).")]
        public float reactCooldown = 5f;
        [Tooltip("Intervalo (s) entre um causo e o próximo, contado a partir do fim do anterior. O Ferdinando conta sozinho, sem apertar T. 0 = desligado.")]
        public float autoCausoCooldown = 30f;

        static readonly string[] Closers =
        {
            "E é verdade, sô. Pode perguntar pro compadre.",
            "Causo de roça é assim: o fim é sempre mais exagerado que o começo.",
            "Tá duvidando? Pergunta pra vaca, ela estava lá.",
            "Pois é, uai. Aperta T que eu tenho mais.",
            "Quem conta um causo aumenta um ponto, mas eu só aumentei um tiquinho.",
            "Foi assim que me contaram, e assim eu passo adiante."
        };

        // ---- estado da fala atual ----
        readonly List<string> lines = new List<string>();
        string title = "";
        int lineIdx;
        float lineTime;
        bool causoMode;

        // ---- sacola embaralhada: nenhum causo repete antes de todos passarem ----
        readonly List<int> bag = new List<int>();
        int lastIndex = -1;

        BilliardGame game;
        float lastReactTime = -999f;
        float lastCausoEnd;
        float greetAt = -1f;
        bool greeted;

        // ---- estilos ----
        GUIStyle styleText, styleTitle, styleHint;

        void Start()
        {
            game = BilliardGame.Instance;
            lastCausoEnd = Time.time;
            greetAt = Time.time + 1.6f;
            if (game != null)
            {
                game.ShotResolved += OnShotResolved;
                game.GameEnded += OnGameEnded;
            }
        }

        void OnDestroy()
        {
            IsTelling = false;
            if (game != null)
            {
                game.ShotResolved -= OnShotResolved;
                game.GameEnded -= OnGameEnded;
            }
        }

        static bool MenuOpen => PauseMenu.IsOpen || HelpGuide.IsOpen || Jukebox.IsOpen;
        string OppName => game != null ? game.opponentName : "Ferdinando";
        bool Active => lines.Count > 0;

        // ------------------------------------------------------------------
        // API publica
        // ------------------------------------------------------------------
        /// <summary>Ferdinando conta um causo agora (interrompe uma fala curta, mas nunca outro causo).</summary>
        public bool TellCausoNow()
        {
            if (causoMode && Active) return false;
            if (CausosData.All == null || CausosData.All.Length == 0) return false;

            Causo c = CausosData.All[NextIndex()];
            lines.Clear();
            lines.AddRange(c.lines);
            lines.Add(Closers[Random.Range(0, Closers.Length)]);
            title = c.title;
            causoMode = true;
            lineIdx = 0;
            lineTime = 0f;
            IsTelling = true;
            return true;
        }

        /// <summary>Fala curta (reação). Não interrompe um causo em andamento.</summary>
        public void Say(string text)
        {
            if (string.IsNullOrEmpty(text) || (causoMode && Active)) return;
            lines.Clear();
            lines.Add(text);
            title = "";
            causoMode = false;
            lineIdx = 0;
            lineTime = 0f;
        }

        // ------------------------------------------------------------------
        int NextIndex()
        {
            if (bag.Count == 0)
            {
                for (int i = 0; i < CausosData.All.Length; i++) bag.Add(i);
                for (int i = bag.Count - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    int tmp = bag[i]; bag[i] = bag[j]; bag[j] = tmp;
                }
                // evita repetir o último causo logo na virada da sacola
                if (lastIndex >= 0 && bag.Count > 1 && bag[bag.Count - 1] == lastIndex)
                {
                    int tmp = bag[0]; bag[0] = bag[bag.Count - 1]; bag[bag.Count - 1] = tmp;
                }
            }
            int idx = bag[bag.Count - 1];
            bag.RemoveAt(bag.Count - 1);
            lastIndex = idx;
            return idx;
        }

        static string Pick(string[] arr)
        {
            return (arr == null || arr.Length == 0) ? null : arr[Random.Range(0, arr.Length)];
        }

        // ------------------------------------------------------------------
        // Reações
        // ------------------------------------------------------------------
        void OnShotResolved(int shooter, int potted, bool scratch)
        {
            if (causoMode && Active) return;
            if (Time.time - lastReactTime < reactCooldown) return;
            if (Random.value > reactChance) return;

            string[] pool;
            if (shooter == 0)
                pool = scratch ? CausosData.PlayerScratch : (potted > 0 ? CausosData.PlayerPot : CausosData.PlayerMiss);
            else
                pool = scratch ? CausosData.OppScratch : (potted > 0 ? CausosData.OppPot : CausosData.OppMiss);

            string s = Pick(pool);
            if (s == null) return;
            Say(s);
            lastReactTime = Time.time;
        }

        void OnGameEnded(int winner)
        {
            string s = winner == 0 ? Pick(CausosData.HumanWins)
                     : winner == 1 ? Pick(CausosData.FerdinandoWins)
                     : Pick(CausosData.Draw);
            if (s == null) return;

            // fim de partida tem prioridade sobre um causo em andamento
            causoMode = false;
            IsTelling = false;
            Say(s);
            lastReactTime = Time.time;
        }

        // ------------------------------------------------------------------
        void Update()
        {
            if (game == null) game = BilliardGame.Instance;

            // Saudação do início da partida
            if (!greeted && greetAt > 0f && Time.time >= greetAt && !MenuOpen)
            {
                greeted = true;
                Say(Pick(CausosData.Greeting));
            }

            // Tecla T
            var kb = Keyboard.current;
            if (kb != null && kb[tellKey].wasPressedThisFrame && !MenuOpen)
            {
                if (causoMode && Active) AdvanceOrComplete();
                else TellCausoNow();
            }

            // Causo automático: a cada 'autoCausoCooldown' segundos depois do último causo
            if (game != null && autoCausoCooldown > 0f && !Active && !MenuOpen
                && game.Phase != BilliardGame.State.GameOver
                && Time.time - lastCausoEnd >= autoCausoCooldown)
                TellCausoNow();

            // Avança a fala atual (parado enquanto algum menu está aberto)
            if (Active && !MenuOpen)
            {
                lineTime += Time.deltaTime;
                string cur = lines[lineIdx];
                float typeDur = cur.Length / Mathf.Max(1f, charsPerSecond);
                float hold = minHold + cur.Length * holdPerChar;
                if (lineTime >= typeDur + hold) NextLine();
            }
        }

        void AdvanceOrComplete()
        {
            string cur = lines[lineIdx];
            float typeDur = cur.Length / Mathf.Max(1f, charsPerSecond);
            if (lineTime < typeDur) lineTime = typeDur;   // completa a fala
            else NextLine();                              // próxima fala
        }

        void NextLine()
        {
            lineIdx++;
            lineTime = 0f;
            if (lineIdx >= lines.Count) EndSpeech();
        }

        void EndSpeech()
        {
            if (causoMode) lastCausoEnd = Time.time;
            lines.Clear();
            lineIdx = 0;
            causoMode = false;
            IsTelling = false;
        }

        // ------------------------------------------------------------------
        // Balão de fala (OnGUI, mesma escala 720p do HUD do jogo)
        // ------------------------------------------------------------------
        void EnsureStyles()
        {
            if (styleText != null) return;
            styleText = new GUIStyle(GUI.skin.label) { fontSize = 22, wordWrap = true, alignment = TextAnchor.UpperLeft, richText = false };
            styleTitle = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            styleHint = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleLeft };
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
            if (game == null) return;
            EnsureStyles();

            Matrix4x4 oldMatrix = GUI.matrix;
            float s = Screen.height / 720f;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));
            float W = Screen.width / s;
            const float H = 720f;

            Color gold = new Color(1f, 0.82f, 0.3f);
            Color cream = new Color(1f, 0.96f, 0.86f, 1f);

            if (Active && lineIdx < lines.Count && !MenuOpen)
            {
                string full = lines[lineIdx];
                int shown = Mathf.Clamp(Mathf.FloorToInt(lineTime * charsPerSecond), 0, full.Length);
                string text = full.Substring(0, shown);

                float bw = Mathf.Min(820f, W - 40f);
                float textH = styleText.CalcHeight(new GUIContent(full), bw - 36f);
                float bh = textH + 62f;
                Rect box = new Rect((W - bw) * 0.5f, H - 112f - bh, bw, bh);

                // moldura + fundo
                Fill(new Rect(box.x - 3f, box.y - 3f, box.width + 6f, box.height + 6f), new Color(0.55f, 0.36f, 0.16f, 0.95f));
                Fill(box, new Color(0.10f, 0.06f, 0.03f, 0.88f));

                // cabeçalho
                string head = causoMode
                    ? OppName + " conta: " + title + "   (" + (lineIdx + 1) + "/" + lines.Count + ")"
                    : OppName + " diz:";
                Label(new Rect(box.x + 18f, box.y + 6f, box.width - 36f, 26f), head, styleTitle, gold);

                // fala
                Label(new Rect(box.x + 18f, box.y + 34f, box.width - 36f, textH + 4f), text, styleText, cream);

                // dica
                bool typing = shown < full.Length;
                string tip = causoMode ? (typing ? "T: completar" : "T: continuar") : "";
                if (tip.Length > 0)
                {
                    styleHint.alignment = TextAnchor.MiddleRight;
                    Label(new Rect(box.xMax - 160f, box.yMax - 24f, 150f, 20f), tip, styleHint, new Color(1f, 1f, 1f, 0.55f));
                    styleHint.alignment = TextAnchor.MiddleLeft;
                }
            }
            else if (!Active && !MenuOpen && game.Phase != BilliardGame.State.GameOver)
            {
                Label(new Rect(16f, H - 34f, 420f, 22f), "T: pedir um causo agora", styleHint, new Color(1f, 1f, 1f, 0.7f));
            }

            GUI.matrix = oldMatrix;
        }
    }
}
