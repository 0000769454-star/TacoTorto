using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TacoTorto.Gameplay;

/// <summary>Upgrade visual da cena Game, aplicado sobre os objetos existentes (colliders e transforms intactos).</summary>
public static class TacoTortoVisualUpgrade
{
    const string Folder = "Assets/Models/Soft";

    static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }

    static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

    [MenuItem("Taco Torto/1 - Arredondar cenario e iluminar")]
    public static void RoundAndLight()
    {
        EnsureFolder("Assets/Models", "Soft");
        var cache = new Dictionary<string, Mesh>();
        int count = 0;
        foreach (var rootName in new[] { "Sala", "Quadro", "Tenis", "Luzes" })
        {
            var root = GameObject.Find(rootName);
            if (root == null) continue;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || mf.sharedMesh.name != "Cube") continue;
                string n = mf.name;
                if (n == "Piso" || n == "Teto" || n.StartsWith("Parede") || n == "Superficie" || n == "Lousa" && mf.transform.parent.name == "QuadroParede" || n == "Boca") continue;
                Vector3 s = mf.transform.lossyScale;
                s = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
                float corner = 0.035f, edge = 0.015f;
                if (n.StartsWith("Borda")) { corner = 0.05f; edge = 0.022f; }
                else if (n.StartsWith("Armario_Porta")) { corner = 0.09f; edge = 0.009f; }
                else if (n.StartsWith("Armario") || n.StartsWith("Estante")) { corner = 0.10f; edge = 0.035f; }
                else if (n.StartsWith("Livro")) { corner = 0.02f; edge = 0.014f; }
                else if (n == "Tampo") { corner = 0.11f; edge = 0.018f; }
                else if (n == "Assento" || n == "Encosto") { corner = 0.13f; edge = 0.018f; }
                else if (n == "Solado") { corner = 0.13f; edge = 0.019f; }
                else if (n == "Corpo") { corner = 0.095f; edge = 0.034f; }
                else if (n == "Faixa") { corner = 0.095f; edge = 0.005f; }
                else if (n == "Lingua") { corner = 0.035f; edge = 0.019f; }
                else if (n == "Suporte" || n == "Base") { corner = 0.12f; edge = 0.012f; }
                else if (n.Contains("Moldura")) { corner = 0.12f; edge = 0.024f; }
                else if (n.StartsWith("Lampada")) { corner = 0.09f; edge = 0.024f; }

                // eixo de extrusão: o mais longo para peças finas (pernas), o mais fino para placas
                int longest = s.x >= s.y && s.x >= s.z ? 0 : (s.y >= s.z ? 1 : 2);
                int shortest = s.x <= s.y && s.x <= s.z ? 0 : (s.y <= s.z ? 1 : 2);
                float mid = s.x + s.y + s.z - s[longest] - s[shortest];
                int axis = shortest;
                if (n.StartsWith("Perna") || n.StartsWith("Pe_")) { axis = longest; corner = mid * 0.5f; edge = 0.012f; }

                string key = "M_" + s.x.ToString("F3") + "x" + s.y.ToString("F3") + "x" + s.z.ToString("F3") + "_" + corner.ToString("F3") + "_" + edge.ToString("F3") + "_" + axis;
                if (!cache.TryGetValue(key, out var mesh))
                {
                    string path = Folder + "/" + key.Replace(',', '.') + ".asset";
                    mesh = Load<Mesh>(path);
                    if (mesh == null)
                    {
                        mesh = SoftShapes.Slab(s, corner, edge, s, axis);
                        mesh.name = key;
                        AssetDatabase.CreateAsset(mesh, path);
                    }
                    cache[key] = mesh;
                }
                mf.sharedMesh = mesh;
                EditorUtility.SetDirty(mf);
                count++;
            }
        }

        Tint("mat_board_rail", new Color(0.66f, 0.40f, 0.19f), 0.38f);
        Tint("mat_wood_wall", new Color(1.25f, 0.98f, 0.78f), 0.22f);
        Tint("mat_wood_table", new Color(1.35f, 1.10f, 0.88f), 0.28f);
        Tint("mat_wall_trim", new Color(0.95f, 0.68f, 0.45f), 0.25f);
        Tint("mat_wallpaper", new Color(1.75f, 1.85f, 1.6f), 0.08f);
        Tint("mat_floor", new Color(1.3f, 1.15f, 1.0f), 0.3f);
        Tint("mat_book_blue", new Color(0.18f, 0.40f, 0.85f), 0.35f);
        Tint("mat_book_green", new Color(0.20f, 0.65f, 0.35f), 0.35f);
        Tint("mat_book_red", new Color(0.88f, 0.22f, 0.20f), 0.35f);
        Tint("mat_book_yellow", new Color(0.98f, 0.78f, 0.18f), 0.35f);
        Tint("mat_shoe_accent", new Color(0.92f, 0.20f, 0.18f), 0.4f);

        var sala = GameObject.Find("Sala").transform;
        if (sala.Find("Tapete") == null)
        {
            var size = new Vector3(3.9f, 0.014f, 2.5f);
            string path = Folder + "/Tapete.asset";
            var mesh = Load<Mesh>(path);
            if (mesh == null) { mesh = SoftShapes.Slab(size, 1.1f, 0.006f, Vector3.one, 1); AssetDatabase.CreateAsset(mesh, path); }
            var rug = ToonKit.Part("Tapete", mesh, Load<Material>("Assets/Materials/mat_rug.mat"), sala, new Vector3(0, 0.006f, 0), Vector3.one);
            rug.gameObject.isStatic = true;
        }

        // iluminação quente e macia
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.74f, 0.72f, 0.78f);
        RenderSettings.ambientEquatorColor = new Color(0.66f, 0.56f, 0.48f);
        RenderSettings.ambientGroundColor = new Color(0.34f, 0.26f, 0.20f);
        var luzes = GameObject.Find("Luzes").transform;
        foreach (var l in luzes.GetComponentsInChildren<Light>())
        {
            if (l.type == LightType.Point) { l.color = new Color(1f, 0.91f, 0.77f); l.intensity = 2.6f; l.range = 8f; EditorUtility.SetDirty(l); }
            if (l.type == LightType.Directional) { l.intensity = 1.0f; l.shadowStrength = 0.55f; EditorUtility.SetDirty(l); }
        }
        if (luzes.Find("Luz_Mesa") == null)
        {
            var go = new GameObject("Luz_Mesa");
            go.transform.SetParent(luzes, false);
            go.transform.SetPositionAndRotation(new Vector3(0.25f, 2.95f, -0.2f), Quaternion.Euler(86f, -30f, 0f));
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot; l.spotAngle = 115f; l.innerSpotAngle = 60f; l.range = 7f; l.intensity = 6f;
            l.color = new Color(1f, 0.90f, 0.72f); l.shadows = LightShadows.Soft; l.shadowStrength = 0.6f;
        }

        string profilePath = "Assets/Settings/TacoTortoGamePost.asset";
        EnsureFolder("Assets", "Settings");
        var profile = Load<VolumeProfile>(profilePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profilePath);
            var tm = Add<Tonemapping>(profile); tm.mode.Override(TonemappingMode.Neutral);
            var ca = Add<ColorAdjustments>(profile); ca.saturation.Override(14f); ca.contrast.Override(8f); ca.postExposure.Override(0.15f);
            var bl = Add<Bloom>(profile); bl.threshold.Override(1.15f); bl.intensity.Override(0.3f); bl.scatter.Override(0.65f);
            var vg = Add<Vignette>(profile); vg.intensity.Override(0.2f); vg.smoothness.Override(0.45f);
        }
        var vol = GameObject.Find("PosProcessamento");
        if (vol == null) { vol = new GameObject("PosProcessamento"); vol.transform.SetParent(luzes, false); }
        var v = vol.GetComponent<Volume>() ?? vol.AddComponent<Volume>();
        v.isGlobal = true; v.priority = 5; v.sharedProfile = profile;
        var cam = Camera.main;
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        EditorUtility.SetDirty(data);

        Save();
        Debug.Log("[TacoTorto] malhas arredondadas: " + count);
    }

    static T Add<T>(VolumeProfile p) where T : VolumeComponent
    {
        var c = p.Add<T>(false);
        c.name = typeof(T).Name;
        AssetDatabase.AddObjectToAsset(c, p);
        return c;
    }

    static void Tint(string name, Color c, float smooth)
    {
        var m = Load<Material>("Assets/Materials/" + name + ".mat");
        if (m == null) return;
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smooth);
        EditorUtility.SetDirty(m);
    }

    public static void Save()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }
}
