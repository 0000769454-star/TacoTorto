#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TacoTorto.UI;

namespace TacoTorto.EditorTools
{
    /// <summary>
    /// Aplica a identidade visual 3D (inspirada na logo nova: TACO prateado, TORTO dourado,
    /// madeira escura, feltro verde) SOMENTE na logo e nos botões do menu principal.
    /// Não toca na sinuca de fundo, câmera, iluminação, textos nem na lógica dos botões.
    /// É idempotente: pode rodar de novo e ele refaz apenas as camadas "3D_*".
    /// </summary>
    public static class TTMenu3DStyle
    {
        const string MatDir = "Assets/Materials/UI3D";
        const string GlossPath = "Assets/Textures/UI/ui_gloss.png";

        // ---------- paleta (tirada da logo) ----------
        static readonly Color Ink = new Color(0.07f, 0.035f, 0.02f, 1f);
        static readonly Color Felt = new Color(0.045f, 0.40f, 0.21f, 1f);
        static readonly Color GoldRing = new Color(0.93f, 0.70f, 0.24f, 1f);
        static readonly Color GoldRingHover = new Color(1f, 0.90f, 0.50f, 1f);

        static Material mBase, mExt, mRim, mFace, mShine;
        static Sprite sFill, sRing, sGlow, sGloss;

        [MenuItem("TacoTorto/Menu/Aplicar estilo 3D (somente logo e botoes)")]
        public static void Apply()
        {
            var scene = SceneManager.GetActiveScene();
            var canvasGo = GameObject.Find("Canvas");
            if (canvasGo == null || canvasGo.transform.Find("Logo") == null)
            {
                Debug.LogError("[TTMenu3DStyle] Abra a cena MainMenu antes de aplicar o estilo.");
                return;
            }

            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/TT_Display SDF.asset");
            sFill = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Textures/UI/ui_button_fill.png");
            sRing = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Textures/UI/ui_button_ring.png");
            sGlow = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Textures/UI/ui_glow.png");
            sGloss = EnsureGloss();
            BuildMaterials(font);

            StyleLogo(canvasGo.transform.Find("Logo"));

            int buttons = 0;
            foreach (var ab in Object.FindObjectsByType<AnimatedButton>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (StyleButton(ab)) buttons++;

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[TTMenu3DStyle] Estilo 3D aplicado: logo + " + buttons + " botões.");
        }

        // =================================================================== materiais

        static void BuildMaterials(TMP_FontAsset font)
        {
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Materials", "UI3D");
            // base: contorno escuro grosso + sombra projetada macia
            mBase = MakeMat(font, "M3D_Base", 0f, Ink, 0.30f, new Color(0f, 0f, 0f, 0.6f), 0.7f, -0.9f, 0.45f, 0.3f);
            // camadas de extrusão (cor vem do vertex color)
            mExt = MakeMat(font, "M3D_Extrusao", 0.16f, Ink, 0f, new Color(0, 0, 0, 0), 0, 0, 0, 0);
            // aro dourado fino
            mRim = MakeMat(font, "M3D_Aro", 0.27f, Ink, 0f, new Color(0, 0, 0, 0), 0, 0, 0, 0);
            // face com borda escura definida
            mFace = MakeMat(font, "M3D_Face", 0f, new Color(0.10f, 0.045f, 0.02f, 1f), 0.21f, new Color(0, 0, 0, 0), 0, 0, 0, 0);
            // brilho (sem borda)
            mShine = MakeMat(font, "M3D_Brilho", 0f, Ink, 0f, new Color(0, 0, 0, 0), 0, 0, 0, 0);
        }

        static Material MakeMat(TMP_FontAsset font, string name, float dilate, Color outline, float outlineW,
            Color shadow, float sx, float sy, float soft, float sdil)
        {
            string path = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(font.material);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = font.material.shader;
            m.CopyPropertiesFromMaterial(font.material);
            m.shaderKeywords = new string[0];
            m.SetTexture("_MainTex", font.atlasTexture);
            m.SetColor("_FaceColor", Color.white);
            m.SetFloat("_FaceDilate", dilate);
            m.SetFloat("_OutlineWidth", outlineW);
            if (outlineW > 0f)
            {
                m.EnableKeyword("OUTLINE_ON");
                m.SetColor("_OutlineColor", outline);
                m.SetFloat("_OutlineSoftness", 0f);
            }
            if (shadow.a > 0f)
            {
                m.EnableKeyword("UNDERLAY_ON");
                m.SetColor("_UnderlayColor", shadow);
                m.SetFloat("_UnderlayOffsetX", sx);
                m.SetFloat("_UnderlayOffsetY", sy);
                m.SetFloat("_UnderlaySoftness", soft);
                m.SetFloat("_UnderlayDilate", sdil);
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        // =================================================================== logo

        static void StyleLogo(Transform logo)
        {
            int idx = 0;
            foreach (Transform c in logo)
            {
                var t = c.GetComponent<TMP_Text>();
                if (t == null || !c.name.StartsWith("L_")) continue;
                StyleLetter(t, idx < 4); // 4 primeiras = TACO, resto = TORTO
                idx++;
            }
        }

        static void StyleLetter(TMP_Text t, bool taco)
        {
            RemoveOld(t.transform);

            float s = t.fontSize / 175f;
            Vector2 face = new Vector2(-7f, 11f) * s; // a face "sobe" em relação à base => profundidade
            const int n = 5;

            Color deep = taco ? new Color(0.09f, 0.055f, 0.035f) : new Color(0.14f, 0.06f, 0.015f);
            Color lite = taco ? new Color(0.42f, 0.30f, 0.19f) : new Color(0.58f, 0.30f, 0.04f);
            Color rim = taco ? new Color(0.96f, 0.74f, 0.28f) : new Color(0.17f, 0.075f, 0.02f);

            // a própria letra vira a camada de trás (contorno escuro + sombra)
            t.fontSharedMaterial = mBase;
            t.enableVertexGradient = false;
            t.color = Ink;
            t.extraPadding = true;
            t.raycastTarget = false;

            for (int i = 1; i <= n; i++)
            {
                float f = i / (float)(n + 1);
                Layer(t.transform, t, "3D_Ext" + i, mExt, Color.Lerp(deep, lite, f), face * f, false, null);
            }

            Layer(t.transform, t, "3D_Aro", mRim, rim, face, false, null);

            VertexGradient g = taco
                ? new VertexGradient(new Color(1f, 1f, 1f), new Color(0.93f, 0.94f, 0.97f),
                                     new Color(0.50f, 0.54f, 0.63f), new Color(0.66f, 0.69f, 0.77f))
                : new VertexGradient(new Color(1f, 0.90f, 0.32f), new Color(1f, 0.80f, 0.20f),
                                     new Color(0.88f, 0.40f, 0.02f), new Color(0.95f, 0.55f, 0.07f));
            Layer(t.transform, t, "3D_Face", mFace, Color.white, face, false, g);

            var sh = new VertexGradient(new Color(1, 1, 1, 0.28f), new Color(1, 1, 1, 0.18f),
                                        new Color(1, 1, 1, 0f), new Color(1, 1, 1, 0f));
            Layer(t.transform, t, "3D_Brilho", mShine, Color.white, face + new Vector2(0f, 1.5f * s), false, sh);

            EditorUtility.SetDirty(t);
        }

        // =================================================================== botões

        static bool StyleButton(AnimatedButton ab)
        {
            if (ab.name.StartsWith("Cartao_")) return false; // cartões de modo ficam como estão

            var visual = ab.transform.Find("Visual") as RectTransform;
            if (visual == null) return false;
            var fundo = visual.Find("Fundo") as RectTransform;
            var moldura = visual.Find("Moldura") as RectTransform;
            var texto = visual.Find("Texto") as RectTransform;
            if (fundo == null || moldura == null || texto == null) return false;
            var label = texto.GetComponent<TMP_Text>();
            if (label == null || string.IsNullOrEmpty(label.text)) return false;

            RemoveOld(visual);

            float k = ((RectTransform)ab.transform).rect.height / 104f;

            // --- corpo: sombra projetada + espessura em madeira (3 degraus) ---
            Behind(fundo, NewImage("3D_Sombra", visual, sGlow, new Color(0f, 0f, 0f, 0.55f), Image.Type.Sliced,
                new Vector2(-22f, -40f * k), new Vector2(22f, -6f * k)));
            Behind(fundo, NewImage("3D_Esp3", visual, sFill, new Color(0.08f, 0.04f, 0.02f, 1f), Image.Type.Sliced,
                new Vector2(0f, -15f * k), new Vector2(0f, -15f * k)));
            Behind(fundo, NewImage("3D_Esp2", visual, sFill, new Color(0.25f, 0.12f, 0.05f, 1f), Image.Type.Sliced,
                new Vector2(0f, -10f * k), new Vector2(0f, -10f * k)));
            Behind(fundo, NewImage("3D_Esp1", visual, sFill, new Color(0.43f, 0.22f, 0.09f, 1f), Image.Type.Sliced,
                new Vector2(0f, -5f * k), new Vector2(0f, -5f * k)));

            // --- topo: feltro verde mais vivo + brilho + borda escura definida ---
            var fundoImg = fundo.GetComponent<Image>();
            fundoImg.color = Felt;
            Behind(moldura, NewImage("3D_Gloss", visual, sGloss, new Color(1f, 1f, 1f, 0.2f), Image.Type.Simple,
                new Vector2(7f, 5f), new Vector2(-7f, -7f)));
            Behind(moldura, NewImage("3D_Bisel", visual, sRing, Ink, Image.Type.Sliced,
                new Vector2(-3f * k, -3f * k), new Vector2(3f * k, 3f * k)));

            // --- cores do componente (só visual) ---
            var so = new SerializedObject(ab);
            so.FindProperty("frameNormal").colorValue = GoldRing;
            so.FindProperty("frameHover").colorValue = GoldRingHover;
            so.FindProperty("labelNormal").colorValue = Color.white;
            so.FindProperty("labelHover").colorValue = new Color(1f, 0.97f, 0.84f, 1f);
            so.ApplyModifiedPropertiesWithoutUndo();
            moldura.GetComponent<Image>().color = GoldRing;

            StyleLabel(visual, texto, label);

            EditorUtility.SetDirty(ab);
            return true;
        }

        static void StyleLabel(RectTransform visual, RectTransform texto, TMP_Text label)
        {
            float s = label.fontSize / 44f;
            Vector2 step = new Vector2(0.5f, -1.3f) * s;
            const int n = 4;

            var container = new GameObject("3D_Texto", typeof(RectTransform));
            container.layer = visual.gameObject.layer;
            var crt = (RectTransform)container.transform;
            crt.SetParent(visual, false);
            crt.anchorMin = Vector2.zero; crt.anchorMax = Vector2.one;
            crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
            crt.SetSiblingIndex(texto.GetSiblingIndex());

            var layers = new List<TMP_Text>();
            Color deep = new Color(0.10f, 0.05f, 0.02f);
            Color lite = new Color(0.62f, 0.36f, 0.09f);

            layers.Add(Layer(crt, label, "3D_Base", mBase, Ink, step * (n + 0.8f), true, null));
            for (int i = n; i >= 1; i--)
            {
                float f = 1f - (i - 1) / (float)n;
                layers.Add(Layer(crt, label, "3D_Ext" + i, mExt, Color.Lerp(deep, lite, f), step * i, true, null));
            }
            layers.Add(Layer(crt, label, "3D_Aro", mRim, new Color(0.95f, 0.72f, 0.26f), Vector2.zero, true, null));

            // a face é o próprio "Texto" original (continua recebendo cor/hover do AnimatedButton)
            label.fontSharedMaterial = mFace;
            label.enableVertexGradient = true;
            label.colorGradient = new VertexGradient(new Color(1f, 0.98f, 0.90f), new Color(1f, 0.97f, 0.88f),
                                                     new Color(0.86f, 0.77f, 0.58f), new Color(0.88f, 0.79f, 0.60f));
            label.color = Color.white;
            label.extraPadding = true;

            var shine = Layer(visual, label, "3D_Brilho", mShine, Color.white, Vector2.zero, true,
                new VertexGradient(new Color(1, 1, 1, 0.25f), new Color(1, 1, 1, 0.18f),
                                   new Color(1, 1, 1, 0f), new Color(1, 1, 1, 0f)));
            shine.rectTransform.SetSiblingIndex(texto.GetSiblingIndex() + 1);
            layers.Add(shine);

            var mirror = container.AddComponent<TextLayerMirror>();
            mirror.Setup(label, layers.ToArray());
            EditorUtility.SetDirty(mirror);
            EditorUtility.SetDirty(label);
        }

        // =================================================================== helpers

        static void RemoveOld(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var c = parent.GetChild(i);
                if (c.name.StartsWith("3D_")) Object.DestroyImmediate(c.gameObject);
            }
        }

        static void Behind(RectTransform reference, RectTransform item)
        {
            item.SetSiblingIndex(reference.GetSiblingIndex());
        }

        static RectTransform NewImage(string name, Transform parent, Sprite sprite, Color color, Image.Type type,
            Vector2 offMin, Vector2 offMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = offMin; rt.offsetMax = offMax;
            var img = go.GetComponent<Image>();
            img.sprite = sprite; img.type = type; img.color = color; img.raycastTarget = false;
            return rt;
        }

        static TMP_Text Layer(Transform parent, TMP_Text src, string name, Material mat, Color color,
            Vector2 offset, bool matchSourceRect, VertexGradient? gradient)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            if (matchSourceRect)
            {
                var srt = src.rectTransform;
                rt.anchorMin = srt.anchorMin; rt.anchorMax = srt.anchorMax;
                rt.pivot = srt.pivot;
                rt.offsetMin = srt.offsetMin + offset;
                rt.offsetMax = srt.offsetMax + offset;
            }
            else
            {
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = offset; rt.offsetMax = offset;
            }

            var t = go.GetComponent<TextMeshProUGUI>();
            t.font = src.font;
            t.fontSharedMaterial = mat;
            t.fontSize = src.fontSize;
            t.fontStyle = src.fontStyle;
            t.alignment = src.alignment;
            t.characterSpacing = src.characterSpacing;
            t.wordSpacing = src.wordSpacing;
            t.richText = src.richText;
            t.textWrappingMode = src.textWrappingMode;
            t.overflowMode = src.overflowMode;
            t.enableAutoSizing = src.enableAutoSizing;
            if (src.enableAutoSizing) { t.fontSizeMin = src.fontSizeMin; t.fontSizeMax = src.fontSizeMax; }
            t.margin = src.margin;
            t.text = src.text;
            t.color = color;
            t.extraPadding = true;
            t.raycastTarget = false;
            if (gradient.HasValue) { t.enableVertexGradient = true; t.colorGradient = gradient.Value; }
            return t;
        }

        static Sprite EnsureGloss()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(GlossPath);
            if (existing != null) return existing;

            const int w = 128, h = 64;
            const float r = 14f;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float cx = Mathf.Clamp(px, r, w - r), cy = Mathf.Clamp(py, r, h - r);
                    float d = Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy));
                    float mask = Mathf.Clamp01(r - d + 0.5f);
                    float t = y / (float)(h - 1); // 0 = baixo, 1 = topo
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 1f, t)) * mask;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            File.WriteAllBytes(GlossPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(GlossPath);
            var imp = (TextureImporter)AssetImporter.GetAtPath(GlossPath);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(GlossPath);
        }
    }
}
#endif
