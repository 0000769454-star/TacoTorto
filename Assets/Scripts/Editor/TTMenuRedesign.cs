#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TacoTorto.Menu;
using TacoTorto.UI;

namespace TacoTorto.EditorTools
{
    /// <summary>
    /// Reestiliza o menu principal conforme a imagem de referência (logo com emblema, botões centralizados
    /// com ícones, telas "Quem somos" e "História do jogo") editando a cena aberta.
    /// Só mexe no Canvas (UI) e na ligação do MainMenuController; não toca no cenário 3D, nas bolas, na
    /// câmera nem na simulação da tacada. Pode ser executado de novo sem duplicar nada.
    /// </summary>
    public static class TTMenuRedesign
    {
        const string IconDir = "Assets/Textures/UI";
        static readonly Color Cream = new Color(0.97f, 0.92f, 0.80f, 1f);
        static readonly Color GoldDark = new Color(0.60f, 0.42f, 0.16f, 1f);

        [MenuItem("Taco Torto/Menu/Aplicar visual da referência")]
        public static void Apply()
        {
            var canvasGo = GameObject.Find("Canvas");
            if (canvasGo == null) { Debug.LogError("Canvas não encontrado. Abra a cena MainMenu."); return; }
            var canvas = (RectTransform)canvasGo.transform;
            var scene = EditorSceneManager.GetActiveScene();

            // backup da cena antes da primeira aplicação
            const string backup = "Assets/Backups/MainMenu_pre_redesign.unity";
            if (!File.Exists(backup))
            {
                Directory.CreateDirectory("Assets/Backups");
                EditorSceneManager.SaveScene(scene);
                AssetDatabase.CopyAsset(scene.path, backup);
            }

            var icons = GenerateIcons();
            var cue = GenerateCue();
            var circle = AssetDatabase.LoadAssetAtPath<Sprite>(IconDir + "/ui_circle.png");

            BuildLogo(canvas, cue, circle);
            BuildMain(canvas, icons);
            BuildInfoScreens(canvas);

            var shade = canvas.Find("SombraEsquerda");
            if (shade != null)
            {
                var img = shade.GetComponent<Image>();
                if (img != null) { var c = img.color; c.a = 0.4f; img.color = c; }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[TTMenuRedesign] Menu atualizado e cena salva.");
        }

        // ------------------------------------------------------------------ utilidades

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static Image NewImage(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static TextMeshProUGUI NewText(string name, Transform parent, string text, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
            t.raycastTarget = false;
            return t;
        }

        static void Centered(RectTransform r, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = pos;
            r.sizeDelta = size;
        }

        static void TopLeft(RectTransform r, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = pos;
            r.sizeDelta = size;
        }

        static void Remove(Transform parent, string name)
        {
            var t = parent.Find(name);
            while (t != null) { Object.DestroyImmediate(t.gameObject); t = parent.Find(name); }
        }

        // ------------------------------------------------------------------ sprites procedurais

        static Sprite SaveSprite(string name, Texture2D tex)
        {
            Directory.CreateDirectory(IconDir);
            string path = IconDir + "/" + name + ".png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.filterMode = FilterMode.Bilinear;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static bool InPoly(Vector2 p, Vector2[] poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if (((poly[i].y > p.y) != (poly[j].y > p.y)) &&
                    (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x))
                    inside = !inside;
            }
            return inside;
        }

        static bool InEllipse(Vector2 p, Vector2 c, float rx, float ry)
        {
            float dx = (p.x - c.x) / rx, dy = (p.y - c.y) / ry;
            return dx * dx + dy * dy <= 1f;
        }

        delegate bool Shape(Vector2 p);

        static Sprite MakeIcon(string name, Shape inside)
        {
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float a = 0f;
                    for (int sy = 0; sy < 4; sy++)
                        for (int sx = 0; sx < 4; sx++)
                        {
                            var p = new Vector2((x + (sx + 0.5f) / 4f) / n, (y + (sy + 0.5f) / 4f) / n);
                            if (inside(p)) a += 1f;
                        }
                    px[y * n + x] = new Color(1f, 1f, 1f, a / 16f);
                }
            tex.SetPixels(px);
            tex.Apply();
            return SaveSprite(name, tex);
        }

        static Sprite[] GenerateIcons()
        {
            var play = MakeIcon("icon_play", p =>
                InPoly(p, new[] { new Vector2(0.24f, 0.12f), new Vector2(0.24f, 0.88f), new Vector2(0.88f, 0.5f) }));

            var people = MakeIcon("icon_people", p =>
            {
                if (InEllipse(p, new Vector2(0.5f, 0.69f), 0.15f, 0.15f)) return true;
                if (InEllipse(p, new Vector2(0.17f, 0.62f), 0.105f, 0.105f)) return true;
                if (InEllipse(p, new Vector2(0.83f, 0.62f), 0.105f, 0.105f)) return true;
                if (p.y >= 0.12f && p.y <= 0.50f && InEllipse(p, new Vector2(0.5f, 0.12f), 0.27f, 0.38f)) return true;
                if (p.y >= 0.12f && p.y <= 0.40f && InEllipse(p, new Vector2(0.15f, 0.12f), 0.17f, 0.27f)) return true;
                if (p.y >= 0.12f && p.y <= 0.40f && InEllipse(p, new Vector2(0.85f, 0.12f), 0.17f, 0.27f)) return true;
                return false;
            });

            var leftPage = new[] { new Vector2(0.08f, 0.27f), new Vector2(0.47f, 0.19f), new Vector2(0.47f, 0.81f), new Vector2(0.08f, 0.89f) };
            var rightPage = new[] { new Vector2(0.53f, 0.19f), new Vector2(0.92f, 0.27f), new Vector2(0.92f, 0.89f), new Vector2(0.53f, 0.81f) };
            var baseCover = new[] { new Vector2(0.04f, 0.15f), new Vector2(0.50f, 0.07f), new Vector2(0.96f, 0.15f), new Vector2(0.96f, 0.21f), new Vector2(0.50f, 0.13f), new Vector2(0.04f, 0.21f) };
            var book = MakeIcon("icon_book", p =>
            {
                bool onPage = InPoly(p, leftPage) || InPoly(p, rightPage);
                if (onPage)
                {
                    float[] ys = { 0.42f, 0.54f, 0.66f };
                    for (int i = 0; i < ys.Length; i++)
                    {
                        bool l = p.x > 0.14f && p.x < 0.41f && Mathf.Abs(p.y - ys[i]) < 0.017f;
                        bool r = p.x > 0.59f && p.x < 0.86f && Mathf.Abs(p.y - ys[i]) < 0.017f;
                        if (l || r) return false;
                    }
                    return true;
                }
                return InPoly(p, baseCover);
            });

            return new[] { play, people, book };
        }

        static Sprite GenerateCue()
        {
            const int w = 1024, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            for (int x = 0; x < w; x++)
            {
                float nx = (x + 0.5f) / w;
                float half = Mathf.Lerp(0.95f, 0.36f, nx);
                Color baseCol;
                if (nx < 0.20f) baseCol = new Color(0.16f, 0.09f, 0.06f);
                else if (nx < 0.215f) baseCol = new Color(0.88f, 0.68f, 0.28f);
                else if (nx < 0.28f) baseCol = new Color(0.24f, 0.13f, 0.08f);
                else if (nx < 0.295f) baseCol = new Color(0.88f, 0.68f, 0.28f);
                else if (nx < 0.965f) baseCol = new Color(0.88f, 0.67f, 0.40f);
                else if (nx < 0.985f) baseCol = new Color(0.95f, 0.93f, 0.88f);
                else baseCol = new Color(0.20f, 0.32f, 0.52f);
                for (int y = 0; y < h; y++)
                {
                    float dy = (y + 0.5f - h * 0.5f) / (h * 0.5f);
                    float cov = Mathf.Clamp01((half - Mathf.Abs(dy)) * (h * 0.5f) + 0.5f);
                    float shade = 0.68f + 0.42f * Mathf.Clamp01(1f - Mathf.Abs(dy + 0.35f));
                    px[y * w + x] = new Color(Mathf.Clamp01(baseCol.r * shade), Mathf.Clamp01(baseCol.g * shade), Mathf.Clamp01(baseCol.b * shade), cov);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return SaveSprite("logo_cue_h", tex);
        }

        // ------------------------------------------------------------------ logo

        static void StyleLetterTexts(RectTransform letter, string text, float size)
        {
            foreach (var tmp in letter.GetComponentsInChildren<TMP_Text>(true))
            {
                tmp.text = text;
                tmp.fontSize = size;
                tmp.fontStyle = FontStyles.Bold | FontStyles.Italic;
            }
        }

        static void BuildLogo(RectTransform canvas, Sprite cue, Sprite circle)
        {
            var logo = (RectTransform)canvas.Find("Logo");
            Remove(logo, "Emblema");

            const float rootW = 900f, rootH = 470f;
            TopLeft(logo, logo.anchoredPosition, new Vector2(rootW, rootH));

            var letters = new List<RectTransform>();
            foreach (Transform c in logo) if (c.name.StartsWith("L_")) letters.Add((RectTransform)c);
            if (letters.Count != 9) { Debug.LogError("Logo: esperava 9 letras, achei " + letters.Count); return; }

            string[] top = { "T", "A", "C", "O" };
            string[] bottom = { "T", "O", "R", "T", "O" };
            float s1 = 190f, s2 = 232f, kern = -10f;
            float maxRow = 860f;

            // mede as larguras com o estilo aplicado
            float[] w1 = new float[4], w2 = new float[5];
            for (int pass = 0; pass < 2; pass++)
            {
                float t1 = kern * 3f, t2 = kern * 4f;
                for (int i = 0; i < 4; i++) { StyleLetterTexts(letters[i], top[i], s1); w1[i] = letters[i].GetComponent<TMP_Text>().GetPreferredValues(top[i]).x; t1 += w1[i]; }
                for (int i = 0; i < 5; i++) { StyleLetterTexts(letters[4 + i], bottom[i], s2); w2[i] = letters[4 + i].GetComponent<TMP_Text>().GetPreferredValues(bottom[i]).x; t2 += w2[i]; }
                float f = Mathf.Min(1f, Mathf.Min(maxRow / t1, maxRow / t2));
                if (f >= 0.999f) break;
                s1 *= f; s2 *= f;
            }

            float[] dy = { 0f, 6f, -4f, 5f, -3f };
            PlaceRow(letters, 0, 4, w1, s1, kern, rootW, 332f, null);
            PlaceRow(letters, 4, 5, w2, s2, kern, rootW, 148f, dy);

            var sub = logo.Find("Subtitulo");
            if (sub != null) sub.gameObject.SetActive(false);

            // emblema: tacos cruzados, losango (rack), bola 8
            var emb = NewRect("Emblema", logo);
            emb.anchorMin = emb.anchorMax = Vector2.zero;
            emb.pivot = new Vector2(0.5f, 0.5f);
            emb.sizeDelta = new Vector2(rootW, rootH);
            emb.anchoredPosition = new Vector2(rootW * 0.5f, rootH * 0.5f);
            emb.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
            emb.gameObject.AddComponent<LogoEmblem>();
            emb.SetAsFirstSibling();

            var cueA = NewImage("TacoA", emb, cue, Color.white);
            Centered(cueA.rectTransform, new Vector2(0f, 27f), new Vector2(900f, 56f));
            cueA.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -33f);
            var cueB = NewImage("TacoB", emb, cue, Color.white);
            Centered(cueB.rectTransform, new Vector2(0f, 27f), new Vector2(900f, 56f));
            cueB.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            cueB.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 33f);

            var rack = NewRect("Rack", emb);
            Centered(rack, new Vector2(0f, 5f), new Vector2(10f, 10f));
            rack.localScale = new Vector3(1.75f, 1f, 1f);
            Diamond(rack, "Borda", 352f, GoldDark);
            Diamond(rack, "Fundo", 336f, new Color(0.07f, 0.05f, 0.035f, 0.97f));
            Diamond(rack, "Fio", 318f, new Color(0.78f, 0.58f, 0.24f, 0.55f));
            Diamond(rack, "Miolo", 312f, new Color(0.10f, 0.07f, 0.05f, 0.97f));

            var font = letters[0].GetComponent<TMP_Text>().font;
            var ball = NewImage("Bola8", emb, circle, new Color(0.04f, 0.04f, 0.05f, 1f));
            Centered(ball.rectTransform, new Vector2(0f, 217f), new Vector2(112f, 112f));
            var disc = NewImage("Disco", ball.transform, circle, Cream);
            Centered(disc.rectTransform, Vector2.zero, new Vector2(52f, 52f));
            var eight = NewText("Numero", disc.transform, "8", font, 40f, new Color(0.08f, 0.06f, 0.05f, 1f), TextAlignmentOptions.Center);
            eight.fontStyle = FontStyles.Bold;
            eight.rectTransform.anchorMin = Vector2.zero; eight.rectTransform.anchorMax = Vector2.one;
            eight.rectTransform.offsetMin = eight.rectTransform.offsetMax = Vector2.zero;
            var shine = NewImage("Brilho", ball.transform, circle, new Color(1f, 1f, 1f, 0.30f));
            Centered(shine.rectTransform, new Vector2(-24f, 27f), new Vector2(26f, 18f));
            shine.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 35f);

            // poses da logo (centralizada no menu principal; compacta à esquerda nos submenus)
            var ctl = logo.GetComponent<LogoController>();
            var so = new SerializedObject(ctl);
            so.FindProperty("heroPosition").vector2Value = new Vector2((1920f - rootW) * 0.5f, -70f);
            so.FindProperty("heroScale").floatValue = 1f;
            so.FindProperty("compactPosition").vector2Value = new Vector2(90f, -36f);
            so.FindProperty("compactScale").floatValue = 0.5f;
            so.ApplyModifiedPropertiesWithoutUndo();
            logo.anchoredPosition = new Vector2((1920f - rootW) * 0.5f, -70f);
        }

        static void Diamond(RectTransform parent, string name, float side, Color color)
        {
            var img = NewImage(name, parent, null, color);
            Centered(img.rectTransform, Vector2.zero, new Vector2(side, side));
            img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        static void PlaceRow(List<RectTransform> letters, int first, int count, float[] widths, float size, float kern,
            float rootW, float y, float[] dy)
        {
            float total = kern * (count - 1);
            for (int i = 0; i < count; i++) total += widths[i];
            float x = (rootW - total) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                var r = letters[first + i];
                r.anchorMin = r.anchorMax = Vector2.zero;
                r.pivot = new Vector2(0.5f, 0.5f);
                r.sizeDelta = new Vector2(widths[i] + 20f, size * 1.3f);
                r.anchoredPosition = new Vector2(x + widths[i] * 0.5f, y + (dy != null ? dy[i] : 0f));
                x += widths[i] + kern;
            }
        }

        // ------------------------------------------------------------------ menu principal

        static void SetLabel(RectTransform button, string text, float size, float leftPad)
        {
            var visual = button.Find("Visual");
            foreach (var tmp in visual.GetComponentsInChildren<TMP_Text>(true))
            {
                tmp.text = text;
                tmp.fontSize = size;
            }
            foreach (var n in new[] { "Texto", "3D_Texto", "3D_Brilho" })
            {
                var r = visual.Find(n) as RectTransform;
                if (r == null) continue;
                r.offsetMin = new Vector2(leftPad, r.offsetMin.y);
                r.offsetMax = new Vector2(0f, r.offsetMax.y);
            }
        }

        static void SetHint(RectTransform button, string hint)
        {
            var ab = button.GetComponent<AnimatedButton>();
            var so = new SerializedObject(ab);
            so.FindProperty("hint").stringValue = hint;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void AddIcon(RectTransform button, Sprite icon, float size, float x)
        {
            var visual = (RectTransform)button.Find("Visual");
            Remove(visual, "IconeSombra");
            Remove(visual, "Icone");
            var sh = NewImage("IconeSombra", visual, icon, new Color(0f, 0f, 0f, 0.55f));
            sh.preserveAspect = true;
            sh.rectTransform.anchorMin = sh.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            sh.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            sh.rectTransform.sizeDelta = new Vector2(size, size);
            sh.rectTransform.anchoredPosition = new Vector2(x + 3f, -4f);
            var ic = NewImage("Icone", visual, icon, Cream);
            ic.preserveAspect = true;
            ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            ic.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            ic.rectTransform.sizeDelta = new Vector2(size, size);
            ic.rectTransform.anchoredPosition = new Vector2(x, 0f);
        }

        static void BuildMain(RectTransform canvas, Sprite[] icons)
        {
            var main = (RectTransform)canvas.Find("Tela_Principal");
            TopLeft(main, new Vector2((1920f - 760f) * 0.5f, -560f), new Vector2(760f, 480f));

            Remove(main, "Btn_QuemSomos");
            Remove(main, "Btn_Historia");

            var jogar = (RectTransform)main.Find("Btn_Jogar");
            var modos = (RectTransform)main.Find("Btn_Modos");
            var config = (RectTransform)main.Find("Btn_Config");

            var quem = (RectTransform)Object.Instantiate(modos.gameObject, main).transform;
            quem.name = "Btn_QuemSomos";
            var hist = (RectTransform)Object.Instantiate(modos.gameObject, main).transform;
            hist.name = "Btn_Historia";

            // JOGAR em destaque, depois os dois botões secundários empilhados
            TopLeft(jogar, new Vector2(70f, 0f), new Vector2(620f, 112f));
            TopLeft(quem, new Vector2(100f, -120f), new Vector2(560f, 90f));
            TopLeft(hist, new Vector2(100f, -218f), new Vector2(560f, 90f));
            jogar.SetSiblingIndex(0); quem.SetSiblingIndex(1); hist.SetSiblingIndex(2);

            SetLabel(jogar, "JOGAR", 52f, 90f);
            SetLabel(quem, "QUEM SOMOS", 38f, 84f);
            SetLabel(hist, "HISTÓRIA DO JOGO", 38f, 84f);
            AddIcon(jogar, icons[0], 54f, 74f);
            AddIcon(quem, icons[1], 46f, 70f);
            AddIcon(hist, icons[2], 46f, 70f);
            SetHint(quem, "Conheça o salão onde a mira é torta e o estilo não.");
            SetHint(hist, "Como o taco entortou: a história por trás do jogo.");

            // Modos de jogo e Configurações continuam acessíveis, em botões pequenos no canto
            TopLeft(modos, new Vector2(730f, -416f), new Vector2(250f, 64f));
            TopLeft(config, new Vector2(1000f, -416f), new Vector2(250f, 64f));
            modos.SetSiblingIndex(3); config.SetSiblingIndex(4);
            SetLabel(modos, "MODOS", 26f, 0f);
            SetLabel(config, "AJUSTES", 26f, 0f);

            var dica = (RectTransform)main.Find("Dica");
            TopLeft(dica, new Vector2(20f, -330f), new Vector2(720f, 80f));
            var dicaText = dica.GetComponent<TMP_Text>();
            if (dicaText != null) dicaText.alignment = TextAlignmentOptions.Top;

            // escalonamento de entrada: de baixo para cima, sem deslocar para a esquerda
            var stagger = main.GetComponent<ScreenStagger>();
            var so = new SerializedObject(stagger);
            var items = so.FindProperty("items");
            var list = new[] { jogar, quem, hist, modos, config };
            items.arraySize = list.Length;
            for (int i = 0; i < list.Length; i++) items.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
            so.FindProperty("offset").vector2Value = new Vector2(0f, -70f);
            so.ApplyModifiedPropertiesWithoutUndo();

            var uis = new SerializedObject(main.GetComponent<UIScreen>());
            uis.FindProperty("hiddenOffset").vector2Value = new Vector2(0f, -30f);
            uis.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ telas Quem somos / História

        static RectTransform MakeInfoScreen(RectTransform canvas, RectTransform modes, string name, string title, string body,
            TMP_FontAsset bodyFont, out Button backButton)
        {
            Remove(canvas, name);
            var clone = (RectTransform)Object.Instantiate(modes.gameObject, canvas).transform;
            clone.name = name;
            clone.SetSiblingIndex(modes.GetSiblingIndex() + 1);

            var kill = new List<GameObject>();
            foreach (Transform c in clone) if (c.name.StartsWith("Cartao_")) kill.Add(c.gameObject);
            foreach (var g in kill) Object.DestroyImmediate(g);

            clone.sizeDelta = new Vector2(1000f, 600f);
            var tt = clone.Find("Titulo").GetComponent<TMP_Text>();
            tt.text = title;

            var text = NewText("Texto", clone, body, bodyFont, 31f, new Color(0.93f, 0.88f, 0.76f, 1f), TextAlignmentOptions.TopLeft);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.lineSpacing = 8f;
            TopLeft(text.rectTransform, new Vector2(70f, -170f), new Vector2(860f, 300f));

            var back = (RectTransform)clone.Find("Btn_Voltar");
            TopLeft(back, new Vector2(70f, -490f), new Vector2(270f, 80f));
            backButton = back.GetComponent<Button>();

            var stagger = clone.GetComponent<ScreenStagger>();
            var so = new SerializedObject(stagger);
            var items = so.FindProperty("items");
            var list = new[] { (RectTransform)clone.Find("Titulo"), text.rectTransform, back };
            items.arraySize = list.Length;
            for (int i = 0; i < list.Length; i++) items.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            var uis = new SerializedObject(clone.GetComponent<UIScreen>());
            var fs = uis.FindProperty("firstSelected");
            if (fs != null) fs.objectReferenceValue = null;
            uis.ApplyModifiedPropertiesWithoutUndo();
            return clone;
        }

        static void BuildInfoScreens(RectTransform canvas)
        {
            var modes = (RectTransform)canvas.Find("Tela_Modos");
            var main = (RectTransform)canvas.Find("Tela_Principal");
            var bodyFont = canvas.Find("Rodape").GetComponent<TMP_Text>().font;

            Button backA, backH;
            var about = MakeInfoScreen(canvas, modes, "Tela_QuemSomos", "QUEM SOMOS",
                "Taco Torto é um jogo de sinuca em 3D com jeito de bar de esquina: mesa de feltro verde, bolas coloridas e uma mira que nunca colabora.\n\n" +
                "Aqui a resenha vale tanto quanto a vitória. Chame um amigo, enfrente o computador e prepare-se para errar com estilo.",
                bodyFont, out backA);
            var history = MakeInfoScreen(canvas, modes, "Tela_Historia", "HISTÓRIA DO JOGO",
                "Numa noite qualquer, no salão mais animado da cidade, um taco entortou. Ninguém soube explicar como.\n\n" +
                "Desde então, quem pega nele acerta onde não esperava. O salão está aberto, a mesa está armada e o Zé do Taco espera para te desafiar. " +
                "Prepare a mira: ela vai torcer mesmo.",
                bodyFont, out backH);

            var sys = GameObject.Find("Sistema");
            var so = new SerializedObject(sys.GetComponent<MainMenuController>());
            so.FindProperty("aboutScreen").objectReferenceValue = about.GetComponent<UIScreen>();
            so.FindProperty("historyScreen").objectReferenceValue = history.GetComponent<UIScreen>();
            so.FindProperty("aboutButton").objectReferenceValue = main.Find("Btn_QuemSomos").GetComponent<Button>();
            so.FindProperty("historyButton").objectReferenceValue = main.Find("Btn_Historia").GetComponent<Button>();

            var back = so.FindProperty("backButtons");
            for (int i = back.arraySize - 1; i >= 0; i--)
                if (back.GetArrayElementAtIndex(i).objectReferenceValue == null) back.DeleteArrayElementAtIndex(i);
            var extra = new[] { backA, backH };
            foreach (var b in extra)
            {
                int n = back.arraySize;
                back.arraySize = n + 1;
                back.GetArrayElementAtIndex(n).objectReferenceValue = b;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
