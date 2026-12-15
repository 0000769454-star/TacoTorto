#if UNITY_EDITOR
using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace TacoTorto.EditorTools
{
    /// <summary>Gera os sprites de interface (filetes, nogueira, sombras) e a fonte de títulos.</summary>
    public static class TTPremiumUIArt
    {
        const string Dir = "Assets/Premium/Resources/PremiumUI/";
        const string Chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,:;!?-–—'\"()[]%+*/&•…ÁÀÂÃÉÊÍÓÔÕÚÜÇÑáàâãéêíóôõúüçñ×";

        public static string Build()
        {
            Directory.CreateDirectory(Dir);
            Save("frame", 96, 96, 40, (x, y) => Frame(x, y, 96, 3f, 2f, 9f, 1.2f, 0.5f, 9f));
            Save("frame_thin", 64, 64, 24, (x, y) => Frame(x, y, 64, 1.5f, 1.6f, 6.5f, 0.9f, 0.3f, 5f));
            Save("shadow", 128, 128, 56, (x, y) =>
            {
                float dx = Mathf.Max(0f, Mathf.Abs(x - 63.5f) - 24f), dy = Mathf.Max(0f, Mathf.Abs(y - 63.5f) - 24f);
                float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) / 39f);
                return new Color(1, 1, 1, d * d * (3f - 2f * d));
            });
            Save("rule", 512, 14, 0, (x, y) =>
            {
                float cx = Mathf.Abs(x - 255.5f), cy = Mathf.Abs(y - 6.5f);
                float a = Mathf.Clamp01(1.1f - cy) * Mathf.Pow(Mathf.Clamp01(1f - cx / 256f), 0.8f) * (cx > 14f ? 1f : 0f);
                a = Mathf.Max(a, Mathf.Clamp01(6f - (cx + cy)));
                return new Color(1, 1, 1, a);
            });
            Save("fade", 512, 8, 0, (x, y) => new Color(1, 1, 1, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - Mathf.Abs(x - 255.5f) / 256f) * 1.7f))));
            Save("fade_left", 256, 8, 0, (x, y) => new Color(1, 1, 1, Mathf.SmoothStep(1f, 0f, x / 255f)));
            Save("sheen", 8, 64, 0, (x, y) => new Color(1, 1, 1, Mathf.Lerp(0.25f, 1f, Mathf.Pow(y / 63f, 1.6f))));
            Save("disc", 128, 128, 0, (x, y) => new Color(1, 1, 1, Mathf.Clamp01(62.5f - Dist(x, y))));
            Save("ring", 160, 160, 0, (x, y) =>
            {
                float d = Mathf.Sqrt((x - 79.5f) * (x - 79.5f) + (y - 79.5f) * (y - 79.5f));
                float a = Mathf.Clamp01(2.4f - Mathf.Abs(d - 75f)) + 0.45f * Mathf.Clamp01(1.3f - Mathf.Abs(d - 68f));
                return new Color(1, 1, 1, Mathf.Clamp01(a));
            });
            Save("ball", 160, 160, 0, (x, y) =>
            {
                float nx = (x - 79.5f) / 77f, ny = (y - 79.5f) / 77f, r = nx * nx + ny * ny, d = Mathf.Sqrt(r) * 77f;
                float nz = Mathf.Sqrt(Mathf.Max(0f, 1f - r));
                float l = Mathf.Clamp01(nx * -0.35f + ny * 0.6f + nz * 0.72f);
                float s = Mathf.Pow(Mathf.Clamp01(nx * -0.3f + ny * 0.45f + nz * 0.84f), 60f);
                float v = 0.32f + 0.66f * l;
                var c = new Color(v, v * 0.965f, v * 0.88f) + new Color(s, s, s) * 0.25f; c.a = Mathf.Clamp01(77.5f - d);
                return c;
            });
            Wood();
            string f = Font();
            AssetDatabase.SaveAssets();
            return f;
        }

        static float Dist(int x, int y) { return Mathf.Sqrt((x - 63.5f) * (x - 63.5f) + (y - 63.5f) * (y - 63.5f)); }

        // filete externo + filete interno fino com cantos recortados em degrau (marcenaria clássica)
        static Color Frame(int x, int y, int n, float outer, float ow, float inner, float iw, float ia, float notch)
        {
            float ex = Mathf.Min(x, n - 1 - x) + 0.5f, ey = Mathf.Min(y, n - 1 - y) + 0.5f;
            float e = Mathf.Min(ex, ey);
            float a = Mathf.Clamp01(ow * 0.5f + 0.5f - Mathf.Abs(e - outer));
            // distância até o contorno interno com o canto em degrau
            float ix = ex - inner, iy = ey - inner, b;
            if (ix < notch && iy < notch)
                b = Mathf.Max(0f, Mathf.Min(Mathf.Abs(ix - notch), Mathf.Abs(iy - notch)));
            else b = Mathf.Min(Mathf.Abs(ix), Mathf.Abs(iy));
            if (ix < -0.6f || iy < -0.6f) b = 99f;
            if (ix < notch - 0.6f && iy < notch - 0.6f) b = 99f;
            a = Mathf.Max(a, ia * Mathf.Clamp01(iw * 0.5f + 0.5f - b));
            return new Color(1, 1, 1, a);
        }

        static void Wood()
        {
            const int W = 1024, H = 512;
            var src = new Texture2D(2, 2);
            src.LoadImage(File.ReadAllBytes("Assets/Premium/Textures/dark_wood/dark_wood_albedo.png"));
            var t = new Texture2D(W, H, TextureFormat.RGB24, false);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var c = src.GetPixelBilinear(x / (float)W, y / (float)H * 0.5f + 0.2f);
                    float g = c.r * 0.45f + c.g * 0.4f + c.b * 0.15f;
                    g = Mathf.Lerp(0.11f, g, 0.55f);
                    // luz suave no alto e bordas mais fechadas
                    float u = Mathf.Abs(x / (float)W - 0.5f) * 2f, v = y / (float)H;
                    g *= Mathf.Lerp(0.80f, 1.12f, v) * (1f - 0.22f * u * u);
                    t.SetPixel(x, y, new Color(g * 1.12f, g * 0.80f, g * 0.60f));
                }
            UnityEngine.Object.DestroyImmediate(src);
            File.WriteAllBytes(Dir + "wood.png", t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
            Import("wood", 0);
        }

        static void Save(string name, int w, int h, int border, Func<int, int, Color> f)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) t.SetPixel(x, y, f(x, y));
            File.WriteAllBytes(Dir + name + ".png", t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
            Import(name, border);
        }

        static void Import(string name, int border)
        {
            string p = Dir + name + ".png";
            AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceSynchronousImport);
            var ti = (TextureImporter)AssetImporter.GetAtPath(p);
            ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single;
            ti.spriteBorder = new Vector4(border, border, border, border);
            ti.mipmapEnabled = false; ti.wrapMode = TextureWrapMode.Clamp; ti.alphaIsTransparency = name != "wood";
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.textureCompression = name == "wood" ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
            var ts = new TextureImporterSettings(); ti.ReadTextureSettings(ts); ts.spriteMeshType = SpriteMeshType.FullRect; ti.SetTextureSettings(ts);
            ti.SaveAndReimport();
        }

        static string Font()
        {
            string asset = Dir + "PR_Title SDF.asset";
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(asset) != null) return "fonte já existe";
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Premium/Resources/PremiumUI/Cinzel.ttf");
            var fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            fa.name = "PR_Title SDF";
            AssetDatabase.CreateAsset(fa, asset);
            fa.material.name = "PR_Title Material"; AssetDatabase.AddObjectToAsset(fa.material, fa);
            string missing; fa.TryAddCharacters(Chars, out missing);
            for (int i = 0; i < fa.atlasTextures.Length; i++)
            {
                fa.atlasTextures[i].name = "PR_Title Atlas " + i;
                if (!AssetDatabase.Contains(fa.atlasTextures[i])) AssetDatabase.AddObjectToAsset(fa.atlasTextures[i], fa);
            }
            fa.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/TT_Display SDF.asset") };
            // espessura um pouco maior: o arquivo variável abre no peso regular
            fa.material.SetFloat(ShaderUtilities.ID_FaceDilate, 0.12f);
            EditorUtility.SetDirty(fa);
            return "fonte ok, faltando: " + missing;
        }
    }
}
#endif
