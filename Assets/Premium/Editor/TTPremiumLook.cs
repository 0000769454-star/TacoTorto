using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace TacoTorto.EditorTools
{
    /// <summary>Materiais do clube premium (mesa azul, madeira nobre, couro, vidro, latão) e assets da convidada.</summary>
    public static class TTPremiumLook
    {
        public const string R = "Assets/Premium/", M = "Assets/Materials/", MP = R + "Materials/";

        public static Texture2D T(string p) { return AssetDatabase.LoadAssetAtPath<Texture2D>(p); }
        public static Color C(string h) { Color c; ColorUtility.TryParseHtmlString(h, out c); return c; }
        public static Material Mat(string n) { return AssetDatabase.LoadAssetAtPath<Material>(M + n + ".mat"); }
        public static Material PM(string n) { return AssetDatabase.LoadAssetAtPath<Material>(MP + n + ".mat"); }
        static Material New(string n) { Directory.CreateDirectory(MP); return TTPremiumImport.Lit(MP + n + ".mat"); }

        static Texture2D Read(Texture2D t)
        {
            var rt = RenderTexture.GetTemporary(t.width, t.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); Graphics.Blit(t, rt);
            RenderTexture.active = rt; var o = new Texture2D(t.width, t.height, TextureFormat.RGB24, false); o.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0);
            RenderTexture.active = null; RenderTexture.ReleaseTemporary(rt); return o;
        }
        static string Write(Texture2D o, string dst) { File.WriteAllBytes(dst, o.EncodeToPNG()); Object.DestroyImmediate(o); AssetDatabase.ImportAsset(dst); return dst; }

        // versão em tons de cinza com média controlada, para tingir um tecido/couro com qualquer cor
        static string Gray(string src, string dst, float mean)
        {
            if (File.Exists(dst)) return dst;
            var o = Read(T(src)); var px = o.GetPixels(); float s = 0; foreach (var c in px) s += c.grayscale; s /= px.Length;
            for (int i = 0; i < px.Length; i++) { float g = Mathf.Clamp01(px[i].grayscale / s * mean); px[i] = new Color(g, g, g); }
            o.SetPixels(px); return Write(o, dst);
        }

        static void Skin(Material m, string set, string tint, Vector2 tile, float smooth, float bump, string albedo = null)
        {
            string p = R + "Textures/" + set + "/" + set;
            m.SetTexture("_BaseMap", T(albedo ?? p + "_albedo.png")); m.SetColor("_BaseColor", C(tint)); m.SetTextureScale("_BaseMap", tile);
            m.SetTexture("_BumpMap", T(p + "_normal.png")); m.SetFloat("_BumpScale", bump); m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_MetallicGlossMap", T(p + "_mask.png")); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", smooth);
            m.enableInstancing = true; EditorUtility.SetDirty(m);
        }
        // tecidos: sem mapa metálico, só trama + cor (evita aspecto molhado)
        static void Fabric(Material m, string set, string tint, Vector2 tile, float smooth, float bump, string albedo)
        { Skin(m, set, tint, tile, smooth, bump, albedo); m.SetTexture("_MetallicGlossMap", null); m.DisableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Metallic", 0f); }
        static Material Plain(Material m, string col, float metal, float smooth)
        {
            m.SetTexture("_BaseMap", null); m.SetTexture("_BumpMap", null); m.SetTexture("_MetallicGlossMap", null); m.DisableKeyword("_METALLICSPECGLOSSMAP"); m.DisableKeyword("_NORMALMAP");
            m.SetColor("_BaseColor", C(col)); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth); EditorUtility.SetDirty(m); return m;
        }
        static Material Emit(Material m, string col, float k)
        { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; m.SetColor("_EmissionColor", C(col).linear * k); EditorUtility.SetDirty(m); return m; }
        static Material Glass(Material m, string col, float alpha, float smooth)
        {
            Plain(m, col, 0f, smooth); var c = C(col); c.a = alpha; m.SetColor("_BaseColor", c);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.One); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_SrcBlendAlpha", 1f); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_BlendModePreserveSpecular", 1f); m.EnableKeyword("_ALPHAPREMULTIPLY_ON"); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000; return m;
        }

        public static void Materials()
        {
            string cloth = Gray(R + "Textures/caban/caban_albedo.png", R + "Textures/caban/caban_gray_albedo.png", 0.78f);
            string jac = Gray(R + "Textures/floral_jacquard/floral_jacquard_albedo.png", R + "Textures/floral_jacquard/floral_jacquard_gray_albedo.png", 0.6f);
            Fabric(Mat("mat_felt"), "caban", "#2467C4", new Vector2(9, 5), 0.06f, 0.35f, cloth);
            Fabric(Mat("mat_cushion"), "caban", "#1F58AA", new Vector2(7, 1), 0.06f, 0.35f, cloth);
            string wal = Gray(R + "Textures/dark_wood/dark_wood_albedo.png", R + "Textures/dark_wood/dark_wood_gray_albedo.png", 0.62f);
            Skin(Mat("mat_wood_table"), "dark_wood", "#8A5A3A", new Vector2(2.2f, 0.35f), 0.75f, 0.5f, wal);
            Skin(Mat("mat_wood_wall"), "lacquered_cherry_wood", "#FFFFFF", new Vector2(6, 1.2f), 0.6f, 0.4f);
            Skin(Mat("mat_wall_trim"), "lacquered_cherry_wood", "#E8D2C2", new Vector2(6, 0.3f), 0.35f, 0.3f);
            Skin(Mat("mat_wallpaper"), "beige_wall_001", "#B0937C", new Vector2(5, 1.1f), 0.12f, 0.6f);
            Skin(Mat("mat_floor"), "herringbone_parquet", "#A08674", new Vector2(6, 5.1f), 0.5f, 0.3f);
            Fabric(Mat("mat_rug"), "floral_jacquard", "#3A5590", new Vector2(3.2f, 2.4f), 0.08f, 0.8f, jac);
            Plain(Mat("mat_ceiling"), "#A08B78", 0f, 0.1f); Plain(Mat("mat_gold"), "#B98A4A", 1f, 0.72f); Plain(Mat("mat_lamp_enamel"), "#17120E", 0.6f, 0.6f);
            Plain(Mat("mat_metal_dark"), "#6B4E2E", 1f, 0.6f); Plain(Mat("mat_pocket"), "#0B0908", 0f, 0.35f);
            foreach (var n in new[] { "Jukebox_neon_rosa", "Jukebox_neon_verde" }) { var m = Mat("Props/" + n); m.SetColor("_BaseColor", C("#FFC98A")); Emit(m, "#FFB066", 1.5f); }
            Plain(Mat("Props/Jukebox_cromado"), "#B98A4A", 1f, 0.75f);
            Skin(Mat("Props/Jukebox_madeira"), "dark_wood", "#7A4C30", Vector2.one, 0.7f, 0.5f, wal);
            Emit(Plain(Mat("Props/Jukebox_ambar"), "#8A4A1C", 0f, 0.35f), "#FF9440", 0.55f);
            Skin(Mat("Props/Jukebox_madeira_escura"), "lacquered_cherry_wood", "#FFFFFF", Vector2.one, 0.8f, 0.5f);

            // sofá preto -> couro marrom; estante clara -> madeira escura
            string sofa = Gray(R + "Models/sofa_02/sofa_02_albedo.png", R + "Models/sofa_02/sofa_02_leather_albedo.png", 0.42f);
            var sm = AssetDatabase.LoadAssetAtPath<Material>(R + "Models/sofa_02/sofa_02.mat"); sm.SetTexture("_BaseMap", T(sofa)); sm.SetColor("_BaseColor", C("#A8623C")); sm.SetFloat("_Smoothness", 0.7f);
            foreach (var f in Directory.GetFiles(R + "Models/vintage_cabinet_01", "*.mat")) { var vm = AssetDatabase.LoadAssetAtPath<Material>(f.Replace('\\', '/')); vm.SetFloat("_Smoothness", 0.6f); vm.SetFloat("_BumpScale", 0.6f); EditorUtility.SetDirty(vm); } EditorUtility.SetDirty(sm);
            var sh = AssetDatabase.LoadAssetAtPath<Material>(R + "Models/wooden_display_shelves_01/wooden_display_shelves_01.mat"); sh.SetColor("_BaseColor", C("#4A3024")); sh.SetFloat("_Smoothness", 0.9f); EditorUtility.SetDirty(sh);

            Skin(New("bar_madeira"), "lacquered_cherry_wood", "#FFFFFF", new Vector2(3, 0.8f), 0.85f, 0.5f);
            Skin(New("bar_marmore"), "marble_01", "#6A5B50", new Vector2(2.5f, 0.35f), 1f, 0.3f);
            Emit(Plain(New("led_quente"), "#FFD9A0", 0f, 0.2f), "#FFC27A", 3.2f);
            Glass(New("vidro"), "#F4F8FA", 0.05f, 0.96f); Glass(New("vidro_verde"), "#16301C", 0.82f, 0.93f); Glass(New("vidro_ambar"), "#5A3210", 0.8f, 0.93f);
            Glass(New("vinho"), "#4A0612", 0.93f, 0.9f).renderQueue = 2990;
            Plain(New("rolha"), "#3A0F14", 0.3f, 0.55f);
            AssetDatabase.SaveAssets();
        }

        static void Remap(string fbx, params string[] pairs)
        {
            var mi = (ModelImporter)AssetImporter.GetAtPath(fbx);
            for (int i = 0; i < pairs.Length; i += 2) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pairs[i]), AssetDatabase.LoadAssetAtPath<Material>(pairs[i + 1]));
            mi.SaveAndReimport();
        }
        public static void Remaps()
        {
            string w = R + "Models/wine_bottles_01/wine_bottles_01", l = w + "_label_", b = "wine_bottles_01_";
            Remap(w + ".fbx", b + "clearwater", l + "clearwater_crystals_01.mat", b + "ftero_vinea_01", l + "ftero_vinea_01.mat", b + "ftero_vinea_02", l + "ftero_vinea_02.mat", b + "intertwine", l + "intertwine_01.mat",
                b + "glass_clear", MP + "vidro_ambar.mat", b + "glass_green", MP + "vidro_verde.mat", b + "glass_orange", MP + "vidro_ambar.mat", b + "glass_yellow", MP + "vidro_ambar.mat",
                b + "seal_cork", MP + "rolha.mat", b + "wine_clear", MP + "vinho.mat", b + "wine_light_red", MP + "vinho.mat", b + "wine_red", MP + "vinho.mat");
            foreach (var id in new[] { "hanging_picture_frame_03", "mantel_clock_01", "vintage_cabinet_01", "vintage_grandfather_clock_01" }) Remap(R + "Models/" + id + "/" + id + ".fbx", id + "_glass", MP + "vidro.mat");
            var lamp = PM("cupula_lustre"); if (lamp == null) { lamp = new Material(AssetDatabase.LoadAssetAtPath<Material>(R + "Models/Chandelier_01/Chandelier_01.mat")); AssetDatabase.CreateAsset(lamp, MP + "cupula_lustre.mat"); }
            lamp.SetTexture("_EmissionMap", lamp.GetTexture("_BaseMap")); Emit(lamp, "#FFC88A", 1.6f);
            // cúpulas de tecido do lustre: só as áreas claras da textura acendem; o latão continua metal
            string ce = R + "Models/Chandelier_01/Chandelier_01_emissao.png";
            if (!File.Exists(ce)) { var o = Read(T(R + "Models/Chandelier_01/Chandelier_01_albedo.png")); var px = o.GetPixels(); for (int i = 0; i < px.Length; i++) { float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.68f, Mathf.Min(px[i].r, Mathf.Min(px[i].g, px[i].b)))); px[i] = new Color(k, k, k); } o.SetPixels(px); Write(o, ce); }
            var cm = AssetDatabase.LoadAssetAtPath<Material>(R + "Models/Chandelier_01/Chandelier_01.mat"); cm.SetTexture("_EmissionMap", T(ce)); Emit(cm, "#FFBE7A", 1.5f);
            Remap(R + "Models/Chandelier_01/Chandelier_01.fbx", "lamps_classic_chandelier_1", MP + "cupula_lustre.mat");
            Remap(R + "WineGlass/WineGlass.obj", "Glass", MP + "vidro.mat", "Wine", MP + "vinho.mat");
        }

        static AnimationClip Clip(string n, string newName, bool loop)
        {
            string p = R + "Character/Animations/" + n + ".fbx"; var mi = (ModelImporter)AssetImporter.GetAtPath(p); var cs = mi.defaultClipAnimations;
            cs[0].name = newName; cs[0].loopTime = loop; mi.clipAnimations = cs; mi.animationCompression = ModelImporterAnimationCompression.KeyframeReduction; mi.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().First(x => !x.name.StartsWith("__"));
        }

        public static void CharacterAssets()
        {
            string t = R + "Character/Textures/", c = R + "Character/";
            // vestido marrom -> bordô (só o tricô; pele, cinto e botas ficam intactos)
            string dress = t + "body_bordo_albedo.png";
            if (!File.Exists(dress))
            {
                var o = Read(T(t + "body_albedo.png")); var px = o.GetPixels(); int W = o.width, H = o.height;
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                {
                    float u = x / (float)W, v = 1f - y / (float)H; bool col = u > 0.333f && u < 0.667f, sleeve = v > 0.385f && v < 0.605f; if (!col && !sleeve) continue;
                    var q = px[y * W + x]; float g = q.grayscale, k = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.42f, g));
                    px[y * W + x] = Color.Lerp(q, new Color(Mathf.Clamp01(g * 2.5f), g * 0.42f, g * 0.55f), k);
                }
                o.SetPixels(px); Write(o, dress);
            }
            foreach (var n in new[] { "body", "head" })
            {
                var m = TTPremiumImport.Lit(c + n + ".mat"); m.SetTexture("_BaseMap", T(n == "body" ? dress : t + "head_albedo.png")); m.SetColor("_BaseColor", Color.white);
                m.SetTexture("_BumpMap", T(t + n + "_normal.png")); m.EnableKeyword("_NORMALMAP"); m.SetTexture("_MetallicGlossMap", T(t + n + "_mask.png")); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", n == "body" ? 0.6f : 0.75f); EditorUtility.SetDirty(m);
            }
            var h = TTPremiumImport.Lit(c + "opacity.mat"); h.SetTexture("_BaseMap", T(t + "opacity_cut_albedo.png")); h.SetColor("_BaseColor", Color.white); h.SetFloat("_AlphaClip", 1); h.EnableKeyword("_ALPHATEST_ON");
            h.SetFloat("_Cutoff", 0.35f); h.SetFloat("_Cull", 0); h.doubleSidedGI = true; h.SetFloat("_Smoothness", 0.35f); h.renderQueue = 2450; EditorUtility.SetDirty(h);
            Remap(c + "Female_Adult_11_facial.fbx", "f011_body", c + "body.mat", "f011_head", c + "head.mat", "f011_opacity", c + "opacity.mat");
            var idle = Clip("f_drink_idle", "Idle", true); var drink = Clip("f_drink_drinking", "Drink", false);
            string cp = c + "Convidada.controller"; AssetDatabase.DeleteAsset(cp); var ac = AnimatorController.CreateAnimatorControllerAtPath(cp); var sm = ac.layers[0].stateMachine;
            var a = sm.AddState("Idle"); a.motion = idle; var b = sm.AddState("Drink"); b.motion = drink; sm.defaultState = a;
            var tr = b.AddTransition(a); tr.hasExitTime = true; tr.hasFixedDuration = true; tr.exitTime = 0.95f; tr.duration = 0.55f; AssetDatabase.SaveAssets();
        }
    }
}
