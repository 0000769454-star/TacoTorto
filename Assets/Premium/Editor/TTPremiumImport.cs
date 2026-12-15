using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TacoTorto.EditorTools
{
    /// <summary>Regras de importação dos assets baixados (Assets/Premium): normais, espaço linear, compressão e malhas.</summary>
    public class TTPremiumPostprocessor : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Premium/")) return;
            var ti = (TextureImporter)assetImporter; string n = Path.GetFileName(assetPath).ToLower();
            if (assetPath.Contains("/_src/"))
            {
                bool color = n.Contains("_diff") || n.Contains("_color");
                ti.textureType = TextureImporterType.Default; ti.sRGBTexture = color; ti.isReadable = true; ti.mipmapEnabled = false;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.textureCompression = TextureImporterCompression.Uncompressed; ti.npotScale = TextureImporterNPOTScale.None; return;
            }
            if (n.EndsWith(".hdr")) { ti.textureShape = TextureImporterShape.TextureCube; var st = new TextureImporterSettings(); ti.ReadTextureSettings(st); st.cubemapConvolution = TextureImporterCubemapConvolution.Specular; st.seamlessCubemap = true; ti.SetTextureSettings(st); ti.maxTextureSize = 1024; return; }
            if (n.EndsWith(".exr")) return;
            ti.mipmapEnabled = true; ti.anisoLevel = 6; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.crunchedCompression = false;
            if (n.Contains("_normal")) { ti.textureType = TextureImporterType.NormalMap; }
            else if (n.Contains("_mask")) { ti.sRGBTexture = false; ti.alphaSource = TextureImporterAlphaSource.FromInput; }
            else if (n.Contains("_albedo")) ti.alphaIsTransparency = n.Contains("_cut");
        }

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/Premium/")) return;
            var mi = (ModelImporter)assetImporter;
            mi.importCameras = false; mi.importLights = false; mi.importBlendShapes = assetPath.Contains("/Character/"); mi.isReadable = false;
            mi.generateMeshLods = !assetPath.Contains("/Character/");
            mi.meshCompression = assetPath.Contains("/Character/") ? ModelImporterMeshCompression.Off : ModelImporterMeshCompression.Low;
            if (assetPath.EndsWith(".obj")) { mi.importNormals = ModelImporterNormals.Calculate; mi.normalSmoothingAngle = 60f; }
            if (assetPath.Contains("/Character/")) { mi.animationType = ModelImporterAnimationType.Generic; mi.optimizeGameObjects = false; }
            else { mi.animationType = ModelImporterAnimationType.None; mi.importAnimation = false; }
        }
    }

    public static class TTPremiumImport
    {
        const string Root = "Assets/Premium/", Src = Root + "_src/";

        static Texture2D Tex(string p) { return p == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(p); }
        static string Pick(IEnumerable<string> files, string prefix, params string[] keys)
        {
            foreach (var k in keys)
                foreach (var f in files)
                { var n = Path.GetFileName(f).ToLower(); if (n.StartsWith(prefix.ToLower() + "_" + k)) return f.Replace('\\', '/'); }
            return null;
        }
        static string Save(Texture2D t, string path) { File.WriteAllBytes(path, t.EncodeToPNG()); Object.DestroyImmediate(t); return path; }

        // redimensiona por GPU (linear, sem conversão de gama) e devolve os pixels crus
        static Color[] Px(Texture2D t, int w, int h, bool srgb)
        {
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            Graphics.Blit(t, rt); var old = RenderTexture.active; RenderTexture.active = rt;
            var o = new Texture2D(w, h, TextureFormat.RGBAFloat, false, true); o.ReadPixels(new Rect(0, 0, w, h), 0, 0); o.Apply();
            RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt); var px = o.GetPixels(); Object.DestroyImmediate(o);
            if (srgb) for (int i = 0; i < px.Length; i++) { var c = px[i]; px[i] = new Color(Mathf.LinearToGammaSpace(c.r), Mathf.LinearToGammaSpace(c.g), Mathf.LinearToGammaSpace(c.b), c.a); }
            return px;
        }
        static string Bake(string src, string dst, bool srgb, int max, string alphaSrc = null)
        {
            var t = Tex(src); if (t == null) return null; float k = Mathf.Min(1f, max / (float)Mathf.Max(t.width, t.height)); int w = Mathf.RoundToInt(t.width * k), h = Mathf.RoundToInt(t.height * k);
            var px = Px(t, w, h, srgb); var a = Tex(alphaSrc); var ap = a != null ? Px(a, w, h, false) : null;
            bool keepA = ap != null || dst.Contains("_cut");
            for (int i = 0; i < px.Length; i++) px[i].a = ap != null ? ap[i].r : keepA ? px[i].a : 1f;
            var o = new Texture2D(w, h, keepA ? TextureFormat.RGBA32 : TextureFormat.RGB24, false); o.SetPixels(px); return Save(o, dst);
        }
        static string BakeMask(string metal, string rough, string arm, string dst, int max)
        {
            var b = Tex(arm ?? rough ?? metal); if (b == null) return null; float k = Mathf.Min(1f, max / (float)Mathf.Max(b.width, b.height)); int w = Mathf.RoundToInt(b.width * k), h = Mathf.RoundToInt(b.height * k);
            Color[] m = null, r = null, a = null; if (arm != null) a = Px(Tex(arm), w, h, false);
            else { if (metal != null) m = Px(Tex(metal), w, h, false); if (rough != null) r = Px(Tex(rough), w, h, false); }
            var o = new Color[w * h];
            for (int i = 0; i < o.Length; i++)
            { float me = a != null ? a[i].b : m != null ? m[i].r : 0f, ro = a != null ? a[i].g : r != null ? r[i].r : 0.5f, ao = a != null ? a[i].r : 1f; o[i] = new Color(me, ao, 0f, 1f - ro); }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false, true); t.SetPixels(o); return Save(t, dst);
        }

        public static Material Lit(string path)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.enableInstancing = true; return m;
        }
        static void Fill(Material m, string alb, string nor, string mask)
        {
            if (alb != null) { m.SetTexture("_BaseMap", Tex(alb)); m.SetColor("_BaseColor", Color.white); }
            if (nor != null) { m.SetTexture("_BumpMap", Tex(nor)); m.EnableKeyword("_NORMALMAP"); }
            if (mask != null) { m.SetTexture("_MetallicGlossMap", Tex(mask)); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", 1f); m.SetTexture("_OcclusionMap", Tex(mask)); m.EnableKeyword("_OCCLUSIONMAP"); }
            if (alb != null && alb.Contains("_cut")) { m.SetFloat("_AlphaClip", 1f); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cutoff", 0.4f); m.renderQueue = 2450; m.SetOverrideTag("RenderType", "TransparentCutout"); }
            EditorUtility.SetDirty(m);
        }

        // 1ª passada: gera PNGs (albedo/normal/máscara) a partir das fontes
        public static string BakeAll()
        {
            var log = new System.Text.StringBuilder();
            foreach (var dir in Directory.GetDirectories(Src))
            {
                string id = Path.GetFileName(dir); if (id == "Character") continue;
                var files = Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Where(f => !f.EndsWith(".meta")).ToArray();
                bool isModel = Directory.Exists(Root + "Models/" + id); string outDir = Root + (isModel ? "Models/" : "Textures/") + id + "/"; Directory.CreateDirectory(outDir);
                int max = files.Any(f => f.Contains("_2k")) ? 2048 : 1024;
                foreach (var d in files.Where(f => Path.GetFileName(f).ToLower().Contains("_diff")))
                {
                    string fn = Path.GetFileName(d); string pre = fn.Substring(0, fn.ToLower().IndexOf("_diff"));
                    string al = Pick(files, pre, "alpha"), me = Pick(files, pre, "metal"), ro = Pick(files, pre, "rough"), no = Pick(files, pre, "nor_gl"), arm = Pick(files, pre, "arm");
                    Bake(d.Replace('\\', '/'), outDir + pre + (al != null ? "_cut" : "") + "_albedo.png", true, max, al);
                    if (no != null) Bake(no, outDir + pre + "_normal.png", false, max);
                    if (me != null || ro != null || arm != null) BakeMask(me, ro, arm, outDir + pre + "_mask.png", 1024);
                    log.Append(id + ":" + pre + " ");
                }
            }
            string c = Src + "Character/", co = Root + "Character/Textures/"; Directory.CreateDirectory(co);
            foreach (var p in new[] { "body", "head" })
            {
                Bake(c + "f011_" + p + "_color.tga", co + p + "_albedo.png", true, 2048); Bake(c + "f011_" + p + "_normal.tga", co + p + "_normal.png", false, 2048);
                var s = Tex(c + "f011_" + p + "_specular.tga"); var px = Px(s, 1024, 1024, false);
                for (int i = 0; i < px.Length; i++) px[i] = new Color(0, 1, 0, Mathf.Clamp01(0.22f + px[i].grayscale * 0.75f));
                var t = new Texture2D(1024, 1024, TextureFormat.RGBA32, false, true); t.SetPixels(px); Save(t, co + p + "_mask.png");
            }
            Bake(c + "f011_opacity_color.tga", co + "opacity_cut_albedo.png", true, 2048);
            AssetDatabase.Refresh(); return log.ToString();
        }

        // 2ª passada: cria os materiais e liga aos modelos
        public static string WireAll()
        {
            var log = new System.Text.StringBuilder(); var pngs = Directory.GetFiles(Root, "*_albedo.png", SearchOption.AllDirectories).Select(f => f.Replace('\\', '/')).Where(f => !f.Contains("/Character/")).ToArray();
            foreach (var a in pngs)
            {
                string pre = a.Replace("_cut_albedo.png", "").Replace("_albedo.png", ""); string n = File.Exists(pre + "_normal.png") ? pre + "_normal.png" : null, k = File.Exists(pre + "_mask.png") ? pre + "_mask.png" : null;
                Fill(Lit(pre + ".mat"), a, n, k);
            }
            AssetDatabase.SaveAssets();
            foreach (var d in Directory.GetDirectories(Root + "Models"))
            {
                string id = Path.GetFileName(d), fbx = Root + "Models/" + id + "/" + id + ".fbx"; var mi = AssetImporter.GetAtPath(fbx) as ModelImporter; if (mi == null) { log.AppendLine("SEM FBX " + id); continue; }
                var mats = Directory.GetFiles(d, "*.mat").Select(f => f.Replace('\\', '/')).ToArray();
                foreach (var em in AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Material>().ToArray())
                {
                    string q = em.name.ToLower(); string best = mats.FirstOrDefault(m => Path.GetFileNameWithoutExtension(m).ToLower() == q);
                    bool exact = best != null; if (best == null) best = mats.OrderByDescending(m => { var x = Path.GetFileNameWithoutExtension(m).ToLower(); int i = 0; while (i < x.Length && i < q.Length && x[i] == q[i]) i++; return i * 100 - x.Length; }).FirstOrDefault();
                    if (best != null) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), em.name), AssetDatabase.LoadAssetAtPath<Material>(best));
                    if (!exact) log.Append("[" + id + ": " + em.name + " -> " + Path.GetFileNameWithoutExtension(best) + "] ");
                }
                mi.SaveAndReimport(); var g = AssetDatabase.LoadAssetAtPath<GameObject>(fbx); var rs = g.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                log.AppendLine(id + " size " + b.size.ToString("F2") + " center " + b.center.ToString("F2") + " parts " + string.Join(",", rs.Select(r => r.name).Take(12)));
            }
            AssetDatabase.SaveAssets(); return log.ToString();
        }
    }
}
