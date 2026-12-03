using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using TacoTorto.Gameplay;

/// <summary>Cria na cena Game os alunos sentados e a mesa do professor com os lápis. Materiais e malhas ficam salvos como assets.</summary>
public static class TacoTortoClassroom
{
    const string MeshDir = "Assets/Models/Soft", MatDir = "Assets/Materials/Toon";

    static Material Mat(Color c)
    {
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Materials", "Toon");
        string path = MatDir + "/toon_" + ColorUtility.ToHtmlStringRGB(c) + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0.22f);
            AssetDatabase.CreateAsset(m, path);
        }
        return m;
    }

    static string Clean(string s) => s.Replace('.', 'p').Replace(',', 'p').Replace(' ', '_');

    /// <summary>Grava como asset toda malha gerada por código que a hierarquia usa.</summary>
    static void PersistMeshes(GameObject root)
    {
        foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
        {
            var m = mf.sharedMesh;
            if (m == null || AssetDatabase.Contains(m)) continue;
            string path = MeshDir + "/Toon_" + Clean(m.name) + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) mf.sharedMesh = existing;
            else AssetDatabase.CreateAsset(m, path);
        }
    }

    static Mesh Slab(Vector3 size, float corner, float edge, int axis)
    {
        var m = SoftShapes.Slab(size, corner, edge, Vector3.one, axis);
        m.name = "Movel_" + size.x + "x" + size.y + "x" + size.z;
        return m;
    }

    static Color C(float r, float g, float b) => new Color(r, g, b);

    [MenuItem("Taco Torto/2 - Alunos e mesa do professor")]
    public static void Build()
    {
        Students();
        TeacherDesk();
        TacoTortoVisualUpgrade.Save();
    }

    static void Students()
    {
        var old = GameObject.Find("Alunos");
        if (old != null) Object.DestroyImmediate(old);
        var group = new GameObject("Alunos");
        var carteiras = GameObject.Find("Sala").transform.Find("Carteiras");
        var looks = new[]
        {
            new ToonLook { skin = C(0.99f,0.80f,0.66f), hair = C(0.78f,0.42f,0.14f), shirt = C(0.95f,0.40f,0.55f), pants = C(0.28f,0.30f,0.55f), shoes = C(0.95f,0.80f,0.20f), hairStyle = 1 },
            new ToonLook { skin = C(0.55f,0.36f,0.25f), hair = C(0.08f,0.06f,0.05f), shirt = C(0.98f,0.76f,0.18f), pants = C(0.20f,0.40f,0.60f), shoes = C(0.30f,0.62f,0.85f), hairStyle = 3 },
            new ToonLook { skin = C(0.93f,0.72f,0.55f), hair = C(0.14f,0.09f,0.08f), shirt = C(0.55f,0.38f,0.80f), pants = C(0.25f,0.25f,0.30f), shoes = C(0.90f,0.90f,0.92f), hairStyle = 2, glasses = true },
            new ToonLook { skin = C(0.99f,0.82f,0.70f), hair = C(0.95f,0.74f,0.30f), shirt = C(0.95f,0.52f,0.18f), pants = C(0.22f,0.45f,0.38f), shoes = C(0.75f,0.20f,0.20f), hairStyle = 4 },
            new ToonLook { skin = C(0.76f,0.54f,0.38f), hair = C(0.22f,0.12f,0.07f), shirt = C(0.18f,0.70f,0.75f), pants = C(0.45f,0.30f,0.55f), shoes = C(0.95f,0.45f,0.60f), hairStyle = 1 },
            new ToonLook { skin = C(0.96f,0.76f,0.60f), hair = C(0.45f,0.22f,0.10f), shirt = C(0.85f,0.24f,0.22f), pants = C(0.24f,0.28f,0.45f), shoes = C(0.20f,0.22f,0.28f), hairStyle = 0 },
        };
        string[] names = { "Aluna_Bia", "Aluno_Davi", "Aluna_Lia", "Aluno_Theo", "Aluna_Nina", "Aluno_Caio" };

        for (int i = 0; i < 6; i++)
        {
            var desk = carteiras.Find("Carteira_" + i);
            if (desk == null) continue;
            Vector3 seat = Vector3.zero;
            foreach (Transform t in desk) if (t.name == "Assento") seat = t.GetComponent<Renderer>().bounds.center;

            var go = new GameObject(names[i]);
            go.transform.SetParent(group.transform, false);
            const float s = 0.86f;
            go.transform.position = new Vector3(seat.x, 0.53f - ToonKit.HipY * s, seat.z + 0.05f);
            var model = ToonKit.Pivot("Modelo", go.transform, Vector3.zero);
            model.localScale = Vector3.one * s;
            var rig = ToonKit.Build(model, looks[i], Mat);

            rig.legL.localRotation = Quaternion.Euler(-88f, -5f, 0f);
            rig.legR.localRotation = Quaternion.Euler(-88f, 5f, 0f);
            rig.kneeL.localRotation = Quaternion.Euler(88f + (i % 3) * 6f, 0f, 0f);
            rig.kneeR.localRotation = Quaternion.Euler(88f - (i % 2) * 10f, 0f, 0f);
            // vira o tronco um pouco para a mesa de jogo
            float toTable = Mathf.Atan2(-seat.x, -seat.z) * Mathf.Rad2Deg;
            float twist = Mathf.Clamp(toTable, -22f, 22f);
            rig.body.localRotation = Quaternion.Euler(5f, twist, 0f);
            rig.armL.localRotation = Quaternion.Euler(-72f, 6f + (i % 2) * 6f, -6f);
            rig.armR.localRotation = Quaternion.Euler(i == 2 || i == 5 ? -108f : -74f, -8f, 6f);
            rig.head.localRotation = Quaternion.Euler(4f, Mathf.Clamp(toTable - twist, -60f, 60f), 0f);

            var idle = go.AddComponent<StudentIdle>();
            idle.body = rig.body; idle.head = rig.head; idle.armL = rig.armL; idle.armR = rig.armR;
            idle.phase = i * 1.37f;

            // impede a câmera de atravessar o aluno; cabe dentro da área da cadeira
            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.8f - go.transform.position.y, 0f);
            col.radius = 0.19f; col.height = 1.0f;
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = BoardTable.LayerFurniture;
            PersistMeshes(go);
        }
    }

    static void TeacherDesk()
    {
        var old = GameObject.Find("MesaProfessor");
        if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("MesaProfessor");
        root.transform.position = new Vector3(0f, 0f, 2.75f);
        var wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/mat_wood_table.mat");
        var trim = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/mat_wall_trim.mat");

        ToonKit.Part("Tampo", Slab(new Vector3(1.55f, 0.07f, 0.66f), 0.17f, 0.028f, 1), wood, root.transform, new Vector3(0, 0.76f, 0), Vector3.one);
        ToonKit.Part("Painel", Slab(new Vector3(1.28f, 0.46f, 0.05f), 0.12f, 0.02f, 2), trim, root.transform, new Vector3(0, 0.47f, 0.2f), Vector3.one);
        var leg = Slab(new Vector3(0.09f, 0.74f, 0.09f), 0.045f, 0.02f, 1);
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                ToonKit.Part("Perna", leg, trim, root.transform, new Vector3(x * 0.66f, 0.37f, z * 0.23f), Vector3.one);
        ToonKit.Part("Livro_A", Slab(new Vector3(0.26f, 0.05f, 0.2f), 0.025f, 0.015f, 1), Mat(C(0.22f,0.42f,0.82f)), root.transform, new Vector3(0.60f, 0.82f, 0.08f), Vector3.one, new Vector3(0, 12, 0));
        ToonKit.Part("Livro_B", Slab(new Vector3(0.22f, 0.045f, 0.17f), 0.025f, 0.015f, 1), Mat(C(0.90f,0.28f,0.24f)), root.transform, new Vector3(0.60f, 0.868f, 0.08f), Vector3.one, new Vector3(0, -8, 0));
        var apple = Resources.GetBuiltinResource<Mesh>("New-Sphere.fbx");
        ToonKit.Part("Maca", apple, Mat(C(0.86f,0.12f,0.12f)), root.transform, new Vector3(-0.60f, 0.855f, 0.05f), new Vector3(0.13f, 0.12f, 0.13f));
        ToonKit.Part("Cabinho", apple, Mat(C(0.28f,0.60f,0.20f)), root.transform, new Vector3(-0.585f, 0.925f, 0.05f), new Vector3(0.05f, 0.018f, 0.03f), new Vector3(0, 0, 30));

        var station = root.AddComponent<PencilStation>();
        station.pencils = new Transform[2];
        station.markers = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? -0.3f : 0.3f;
            var holder = new GameObject(i == 0 ? "Lapis_Jogador1" : "Lapis_Jogador2").transform;
            holder.SetParent(root.transform, false);
            holder.localPosition = new Vector3(x, 0.82f, -0.14f);
            holder.localRotation = Quaternion.Euler(0f, i == 0 ? 62f : -62f, 0f);
            ToonKit.Pencil(holder, ToonKit.PencilPaint[i], 0.5f, 0.024f, Mat);
            station.pencils[i] = holder;

            var marker = new GameObject("Marcador_" + (i + 1)).transform;
            marker.SetParent(root.transform, false);
            marker.localPosition = new Vector3(x, 1.12f, -0.14f);
            var glow = Mat(ToonKit.PencilPaint[i]);
            glow.EnableKeyword("_EMISSION");
            glow = MarkerMat(i);
            var cone = SoftShapes.Lathe(new[] { new Vector2(0, -0.075f), new Vector2(0.06f, 0.005f), new Vector2(0.025f, 0.01f), new Vector2(0.025f, 0.085f), new Vector2(0, 0.095f) }, 4);
            cone.name = "Seta";
            var arrow = ToonKit.Part("Seta", cone, glow, marker, Vector3.zero, Vector3.one);
            arrow.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            station.markers[i] = marker;
        }

        var box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0, 0.4f, 0);
        box.size = new Vector3(1.55f, 0.8f, 0.66f);
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = BoardTable.LayerFurniture;
        PersistMeshes(root);
    }

    static Material MarkerMat(int i)
    {
        string path = MatDir + "/marcador_" + i + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            m.SetColor("_BaseColor", ToonKit.PencilPaint[i] * 1.5f);
            AssetDatabase.CreateAsset(m, path);
        }
        return m;
    }
}
