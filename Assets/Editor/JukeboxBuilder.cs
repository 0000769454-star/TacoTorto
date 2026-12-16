using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

/// <summary>
/// Gera um modelo 3D de jukebox (malhas procedurais) e o prefab Assets/Prefabs/Jukebox.prefab.
/// Menu: Tools > Taco Torto > Reconstruir Jukebox
/// </summary>
public static class JukeboxBuilder
{
    class MB
    {
        public List<Vector3> v = new List<Vector3>();
        public List<Vector3> n = new List<Vector3>();
        public List<Vector2> uv = new List<Vector2>();
        public List<int> t = new List<int>();

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 nrm)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), nrm) < 0f) { Vector3 tmp = b; b = c; c = tmp; }
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            n.Add(nrm); n.Add(nrm); n.Add(nrm);
            uv.Add(new Vector2(a.x, a.y)); uv.Add(new Vector2(b.x, b.y)); uv.Add(new Vector2(c.x, c.y));
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 nrm)
        {
            Tri(a, b, c, nrm);
            Tri(a, c, d, nrm);
        }

        public Mesh Build(string name)
        {
            var m = new Mesh();
            m.name = name;
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }
    }

    static List<Vector2> Arch(float hw, float yb, float ys, int seg)
    {
        var p = new List<Vector2>();
        p.Add(new Vector2(-hw, yb));
        p.Add(new Vector2(hw, yb));
        for (int i = 0; i <= seg; i++)
        {
            float a = Mathf.PI * i / seg;
            p.Add(new Vector2(hw * Mathf.Cos(a), ys + hw * Mathf.Sin(a)));
        }
        return p;
    }

    static Vector3 P(Vector2 p, float z) { return new Vector3(p.x, p.y, z); }

    static Vector3 EdgeNormal(Vector2 a, Vector2 b)
    {
        Vector2 d = (b - a).normalized;
        return new Vector3(d.y, -d.x, 0f);
    }

    static void Walls(MB mb, List<Vector2> poly, float z0, float z1, bool outward)
    {
        for (int i = 0; i < poly.Count; i++)
        {
            Vector2 a = poly[i], b = poly[(i + 1) % poly.Count];
            Vector3 nrm = EdgeNormal(a, b);
            if (!outward) nrm = -nrm;
            mb.Quad(P(a, z1), P(b, z1), P(b, z0), P(a, z0), nrm);
        }
    }

    static Mesh Solid(string name, List<Vector2> poly, float z0, float z1)
    {
        var mb = new MB();
        Vector2 c = Vector2.zero;
        foreach (var q in poly) c += q;
        c /= poly.Count;
        for (int i = 0; i < poly.Count; i++)
        {
            Vector2 a = poly[i], b = poly[(i + 1) % poly.Count];
            mb.Tri(P(c, z1), P(a, z1), P(b, z1), Vector3.forward);
            mb.Tri(P(c, z0), P(a, z0), P(b, z0), Vector3.back);
        }
        Walls(mb, poly, z0, z1, true);
        return mb.Build(name);
    }

    static Mesh Fill(string name, List<Vector2> poly, float z)
    {
        var mb = new MB();
        Vector2 c = Vector2.zero;
        foreach (var q in poly) c += q;
        c /= poly.Count;
        for (int i = 0; i < poly.Count; i++)
            mb.Tri(P(c, z), P(poly[i], z), P(poly[(i + 1) % poly.Count], z), Vector3.forward);
        return mb.Build(name);
    }

    static Mesh Ring(string name, List<Vector2> outer, List<Vector2> inner, float z0, float z1)
    {
        var mb = new MB();
        for (int i = 0; i < outer.Count; i++)
        {
            int j = (i + 1) % outer.Count;
            mb.Quad(P(outer[i], z1), P(outer[j], z1), P(inner[j], z1), P(inner[i], z1), Vector3.forward);
        }
        Walls(mb, outer, z0, z1, true);
        Walls(mb, inner, z0, z1, false);
        return mb.Build(name);
    }

    static Material Mat(string name, Color col, Color emis, float metal, float smooth)
    {
        string p = "Assets/Materials/Jukebox/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, p);
        }
        m.color = col;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (emis.maxColorComponent > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emis);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Folder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }

    static GameObject MeshPart(GameObject root, string name, Mesh mesh, Material mat)
    {
        AssetDatabase.CreateAsset(mesh, "Assets/Models/Jukebox/" + name + ".asset");
        var g = new GameObject(name);
        g.transform.SetParent(root.transform, false);
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        g.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return g;
    }

    static GameObject Prim(GameObject root, string name, PrimitiveType type, Vector3 pos, Vector3 rot, Vector3 scl, Material mat)
    {
        var g = GameObject.CreatePrimitive(type);
        g.name = name;
        g.transform.SetParent(root.transform, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = Quaternion.Euler(rot);
        g.transform.localScale = scl;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        var c = g.GetComponent<Collider>();
        if (c != null) Object.DestroyImmediate(c);
        return g;
    }

    [MenuItem("Tools/Taco Torto/Reconstruir Jukebox")]
    public static string Build()
    {
        Folder("Assets", "Materials"); Folder("Assets/Materials", "Jukebox");
        Folder("Assets", "Models"); Folder("Assets/Models", "Jukebox");
        Folder("Assets", "Prefabs");

        // guarda configuracao da jukebox antiga
        Vector3 pos = new Vector3(6.7f, 0.2f, 0.6f);
        Quaternion rot = Quaternion.Euler(0f, -90f, 0f);
        Transform parent = null;
        AudioClip[] tracks = null; string[] titles = null;
        var old = GameObject.Find("Jukebox_Varanda");
        if (old != null)
        {
            pos = old.transform.position; rot = old.transform.rotation; parent = old.transform.parent;
            var oj = old.GetComponent<Rancho.Jukebox>();
            if (oj != null) { tracks = oj.tracks; titles = oj.titles; }
            Undo.DestroyObjectImmediate(old);
        }
        if (tracks == null)
        {
            string[] paths = { "Assets/Audio/Music/music_rancho_boogie.wav", "Assets/Audio/Music/music_valsa_rancho.wav",
                               "Assets/Audio/Music/music_viola_caipira.wav", "Assets/Audio/Music/music_menu_lounge.wav" };
            tracks = new AudioClip[paths.Length];
            for (int i = 0; i < paths.Length; i++) tracks[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(paths[i]);
            titles = new string[] { "Rancho Boogie", "Valsa do Rancho", "Viola Caipira", "Lounge do Menu" };
        }

        var wood   = Mat("Jukebox_Madeira", new Color(0.42f, 0.2f, 0.08f), Color.black, 0f, 0.4f);
        var panel  = Mat("Jukebox_Painel", new Color(0.16f, 0.08f, 0.04f), Color.black, 0f, 0.3f);
        var dark   = Mat("Jukebox_Escuro", new Color(0.07f, 0.06f, 0.06f), Color.black, 0f, 0.3f);
        var chrome = Mat("Jukebox_Cromado", new Color(0.85f, 0.85f, 0.88f), Color.black, 0.95f, 0.85f);
        var gold   = Mat("Jukebox_Dourado", new Color(0.9f, 0.7f, 0.25f), Color.black, 0.9f, 0.7f);
        var glass  = Mat("Jukebox_Visor", new Color(1f, 0.7f, 0.25f), new Color(1.3f, 0.75f, 0.25f), 0f, 0.6f);
        var vinylM = Mat("Jukebox_Vinil", new Color(0.03f, 0.03f, 0.03f), Color.black, 0f, 0.7f);
        var labelM = Mat("Jukebox_Rotulo", new Color(0.85f, 0.12f, 0.1f), Color.black, 0f, 0.4f);
        var neonR  = Mat("Jukebox_NeonVermelho", new Color(1f, 0.15f, 0.1f), new Color(2.4f, 0.2f, 0.15f), 0f, 0.5f);
        var neonB  = Mat("Jukebox_NeonAzul", new Color(0.1f, 0.5f, 1f), new Color(0.2f, 0.9f, 2.4f), 0f, 0.5f);
        var btnG   = Mat("Jukebox_BotaoVerde", new Color(0.2f, 0.9f, 0.3f), new Color(0.3f, 1.8f, 0.4f), 0f, 0.6f);
        var btnY   = Mat("Jukebox_BotaoAmarelo", new Color(1f, 0.85f, 0.2f), new Color(2f, 1.5f, 0.3f), 0f, 0.6f);

        var root = new GameObject("Jukebox_Varanda");
        Undo.RegisterCreatedObjectUndo(root, "Criar Jukebox");
        if (parent != null) root.transform.SetParent(parent, true);
        root.transform.position = pos;
        root.transform.rotation = rot;

        const int S = 24;
        // corpo de madeira em arco
        MeshPart(root, "Corpo", Solid("Corpo", Arch(0.45f, 0.1f, 1.25f, S), -0.28f, 0.28f), wood);
        // moldura cromada
        MeshPart(root, "Moldura", Ring("Moldura", Arch(0.46f, 0.1f, 1.25f, S), Arch(0.40f, 0.16f, 1.25f, S), 0.27f, 0.31f), chrome);
        // painel frontal escuro
        MeshPart(root, "Painel", Fill("Painel", Arch(0.40f, 0.16f, 1.25f, S), 0.282f), panel);
        // visor luminoso + aro dourado
        MeshPart(root, "Visor", Fill("Visor", Arch(0.335f, 0.625f, 1.25f, S), 0.286f), glass);
        MeshPart(root, "AroVisor", Ring("AroVisor", Arch(0.355f, 0.605f, 1.25f, S), Arch(0.335f, 0.625f, 1.25f, S), 0.28f, 0.30f), gold);
        // neons laterais e do arco
        MeshPart(root, "NeonVermelho", Ring("NeonVermelho", Arch(0.478f, 0.1f, 1.25f, S), Arch(0.462f, 0.1f, 1.25f, S), 0.24f, 0.29f), neonR);
        MeshPart(root, "NeonAzul", Ring("NeonAzul", Arch(0.496f, 0.1f, 1.25f, S), Arch(0.48f, 0.1f, 1.25f, S), 0.24f, 0.29f), neonB);

        // base
        Prim(root, "Base", PrimitiveType.Cube, new Vector3(0f, 0.05f, 0f), Vector3.zero, new Vector3(1.0f, 0.1f, 0.68f), dark);
        Prim(root, "BaseCromada", PrimitiveType.Cube, new Vector3(0f, 0.105f, 0.02f), Vector3.zero, new Vector3(0.98f, 0.02f, 0.66f), chrome);

        // grade do alto-falante
        Prim(root, "GradeFundo", PrimitiveType.Cube, new Vector3(0f, 0.37f, 0.286f), Vector3.zero, new Vector3(0.64f, 0.34f, 0.01f), dark);
        for (int i = 0; i < 5; i++)
            Prim(root, "Ripa_" + i, PrimitiveType.Cube, new Vector3(0f, 0.23f + i * 0.07f, 0.295f), Vector3.zero, new Vector3(0.62f, 0.022f, 0.016f), chrome);

        // botoes de selecao
        for (int i = 0; i < 5; i++)
            Prim(root, "Botao_" + i, PrimitiveType.Cylinder, new Vector3(-0.2f + i * 0.1f, 0.585f, 0.292f), new Vector3(90f, 0f, 0f),
                 new Vector3(0.045f, 0.01f, 0.045f), (i % 2 == 0) ? btnG : btnY);

        // vinil giratorio
        var vinyl = Prim(root, "Vinil", PrimitiveType.Cylinder, new Vector3(0f, 1.05f, 0.31f), new Vector3(90f, 0f, 0f), new Vector3(0.42f, 0.008f, 0.42f), vinylM);
        var lab = Prim(root, "Rotulo", PrimitiveType.Cylinder, Vector3.zero, Vector3.zero, Vector3.one, labelM);
        lab.transform.SetParent(vinyl.transform, false);
        lab.transform.localPosition = new Vector3(0f, 1f, 0f);
        lab.transform.localScale = new Vector3(0.35f, 0.5f, 0.35f);
        var mark = Prim(root, "Marca", PrimitiveType.Cube, Vector3.zero, Vector3.zero, Vector3.one, gold);
        mark.transform.SetParent(vinyl.transform, false);
        mark.transform.localPosition = new Vector3(0.36f, 1f, 0f);
        mark.transform.localScale = new Vector3(0.12f, 0.5f, 0.06f);

        // luz
        var lg = new GameObject("Brilho");
        lg.transform.SetParent(root.transform, false);
        lg.transform.localPosition = new Vector3(0f, 1.1f, 0.8f);
        var light = lg.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.7f, 0.35f);
        light.range = 3.5f;
        light.intensity = 1.6f;

        // colisor unico
        var col = root.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.9f, 0f);
        col.size = new Vector3(1.0f, 1.8f, 0.68f);

        // script
        var jb = root.AddComponent<Rancho.Jukebox>();
        jb.vinyl = vinyl.transform;
        jb.glow = light;
        jb.tracks = tracks;
        jb.titles = titles;

        // prefab
        string prefabPath = "Assets/Prefabs/Jukebox.prefab";
        PrefabUtility.SaveAsPrefabAssetAndConnect(root, prefabPath, InteractionMode.AutomatedAction);

        AssetDatabase.SaveAssets();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        return "Jukebox criada em " + root.transform.position.ToString("F2") + " | prefab: " + prefabPath;
    }
}
