#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using TacoTorto.Game;

/// <summary>Descrição de um personagem para o TTCharacterBuilder.</summary>
public class TTCharacterSpec
{
    public string name = "Personagem";
    public Color skin = new Color(0.86f, 0.66f, 0.52f);
    public Color hair = new Color(0.12f, 0.08f, 0.06f);
    public Color shirt = new Color(0.2f, 0.3f, 0.45f);
    public Color vest = new Color(0f, 0f, 0f, 0f);       // alfa 0 = sem colete
    public Color pants = new Color(0.14f, 0.14f, 0.2f);
    public Color shoes = new Color(0.07f, 0.05f, 0.04f);
    public bool woman, hat, mustache, longHair, longDress, belly, shortSleeves;
    public Color dress = new Color(0.62f, 0.04f, 0.09f);
    public float hipsHeight = 0.94f;
}

/// <summary>
/// Monta, só com primitivas e malhas procedurais, o corpo inteiro de um personagem compatível com o
/// StylizedHumanoid (ossos nomeados, dedos, polegar, olhos, cabelo, chapéu, vestido...). Materiais e malhas
/// são salvos como assets para a cena sobreviver ao recarregamento.
/// </summary>
public static class TTCharacterBuilder
{
    const string MatDir = "Assets/Materials/Characters";
    const string MeshDir = "Assets/Meshes/Characters";

    // ------------------------------------------------------------ materiais
    static Material Mat(string key, Color c, float smooth = 0.3f, float metal = 0f)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Materials", "Characters");
        string path = MatDir + "/" + key + ".mat";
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

    public static Material EmissiveMat(string key, Color baseC, Color emit, float intensity)
    {
        var m = Mat(key, baseC, 0.5f, 0f);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        m.SetColor("_EmissionColor", emit * intensity);
        EditorUtility.SetDirty(m);
        return m;
    }

    public static Material GlassMat(string key, Color c)
    {
        var m = Mat(key, c, 0.95f, 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", 5f); m.SetFloat("_DstBlend", 10f); m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3000;
        EditorUtility.SetDirty(m);
        return m;
    }

    // ------------------------------------------------------------ geometria
    public static GameObject Prim(PrimitiveType t, string name, Transform parent, Vector3 lp, Vector3 euler, Vector3 scale, Material m)
    {
        var g = GameObject.CreatePrimitive(t);
        g.name = name;
        var col = g.GetComponent<Collider>(); if (col != null) Object.DestroyImmediate(col);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = lp; g.transform.localEulerAngles = euler; g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g;
    }

    /// <summary>Cápsula ao longo de +Z local (de 0 a len).</summary>
    static GameObject Limb(Transform bone, string name, float len, float radius, Material m, float zStart = 0f)
    {
        return Prim(PrimitiveType.Capsule, name, bone, new Vector3(0f, 0f, zStart + len * 0.5f), new Vector3(90f, 0f, 0f),
            new Vector3(radius * 2f, len * 0.5f, radius * 2f), m);
    }

    /// <summary>Tronco de cone ao longo de +Z (0..len), para mangas e saias do vestido.</summary>
    static Mesh Frustum(string key, float rTop, float rBot, float len, int seg = 20)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Meshes")) AssetDatabase.CreateFolder("Assets", "Meshes");
        if (!AssetDatabase.IsValidFolder(MeshDir)) AssetDatabase.CreateFolder("Assets/Meshes", "Characters");
        string path = MeshDir + "/" + key + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        var mesh = existing != null ? existing : new Mesh { name = key };
        mesh.Clear();
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        for (int i = 0; i <= seg; i++)
        {
            float a = i / (float)seg * Mathf.PI * 2f;
            Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            v.Add(dir * rTop); n.Add(dir); uv.Add(new Vector2(i / (float)seg, 1f));
            v.Add(dir * rBot + new Vector3(0f, 0f, len)); n.Add(dir); uv.Add(new Vector2(i / (float)seg, 0f));
        }
        for (int i = 0; i < seg; i++)
        {
            int a = i * 2, b = i * 2 + 1, c = i * 2 + 2, d = i * 2 + 3;
            tri.Add(a); tri.Add(c); tri.Add(b);
            tri.Add(c); tri.Add(d); tri.Add(b);
            tri.Add(a); tri.Add(b); tri.Add(c); // face interna (visível por dentro quando a perna se mexe)
            tri.Add(c); tri.Add(b); tri.Add(d);
        }
        mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
        mesh.RecalculateBounds();
        if (existing == null) AssetDatabase.CreateAsset(mesh, path);
        else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    static GameObject MeshObj(string name, Transform parent, Mesh mesh, Material m, Vector3 lp, Vector3 euler)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = lp; g.transform.localEulerAngles = euler;
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        g.AddComponent<MeshRenderer>().sharedMaterial = m;
        return g;
    }

    static Transform Bone(string name, Transform parent, Vector3 lp)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = lp;
        return g.transform;
    }

    // ------------------------------------------------------------ construção
    public static StylizedHumanoid Build(TTCharacterSpec s)
    {
        string k = s.name.Replace(" ", "_");
        var skin = Mat(k + "_pele", s.skin, 0.35f);
        var hair = Mat(k + "_cabelo", s.hair, 0.45f);
        var shirt = Mat(k + "_camisa", s.shirt, 0.25f);
        var pants = Mat(k + "_calca", s.pants, 0.2f);
        var shoes = Mat(k + "_sapato", s.shoes, 0.55f);
        var white = Mat("Branco_olho", new Color(0.95f, 0.95f, 0.93f), 0.6f);
        var dark = Mat("Preto_pupila", new Color(0.04f, 0.03f, 0.03f), 0.8f);
        var dressM = Mat(k + "_vestido", s.dress, 0.55f);

        var root = new GameObject(s.name);
        var hum = root.AddComponent<StylizedHumanoid>();
        hum.hipsHeight = s.hipsHeight;
        var body = new List<Renderer>(); var arms = new List<Renderer>();
        System.Action<GameObject, bool> reg = (g, isArm) => { foreach (var r in g.GetComponentsInChildren<Renderer>()) (isArm ? arms : body).Add(r); };

        // ---- quadril, cintura, cabeça ----
        var hips = Bone("Hips", root.transform, new Vector3(0f, s.hipsHeight, 0f));
        var waist = Bone("Waist", hips, Vector3.zero);
        hum.hips = hips; hum.waist = waist;
        Material lower = s.woman && s.longDress ? dressM : pants;
        reg(Prim(PrimitiveType.Sphere, "Pelve", hips, new Vector3(0f, -0.01f, 0f), Vector3.zero, new Vector3(0.34f, 0.22f, 0.25f), lower), false);

        // torso
        Material top = s.woman ? dressM : shirt;
        reg(Prim(PrimitiveType.Capsule, "Torso", waist, new Vector3(0f, 0.27f, 0f), Vector3.zero, new Vector3(s.woman ? 0.31f : 0.35f, 0.30f, s.woman ? 0.19f : 0.21f), top), false);
        if (s.woman)
        {
            reg(Prim(PrimitiveType.Sphere, "Busto", waist, new Vector3(0f, 0.36f, 0.055f), Vector3.zero, new Vector3(0.27f, 0.16f, 0.16f), dressM), false);
            reg(Prim(PrimitiveType.Sphere, "Colo", waist, new Vector3(0f, 0.53f, 0.01f), Vector3.zero, new Vector3(0.30f, 0.10f, 0.15f), skin), false); // decote
        }
        if (s.belly) reg(Prim(PrimitiveType.Sphere, "Barriga", waist, new Vector3(0f, 0.14f, 0.05f), Vector3.zero, new Vector3(0.38f, 0.30f, 0.30f), top), false);
        if (s.vest.a > 0.5f)
        {
            var vestM = Mat(k + "_colete", s.vest, 0.3f);
            reg(Prim(PrimitiveType.Capsule, "Colete", waist, new Vector3(0f, 0.25f, 0.012f), Vector3.zero, new Vector3(0.365f, 0.255f, 0.225f), vestM), false);
            if (s.belly) reg(Prim(PrimitiveType.Sphere, "ColeteBarriga", waist, new Vector3(0f, 0.14f, 0.055f), Vector3.zero, new Vector3(0.395f, 0.30f, 0.31f), vestM), false);
            var gold = Mat("Dourado", new Color(0.85f, 0.65f, 0.2f), 0.7f, 0.8f);
            for (int i = 0; i < 3; i++)
                reg(Prim(PrimitiveType.Sphere, "Botao", waist, new Vector3(0f, 0.38f - i * 0.1f, 0.115f + (s.belly ? 0.04f : 0f) * (i / 2f)), Vector3.zero, Vector3.one * 0.018f, gold), false);
        }
        reg(Prim(PrimitiveType.Cylinder, "Pescoco", waist, new Vector3(0f, 0.545f, 0f), Vector3.zero, new Vector3(0.1f, 0.05f, 0.1f), skin), false);

        var head = Bone("Cabeca", waist, new Vector3(0f, 0.58f, 0.005f));
        var eyes = Bone("Olhos", head, new Vector3(0f, 0.125f, 0.09f));
        hum.head = head; hum.eyes = eyes;
        reg(Prim(PrimitiveType.Sphere, "Cranio", head, new Vector3(0f, 0.115f, 0f), Vector3.zero, new Vector3(0.19f, 0.23f, 0.21f), skin), false);
        reg(Prim(PrimitiveType.Sphere, "Queixo", head, new Vector3(0f, 0.045f, 0.018f), Vector3.zero, new Vector3(0.15f, 0.12f, 0.17f), skin), false);
        reg(Prim(PrimitiveType.Sphere, "Nariz", head, new Vector3(0f, 0.085f, 0.108f), Vector3.zero, new Vector3(0.035f, 0.045f, 0.05f), skin), false);
        foreach (float sx in new[] { -1f, 1f })
        {
            reg(Prim(PrimitiveType.Sphere, "Orelha", head, new Vector3(sx * 0.097f, 0.10f, -0.005f), Vector3.zero, new Vector3(0.028f, 0.05f, 0.03f), skin), false);
            reg(Prim(PrimitiveType.Sphere, "Olho", head, new Vector3(sx * 0.04f, 0.128f, 0.087f), Vector3.zero, new Vector3(0.034f, 0.026f, 0.02f), white), false);
            reg(Prim(PrimitiveType.Sphere, "Pupila", head, new Vector3(sx * 0.04f, 0.128f, 0.0975f), Vector3.zero, Vector3.one * 0.014f, dark), false);
            reg(Prim(PrimitiveType.Cube, "Sobrancelha", head, new Vector3(sx * 0.042f, 0.158f, 0.092f), new Vector3(0f, 0f, sx * -6f), new Vector3(0.05f, 0.008f, 0.01f), hair), false);
        }
        if (s.woman)
        {
            var lips = Mat("Batom", new Color(0.7f, 0.05f, 0.1f), 0.7f);
            reg(Prim(PrimitiveType.Sphere, "Labios", head, new Vector3(0f, 0.05f, 0.1f), Vector3.zero, new Vector3(0.042f, 0.014f, 0.02f), lips), false);
        }
        else reg(Prim(PrimitiveType.Sphere, "Boca", head, new Vector3(0f, 0.048f, 0.102f), Vector3.zero, new Vector3(0.03f, 0.008f, 0.012f), Mat("Boca", new Color(0.45f, 0.18f, 0.16f), 0.4f)), false);
        if (s.mustache)
            reg(Prim(PrimitiveType.Capsule, "Bigode", head, new Vector3(0f, 0.066f, 0.104f), new Vector3(0f, 0f, 90f), new Vector3(0.034f, 0.058f, 0.034f), hair), false);

        // cabelo
        reg(Prim(PrimitiveType.Sphere, "Cabelo", head, new Vector3(0f, 0.152f, -0.014f), Vector3.zero, new Vector3(0.205f, 0.2f, 0.225f), hair), false);
        if (s.longHair)
        {
            reg(Prim(PrimitiveType.Capsule, "CabeloCostas", head, new Vector3(0f, -0.07f, -0.085f), Vector3.zero, new Vector3(0.19f, 0.2f, 0.085f), hair), false);
            foreach (float sx in new[] { -1f, 1f })
                reg(Prim(PrimitiveType.Capsule, "Mecha", head, new Vector3(sx * 0.1f, 0.03f, -0.02f), Vector3.zero, new Vector3(0.05f, 0.11f, 0.07f), hair), false);
        }
        if (s.hat)
        {
            var straw = Mat(k + "_chapeu", new Color(0.82f, 0.7f, 0.42f), 0.25f);
            var band = Mat(k + "_fita", new Color(0.12f, 0.1f, 0.09f), 0.3f);
            reg(Prim(PrimitiveType.Cylinder, "AbaChapeu", head, new Vector3(0f, 0.2f, 0f), Vector3.zero, new Vector3(0.40f, 0.007f, 0.40f), straw), false);
            reg(Prim(PrimitiveType.Cylinder, "CopaChapeu", head, new Vector3(0f, 0.245f, 0f), Vector3.zero, new Vector3(0.215f, 0.052f, 0.215f), straw), false);
            reg(Prim(PrimitiveType.Cylinder, "FitaChapeu", head, new Vector3(0f, 0.213f, 0f), Vector3.zero, new Vector3(0.222f, 0.012f, 0.222f), band), false);
        }

        // ---- pernas ----
        var thighL = Bone("CoxaE", root.transform, Vector3.zero); var shinL = Bone("CanelaE", root.transform, Vector3.zero); var footL = Bone("PeE", root.transform, Vector3.zero);
        var thighR = Bone("CoxaD", root.transform, Vector3.zero); var shinR = Bone("CanelaD", root.transform, Vector3.zero); var footR = Bone("PeD", root.transform, Vector3.zero);
        hum.thighL = thighL; hum.shinL = shinL; hum.footL = footL; hum.thighR = thighR; hum.shinR = shinR; hum.footR = footR;
        foreach (var leg in new[] { new[] { thighL, shinL, footL }, new[] { thighR, shinR, footR } })
        {
            if (s.woman && s.longDress)
            {
                var thighMesh = Frustum("Vestido_coxa", 0.11f, 0.125f, hum.thighLen + 0.02f);
                var shinMesh = Frustum("Vestido_canela", 0.125f, 0.2f, hum.shinLen + 0.03f);
                reg(MeshObj("VestidoCoxa", leg[0], thighMesh, dressM, Vector3.zero, Vector3.zero), false);
                reg(MeshObj("VestidoBarra", leg[1], shinMesh, dressM, Vector3.zero, Vector3.zero), false);
                reg(Limb(leg[1], "Canela", hum.shinLen, 0.045f, skin), false);
            }
            else
            {
                reg(Limb(leg[0], "Coxa", hum.thighLen + 0.02f, 0.078f, pants), false);
                reg(Limb(leg[1], "Canela", hum.shinLen + 0.02f, 0.06f, pants), false);
            }
            // pé / sapato
            reg(Prim(PrimitiveType.Cube, "Sapato", leg[2], new Vector3(0f, -0.034f, 0.07f), Vector3.zero, new Vector3(0.095f, 0.075f, 0.23f), shoes), false);
            reg(Prim(PrimitiveType.Sphere, "BicoSapato", leg[2], new Vector3(0f, -0.034f, 0.185f), Vector3.zero, new Vector3(0.095f, 0.075f, 0.1f), shoes), false);
        }

        // ---- braços e mãos ----
        Material sleeve = s.woman ? skin : (s.shortSleeves ? skin : shirt);
        var upperL = Bone("BracoE", root.transform, Vector3.zero); var foreL = Bone("AntebracoE", root.transform, Vector3.zero); var handL = Bone("MaoE", root.transform, Vector3.zero);
        var upperR = Bone("BracoD", root.transform, Vector3.zero); var foreR = Bone("AntebracoD", root.transform, Vector3.zero); var handR = Bone("MaoD", root.transform, Vector3.zero);
        hum.upperArmL = upperL; hum.foreArmL = foreL; hum.handL = handL; hum.upperArmR = upperR; hum.foreArmR = foreR; hum.handR = handR;
        foreach (var arm in new[] { new[] { upperL, foreL, handL }, new[] { upperR, foreR, handR } })
        {
            bool right = arm[0] == upperR;
            Material up = s.woman ? skin : (s.shortSleeves ? skin : shirt);
            reg(Prim(PrimitiveType.Sphere, "Ombro", arm[0], Vector3.zero, Vector3.zero, Vector3.one * 0.105f, s.woman ? dressM : shirt), true);
            reg(Limb(arm[0], "Braco", hum.upperLen, 0.047f, up), true);
            reg(Prim(PrimitiveType.Sphere, "Cotovelo", arm[1], Vector3.zero, Vector3.zero, Vector3.one * 0.085f, up), true);
            Material fore = s.woman ? skin : (s.shirt.a > 0.5f && !s.shortSleeves ? shirt : skin);
            reg(Limb(arm[1], "Antebraco", hum.foreLen, 0.04f, (s.woman || s.shortSleeves) ? skin : fore), true);
            if (!s.woman && !s.shortSleeves) reg(Limb(arm[1], "Punho", 0.06f, 0.044f, skin, hum.foreLen - 0.06f), true); // punho da mão aparece
            // mão
            float sgn = right ? 1f : -1f;
            reg(Prim(PrimitiveType.Cube, "Palma", arm[2], new Vector3(0f, 0f, 0.045f), Vector3.zero, new Vector3(0.078f, 0.03f, 0.09f), skin), true);
            var fingers = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                var f = Bone("Dedo" + i, arm[2], new Vector3((i - 1.5f) * 0.02f, 0f, 0.088f));
                reg(Limb(f, "Falange", 0.06f - Mathf.Abs(i - 1.5f) * 0.004f, 0.0098f, skin), true);
                fingers[i] = f;
            }
            var th = Bone("Polegar", arm[2], new Vector3(-sgn * 0.04f, 0f, 0.02f));
            reg(Limb(th, "FalangePolegar", 0.05f, 0.012f, skin), true);
            if (right) { hum.fingersR = fingers; hum.thumbR = th; } else { hum.fingersL = fingers; hum.thumbL = th; }
        }

        hum.bodyRenderers = body.ToArray();
        hum.armRenderers = arms.ToArray();
        return hum;
    }
}
#endif
