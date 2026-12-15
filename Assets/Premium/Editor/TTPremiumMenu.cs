#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using TacoTorto.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TacoTorto.EditorTools
{
    /// <summary>
    /// Reveste o menu principal: traz o mesmo salão da partida para o fundo e troca a roupa da interface.
    /// Botões, telas, navegação e referências dos scripts continuam os mesmos.
    /// </summary>
    public static class TTPremiumMenu
    {
        const string Menu = "Assets/Scenes/MainMenu.unity", Game = "Assets/Scenes/Game.unity";
        static readonly string[] Keep = { "Visual", "Brilho", "Fundo", "Moldura", "Texto", "Icone" };
        static Transform canvas;

        public static string Build()
        {
            var sc = EditorSceneManager.OpenScene(Menu);
            string a = World(sc);
            canvas = sc.GetRootGameObjects().First(g => g.name == "Canvas").transform;
            Buttons(); Panels(); Widgets(); Recolor(); Logo(); Texts();
            EditorSceneManager.MarkSceneDirty(sc);
            EditorSceneManager.SaveScene(sc);
            return a;
        }

        // ------------------------------------------------------------ cenário
        static string World(Scene menu)
        {
            var root = menu.GetRootGameObjects().First(g => g.name == "Salao").transform;
            var old = root.Find("Clube"); if (old != null) Object.DestroyImmediate(old.gameObject);
            var holder = new GameObject("Clube"); holder.transform.SetParent(root, false);

            var game = EditorSceneManager.OpenScene(Game, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(game);
            var skyA = RenderSettings.ambientSkyColor; var eqA = RenderSettings.ambientEquatorColor; var grA = RenderSettings.ambientGroundColor;
            var mode = RenderSettings.ambientMode; var inten = RenderSettings.ambientIntensity; var fog = RenderSettings.fog; var fc = RenderSettings.fogColor;
            var fd = RenderSettings.fogDensity; var fm = RenderSettings.fogMode; var fs = RenderSettings.fogStartDistance; var fe = RenderSettings.fogEndDistance;
            var rm = RenderSettings.defaultReflectionMode; var rt = RenderSettings.customReflectionTexture; var ri = RenderSettings.reflectionIntensity;

            var src = game.GetRootGameObjects().First(g => g.name == "Salao").transform;
            string done = "";
            foreach (Transform c in src)
            {
                if (!c.gameObject.activeSelf) continue;
                string n = c.name;
                if (n != "Sala" && n != "Clube_Premium" && n != "Luzes" && n.IndexOf("Jukebox") < 0) { done += " (-" + n + ")"; continue; }
                var copy = Object.Instantiate(c.gameObject);
                SceneManager.MoveGameObjectToScene(copy, menu);
                copy.name = n; copy.transform.SetParent(holder.transform, true);
                copy.transform.SetPositionAndRotation(c.position, c.rotation);
                done += " +" + n;
            }
            foreach (var r in game.GetRootGameObjects().Where(g => g.name.Contains("Jukebox") && g.activeSelf))
            {
                var copy = Object.Instantiate(r); SceneManager.MoveGameObjectToScene(copy, menu);
                copy.name = r.name; copy.transform.SetParent(holder.transform, true); done += " +" + r.name;
            }
            // só cenário: sem colisão, sem som e sem lógica (a convidada mantém a animação)
            foreach (var m in holder.GetComponentsInChildren<MonoBehaviour>(true))
                if (m != null && !(m is TacoTorto.Game.ClubGuest) && !(m is UnityEngine.Rendering.Universal.UniversalAdditionalLightData)) Object.DestroyImmediate(m);
            foreach (var x in holder.GetComponentsInChildren<AudioSource>(true)) Object.DestroyImmediate(x);
            foreach (var x in holder.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(x);
            foreach (var x in holder.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(x);

            // luz das luminárias igual à da partida
            var lg = src.Find("Luminarias").GetComponentsInChildren<Light>(); var lm = root.Find("Luminarias").GetComponentsInChildren<Light>();
            for (int i = 0; i < lm.Length && i < lg.Length; i++) EditorUtility.CopySerialized(lg[i], lm[i]);

            SceneManager.SetActiveScene(menu);
            RenderSettings.ambientMode = mode; RenderSettings.ambientSkyColor = skyA; RenderSettings.ambientEquatorColor = eqA; RenderSettings.ambientGroundColor = grA; RenderSettings.ambientIntensity = inten;
            RenderSettings.fog = fog; RenderSettings.fogColor = fc; RenderSettings.fogDensity = fd; RenderSettings.fogMode = fm; RenderSettings.fogStartDistance = fs; RenderSettings.fogEndDistance = fe;
            RenderSettings.defaultReflectionMode = rm; RenderSettings.customReflectionTexture = rt; RenderSettings.reflectionIntensity = ri;
            EditorSceneManager.CloseScene(game, true);

            foreach (var n in new[] { "Sala", "Decoracao", "Luzes" }) { var t = root.Find(n); if (t != null) t.gameObject.SetActive(false); }
            foreach (Transform t in root.Find("Tacos")) if (t.name != "Taco_Mira") t.gameObject.SetActive(false);
            // a ardósia ficava no mesmo plano do feltro e os dois piscavam
            var slate = root.Find("Mesa/Ardosia"); if (slate != null) { var p = slate.localPosition; p.y = 0.772f; slate.localPosition = p; }

            var vol = menu.GetRootGameObjects().First(g => g.name == "Global Volume").GetComponent<UnityEngine.Rendering.Volume>();
            vol.sharedProfile = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>("Assets/Settings/GameVolumeProfile.asset");
            var rig = new SerializedObject(menu.GetRootGameObjects().First(g => g.name == "Main Camera").GetComponent<TacoTorto.Menu.MenuCameraRig>());
            Pose(rig, "mainPose", new Vector3(-3.55f, 1.62f, -2.15f), new Vector3(0.15f, 1.12f, 0.95f), 50f);
            Pose(rig, "subPose", new Vector3(-3.35f, 1.75f, -2.35f), new Vector3(-0.2f, 1.10f, 0.6f), 47f);
            rig.FindProperty("swayAmount").floatValue = 0.06f;
            rig.ApplyModifiedPropertiesWithoutUndo();
            return done;
        }

        static void Pose(SerializedObject o, string n, Vector3 p, Vector3 l, float f)
        {
            var s = o.FindProperty(n);
            s.FindPropertyRelative("position").vector3Value = p; s.FindPropertyRelative("lookAt").vector3Value = l; s.FindPropertyRelative("fov").floatValue = f;
        }

        // ------------------------------------------------------------ botões
        static void Buttons()
        {
            foreach (var ab in canvas.GetComponentsInChildren<AnimatedButton>(true))
            {
                var so = new SerializedObject(ab);
                so.FindProperty("frameNormal").colorValue = PremiumUI.Brass; so.FindProperty("frameHover").colorValue = new Color(1f, 0.91f, 0.70f);
                so.FindProperty("labelNormal").colorValue = PremiumUI.Cream; so.FindProperty("labelHover").colorValue = new Color(1f, 0.97f, 0.88f);
                so.FindProperty("tiltDegrees").floatValue = 0f; so.FindProperty("hoverScale").floatValue = 1.015f; so.FindProperty("hoverShift").floatValue = 8f; so.FindProperty("pressScale").floatValue = 0.985f;
                so.ApplyModifiedPropertiesWithoutUndo();

                var v = ab.transform.Find("Visual");
                var seta = ab.transform.Find("Seta");
                if (v == null && seta != null)
                {   // setas dos seletores: só o desenho da seta aparece; a área de clique fica invisível
                    ab.GetComponent<Image>().color = Color.clear;
                    so.FindProperty("frame").objectReferenceValue = seta.GetComponent<Image>(); so.ApplyModifiedPropertiesWithoutUndo();
                    seta.GetComponent<Image>().color = PremiumUI.Brass;
                }
                if (v == null) continue;
                bool card = ab.name.StartsWith("Cartao");
                if (!card) foreach (var t in v.Cast<Transform>().ToArray()) if (!Keep.Contains(t.name)) Object.DestroyImmediate(t.gameObject);
                // letras paradas: a versão elegante não "respira"
                var lb = v.GetComponent<LetterBreathing>(); if (lb == null) lb = v.gameObject.AddComponent<LetterBreathing>();
                var ls = new SerializedObject(lb);
                foreach (var f in new[] { "scaleAmount", "liftAmount", "driftAmount" }) ls.FindProperty(f).floatValue = 0f;
                ls.ApplyModifiedPropertiesWithoutUndo(); lb.enabled = false;

                var fundo = Img(v, "Fundo", "wood", card ? PremiumUI.Wood : PremiumUI.WoodButton, false);
                Img(v, "Moldura", card ? "frame" : "frame_thin", PremiumUI.Brass, true);
                var glow = Img(v, "Brilho", "sheen", new Color(0.62f, 0.43f, 0.20f, 0f), false);
                if (glow != null && fundo != null)
                {
                    Fit(glow.rectTransform); glow.transform.SetSiblingIndex(fundo.transform.GetSiblingIndex() + 1);
                    var sh = PremiumUI.Layer((RectTransform)v, "Sombra", "shadow", new Color(0, 0, 0, 0.6f), 26f); sh.transform.SetAsFirstSibling();
                }
                Img(v, "Icone", null, PremiumUI.BrassLight, false);
                var tx = v.Find("Texto"); if (tx != null) { var t = tx.GetComponent<TMP_Text>(); t.characterSpacing = 8f; t.fontSize = Mathf.Min(t.fontSize, ab.name == "Btn_Jogar" ? 36f : 26f); t.color = PremiumUI.Cream; }
            }
            // coluna principal alinhada pela esquerda
            Place("Tela_Principal/Btn_Jogar", 0, 0, 520, 84); Place("Tela_Principal/Btn_QuemSomos", 0, -104, 520, 68); Place("Tela_Principal/Btn_Historia", 0, -188, 520, 68);
            Place("Tela_Principal/Btn_Modos", 0, -272, 252, 60); Place("Tela_Principal/Btn_Config", 268, -272, 252, 60);
            var scr = (RectTransform)canvas.Find("Tela_Principal"); scr.anchoredPosition = new Vector2(120, -470);
            var d = (RectTransform)canvas.Find("Tela_Principal/Dica"); if (d != null) { d.anchorMin = d.anchorMax = d.pivot = new Vector2(0, 1); d.anchoredPosition = new Vector2(2, -356); d.sizeDelta = new Vector2(620, 60); }
        }

        static void Place(string path, float x, float y, float w, float h)
        {
            var rt = (RectTransform)canvas.Find(path); if (rt == null) { Debug.LogWarning("sem " + path); return; }
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1); rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
            var v = (RectTransform)rt.Find("Visual"); v.anchorMin = v.anchorMax = v.pivot = new Vector2(0.5f, 0.5f); v.anchoredPosition = Vector2.zero; v.sizeDelta = new Vector2(w, h);
            foreach (var n in new[] { "Fundo", "Moldura", "Brilho" }) Fit((RectTransform)v.Find(n));
            var ic = (RectTransform)v.Find("Icone"); if (ic != null) { ic.anchorMin = ic.anchorMax = new Vector2(0, 0.5f); ic.pivot = new Vector2(0.5f, 0.5f); ic.anchoredPosition = new Vector2(52, 0); ic.sizeDelta = new Vector2(32, 32); }
            var tx = (RectTransform)v.Find("Texto"); tx.anchorMin = Vector2.zero; tx.anchorMax = Vector2.one; tx.offsetMin = new Vector2(ic != null ? 92 : 0, 0); tx.offsetMax = Vector2.zero;
            tx.GetComponent<TMP_Text>().alignment = ic != null ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
        }

        // ------------------------------------------------------------ painéis e controles
        static void Panels()
        {
            foreach (Transform s in canvas)
            {
                var p = s.Find("Painel"); if (p == null) continue;
                Img(s, "Painel", "wood", PremiumUI.Wood, false);
                var b = p.Find("BordaNeon"); if (b != null) b.name = "Filete";
                Img(p, "Filete", "frame", PremiumUI.Brass, true); Fit((RectTransform)p.Find("Filete"));
                var os = s.Find("Sombra_Painel"); if (os != null) Object.DestroyImmediate(os.gameObject);
                var sh = PremiumUI.Layer((RectTransform)p, "Sombra_Painel", "shadow", new Color(0, 0, 0, 0.8f), 48f).rectTransform;
                sh.SetParent(s, true); sh.SetAsFirstSibling();
                Img(s, "Fio", "rule", PremiumUI.Brass, false);
                var fio = s.Find("Fio") as RectTransform; if (fio != null) fio.sizeDelta = new Vector2(fio.sizeDelta.x, 14);
                var t = s.Find("Titulo"); if (t != null) { var tm = t.GetComponent<TMP_Text>(); Title(tm, 42f, 5f); ((RectTransform)t).anchoredPosition = new Vector2(((RectTransform)t).anchoredPosition.x, -26f); }
                if (fio != null) fio.anchoredPosition = new Vector2(fio.anchoredPosition.x, -108f);
            }
            var shade = canvas.Find("SombraEsquerda"); if (shade != null) Img(canvas, "SombraEsquerda", "fade_left", new Color(0.025f, 0.018f, 0.014f, 0.93f), false);
            var toast = canvas.Find("Aviso"); if (toast != null) { Img(toast, "Fundo", "wood", PremiumUI.Wood, false); Img(toast, "Borda", "frame_thin", PremiumUI.Brass, true); }
        }

        static void Widgets()
        {
            foreach (var s in canvas.GetComponentsInChildren<Slider>(true))
            {
                var bg = s.transform.Find("Fundo").GetComponent<Image>(); bg.sprite = null; bg.color = new Color(0.03f, 0.022f, 0.018f, 0.95f); bg.rectTransform.sizeDelta = new Vector2(bg.rectTransform.sizeDelta.x, 10f - (bg.rectTransform.anchorMax.y - bg.rectTransform.anchorMin.y) * ((RectTransform)s.transform).rect.height);
                var f = s.fillRect.GetComponent<Image>(); f.sprite = null; f.color = PremiumUI.Brass;
                var area = (RectTransform)s.fillRect.parent; area.sizeDelta = new Vector2(area.sizeDelta.x, 6f - (area.anchorMax.y - area.anchorMin.y) * ((RectTransform)s.transform).rect.height);
                var h = s.handleRect.GetComponent<Image>(); h.sprite = PremiumUI.Sprite("ball"); h.color = PremiumUI.BrassLight; h.preserveAspect = true;
                h.rectTransform.sizeDelta = new Vector2(34, h.rectTransform.sizeDelta.y);
            }
            foreach (var im in canvas.GetComponentsInChildren<Image>(true))
            {
                if (im.name == "Fundo" && (im.transform.parent.name == "Seletor" || im.transform.parent.name.StartsWith("Seletor_")))
                { im.sprite = null; im.color = new Color(0.04f, 0.03f, 0.024f, 0.82f); var fr = im.transform.Find("Filete"); if (fr == null) PremiumUI.Layer(im.rectTransform, "Filete", "frame_thin", new Color(0.80f, 0.65f, 0.39f, 0.55f)); }
                if (im.name == "Selo") { im.sprite = null; }
                if (im.name == "Bola") { im.sprite = PremiumUI.Sprite("ball"); }
                if (im.name.StartsWith("Sep_")) im.color = new Color(0.80f, 0.65f, 0.39f, 0.18f);
            }
        }

        static void Recolor()
        {
            foreach (var g in canvas.GetComponentsInChildren<Graphic>(true))
            {
                var c = g.color; float h, s, v; Color.RGBToHSV(c, out h, out s, out v);
                bool cold = h > 0.42f && h < 0.97f && s > 0.03f && v > 0.35f;   // ciano, azul, roxo e magenta
                if (!cold) continue;
                var n = g is TMP_Text ? (s > 0.5f ? PremiumUI.BrassLight : PremiumUI.Cream) : PremiumUI.Brass; n.a = c.a; g.color = n;
            }
            foreach (var t in canvas.GetComponentsInChildren<TMP_Text>(true)) if (t.name == "Texto" && t.color.maxColorComponent > 0.99f && t.transform.parent.name == "Visual") t.color = PremiumUI.Cream;
        }

        // ------------------------------------------------------------ logotipo
        static void Logo()
        {
            var logo = (RectTransform)canvas.Find("Logo"); var lc = logo.GetComponent<TacoTorto.Menu.LogoController>(); var so = new SerializedObject(lc);
            var emb = logo.Find("Emblema"); if (emb != null) emb.gameObject.SetActive(false);
            foreach (var n in new[] { "Friso_Logo", "Assinatura" }) { var o = logo.Find(n); if (o != null) Object.DestroyImmediate(o.gameObject); }
            logo.anchorMin = logo.anchorMax = logo.pivot = new Vector2(0, 1); logo.sizeDelta = new Vector2(860, 320); logo.localScale = Vector3.one;

            var arr = so.FindProperty("letters"); float x = 0f; const float size = 118f;
            for (int i = 0; i < arr.arraySize; i++)
            {
                var rt = (RectTransform)arr.GetArrayElementAtIndex(i).objectReferenceValue;
                foreach (var c in rt.Cast<Transform>().ToArray()) Object.DestroyImmediate(c.gameObject);
                var t = rt.GetComponent<TextMeshProUGUI>();
                Title(t, size, 0f); t.alignment = TextAlignmentOptions.Center; t.textWrappingMode = TextWrappingModes.NoWrap; t.raycastTarget = false;
                if (i == 4) x += 46f;
                float w = t.GetPreferredValues(t.text).x;
                rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = new Vector2(w + 20f, 180f); rt.localScale = Vector3.one;
                rt.anchoredPosition = new Vector2(x + w * 0.5f, -120f);
                // a única letra fora do prumo é o último "T": o "torto" do nome
                rt.localRotation = Quaternion.Euler(0, 0, i == arr.arraySize - 2 ? -9f : 0f);
                x += w + 5f;
            }
            logo.sizeDelta = new Vector2(x, 320);
            var rule = PremiumUI.Rule(logo, new Vector2(0, 1), new Vector2(x * 0.5f, -196), x); rule.name = "Friso_Logo";
            var go = new GameObject("Assinatura", typeof(RectTransform)); go.transform.SetParent(logo, false);
            var ar = (RectTransform)go.transform; ar.anchorMin = ar.anchorMax = new Vector2(0, 1); ar.pivot = new Vector2(0.5f, 0.5f); ar.anchoredPosition = new Vector2(x * 0.5f, -228); ar.sizeDelta = new Vector2(x, 34);
            var at = go.AddComponent<TextMeshProUGUI>(); at.font = PremiumUI.Title; at.text = "CLUBE DE SINUCA"; at.fontSize = 23; at.characterSpacing = 34; at.alignment = TextAlignmentOptions.Center; at.color = PremiumUI.Muted; at.raycastTarget = false;

            so.FindProperty("heroPosition").vector2Value = new Vector2(120, -120); so.FindProperty("heroScale").floatValue = 1f;
            so.FindProperty("compactPosition").vector2Value = new Vector2(120, -44); so.FindProperty("compactScale").floatValue = 0.66f;
            so.FindProperty("idleWobbleDegrees").floatValue = 0f; so.FindProperty("idleBobPixels").floatValue = 0f;
            so.ApplyModifiedPropertiesWithoutUndo();
            logo.anchoredPosition = new Vector2(120, -120);
        }

        static void Texts()
        {
            var q = canvas.Find("Tela_QuemSomos/Texto"); if (q != null) q.GetComponent<TMP_Text>().text = "Taco Torto é um jogo de sinuca em 3D ambientado em um clube reservado: madeira escura, pano azul, boa música e uma mira que nunca colabora.\n\nAqui a resenha vale tanto quanto a vitória. Chame um amigo, enfrente o computador e prepare-se para errar com estilo.";
            foreach (var n in new[] { "Tela_QuemSomos/Texto", "Tela_Historia/Texto" }) { var t = canvas.Find(n); if (t != null) { var m = t.GetComponent<TMP_Text>(); m.color = PremiumUI.Cream; m.fontSize = 28; m.lineSpacing = 8; } }
            var tela = canvas.Find("Tela_QuemSomos"); var oc = tela.Find("Creditos"); if (oc != null) Object.DestroyImmediate(oc.gameObject);
            var go = new GameObject("Creditos", typeof(RectTransform)); go.transform.SetParent(tela, false); var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1); rt.anchoredPosition = new Vector2(372, -486); rt.sizeDelta = new Vector2(570, 88);
            var c = go.AddComponent<TextMeshProUGUI>(); c.font = canvas.Find("Tela_QuemSomos/Texto").GetComponent<TMP_Text>().font; c.fontSize = 17; c.color = PremiumUI.Muted; c.alignment = TextAlignmentOptions.BottomRight; c.raycastTarget = false;
            c.text = "Taça: “Wine Glass”, de Poly by Google (CC-BY 3.0, poly.pizza/m/54fyUYY4Hlm), adaptada.\nMóveis e texturas: Poly Haven (CC0). Convidada: Microsoft Rocketbox (MIT).\nFontes: Cinzel, DM Serif Display e Barlow (OFL).";
            var r = canvas.Find("Rodape"); if (r != null) { var m = r.GetComponent<TMP_Text>(); m.color = PremiumUI.Muted; m.alpha = 0.6f; m.fontSize = 18; ((RectTransform)r).anchoredPosition = new Vector2(122, 30); }
            var d = canvas.Find("Tela_Principal/Dica"); if (d != null) { var m = d.GetComponent<TMP_Text>(); m.font = TTFontTool.BodyItalic; m.color = PremiumUI.Muted; m.fontSize = 24; m.alignment = TextAlignmentOptions.TopLeft; }
        }

        // ------------------------------------------------------------ utilidades
        static void Title(TMP_Text t, float size, float spacing)
        {
            t.font = PremiumUI.Title; t.fontSharedMaterial = PremiumUI.Title.material; t.fontSize = size; t.enableAutoSizing = false; t.fontStyle = FontStyles.Normal;
            PremiumUI.StyleTitle(t, spacing);
        }

        static void Fit(RectTransform r)
        {
            if (r == null) return; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; r.localScale = Vector3.one;
        }

        static Image Img(Transform parent, string name, string sprite, Color c, bool sliced)
        {
            var t = parent.Find(name); if (t == null) return null; var im = t.GetComponent<Image>(); if (im == null) return null;
            if (sprite != null) { im.sprite = PremiumUI.Sprite(sprite); im.type = sliced ? Image.Type.Sliced : Image.Type.Simple; im.preserveAspect = false; im.pixelsPerUnitMultiplier = 1f; }
            im.color = c; return im;
        }
    }
}
#endif
