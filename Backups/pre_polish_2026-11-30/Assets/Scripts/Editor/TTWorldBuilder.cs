#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TacoTorto.Game;

/// <summary>
/// Completa a cena Game: colliders do salão, jogador, Zé do Taco, a dama de vermelho e a jukebox.
/// Reexecutável: apaga e recria só o que ele mesmo gera (Jogador, ZeDoTaco, Dama, Salao/Jukebox, Salao/Colisores).
/// </summary>
public static class TTWorldBuilder
{
    const string PropMatDir = "Assets/Materials/Props";

    [MenuItem("Taco Torto/Game/Build World (colliders, personagens, jukebox)")]
    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "Game") return "Abra a cena Game antes.";
        var log = new System.Text.StringBuilder();

        foreach (var n in new[] { "Jogador", "ZeDoTaco", "Dama", "Salao/Jukebox", "Salao/Colisores" })
        {
            var old = GameObject.Find(n);
            if (old != null) Object.DestroyImmediate(old);
        }
        var salao = GameObject.Find("Salao");
        if (salao == null) return "Salao não encontrado.";

        BuildColliders(salao.transform, log);
        BuildJukebox(salao.transform, log);
        BuildPlayer(log);
        BuildZe(log);
        BuildWoman(log);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("Cena salva.");
        return log.ToString();
    }

    // ------------------------------------------------------------------ colliders
    static void BuildColliders(Transform salao, System.Text.StringBuilder log)
    {
        var root = new GameObject("Colisores").transform;
        root.SetParent(salao, false);

        var floor = GameObject.Find("Salao/Sala/Piso");
        var fr = floor.GetComponent<Renderer>();
        Bounds fb = fr.bounds;
        float minX = fb.min.x, maxX = fb.max.x, minZ = fb.min.z, maxZ = fb.max.z;
        const float T = 1f, H = 4f;

        Box(root, "Chao", new Vector3(fb.center.x, -T * 0.5f, fb.center.z), new Vector3(fb.size.x + 2f, T, fb.size.z + 2f));
        Box(root, "Teto", new Vector3(fb.center.x, 3.3f + T * 0.5f, fb.center.z), new Vector3(fb.size.x + 2f, T, fb.size.z + 2f));
        Box(root, "Parede_E", new Vector3(minX - T * 0.5f, H * 0.5f, fb.center.z), new Vector3(T, H, fb.size.z + 2f));
        Box(root, "Parede_D", new Vector3(maxX + T * 0.5f, H * 0.5f, fb.center.z), new Vector3(T, H, fb.size.z + 2f));
        Box(root, "Parede_F", new Vector3(fb.center.x, H * 0.5f, minZ - T * 0.5f), new Vector3(fb.size.x + 2f, H, T));
        Box(root, "Parede_T", new Vector3(fb.center.x, H * 0.5f, maxZ + T * 0.5f), new Vector3(fb.size.x + 2f, H, T));

        // corpo da mesa (abaixo do feltro, não interfere nas bolas)
        var mesa = GameObject.Find("Salao/Mesa");
        Bounds mb = new Bounds(mesa.transform.position, Vector3.zero);
        bool first = true;
        foreach (var r in mesa.GetComponentsInChildren<Renderer>())
        {
            if (first) { mb = r.bounds; first = false; } else mb.Encapsulate(r.bounds);
        }
        float ay = 0.78f;
        Box(root, "CorpoMesa", new Vector3(mb.center.x, ay * 0.5f, mb.center.z), new Vector3(mb.size.x - 0.1f, ay, mb.size.z - 0.1f));

        // banquetas e porta-tacos
        var deco = GameObject.Find("Salao/Decoracao");
        foreach (Transform t in deco.transform)
            if (t.name.StartsWith("Banqueta")) BoundsBox(root, "Col_" + t.name, t, 0.02f);
        var rack = GameObject.Find("Salao/Tacos/PortaTacos");
        if (rack != null) BoundsBox(root, "Col_PortaTacos", rack.transform, 0.0f);
        log.AppendLine("Colliders: chão, teto, 4 paredes, corpo da mesa, banquetas e porta-tacos.");
    }

    static void Box(Transform parent, string name, Vector3 center, Vector3 size)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.position = center;
        g.isStatic = true;
        g.AddComponent<BoxCollider>().size = size;
    }

    static void BoundsBox(Transform parent, string name, Transform target, float shrink)
    {
        var rs = target.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return;
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        Box(parent, name, b.center, new Vector3(Mathf.Max(0.05f, b.size.x - shrink), b.size.y, Mathf.Max(0.05f, b.size.z - shrink)));
    }

    // ------------------------------------------------------------------ materiais
    static Material PropMat(string key, Color c, float smooth, float metal)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder(PropMatDir)) AssetDatabase.CreateFolder("Assets/Materials", "Props");
        string path = PropMatDir + "/" + key + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", c); m.SetColor("_Color", c);
        m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material GlowMat(string key, Color baseC, Color emit, float k)
    {
        var m = PropMat(key, baseC, 0.5f, 0f);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        m.SetColor("_EmissionColor", emit * k);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ------------------------------------------------------------------ jukebox
    static void BuildJukebox(Transform salao, System.Text.StringBuilder log)
    {
        var wood = PropMat("Jukebox_madeira", new Color(0.30f, 0.14f, 0.07f), 0.45f, 0f);
        var darkWood = PropMat("Jukebox_madeira_escura", new Color(0.16f, 0.07f, 0.04f), 0.4f, 0f);
        var chrome = PropMat("Jukebox_cromado", new Color(0.8f, 0.8f, 0.78f), 0.85f, 1f);
        var grille = PropMat("Jukebox_grade", new Color(0.12f, 0.1f, 0.08f), 0.2f, 0f);
        var vinyl = PropMat("Jukebox_disco", new Color(0.03f, 0.03f, 0.03f), 0.7f, 0f);
        var amber = GlowMat("Jukebox_ambar", new Color(0.9f, 0.55f, 0.15f), new Color(1f, 0.55f, 0.12f), 1.6f);
        var neonA = GlowMat("Jukebox_neon_verde", new Color(0.2f, 0.9f, 0.5f), new Color(0.15f, 1f, 0.55f), 2.2f);
        var neonB = GlowMat("Jukebox_neon_rosa", new Color(1f, 0.3f, 0.5f), new Color(1f, 0.25f, 0.5f), 2.2f);

        var root = new GameObject("Jukebox");
        root.transform.SetParent(salao, false);
        root.transform.position = new Vector3(4.72f, 0f, -0.6f);
        root.transform.rotation = Quaternion.Euler(0f, -90f, 0f); // frente (+Z local) olhando para -X
        Transform t = root.transform;

        TTCharacterBuilder.Prim(PrimitiveType.Cube, "Base", t, new Vector3(0f, 0.06f, 0f), Vector3.zero, new Vector3(0.88f, 0.12f, 0.52f), darkWood);
        TTCharacterBuilder.Prim(PrimitiveType.Cube, "Corpo_Baixo", t, new Vector3(0f, 0.41f, 0f), Vector3.zero, new Vector3(0.82f, 0.58f, 0.47f), wood);
        TTCharacterBuilder.Prim(PrimitiveType.Cube, "Grade_Alto_Falante", t, new Vector3(0f, 0.36f, 0.238f), Vector3.zero, new Vector3(0.62f, 0.34f, 0.015f), grille);
        for (int i = 0; i < 5; i++)
            TTCharacterBuilder.Prim(PrimitiveType.Cube, "Barra_Grade", t, new Vector3(0f, 0.22f + i * 0.07f, 0.248f), Vector3.zero, new Vector3(0.6f, 0.012f, 0.008f), chrome);
        TTCharacterBuilder.Prim(PrimitiveType.Cube, "Corpo_Alto", t, new Vector3(0f, 0.98f, 0f), Vector3.zero, new Vector3(0.82f, 0.62f, 0.47f), wood);
        var arch = TTCharacterBuilder.Prim(PrimitiveType.Cylinder, "Arco", t, new Vector3(0f, 1.29f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.82f, 0.235f, 0.82f), wood);
        TTCharacterBuilder.Prim(PrimitiveType.Cube, "Visor", t, new Vector3(0f, 1.0f, 0.238f), Vector3.zero, new Vector3(0.6f, 0.5f, 0.012f), amber);
        TTCharacterBuilder.Prim(PrimitiveType.Cylinder, "Disco", t, new Vector3(0f, 0.98f, 0.222f), new Vector3(90f, 0f, 0f), new Vector3(0.34f, 0.006f, 0.34f), vinyl);
        TTCharacterBuilder.Prim(PrimitiveType.Sphere, "Rotulo", t, new Vector3(0f, 0.98f, 0.228f), Vector3.zero, new Vector3(0.1f, 0.1f, 0.012f), neonB);
        TTCharacterBuilder.Prim(PrimitiveType.Cube, "Moldura_E", t, new Vector3(-0.32f, 1.0f, 0.243f), Vector3.zero, new Vector3(0.03f, 0.54f, 0.02f), chrome);
        TTCharacterBuilder.Prim(PrimitiveType.Cube, "Moldura_D", t, new Vector3(0.32f, 1.0f, 0.243f), Vector3.zero, new Vector3(0.03f, 0.54f, 0.02f), chrome);
        TTCharacterBuilder.Prim(PrimitiveType.Cube, "Moldura_Baixo", t, new Vector3(0f, 0.74f, 0.243f), Vector3.zero, new Vector3(0.66f, 0.03f, 0.02f), chrome);

        var neons = new List<Renderer>();
        for (int i = 0; i <= 8; i++)
        {
            float a = Mathf.PI * i / 8f;
            var seg = TTCharacterBuilder.Prim(PrimitiveType.Cube, "NeonArco", t, new Vector3(Mathf.Cos(a) * 0.345f, 1.26f + Mathf.Sin(a) * 0.335f, 0.245f),
                new Vector3(0f, 0f, a * Mathf.Rad2Deg + 90f), new Vector3(0.026f, 0.1f, 0.02f), neonA);
            neons.Add(seg.GetComponent<Renderer>());
        }
        foreach (float sx in new[] { -1f, 1f })
            neons.Add(TTCharacterBuilder.Prim(PrimitiveType.Cube, "NeonLateral", t, new Vector3(sx * 0.395f, 0.95f, 0.245f), Vector3.zero, new Vector3(0.024f, 0.62f, 0.02f), neonB).GetComponent<Renderer>());
        neons.Add(TTCharacterBuilder.Prim(PrimitiveType.Cube, "NeonBase", t, new Vector3(0f, 0.15f, 0.262f), Vector3.zero, new Vector3(0.74f, 0.02f, 0.012f), neonA).GetComponent<Renderer>());

        var lg = new GameObject("Brilho");
        lg.transform.SetParent(t, false);
        lg.transform.localPosition = new Vector3(0f, 1.0f, 0.65f);
        var light = lg.AddComponent<Light>();
        light.type = LightType.Point; light.color = new Color(1f, 0.62f, 0.25f);
        light.intensity = 1.6f; light.range = 3.2f; light.shadows = LightShadows.None;

        var bc = root.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 0.78f, 0f); bc.size = new Vector3(0.88f, 1.56f, 0.52f);

        var jb = root.AddComponent<Jukebox>();
        var so = new SerializedObject(jb);
        string[] files = { "music_bossa_bar", "music_samba_boteco", "music_blues_madrugada", "music_menu_lounge" };
        string[] titles = { "Bossa do Bar", "Samba de Boteco", "Blues da Madrugada", "Lounge do Taco" };
        var songs = new List<AudioClip>(); var tl = new List<string>(); var ar = new List<string>();
        for (int i = 0; i < files.Length; i++)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/" + files[i] + ".wav");
            if (clip == null) { log.AppendLine("AVISO: faixa não encontrada: " + files[i]); continue; }
            songs.Add(clip); tl.Add(titles[i]); ar.Add("Banda do Taco Torto");
        }
        SetObjArray(so.FindProperty("songs"), songs.ToArray());
        var tp = so.FindProperty("titles"); tp.arraySize = tl.Count;
        for (int i = 0; i < tl.Count; i++) tp.GetArrayElementAtIndex(i).stringValue = tl[i];
        var ap = so.FindProperty("artists"); ap.arraySize = ar.Count;
        for (int i = 0; i < ar.Count; i++) ap.GetArrayElementAtIndex(i).stringValue = ar[i];
        so.FindProperty("glow").objectReferenceValue = light;
        SetObjArray(so.FindProperty("neon"), neons.ToArray());
        so.ApplyModifiedPropertiesWithoutUndo();
        log.AppendLine("Jukebox criada com " + songs.Count + " faixas.");
    }

    static void SetObjArray(SerializedProperty p, Object[] items)
    {
        p.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }

    // ------------------------------------------------------------------ personagens
    static void BuildPlayer(System.Text.StringBuilder log)
    {
        var spec = new TTCharacterSpec
        {
            name = "Jogador_Corpo",
            skin = new Color(0.80f, 0.60f, 0.46f),
            hair = new Color(0.16f, 0.10f, 0.07f),
            shirt = new Color(0.16f, 0.36f, 0.30f),
            pants = new Color(0.14f, 0.19f, 0.32f),
            hipsHeight = 0.94f
        };
        var hum = TTCharacterBuilder.Build(spec);

        var root = new GameObject("Jogador");
        root.transform.position = new Vector3(-2.6f, 0f, -1.5f);
        root.transform.rotation = Quaternion.Euler(0f, 60f, 0f);
        hum.transform.SetParent(root.transform, false);
        hum.transform.localPosition = Vector3.zero; hum.transform.localRotation = Quaternion.identity;

        var pc = root.AddComponent<PlayerController>(); // adiciona o CharacterController
        var so = new SerializedObject(pc);
        so.FindProperty("body").objectReferenceValue = hum;
        var clips = new List<AudioClip>();
        for (int i = 0; i < 4; i++)
        {
            var c = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/sfx_step_" + i + ".wav");
            if (c != null) clips.Add(c);
        }
        SetObjArray(so.FindProperty("stepClips"), clips.ToArray());
        so.ApplyModifiedPropertiesWithoutUndo();
        log.AppendLine("Jogador criado (passos: " + clips.Count + ").");
    }

    static void BuildZe(System.Text.StringBuilder log)
    {
        var spec = new TTCharacterSpec
        {
            name = "ZeDoTaco",
            skin = new Color(0.84f, 0.60f, 0.46f),
            hair = new Color(0.30f, 0.27f, 0.25f),
            shirt = new Color(0.90f, 0.84f, 0.70f),
            vest = new Color(0.36f, 0.12f, 0.10f, 1f),
            pants = new Color(0.20f, 0.17f, 0.13f),
            hat = true, mustache = true, belly = true, shortSleeves = false,
            hipsHeight = 0.92f
        };
        var hum = TTCharacterBuilder.Build(spec);
        hum.transform.position = new Vector3(1.9f, 0f, -1.35f);
        var ze = hum.gameObject.AddComponent<ZeController>();
        var so = new SerializedObject(ze);
        so.FindProperty("body").objectReferenceValue = hum;
        so.ApplyModifiedPropertiesWithoutUndo();
        log.AppendLine("Zé do Taco criado.");
    }

    static void BuildWoman(System.Text.StringBuilder log)
    {
        var spec = new TTCharacterSpec
        {
            name = "Dama",
            woman = true, longHair = true, longDress = true,
            skin = new Color(0.90f, 0.72f, 0.60f),
            hair = new Color(0.08f, 0.04f, 0.03f),
            dress = new Color(0.62f, 0.04f, 0.09f),
            hipsHeight = 0.76f
        };
        var hum = TTCharacterBuilder.Build(spec);
        var stool = GameObject.Find("Salao/Decoracao/Banqueta_2");
        Vector3 sp = stool != null ? stool.transform.position : new Vector3(2.3f, 0f, 1f);
        Vector3 toTable = new Vector3(-sp.x, 0f, -sp.z);
        float yaw = Mathf.Atan2(toTable.x, toTable.z) * Mathf.Rad2Deg;
        hum.transform.position = new Vector3(sp.x, 0f, sp.z) - toTable.normalized * 0.04f;
        hum.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        // taça de vinho na mão direita
        var glassMat = TTCharacterBuilder.GlassMat("Taca_vidro", new Color(0.85f, 0.92f, 0.95f, 0.28f));
        var wine = PropMat("Taca_vinho", new Color(0.35f, 0.02f, 0.06f), 0.9f, 0f);
        var g = new GameObject("Taca");
        g.transform.SetParent(hum.handR, false);
        g.transform.localPosition = new Vector3(0f, 0.015f, 0.07f);
        g.transform.localRotation = Quaternion.identity;
        TTCharacterBuilder.Prim(PrimitiveType.Cylinder, "Haste", g.transform, new Vector3(0f, 0.045f, 0f), Vector3.zero, new Vector3(0.008f, 0.05f, 0.008f), glassMat);
        TTCharacterBuilder.Prim(PrimitiveType.Cylinder, "Pe", g.transform, new Vector3(0f, -0.004f, 0f), Vector3.zero, new Vector3(0.05f, 0.004f, 0.05f), glassMat);
        TTCharacterBuilder.Prim(PrimitiveType.Sphere, "Bojo", g.transform, new Vector3(0f, 0.125f, 0f), Vector3.zero, new Vector3(0.075f, 0.09f, 0.075f), glassMat);
        TTCharacterBuilder.Prim(PrimitiveType.Sphere, "Vinho", g.transform, new Vector3(0f, 0.112f, 0f), Vector3.zero, new Vector3(0.066f, 0.05f, 0.066f), wine);

        var wc = hum.gameObject.AddComponent<WomanController>();
        var so = new SerializedObject(wc);
        so.FindProperty("body").objectReferenceValue = hum;
        so.FindProperty("glass").objectReferenceValue = g.transform;
        so.ApplyModifiedPropertiesWithoutUndo();
        log.AppendLine("Dama de vestido vermelho criada na banqueta.");
    }
}
#endif
