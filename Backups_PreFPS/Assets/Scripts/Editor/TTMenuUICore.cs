#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using TacoTorto.Core;
using TacoTorto.Menu;
using TacoTorto.UI;

namespace TacoTorto.EditorTools
{
    public static partial class TTMenuBuilder
    {
        // paleta
        static readonly Color Cream = new Color(0.96f, 0.91f, 0.78f, 1f);
        static readonly Color CreamDim = new Color(0.80f, 0.74f, 0.60f, 1f);
        static readonly Color Gold = new Color(0.93f, 0.74f, 0.34f, 1f);
        static readonly Color GoldDark = new Color(0.58f, 0.45f, 0.22f, 1f);
        static readonly Color FeltDark = new Color(0.045f, 0.16f, 0.105f, 1f);
        static readonly Color Ink = new Color(0.09f, 0.045f, 0.03f, 1f);

        static Canvas canvas;
        static RectTransform cv;
        static TMP_FontAsset fDisplay, fBody, fItalic;
        static Material mLabel, mTitle;
        static Sprite sPanel, sCard, sFill, sRing, sGlow, sTrack, sHandle, sDivider, sShade, sVignette, sCircle, sCue, sArrow;

        // referências para a ligação final
        static UIScreen mainScr, playScr, modesScr, settingsScr;
        static Button btnPlay, btnModes, btnSettings;
        static readonly List<Button> backButtons = new List<Button>();
        static LogoController logoCtl;
        static CanvasGroup introGroup;

        // ------------------------------------------------------------------ áudio

        static void BuildAudio()
        {
            var go = new GameObject("Audio", typeof(AudioManager));
            var music = new GameObject("Musica", typeof(AudioSource));
            var sfx = new GameObject("Efeitos", typeof(AudioSource));
            music.transform.SetParent(go.transform, false);
            sfx.transform.SetParent(go.transform, false);
            foreach (var s in new[] { music.GetComponent<AudioSource>(), sfx.GetComponent<AudioSource>() })
            {
                s.playOnAwake = false;
                s.spatialBlend = 0f;
            }
            music.GetComponent<AudioSource>().loop = true;

            var so = new SerializedObject(go.GetComponent<AudioManager>());
            SetObj(so, "musicSource", music.GetComponent<AudioSource>());
            SetObj(so, "sfxSource", sfx.GetComponent<AudioSource>());
            var mixer = AssetDatabase.LoadAssetAtPath<UnityEngine.Audio.AudioMixer>("Assets/Audio/TacoTortoMixer.mixer");
            if (mixer != null)
            {
                var gMusic = mixer.FindMatchingGroups("Music"); var gSfx = mixer.FindMatchingGroups("SFX");
                SetObj(so, "mixer", mixer);
                if (gMusic.Length > 0) { SetObj(so, "musicGroup", gMusic[0]); music.GetComponent<AudioSource>().outputAudioMixerGroup = gMusic[0]; }
                if (gSfx.Length > 0) { SetObj(so, "sfxGroup", gSfx[0]); sfx.GetComponent<AudioSource>().outputAudioMixerGroup = gSfx[0]; }
            }
            SetObj(so, "menuMusic", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/music_menu_lounge.wav"));
            SetObj(so, "hoverClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_hover.wav"));
            SetObj(so, "clickClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_click.wav"));
            SetObj(so, "backClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_back.wav"));
            SetObj(so, "whooshClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_whoosh.wav"));
            SetObj(so, "ballClickClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_ball_click.wav"));
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ helpers de serialização

        static void SetObj(SerializedObject so, string prop, Object value)
        {
            var p = so.FindProperty(prop);
            if (p == null) { Debug.LogWarning("Propriedade ausente: " + so.targetObject.GetType().Name + "." + prop); return; }
            p.objectReferenceValue = value;
        }

        static void SetArr<T>(SerializedObject so, string prop, IList<T> values) where T : Object
        {
            var p = so.FindProperty(prop);
            if (p == null) { Debug.LogWarning("Propriedade ausente: " + so.targetObject.GetType().Name + "." + prop); return; }
            p.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        static void SetBool(SerializedObject so, string prop, bool v) { var p = so.FindProperty(prop); if (p != null) p.boolValue = v; }
        static void SetFloat(SerializedObject so, string prop, float v) { var p = so.FindProperty(prop); if (p != null) p.floatValue = v; }
        static void SetString(SerializedObject so, string prop, string v) { var p = so.FindProperty(prop); if (p != null) p.stringValue = v; }
        static void SetColor(SerializedObject so, string prop, Color v) { var p = so.FindProperty(prop); if (p != null) p.colorValue = v; }
        static void SetVec2(SerializedObject so, string prop, Vector2 v) { var p = so.FindProperty(prop); if (p != null) p.vector2Value = v; }

        // ------------------------------------------------------------------ helpers de UI

        static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Place(RectTransform r, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            r.anchorMin = anchor; r.anchorMax = anchor; r.pivot = pivot;
            r.anchoredPosition = pos; r.sizeDelta = size;
        }

        static void Stretch(RectTransform r, float l = 0f, float b = 0f, float rr = 0f, float t = 0f)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-rr, -t);
        }

        static Image Img(string name, Transform parent, Sprite sprite, Color color, bool sliced = false, bool raycast = false)
        {
            var r = Rect(name, parent);
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.raycastTarget = raycast;
            img.pixelsPerUnitMultiplier = 1f;
            return img;
        }

        static TextMeshProUGUI Txt(string name, Transform parent, string text, TMP_FontAsset font, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center, float spacing = 0f, Material mat = null)
        {
            var r = Rect(name, parent);
            var t = r.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = font;
            if (mat != null) t.fontSharedMaterial = mat;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.characterSpacing = spacing;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            t.richText = false;
            return t;
        }

        static Material FontMat(TMP_FontAsset font, string name, Color outline, float outlineW, Color shadow, float sx, float sy, float soft, float dilate = 0.1f)
        {
            string path = TTFontTool.Dir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(font.material);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = font.material.shader;
            m.CopyPropertiesFromMaterial(font.material);
            m.SetTexture("_MainTex", font.atlasTexture);
            m.SetColor("_FaceColor", Color.white);
            if (outlineW > 0f)
            {
                m.EnableKeyword("OUTLINE_ON");
                m.SetColor("_OutlineColor", outline);
                m.SetFloat("_OutlineWidth", outlineW);
            }
            if (shadow.a > 0f)
            {
                m.EnableKeyword("UNDERLAY_ON");
                m.SetColor("_UnderlayColor", shadow);
                m.SetFloat("_UnderlayOffsetX", sx);
                m.SetFloat("_UnderlayOffsetY", sy);
                m.SetFloat("_UnderlaySoftness", soft);
                m.SetFloat("_UnderlayDilate", dilate);
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static Sprite EnsureArrowSprite()
        {
            const string path = "Assets/Textures/UI/ui_arrow.png";
            if (!File.Exists(path))
            {
                const int s = 64;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
                Vector2 a = new Vector2(0.26f, 0.5f), b = new Vector2(0.76f, 0.12f), c = new Vector2(0.76f, 0.88f);
                for (int y = 0; y < s; y++)
                    for (int x = 0; x < s; x++)
                    {
                        float hit = 0f;
                        for (int sy = 0; sy < 4; sy++)
                            for (int sx = 0; sx < 4; sx++)
                            {
                                var p = new Vector2((x + (sx + 0.5f) / 4f) / s, (y + (sy + 0.5f) / 4f) / s);
                                if (InTri(p, a, b, c)) hit += 1f / 16f;
                            }
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, hit));
                    }
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                TTDraw.ImportSprite(path, Vector4.zero);
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static bool InTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cross(p, a, b), d2 = Cross(p, b, c), d3 = Cross(p, c, a);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0;
            bool pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        static float Cross(Vector2 p, Vector2 a, Vector2 b) => (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);

        static float Measure(string s, float size)
        {
            var r = Rect("tmp", cv);
            var t = r.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = fDisplay;
            t.fontSize = size;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            float w = t.GetPreferredValues(s, 2000f, 500f).x;
            Object.DestroyImmediate(r.gameObject);
            return w;
        }

        // ------------------------------------------------------------------ modos de jogo (dados)

        static GameModeDefinition[] EnsureModes()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Data")) AssetDatabase.CreateFolder("Assets", "Data");
            if (!AssetDatabase.IsValidFolder("Assets/Data/Modes")) AssetDatabase.CreateFolder("Assets/Data", "Modes");
            var defs = new[]
            {
                new[] { "bola8", "Bola 8", "Duas turmas, uma bola 8 e muita pose. Encaçapar a 8 na hora errada é derrota na certa." },
                new[] { "bola9", "Bola 9", "Rápida e cruel: sempre a menor bola primeiro. A 9 vale o jogo e o orgulho." },
                new[] { "livre", "Sinuca livre", "Sem regras, sem juiz, sem vergonha. Só você, a mesa e uma desculpa pronta." }
            };
            var result = new GameModeDefinition[defs.Length];
            for (int i = 0; i < defs.Length; i++)
            {
                string path = "Assets/Data/Modes/Mode_" + defs[i][0] + ".asset";
                var a = AssetDatabase.LoadAssetAtPath<GameModeDefinition>(path);
                if (a == null)
                {
                    a = ScriptableObject.CreateInstance<GameModeDefinition>();
                    AssetDatabase.CreateAsset(a, path);
                }
                a.id = defs[i][0];
                a.displayName = defs[i][1];
                a.description = defs[i][2];
                a.available = false;
                a.sceneName = "";
                EditorUtility.SetDirty(a);
                result[i] = a;
            }
            AssetDatabase.SaveAssets();
            return result;
        }
    }
}
#endif
