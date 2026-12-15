using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using TacoTorto.Game;
using TacoTorto.UI;

namespace TacoTorto.Club
{
    /// <summary>
    /// Quadros e peças de decoração com curiosidades, e a própria mesa como ponto de interação ("ir jogar").
    /// Os textos descrevem o que se vê; não atribuem autoria às obras.
    /// </summary>
    public class Curiosities : MonoBehaviour
    {
        class Piece { public string title; public string[] texts; public int next; }

        Canvas canvas;
        TextMeshProUGUI title, body;
        public bool IsOpen => canvas != null && canvas.gameObject.activeSelf;

        static readonly string[] Landscape =
        {
            "Uma paisagem de fim de tarde: um sobrado junto à água, uma ponte e um cavaleiro lá no alto da colina. O pintor põe o sol bem no meio e deixa o resto em silhueta quente.",
            "Repare nas empenas em degraus do sobrado. Alguns dos exemplos mais antigos desse recorte estão em Gante, na Bélgica, e são do século XII.",
        };
        static readonly string[] Street =
        {
            "Uma rua de cidade antiga, com gente à porta. A empena em degraus servia de enfeite e era um jeito prático de arrematar as fileiras de tijolo.",
            "Olhe as figuras pequenas perto da porta: são elas que dão a escala. Sem gente, a casa pareceria um brinquedo.",
        };
        static readonly string[] Castle =
        {
            "Uma fotografia de um castelo japonês visto por cima das árvores. Os telhados em camadas ajudam a afastar a chuva das paredes.",
            "Nas pontas do telhado há figuras que lembram os shachihoko, criaturas com corpo de carpa e cabeça de dragão ou tigre. A tradição diz que protegem contra incêndios.",
        };

        void Start()
        {
            var ci = ClubInteraction.Instance;
            var club = GameObject.Find("Clube_Premium");
            if (club != null)
                foreach (Transform t in club.transform)
                {
                    var rs = t.GetComponentsInChildren<Renderer>();
                    if (rs.Length == 0) continue;
                    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    Vector3 at = b.center;
                    string n = t.name;
                    // o quadro atrás da vitrola fica fora: ali o aviso é da jukebox
                    if (n.StartsWith("Quadro") && Jukebox.Instance != null && Flat(at, Jukebox.Instance.transform.position) < 0.8f) continue;
                    if (n == "Quadro_fancy_picture_frame_01") Add(ci, at, "OBSERVAR O QUADRO", "PAISAGEM AO ENTARDECER", Landscape);
                    else if (n == "Quadro_fancy_picture_frame_02") Add(ci, at, "OBSERVAR O QUADRO", "A RUA DAS FACHADAS", Street);
                    else if (n.StartsWith("Quadro_hanging")) Add(ci, at, "OBSERVAR A FOTOGRAFIA", "O CASTELO", Castle);
                    else if (n.StartsWith("vintage_grandfather_clock")) Add(ci, at, "OLHAR O RELÓGIO", "RELÓGIO DE PÉ", new[]
                        {
                            "Em inglês ele se chama \"grandfather clock\", nome popularizado pela canção \"My Grandfather's Clock\", de Henry Clay Work, de 1876.",
                            "O pêndulo longo marca o tempo com calma. Os pesos, lá dentro, são o que mantém tudo andando."
                        });
                    else if (n.StartsWith("marble_bust")) Add(ci, at, "OLHAR O BUSTO", "BUSTO DE MÁRMORE", new[]
                        { "O busto é a forma clássica de retrato: só a cabeça e o alto do tronco. Este já viu mais tacadas erradas do que qualquer um aqui." });
                    else if (n.StartsWith("horse_head")) Add(ci, at, "OLHAR A ESCULTURA", "CABEÇA DE CAVALO", new[]
                        { "Peça de gabinete. No xadrez o cavalo salta por cima das outras peças; na sinuca, quem faz a branca saltar costuma ouvir reclamação." });
                }

            ci.Spots.Add(new Spot
            {
                Id = "mesa", Radius = 0.75f,
                Position = () =>
                {
                    var pc = PlayerController.Instance; Vector3 p = pc != null ? pc.transform.position : Vector3.zero;
                    return new Vector3(Mathf.Clamp(p.x, -TableLayout.HalfX - 0.12f, TableLayout.HalfX + 0.12f), TableLayout.FeltY, Mathf.Clamp(p.z, -TableLayout.HalfZ - 0.12f, TableLayout.HalfZ + 0.12f));
                },
                Enabled = () => TurnManager.Instance != null && TurnManager.Instance.IsHumanTurn,
                Label = () => "IR JOGAR  (mirar)",
                Use = () => { var pc = PlayerController.Instance; if (pc != null) pc.GoToTable(); }
            });
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b); }

        void Add(ClubInteraction ci, Vector3 at, string label, string name, string[] texts)
        {
            var piece = new Piece { title = name, texts = texts };
            ci.Spots.Add(new Spot { Id = "peca_" + ci.Spots.Count, Radius = 1.7f, SeatedAllowed = true, Position = () => at, Label = () => label, Use = () => Show(piece.title, piece.texts[piece.next++ % piece.texts.Length]) });
        }

        public void Show(string name, string text)
        {
            if (canvas == null)
            {
                canvas = ClubUI.NewCanvas("Curiosidade", 37, transform);
                var box = ClubUI.Rect("Placa", canvas.transform, new Vector2(0f, 40f), new Vector2(900f, 290f), new Vector2(0.5f, 0f));
                PremiumUI.Plate(box, 0.97f);
                title = ClubUI.Title(box, "", 30f, new Vector2(0f, 104f), new Vector2(820f, 40f));
                PremiumUI.Rule(box, new Vector2(0.5f, 0.5f), new Vector2(0f, 72f), 480f);
                body = ClubUI.Text(box, "", 24f, new Vector2(0f, -8f), new Vector2(820f, 130f), TextAlignmentOptions.Center, PremiumUI.Cream);
                body.enableAutoSizing = true; body.fontSizeMin = 17f; body.fontSizeMax = 24f;
                ClubUI.Button(box, "FECHAR  (ESC)", new Vector2(0f, -108f), new Vector2(240f, 44f), Close, 18f);
            }
            title.text = name; body.text = text;
            ClubUI.Open(canvas.gameObject);
        }

        public void Close() { if (IsOpen) ClubUI.Close(canvas.gameObject); }

        void Update()
        {
            var kb = Keyboard.current;
            if (IsOpen && kb != null && kb.escapeKey.wasPressedThisFrame) Close();
        }
    }
}
