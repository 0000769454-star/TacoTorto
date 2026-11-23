#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using TacoTorto.Core;

namespace TacoTorto.EditorTools
{
    /// <summary>
    /// Constrói a cena do menu principal (salão de sinuca 3D + interface) de forma idempotente.
    /// Menu: Taco Torto > Construir cena do menu principal.
    /// </summary>
    public static partial class TTMenuBuilder
    {
        public const string OldScenePath = "Assets/Scenes/SampleScene.unity";
        public const string ScenePath = "Assets/Scenes/MainMenu.unity";
        const string MatDir = "Assets/Materials/";
        const string ModelDir = "Assets/Models/";

        // gordura do salão
        const float TableTop = 0.80f;
        const float BallR = 0.0286f;

        static Scene scene;
        static Camera cam;
        static MenuCameraRigRef rigRef;

        // objetos criados no mundo que a UI/ligações precisam
        static Transform ballRoot;
        static readonly List<Transform> balls = new List<Transform>();
        static readonly List<Component> lampSways = new List<Component>();

        class MenuCameraRigRef { }

        [MenuItem("Taco Torto/Construir cena do menu principal")]
        public static void BuildMenu() { Debug.Log(Build()); }

        public static string Build()
        {
            balls.Clear();
            lampSways.Clear();
            TTFontTool.Generate();
            PrepareScene();
            TuneMaterials();
            BuildWorld();
            BuildAudio();
            BuildUI();
            Finish();
            return "Cena do menu construída em " + ScenePath;
        }

        // ------------------------------------------------------------------ cena

        static void PrepareScene()
        {
            if (!System.IO.File.Exists(ScenePath) && System.IO.File.Exists(OldScenePath))
            {
                string err = AssetDatabase.MoveAsset(OldScenePath, ScenePath);
                if (!string.IsNullOrEmpty(err)) Debug.LogWarning("Renomear cena: " + err);
            }
            string open = System.IO.File.Exists(ScenePath) ? ScenePath : OldScenePath;
            scene = EditorSceneManager.OpenScene(open, OpenSceneMode.Single);

            foreach (var go in scene.GetRootGameObjects())
            {
                if (go.name == "Main Camera" || go.name == "Global Volume") continue;
                Object.DestroyImmediate(go);
            }

            var camGo = GameObject.Find("Main Camera");
            if (camGo == null)
            {
                camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                camGo.tag = "MainCamera";
            }
            cam = camGo.GetComponent<Camera>();
            if (camGo.GetComponent<AudioListener>() == null) camGo.AddComponent<AudioListener>();
        }

        static void Finish()
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ materiais

        static Material M(string n)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "mat_" + n + ".mat");
            if (m == null) Debug.LogWarning("Material ausente: mat_" + n);
            return m;
        }

        static void Tune(string n, float smooth, float metal = 0f, float tileX = 0f, float tileY = 0f)
        {
            var m = M(n);
            if (m == null) return;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            if (tileX > 0f) m.SetTextureScale("_BaseMap", new Vector2(tileX, tileY));
            EditorUtility.SetDirty(m);
        }

        static void Emit(string n, Color color, float intensity)
        {
            var m = M(n);
            if (m == null) return;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * intensity);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(m);
        }

        static void TuneMaterials()
        {
            Tune("floor", 0.42f, 0f, 6f, 5f);
            Tune("wallpaper", 0.12f, 0f, 4f, 1.4f);
            Tune("wood_wall", 0.38f, 0f, 4f, 1f);
            Tune("wall_trim", 0.55f);
            Tune("wood_table", 0.52f, 0f, 1f, 1f);
            Tune("felt", 0.06f, 0f, 3f, 2f);
            Tune("cushion", 0.06f);
            Tune("rug", 0.05f, 0f, 1f, 1f);
            Tune("chalkboard", 0.05f);
            Tune("gold", 0.82f, 0.95f);
            Tune("lamp_enamel", 0.72f);
            Tune("lamp_inner", 0.25f);
            Tune("pocket", 0.05f);
            Tune("leather", 0.4f);
            Tune("stool_leather", 0.5f);
            Tune("metal_dark", 0.55f, 0.85f);
            Tune("cord", 0.2f);
            Tune("ceiling", 0.1f);
            Tune("cue_dark", 0.6f);
            Tune("cue_maple", 0.55f);
            Tune("cue_tip", 0.15f);
            Tune("cue_ferrule", 0.7f);
            Tune("cue_rubber", 0.3f);
            Tune("pearl", 0.8f);
            for (int i = 0; i <= 15; i++) Tune("ball_" + i.ToString("00"), 0.93f);
            Emit("bulb", new Color(1f, 0.78f, 0.45f), 3f);
            Emit("lamp_inner", new Color(0.95f, 0.55f, 0.2f), 0.9f);
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ helpers de cena

        static GameObject Prim(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat,
            Vector3 euler = default(Vector3), bool isStatic = true, bool castShadow = true)
        {
            var go = GameObject.CreatePrimitive(t);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            if (!castShadow) r.shadowCastingMode = ShadowCastingMode.Off;
            if (isStatic) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        static GameObject MeshObj(string name, Transform parent, Mesh mesh, Material[] mats, Vector3 pos, Vector3 euler,
            Vector3 scale, bool isStatic = true)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterials = mats;
            if (isStatic) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go;
        }

        static Transform Group(string name, Transform parent, Vector3 pos, Vector3 euler = default(Vector3))
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            return go.transform;
        }

        static Light MakeLight(string name, Transform parent, LightType type, Vector3 pos, Vector3 euler, Color color,
            float intensity, float range, float spotAngle = 90f, bool shadows = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            var l = go.AddComponent<Light>();
            l.type = type;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            if (type == LightType.Spot) { l.spotAngle = spotAngle; l.innerSpotAngle = spotAngle * 0.55f; }
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            l.shadowStrength = 0.92f;
            l.shadowBias = 0.02f;
            l.shadowNormalBias = 0.4f;
            return l;
        }

        static Mesh SaveMesh(Mesh mesh, string name)
        {
            string path = ModelDir + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        // Prisma convexo extrudado ao longo de X (perfil em (profundidade z, altura y)).
        static Mesh Prism(string name, Vector2[] profile, float length)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float hx = length * 0.5f;
            var centroid = Vector3.zero;
            foreach (var p in profile) centroid += new Vector3(0f, p.y, p.x);
            centroid /= profile.Length;

            void Face(params Vector3[] poly)
            {
                var center = Vector3.zero;
                foreach (var p in poly) center += p;
                center /= poly.Length;
                var n = Vector3.Cross(poly[1] - poly[0], poly[2] - poly[0]);
                bool flip = Vector3.Dot(n, center - centroid) < 0f;
                int start = verts.Count;
                foreach (var p in poly) { verts.Add(p); uvs.Add(new Vector2(p.x * 2.4f, p.y * 6f + p.z * 6f)); }
                for (int i = 1; i < poly.Length - 1; i++)
                {
                    if (flip) { tris.Add(start); tris.Add(start + i + 1); tris.Add(start + i); }
                    else { tris.Add(start); tris.Add(start + i); tris.Add(start + i + 1); }
                }
            }

            for (int i = 0; i < profile.Length; i++)
            {
                var a = profile[i];
                var b = profile[(i + 1) % profile.Length];
                Face(new Vector3(-hx, a.y, a.x), new Vector3(hx, a.y, a.x), new Vector3(hx, b.y, b.x), new Vector3(-hx, b.y, b.x));
            }
            var capL = new Vector3[profile.Length];
            var capR = new Vector3[profile.Length];
            for (int i = 0; i < profile.Length; i++)
            {
                capL[i] = new Vector3(-hx, profile[i].y, profile[i].x);
                capR[i] = new Vector3(hx, profile[i].y, profile[i].x);
            }
            Face(capL);
            Face(capR);

            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
#endif
