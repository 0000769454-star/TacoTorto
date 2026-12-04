#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace TacoTorto.EditorTools
{
    /// <summary>
    /// Troca a tipografia do jogo mantendo os GUIDs dos assets TMP (cenas e prefabs continuam apontando para eles):
    ///   TT_Display  -> DM Serif Display (títulos e números grandes)
    ///   TT_Body     -> Barlow Semi Condensed Medium (textos e dicas)
    ///   TT_Button   -> Barlow Semi Condensed SemiBold (botões e rótulos)
    /// Fontes com licença SIL OFL 1.1 (uso comercial permitido); os textos de licença ficam em Assets/Fonts/Licencas.
    /// O logotipo (TT_Logo) não é alterado: faz parte da identidade da marca.
    /// </summary>
    public static class TTFontSwap
    {
        const string Dir = "Assets/Fonts/";
        const string Chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,:;!?¡¿-–—_'\"()[]%+*/&@#•…«»ÁÀÂÃÄÉÈÊËÍÌÎÏÓÒÔÕÖÚÙÛÜÇÑáàâãäéèêëíìîïóòôõöúùûüçñ<>=×÷|\\";

        public static string Swap(string srcDir)
        {
            var log = new System.Text.StringBuilder();
            log.AppendLine(One(srcDir, "DMSerifDisplay-Regular.ttf", "TT_Display"));
            log.AppendLine(One(srcDir, "BarlowSemiCondensed-Medium.ttf", "TT_Body"));
            log.AppendLine(One(srcDir, "BarlowSemiCondensed-Medium.ttf", "TT_BodyItalic"));
            log.AppendLine(One(srcDir, "BarlowSemiCondensed-SemiBold.ttf", "TT_Button"));

            Directory.CreateDirectory(Dir + "Licencas");
            foreach (var l in new[] { "OFL_DMSerif.txt", "OFL_Barlow.txt" })
            {
                string p = Path.Combine(srcDir, l);
                if (File.Exists(p)) File.Copy(p, Dir + "Licencas/" + l, true);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return log.ToString();
        }

        static string One(string srcDir, string file, string name)
        {
            string src = Path.Combine(srcDir, file);
            if (!File.Exists(src)) return name + ": origem ausente " + src;
            string ttf = Dir + name + ".ttf";
            File.Copy(src, ttf, true); // sobrescreve os bytes; o .meta (GUID) permanece
            AssetDatabase.ImportAsset(ttf, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Dir + name + " SDF.asset");
            if (fa == null) return name + ": asset TMP não encontrado";
            fa.ReadFontAssetDefinition();
            fa.ClearFontAssetData(true);
            fa.TryAddCharacters(Chars, out string missing);
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            return name + ": ok <- " + file + (string.IsNullOrEmpty(missing) ? "" : "  (faltando: " + missing + ")");
        }
    }
}
#endif
