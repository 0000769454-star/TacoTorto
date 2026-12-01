#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace TacoTorto.EditorTools
{
    /// <summary>Copia fontes do sistema para o projeto e gera os assets TMP SDF usados pelo menu.</summary>
    public static class TTFontTool
    {
        public const string Dir = "Assets/Fonts/";
        const string Chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,:;!?¡¿-–—_'\"()[]%+*/&@#•…«»ÁÀÂÃÄÉÈÊËÍÌÎÏÓÒÔÕÖÚÙÛÜÇÑáàâãäéèêëíìîïóòôõöúùûüçñ<>=";

        public static TMP_FontAsset Display => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Dir + "TT_Display SDF.asset");
        public static TMP_FontAsset Body => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Dir + "TT_Body SDF.asset");
        public static TMP_FontAsset BodyItalic => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Dir + "TT_BodyItalic SDF.asset");

        public static string Generate()
        {
            Directory.CreateDirectory(Dir);
            string fonts = System.Environment.GetFolderPath(System.Environment.SpecialFolder.Fonts);
            var log = new System.Text.StringBuilder();
            log.AppendLine(Make(fonts, new[] { "COOPBL.TTF", "ROCKB.TTF", "georgiab.ttf" }, "TT_Display"));
            log.AppendLine(Make(fonts, new[] { "georgiab.ttf", "georgia.ttf", "trebucbd.ttf" }, "TT_Body"));
            log.AppendLine(Make(fonts, new[] { "georgiai.ttf", "georgia.ttf", "trebucit.ttf" }, "TT_BodyItalic"));
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return log.ToString();
        }

        static string Make(string fontsDir, string[] candidates, string name)
        {
            string assetPath = Dir + name + " SDF.asset";
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath) != null) return name + ": já existe";

            string src = null;
            foreach (var c in candidates)
            {
                string p = Path.Combine(fontsDir, c);
                if (File.Exists(p)) { src = p; break; }
            }
            if (src == null) return name + ": nenhuma fonte encontrada";

            string ttfPath = Dir + name + Path.GetExtension(src).ToLowerInvariant();
            File.Copy(src, ttfPath, true);
            AssetDatabase.ImportAsset(ttfPath, ImportAssetOptions.ForceSynchronousImport);
            var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (font == null) return name + ": falha ao importar " + ttfPath;

            var fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            if (fa == null) return name + ": CreateFontAsset retornou nulo";
            fa.name = name + " SDF";
            AssetDatabase.CreateAsset(fa, assetPath);
            fa.material.name = name + " Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            if (fa.atlasTextures != null)
                for (int i = 0; i < fa.atlasTextures.Length; i++)
                {
                    fa.atlasTextures[i].name = name + " Atlas " + i;
                    AssetDatabase.AddObjectToAsset(fa.atlasTextures[i], fa);
                }
            fa.TryAddCharacters(Chars, out string missing);
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            return name + ": ok (" + Path.GetFileName(src) + ")" + (string.IsNullOrEmpty(missing) ? "" : " faltando: " + missing);
        }
    }
}
#endif
