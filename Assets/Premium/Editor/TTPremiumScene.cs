using System.IO;
using System.Linq;
using TacoTorto.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TacoTorto.EditorTools
{
    /// <summary>
    /// Monta o clube premium na cena Game. Pode ser executado de novo: recria só "Clube_Premium".
    /// Os objetos antigos são apenas desativados. Não toca em física, bolas nem scripts de jogo.
    /// </summary>
    public static class TTPremiumScene
    {
        const string R = TTPremiumLook.R;
        static Transform root, solids;
        static Material PM(string n) { return TTPremiumLook.PM(n); }

        static GameObject Put(string id, Vector3 p, float yaw, float scale = 1f, bool solid = false, string name = null)
        {
            var pivot = new GameObject(name ?? id); pivot.transform.SetParent(root, false);
            var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(R + "Models/" + id + "/" + id + ".fbx")); g.transform.SetParent(pivot.transform, false);
            pivot.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); pivot.transform.localScale = Vector3.one * scale;
            foreach (var r in g.GetComponentsInChildren<Renderer>()) { GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic); r.shadowCastingMode = r.bounds.size.magnitude < 0.9f ? ShadowCastingMode.Off : ShadowCastingMode.On; }
            if (solid) Solid(pivot); return pivot;
        }
        static void Solid(GameObject g)
        {
            var rs = g.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            var c = new GameObject("Col_" + g.name).AddComponent<BoxCollider>(); c.transform.SetParent(solids, false); c.transform.position = b.center; c.size = b.size;
        }
        static GameObject Box(string n, Vector3 c, Vector3 s, Material m, bool solid = false, PrimitiveType t = PrimitiveType.Cube)
        {
            var g = GameObject.CreatePrimitive(t); Object.DestroyImmediate(g.GetComponent<Collider>()); g.name = n; g.transform.SetParent(root, false); g.transform.position = c; g.transform.localScale = s;
            g.GetComponent<Renderer>().sharedMaterial = m; g.isStatic = true; if (solid) Solid(g); return g;
        }
        static Light Lamp(string n, Vector3 p, float i, float range, string col = "#FFC58A", LightType t = LightType.Point, float ang = 60f, Vector3 eul = default(Vector3))
        {
            var l = new GameObject("Luz_" + n).AddComponent<Light>(); l.transform.SetParent(root, false); l.transform.position = p; l.transform.eulerAngles = eul; l.type = t; l.intensity = i; l.range = range;
            l.color = TTPremiumLook.C(col); l.spotAngle = ang; l.innerSpotAngle = ang * 0.4f; l.shadows = LightShadows.None; l.gameObject.AddComponent<UniversalAdditionalLightData>(); return l;
        }
        static void Off(Transform t) { if (t != null) { t.gameObject.SetActive(false); EditorUtility.SetDirty(t.gameObject); } }

        static void Shelf(Vector3 p, float yaw, int seed)
        {
            const float k = 1.25f; Put("wooden_display_shelves_01", p, yaw, k, true, "Estante"); var q = Quaternion.Euler(0, yaw, 0);
            for (int c = 0; c < 3; c++) for (int r = 0; r < 3; r++)
            {
                Vector3 w = p + q * (new Vector3((c - 1) * 0.345f, 0.415f + r * 0.378f, 0.02f) * k); int pick = new[] { 1, 0, 2, 3, 2 }[(c + r * 2 + seed) % 5];
                if (pick == 0) Put("book_encyclopedia_set_01", w + q * new Vector3(0.16f, 0, 0), yaw, 0.58f, false, "Livros");
                else if (pick == 1 || pick == 3) Put("wine_bottles_01", w + q * new Vector3(0.16f, 0, 0.02f), yaw, 1f, false, "Garrafas").transform.localScale = new Vector3(0.52f, 1f, 1f);
                else if (pick == 2) Put("brass_vase_03", w, yaw, 1.25f, false, "Vaso");
                else Put("mantel_clock_01", w, yaw, 0.95f, false, "Relogio_Mesa");
            }
            for (int r = 0; r < 3; r++)
            {
                var led = Box("Led", p + q * new Vector3(0, (0.765f + r * 0.378f) * k - 0.012f, 0.13f * k), new Vector3(1.2f, 0.008f, 0.012f), PM("led_quente"));
                led.transform.rotation = q; led.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            Lamp("Estante", p + q * new Vector3(0, 1.15f, 0.42f), 1.1f, 2.0f, "#FFB871");
        }
        static void Picture(string id, Vector3 p, float yaw, float scale, float ang = 75f)
        {
            Put(id, p, yaw, scale, false, "Quadro_" + id); if (ang <= 0f) return; var n = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            Lamp("Quadro", p + n * 0.75f + Vector3.up * 0.75f, 3.2f * (ang > 90f ? 1.1f : 1f), ang > 90f ? 3.2f : 2.6f, "#FFD2A0", LightType.Spot, ang, Quaternion.LookRotation(-n - Vector3.up).eulerAngles);
        }
        static GameObject GlassAt(Vector3 p, Transform parent)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(R + "WineGlass/WineGlass.obj")); g.name = "Taca_Vinho"; g.transform.SetParent(parent, false); g.transform.position = p;
            foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off; return g;
        }

        public static string Build()
        {
            var salao = GameObject.Find("Salao").transform; var old = salao.Find("Clube_Premium"); if (old != null) Object.DestroyImmediate(old.gameObject);
            root = new GameObject("Clube_Premium").transform; root.SetParent(salao, false); solids = new GameObject("Colisores_Moveis").transform; solids.SetParent(root, false);
            var dec = salao.Find("Decoracao");
            foreach (Transform t in dec)
            {
                if (t.name.StartsWith("Banqueta") || t.name == "Lousa" || t.name.StartsWith("Quadro")) Off(t);
                else if (t.name == "Arandela") foreach (var r in t.GetComponentsInChildren<Renderer>()) r.enabled = false;
            }
            foreach (var g in EditorSceneManager.GetActiveScene().GetRootGameObjects()) if (g.name == "Dama") Off(g.transform);

            // banquetas nos mesmos lugares (os colisores originais continuam valendo)
            Put("bar_chair_round_01", new Vector3(-0.75f, 0, 1.65f), 200, 0.95f); Put("bar_chair_round_01", new Vector3(0.85f, 0, 1.78f), 170, 0.95f);

            // parede +X (fundo da visão de mira): estantes iluminadas ao lado da jukebox e quadros
            Shelf(new Vector3(4.74f, 0, 0.78f), -90, 1); Shelf(new Vector3(4.74f, 0, -2.0f), -90, 3);
            Picture("fancy_picture_frame_01", new Vector3(4.97f, 2.42f, -0.6f), -90, 2.0f, 125f);
            Picture("fancy_picture_frame_02", new Vector3(4.97f, 2.62f, 0.78f), -90, 1.15f, 0f); Picture("fancy_picture_frame_02", new Vector3(4.97f, 2.62f, -2.0f), -90, 1.15f, 0f);
            Put("vintage_grandfather_clock_01", new Vector3(4.66f, 0, 3.1f), -110, 1f, true);

            // parede +Z: chesterfield, aparador com bronzes e quadros
            Put("sofa_02", new Vector3(2.75f, 0, 3.12f), 180, 1.08f, true); Put("side_table_tall_01", new Vector3(1.5f, 0, 3.25f), 0, 0.95f); Put("brass_vase_01", new Vector3(1.5f, 0.722f, 3.25f), 0, 0.75f);
            Put("modern_wooden_cabinet", new Vector3(-0.35f, 0, 3.26f), 180, 1f, true); Put("horse_head", new Vector3(-1.2f, 0.68f, 3.24f), 160, 1.1f);
            Put("marble_bust_01", new Vector3(0.5f, 0.68f, 3.26f), 195, 0.95f); Put("mantel_clock_01", new Vector3(-0.35f, 0.68f, 3.22f), 180, 1.35f);
            Picture("fancy_picture_frame_01", new Vector3(2.75f, 2.15f, 3.57f), 180, 2.4f); Picture("fancy_picture_frame_02", new Vector3(-0.35f, 2.2f, 3.57f), 180, 1.5f);
            Put("mid_century_lounge_chair", new Vector3(-4.35f, 0, 2.55f), 130, 0.95f, true);

            // parede -X: segundo sofá
            Put("sofa_02", new Vector3(-5.02f, 0, 0f), 90, 1.08f, true); Put("side_table_tall_01", new Vector3(-5.1f, 0, 1.3f), 0, 0.95f); Put("brass_candleholders", new Vector3(-5.1f, 0.722f, 1.3f), 90, 0.42f);
            Picture("fancy_picture_frame_01", new Vector3(-5.5f, 2.15f, 0f), 90, 2.4f, 125f); Picture("hanging_picture_frame_03", new Vector3(-5.5f, 2.1f, 1.75f), 90, 1.4f, 0f); Picture("hanging_picture_frame_03", new Vector3(-5.5f, 2.1f, -1.75f), 90, 1.4f, 0f);

            Bar(); Lounge();

            // arandelas de bronze
            Put("industrial_wall_sconce", new Vector3(4.97f, 1.9f, -3.2f), -90, 1.1f); Put("industrial_wall_sconce", new Vector3(-3.5f, 1.9f, 3.57f), 180, 1.1f); Put("industrial_wall_sconce", new Vector3(4.1f, 1.9f, 3.57f), 180, 1.1f);

            // spots embutidos no teto
            foreach (var p in new[] { new Vector2(-3.6f, -0.9f), new Vector2(0f, -2.3f), new Vector2(3.5f, -0.6f), new Vector2(3.2f, 2.1f), new Vector2(-0.4f, 2.4f) })
            {
                Box("Spot_Teto", new Vector3(p.x, 3.298f, p.y), new Vector3(0.13f, 0.004f, 0.13f), PM("led_quente"), false, PrimitiveType.Cylinder).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                Lamp("Teto", new Vector3(p.x, 3.2f, p.y), 9f, 5.5f, "#FFD0A0", LightType.Spot, 115f, new Vector3(90, 0, 0));
            }
            var rug = salao.Find("Sala/Tapete"); rug.localScale = new Vector3(6.2f, 0.012f, 4.5f); EditorUtility.SetDirty(rug);

            Lighting(salao); Guest();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveOpenScenes();
            long tri = 0; foreach (var f in root.GetComponentsInChildren<MeshFilter>()) for (int i = 0; i < f.sharedMesh.subMeshCount; i++) tri += f.sharedMesh.GetIndexCount(i) / 3;
            return "renderers " + root.GetComponentsInChildren<Renderer>().Length + " tris " + tri + " luzes " + root.GetComponentsInChildren<Light>().Length;
        }

        static void Bar()
        {
            Material wood = PM("bar_madeira"), gold = TTPremiumLook.Mat("mat_gold");
            Put("vintage_cabinet_01", new Vector3(-0.9f, 0, -4.88f), 0, 1.12f, true); Shelf(new Vector3(-2.75f, 0, -4.97f), 0, 2); Shelf(new Vector3(0.95f, 0, -4.97f), 0, 4);
            Box("Balcao_Corpo", new Vector3(-0.9f, 0.52f, -3.75f), new Vector3(4.3f, 1.04f, 0.5f), wood, true); Box("Balcao_Tampo", new Vector3(-0.9f, 1.07f, -3.72f), new Vector3(4.5f, 0.06f, 0.68f), PM("bar_marmore"));
            Box("Balcao_Friso", new Vector3(-0.9f, 1.02f, -3.49f), new Vector3(4.32f, 0.02f, 0.02f), gold); Box("Balcao_ApoioPe", new Vector3(-0.9f, 0.2f, -3.4f), new Vector3(4.2f, 0.035f, 0.035f), gold);
            Box("Balcao_Rodape", new Vector3(-0.9f, 0.05f, -3.74f), new Vector3(4.34f, 0.1f, 0.54f), gold);
            for (int i = 0; i < 6; i++) Box("Balcao_Almofada", new Vector3(-2.7f + i * 0.72f, 0.56f, -3.495f), new Vector3(0.6f, 0.7f, 0.02f), wood);
            for (int i = 0; i < 4; i++) Put("bar_chair_round_01", new Vector3(-2.4f + i, 0, -3.02f), 168 + i * 9, 1f, true);
            Put("wine_bottles_01", new Vector3(-1.9f, 1.1f, -3.8f), 8, 1f); Put("brass_candleholders", new Vector3(0.55f, 1.1f, -3.78f), 0, 0.5f);
            for (int i = 0; i < 4; i++) GlassAt(new Vector3(-0.95f + i * 0.13f, 1.1f, -3.66f - (i % 2) * 0.08f), root);
            for (int i = 0; i < 2; i++) Lamp("Bar", new Vector3(-2.1f + i * 2.4f, 2.5f, -3.4f), 3.2f, 4.2f, "#FFC58A", LightType.Spot, 95f, new Vector3(90, 0, 0));
        }

        static void Lounge()
        {
            Put("gothic_coffee_table", new Vector3(3.5f, 0, -3.55f), 0, 0.72f, true); Put("sofa_02", new Vector3(3.5f, 0, -4.72f), 0, 1.08f, true);
            Put("mid_century_lounge_chair", new Vector3(2.2f, 0, -3.45f), 75, 0.95f, true); Put("Ottoman_01", new Vector3(3.5f, 0, -2.6f), 8, 0.7f, true);
            Put("wine_bottles_01", new Vector3(3.6f, 0.405f, -3.5f), 20, 0.9f); GlassAt(new Vector3(3.15f, 0.405f, -3.35f), root); GlassAt(new Vector3(3.85f, 0.405f, -3.75f), root);
            Put("Chandelier_01", new Vector3(3.5f, 3.3f, -3.5f), 20, 1.25f); Lamp("Lustre", new Vector3(3.5f, 2.35f, -3.5f), 3.2f, 5.5f, "#FFC98F");
            Put("Chandelier_01", new Vector3(-4.0f, 3.3f, 2.2f), 0, 1.1f); Lamp("Lustre", new Vector3(-4.0f, 2.4f, 2.2f), 2.4f, 4.5f, "#FFC98F");
            Picture("fancy_picture_frame_01", new Vector3(3.5f, 2.1f, -5.2f), 0, 2.2f);
            Put("dining_chair_02", new Vector3(-4.9f, 0, -2.75f), 110, 1f, true); Put("dining_chair_02", new Vector3(-4.9f, 0, -4.15f), 70, 1f, true);
            Put("side_table_tall_01", new Vector3(-4.95f, 0, -3.45f), 0, 1f, true); Put("brass_vase_03", new Vector3(-4.95f, 0.76f, -3.45f), 0, 1.2f);
        }

        static void Lighting(Transform salao)
        {
            var c = salao.Find("Luzes/Contraluz").GetComponent<Light>(); c.color = TTPremiumLook.C("#FFB27A"); c.intensity = 2.2f; EditorUtility.SetDirty(c);
            foreach (var l in salao.Find("Luminarias").GetComponentsInChildren<Light>())
            {   // três sombras de 1024 cabem no atlas de 2048
                var so = new SerializedObject(l.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>()); so.FindProperty("m_AdditionalLightsShadowResolutionTier").intValue = 1; so.ApplyModifiedPropertiesWithoutUndo();
            }
            var s = salao.Find("Luzes/SondaReflexo").GetComponent<ReflectionProbe>(); RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = AssetDatabase.LoadAssetAtPath<Cubemap>(R + "HDRI/wooden_lounge_2k.hdr"); RenderSettings.reflectionIntensity = 0.5f;
            // sonda: reflexo fotografado do próprio salão já montado (estático, sem custo por quadro)
            string cube = R + "HDRI/salao_reflexo.exr"; s.mode = ReflectionProbeMode.Baked; s.resolution = 256; s.hdr = true; s.clearFlags = ReflectionProbeClearFlags.SolidColor; s.backgroundColor = Color.black; s.transform.position = new Vector3(0f, 1.6f, -0.4f); s.size = new Vector3(12.5f, 4.4f, 11f); s.blendDistance = 0f; s.center = new Vector3(-0.25f, 0.05f, -0.4f); s.boxProjection = true; s.intensity = 0.9f;
            Lightmapping.BakeReflectionProbe(s, cube); AssetDatabase.ImportAsset(cube); var tx = AssetDatabase.LoadAssetAtPath<Texture>(cube); s.mode = ReflectionProbeMode.Custom; s.customBakedTexture = tx; EditorUtility.SetDirty(s);
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = TTPremiumLook.C("#8A6E58"); RenderSettings.ambientEquatorColor = TTPremiumLook.C("#6E5644"); RenderSettings.ambientGroundColor = TTPremiumLook.C("#4A382B");
            RenderSettings.fogColor = TTPremiumLook.C("#1A120C"); RenderSettings.fogDensity = 0.02f;
        }

        static Transform Deep(Transform t, string n) { return t.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == n); }
        public static Vector3 GripOffset = new Vector3(0f, -0.085f, 0f);
        static void Guest()
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(R + "Character/Female_Adult_11_facial.fbx")); g.name = "Convidada"; g.transform.SetParent(root, false);
            g.transform.SetPositionAndRotation(new Vector3(3.35f, 0f, 1.75f), Quaternion.Euler(0, 242, 0));
            var an = g.GetComponent<Animator>(); if (an == null) an = g.AddComponent<Animator>();
            an.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(R + "Character/Convidada.controller"); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            AssetDatabase.LoadAllAssetsAtPath(R + "Character/Animations/f_drink_idle.fbx").OfType<AnimationClip>().First(x => !x.name.StartsWith("__")).SampleAnimation(g, 0f);
            var hand = Deep(g.transform, "Bip01 R Hand"); Vector3 grip = (Deep(hand, "Bip01 R Finger02").position + Deep(hand, "Bip01 R Finger12").position + Deep(hand, "Bip01 R Finger22").position) / 3f;
            var gl = GlassAt(grip + GripOffset, hand); gl.transform.SetPositionAndRotation(grip + GripOffset, Quaternion.identity); gl.name = "Taca";
            var cg = g.AddComponent<ClubGuest>(); cg.animator = an; cg.face = g.GetComponentInChildren<SkinnedMeshRenderer>(); cg.head = Deep(g.transform, "Bip01 Head"); cg.glass = gl.transform; cg.mouth = Deep(g.transform, "Bip01 MBottomLip");
            Lamp("Convidada", g.transform.position + new Vector3(-0.75f, 2.05f, -0.75f), 1.1f, 2.4f, "#FFD6AE");
        }

        /// <summary>Custo médio de um quadro 1080p (ms), com a GPU sincronizada a cada quadro.</summary>
        public static float Bench(Vector3 pos, Vector3 look, float fov, int frames = 25)
        {
            var go = new GameObject("__bench"); var cam = go.AddComponent<Camera>(); var d = go.AddComponent<UniversalAdditionalCameraData>(); d.renderPostProcessing = true; cam.fieldOfView = fov; cam.nearClipPlane = 0.03f; cam.allowHDR = true; go.transform.position = pos; go.transform.LookAt(look);
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt; var t = new Texture2D(4, 4, TextureFormat.RGB24, false); var w = new System.Diagnostics.Stopwatch();
            for (int i = 0; i < frames + 5; i++) { if (i == 5) w.Start(); cam.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 4, 4), 0, 0); RenderTexture.active = null; }
            w.Stop(); cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(t); Object.DestroyImmediate(go); return w.ElapsedMilliseconds / (float)frames;
        }

        /// <summary>Foto de conferência com pós-processamento, de qualquer ponto da sala.</summary>
        public static string Shot(string file, Vector3 pos, Vector3 look, float fov, int w = 1280, int h = 720)
        {
            var go = new GameObject("__cam"); var cam = go.AddComponent<Camera>(); var d = go.AddComponent<UniversalAdditionalCameraData>(); d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cam.fieldOfView = fov; cam.nearClipPlane = 0.03f; cam.allowHDR = true; go.transform.position = pos; go.transform.LookAt(look);
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt; cam.Render(); cam.Render(); RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); RenderTexture.active = null;
            File.WriteAllBytes("C:/TacoTorto/Captures/" + file + ".png", t.EncodeToPNG()); cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(t); Object.DestroyImmediate(go); return file;
        }
    }
}
