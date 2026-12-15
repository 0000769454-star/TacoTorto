
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Rancho;

public static class AnimalBuilder
{
    struct R { public Vector3 c; public float rx, ry; public R(float x, float y, float z, float rx, float ry) { c = new Vector3(x, y, z); this.rx = rx; this.ry = ry; } }
    const string DirM = "Assets/Models/Rancho/Animais";
    const string DirMat = "Assets/Materials/Environments/RanchoDoFerdinando/Animais";
    const string DirT = "Assets/Textures/Rancho";
    static Vector3 uvOff; static float uvK = 0.55f, uvKx = 0.3f;

    static Mesh Loft(string name, R[] r, Vector3 up, int seg = 14, float apex0 = -1f, float apex1 = -1f)
    {
        int n = r.Length; var v = new List<Vector3>(); var tri = new List<int>();
        for (int i = 0; i < n; i++)
        {
            Vector3 T = (r[Mathf.Min(i + 1, n - 1)].c - r[Mathf.Max(i - 1, 0)].c).normalized;
            Vector3 u = Mathf.Abs(Vector3.Dot(T, up)) > 0.98f ? (Mathf.Abs(Vector3.Dot(T, Vector3.forward)) < 0.98f ? Vector3.forward : Vector3.up) : up;
            Vector3 right = Vector3.Cross(u, T).normalized, upv = Vector3.Cross(T, right);
            for (int j = 0; j < seg; j++) { float a = j * 2f * Mathf.PI / seg; v.Add(r[i].c + right * (r[i].rx * Mathf.Cos(a)) + upv * (r[i].ry * Mathf.Sin(a))); }
        }
        Vector3 T0 = (r[1].c - r[0].c).normalized, T1 = (r[n - 1].c - r[n - 2].c).normalized;
        int ap0 = v.Count; v.Add(r[0].c - T0 * (apex0 >= 0f ? apex0 : Mathf.Min(r[0].rx, r[0].ry) * 0.7f));
        int ap1 = v.Count; v.Add(r[n - 1].c + T1 * (apex1 >= 0f ? apex1 : Mathf.Min(r[n - 1].rx, r[n - 1].ry) * 0.7f));
        for (int i = 0; i < n - 1; i++) for (int j = 0; j < seg; j++)
        {
            int a = i * seg + j, b = i * seg + (j + 1) % seg, c = (i + 1) * seg + j, d = (i + 1) * seg + (j + 1) % seg;
            tri.Add(a); tri.Add(b); tri.Add(c); tri.Add(b); tri.Add(d); tri.Add(c);
        }
        for (int j = 0; j < seg; j++) { int a = j, b = (j + 1) % seg; tri.Add(ap0); tri.Add(b); tri.Add(a); int e = (n - 1) * seg; tri.Add(ap1); tri.Add(e + j); tri.Add(e + b); }
        return Build(name, v, tri);
    }
    static Mesh Build(string name, List<Vector3> v, List<int> tri)
    {
        var uv = new List<Vector2>();
        foreach (var p0 in v) { var p = p0 + uvOff; uv.Add(new Vector2(p.z * uvK + 0.5f, p.y * uvK + p.x * uvKx + 0.2f)); }
        var m = new Mesh { name = name }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
        m.RecalculateNormals(); m.RecalculateBounds(); m.RecalculateTangents(); return m;
    }
    static Mesh Ell(string name, float rx, float ry, float rz, int seg = 10, int rings = 7)
    {
        var rs = new List<R>();
        for (int i = 1; i < rings; i++) { float a = Mathf.PI * i / rings; rs.Add(new R(0, 0, -rz * Mathf.Cos(a), rx * Mathf.Sin(a), ry * Mathf.Sin(a))); }
        float cap = rz * (1f - Mathf.Cos(Mathf.PI / rings));
        return Loft(name, rs.ToArray(), Vector3.up, seg, cap, cap);
    }
    static Mesh Combine(string name, List<Mesh> parts, List<Matrix4x4> mats)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        for (int k = 0; k < parts.Count; k++)
        {
            int b = v.Count; foreach (var p in parts[k].vertices) v.Add(mats[k].MultiplyPoint3x4(p));
            uv.AddRange(parts[k].uv); foreach (var i in parts[k].triangles) t.Add(b + i);
        }
        var m = new Mesh { name = name }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
        m.RecalculateNormals(); m.RecalculateBounds(); m.RecalculateTangents(); return m;
    }
    static Mesh Save(Mesh m) { string p = DirM + "/" + m.name + ".asset"; AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(m, p); return m; }
    static Matrix4x4 At(float x, float y, float z) { return Matrix4x4.Translate(new Vector3(x, y, z)); }

    // ---------------- texturas e materiais ----------------
    static float Fbm(float x, float y) { return (Mathf.PerlinNoise(x, y) * 0.5f + Mathf.PerlinNoise(x * 2f + 5f, y * 2f + 9f) * 0.3f + Mathf.PerlinNoise(x * 4f + 11f, y * 4f + 3f) * 0.2f); }
    static Texture2D SaveTex(Texture2D t, string path)
    {
        t.Apply(); System.IO.File.WriteAllBytes(path, t.EncodeToPNG()); Object.DestroyImmediate(t); AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path); imp.wrapMode = TextureWrapMode.Clamp; imp.anisoLevel = 4; imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static Texture2D CowTex(int seed)
    {
        const int S = 512; var t = new Texture2D(S, S, TextureFormat.RGB24, true); float ox = seed * 17.3f, oy = seed * 9.1f;
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
        {
            float u = x / (float)S, v = y / (float)S, n = Fbm(u * 3.2f + ox, v * 3.2f + oy);
            float m = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.53f, 0.57f, n));
            float hf = Mathf.PerlinNoise(u * 150f, v * 150f), lf = Mathf.PerlinNoise(u * 9f + 3f, v * 9f + 1f);
            var white = new Color(0.93f, 0.91f, 0.86f) * (0.95f + 0.05f * hf + 0.04f * (lf - 0.5f)); var black = new Color(0.075f, 0.065f, 0.06f) * (0.85f + 0.3f * hf);
            var c = Color.Lerp(white, black, m); c.a = 1f; t.SetPixel(x, y, c);
        }
        return SaveTex(t, DirT + "/Vaca_Pelagem_" + seed + ".png");
    }
    static Texture2D FeatherTex()
    {
        const int S = 256; var t = new Texture2D(S, S, TextureFormat.RGB24, true);
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
        {
            float u = x / (float)S, v = y / (float)S;
            float g = 0.9f + (Mathf.PerlinNoise(u * 70f, v * 16f) - 0.5f) * 0.16f + Mathf.Sin(v * 90f + Mathf.Sin(u * 30f) * 2f) * 0.035f + (Mathf.PerlinNoise(u * 6f, v * 6f) - 0.5f) * 0.12f;
            t.SetPixel(x, y, new Color(g, g, g));
        }
        return SaveTex(t, DirT + "/Pena_Detalhe.png");
    }
    static Material LoadMat(string n) { return AssetDatabase.LoadAssetAtPath<Material>(DirMat + "/" + n + ".mat"); }
    static Material NewMat(string name, Material from, Texture tex, Color col, float smooth)
    {
        string p = DirMat + "/" + name + ".mat"; AssetDatabase.DeleteAsset(p);
        var m = new Material(from) { name = name }; m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", col); m.SetFloat("_Smoothness", smooth); m.enableInstancing = true;
        AssetDatabase.CreateAsset(m, p); return m;
    }

    // ---------------- hierarquia ----------------
    static GameObject Part(Transform parent, string name, Mesh mesh, Material mat, Vector3 lp)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = lp;
        if (mesh != null) { go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = mat; }
        return go;
    }
    static void Clear(Transform root)
    {
        for (int i = root.childCount - 1; i >= 0; i--)
        {
            var c = root.GetChild(i);
            if (c.name.StartsWith("Perna") || c.name == "Cabeca") { for (int j = c.childCount - 1; j >= 0; j--) Object.DestroyImmediate(c.GetChild(j).gameObject); }
            else Object.DestroyImmediate(c.gameObject);
        }
    }

    public static string Run()
    {
        var sb = new System.Text.StringBuilder();
        System.IO.Directory.CreateDirectory(DirM); System.IO.Directory.CreateDirectory(DirT); AssetDatabase.Refresh();
        var preto = LoadMat("Preto"); var rosa = LoadMat("Rosa"); var chifre = LoadMat("Chifre_Vaca"); var bico = LoadMat("Bico"); var crista = LoadMat("Crista"); var penaB = LoadMat("Pena_Branca"); var penaM = LoadMat("Pena_Marrom");
        var brilho = NewMat("Olho_Brilho", preto, null, Color.white, 0.9f);
        var cowTex = new[] { CowTex(1), CowTex(2), CowTex(3) }; var feTex = FeatherTex();
        var cowMats = new Material[3]; for (int i = 0; i < 3; i++) cowMats[i] = NewMat("Vaca_Pelagem_" + i, LoadMat("Vaca_Branca"), cowTex[i], Color.white, 0.12f);
        var galB = NewMat("Galinha_Branca", penaB, feTex, penaB.color, 0.1f); var galM = NewMat("Galinha_Marrom", penaM, feTex, penaM.color, 0.1f);

        // ===== VACA =====
        uvOff = Vector3.zero; uvK = 0.55f; uvKx = 0.3f;
        var body = Save(Loft("Vaca_Corpo", new[] { new R(0, .98f, -.88f, .05f, .05f), new R(0, .97f, -.80f, .22f, .26f), new R(0, .96f, -.62f, .33f, .37f), new R(0, .92f, -.30f, .33f, .38f), new R(0, .89f, 0f, .34f, .40f), new R(0, .91f, .30f, .34f, .40f), new R(0, .96f, .55f, .32f, .40f), new R(0, .99f, .75f, .24f, .32f), new R(0, 1.03f, .88f, .10f, .12f) }, Vector3.up, 18));
        var udder = Save(Ell("Vaca_Ubere", .13f, .09f, .14f));
        var tetaL = new List<Mesh>(); var tetaM = new List<Matrix4x4>();
        foreach (var p in new[] { new Vector2(-.06f, .06f), new Vector2(.06f, .06f), new Vector2(-.06f, -.07f), new Vector2(.06f, -.07f) }) { tetaL.Add(Loft("t", new[] { new R(0, 0, 0, .02f, .02f), new R(0, -.04f, 0, .016f, .016f), new R(0, -.075f, 0, .011f, .011f) }, Vector3.forward, 8)); tetaM.Add(At(p.x, 0, p.y)); }
        var teats = Save(Combine("Vaca_Tetas", tetaL, tetaM));
        uvOff = new Vector3(0, 1.10f, .78f);
        var head = Save(Loft("Vaca_Cabeca", new[] { new R(0, .02f, -.16f, .20f, .22f), new R(0, .02f, -.08f, .18f, .20f), new R(0, .01f, .06f, .15f, .18f), new R(0, .03f, .18f, .15f, .17f), new R(0, .02f, .30f, .14f, .16f), new R(0, -.02f, .42f, .115f, .125f), new R(0, -.07f, .50f, .10f, .10f), new R(0, -.085f, .57f, .085f, .08f) }, Vector3.up, 16));
        var muzzle = Save(Ell("Vaca_Focinho", .098f, .082f, .075f, 12, 8)); var nostril = Save(Ell("Vaca_Narina", .018f, .012f, .01f, 8, 5));
        var iris = Save(Ell("Vaca_Iris", .032f, .034f, .026f, 10, 6)); var glint = Save(Ell("Brilho_Olho", .008f, .008f, .006f, 6, 4));
        var earR_ = Save(Loft("Vaca_OrelhaD", new[] { new R(0, 0, 0, .03f, .012f), new R(.07f, .01f, -.01f, .055f, .012f), new R(.14f, 0, -.02f, .05f, .01f), new R(.2f, -.01f, -.03f, .02f, .006f) }, Vector3.up, 10));
        var earL_ = Save(Loft("Vaca_OrelhaE", new[] { new R(0, 0, 0, .03f, .012f), new R(-.07f, .01f, -.01f, .055f, .012f), new R(-.14f, 0, -.02f, .05f, .01f), new R(-.2f, -.01f, -.03f, .02f, .006f) }, Vector3.up, 10));
        var hornR = Save(Loft("Vaca_ChifreD", new[] { new R(0, 0, 0, .022f, .022f), new R(.03f, .04f, -.01f, .018f, .018f), new R(.06f, .085f, 0, .012f, .012f), new R(.075f, .12f, .01f, .005f, .005f) }, Vector3.forward, 8));
        var hornL = Save(Loft("Vaca_ChifreE", new[] { new R(0, 0, 0, .022f, .022f), new R(-.03f, .04f, -.01f, .018f, .018f), new R(-.06f, .085f, 0, .012f, .012f), new R(-.075f, .12f, .01f, .005f, .005f) }, Vector3.forward, 8));
        var upper = new Mesh[2]; var lower = new Mesh[2]; var hoof = Save(Loft("Vaca_Casco", new[] { new R(0, -.31f, .005f, .036f, .04f), new R(0, -.335f, .012f, .047f, .058f), new R(0, -.352f, .016f, .05f, .065f) }, Vector3.forward, 10));
        var tail = Save(Loft("Vaca_Cauda", new[] { new R(0, 0, 0, .03f, .03f), new R(0, -.15f, -.03f, .024f, .024f), new R(0, -.32f, -.04f, .018f, .018f), new R(0, -.46f, -.035f, .015f, .015f) }, Vector3.forward, 8));
        var tuft = Save(Loft("Vaca_Tufo", new[] { new R(0, 0, 0, .015f, .015f), new R(0, -.04f, 0, .04f, .04f), new R(0, -.12f, 0, .035f, .035f), new R(0, -.19f, 0, .01f, .01f) }, Vector3.forward, 8));
        string[] side = { "E", "D" };
        // pernas (uv por perna)
        var legPos = new[] { new Vector3(-.22f, .70f, .45f), new Vector3(.22f, .70f, .45f), new Vector3(.22f, .70f, -.55f), new Vector3(-.22f, .70f, -.55f) };
        var upperF = new[] { new R(0, 0, 0, .115f, .125f), new R(0, -.10f, 0, .095f, .10f), new R(0, -.22f, .01f, .07f, .075f), new R(0, -.34f, .015f, .055f, .06f) };
        var upperRr = new[] { new R(0, 0, 0, .14f, .17f), new R(0, -.10f, .03f, .115f, .14f), new R(0, -.22f, .06f, .07f, .09f), new R(0, -.34f, .065f, .052f, .058f) };
        var lowerR = new[] { new R(0, 0, 0, .05f, .055f), new R(0, -.08f, -.005f, .04f, .042f), new R(0, -.20f, -.01f, .034f, .036f), new R(0, -.27f, -.01f, .04f, .042f), new R(0, -.31f, -.005f, .034f, .036f) };

        // ===== GALINHA =====
        uvK = 1.6f; uvKx = 0.9f; uvOff = Vector3.zero;
        var gBody = Save(Loft("Galinha_Corpo", new[] { new R(0, .36f, -.24f, .03f, .04f), new R(0, .34f, -.18f, .09f, .11f), new R(0, .28f, -.06f, .14f, .16f), new R(0, .27f, .06f, .15f, .17f), new R(0, .30f, .16f, .11f, .14f), new R(0, .34f, .22f, .05f, .07f) }, Vector3.up, 14));
        var tf = new List<Mesh>(); var tm = new List<Matrix4x4>();
        foreach (float ang in new[] { -28f, -14f, 0f, 14f, 28f })
        {
            var d = new Vector3(Mathf.Sin(ang * Mathf.Deg2Rad) * 0.5f, 0.75f, -0.65f).normalized; var b = new Vector3(0, .33f, -.2f);
            tf.Add(Loft("f", new[] { new R(b.x, b.y, b.z, .012f, .008f), new R(b.x + d.x * .08f, b.y + d.y * .08f, b.z + d.z * .08f, .03f, .008f), new R(b.x + d.x * .16f, b.y + d.y * .16f, b.z + d.z * .16f, .032f, .007f), new R(b.x + d.x * .23f, b.y + d.y * .23f, b.z + d.z * .23f, .012f, .005f) }, Vector3.forward, 8)); tm.Add(Matrix4x4.identity);
        }
        var gTail = Save(Combine("Galinha_Rabo", tf, tm));
        var gNeck = Save(Loft("Galinha_Pescoco", new[] { new R(0, -.02f, -.02f, .075f, .08f), new R(0, .04f, 0, .058f, .06f), new R(0, .10f, .035f, .046f, .05f), new R(0, .145f, .06f, .042f, .045f) }, Vector3.forward, 12));
        var gSkull = Save(Ell("Galinha_Cranio", .048f, .052f, .062f, 12, 8));
        var gBeak = Save(Combine("Galinha_Bico", new List<Mesh> {
            Loft("b1", new[] { new R(0, .168f, .12f, .03f, .022f), new R(0, .166f, .15f, .022f, .016f), new R(0, .162f, .185f, .006f, .005f) }, Vector3.up, 8),
            Loft("b2", new[] { new R(0, .152f, .125f, .022f, .01f), new R(0, .153f, .165f, .004f, .003f) }, Vector3.up, 8) }, new List<Matrix4x4> { Matrix4x4.identity, Matrix4x4.identity }));
        var cl = new List<Mesh>(); var cm = new List<Matrix4x4>(); float[] ch = { .02f, .03f, .035f, .026f, .016f }; 
        for (int i = 0; i < 5; i++) { cl.Add(Ell("c", .008f, ch[i], .014f, 8, 5)); cm.Add(At(0, .225f + ch[i] * 0.6f, .03f + i * .02f)); }
        var gComb = Save(Combine("Galinha_Crista", cl, cm));
        var gWattle = Save(Ell("Galinha_Barbela", .009f, .028f, .011f, 8, 5)); var gIris = Save(Ell("Galinha_Iris", .019f, .019f, .012f, 8, 5)); var gPupil = Save(Ell("Galinha_Pupila", .01f, .01f, .007f, 6, 4));
        var gWingR = Save(Loft("Galinha_AsaD", WingR(1f), Vector3.up, 10)); var gWingL = Save(Loft("Galinha_AsaE", WingR(-1f), Vector3.up, 10));
        var gThigh = Save(Loft("Galinha_Coxa", new[] { new R(0, 0, 0, .042f, .055f), new R(0, -.04f, .005f, .04f, .05f), new R(0, -.075f, 0, .02f, .022f) }, Vector3.forward, 10));
        var gShank = Save(Loft("Galinha_Canela", new[] { new R(0, -.07f, 0, .014f, .015f), new R(0, -.12f, 0, .012f, .013f), new R(0, -.168f, 0, .015f, .015f) }, Vector3.forward, 6));
        var toeL = new List<Mesh>(); var toeM = new List<Matrix4x4>();
        foreach (float ang in new[] { -28f, 0f, 28f, 180f })
        {
            float len = ang == 180f ? .035f : .07f; var dd = new Vector3(Mathf.Sin(ang * Mathf.Deg2Rad), 0f, Mathf.Cos(ang * Mathf.Deg2Rad));
            toeL.Add(Loft("d", new[] { new R(0, -.165f, 0, .009f, .007f), new R(dd.x * len * .5f, -.167f, dd.z * len * .5f, .007f, .006f), new R(dd.x * len, -.169f, dd.z * len, .003f, .003f) }, Vector3.up, 6)); toeM.Add(Matrix4x4.identity);
        }
        var gFoot = Save(Combine("Galinha_Pe", toeL, toeM));
        AssetDatabase.SaveAssets();

        var legUp = new Mesh[4]; var legLo = new Mesh[4];
        for (int i = 0; i < 4; i++) { bool fr = i < 2; uvOff = legPos[i]; legUp[i] = Save(Loft("Vaca_Perna_Sup_" + i, fr ? upperF : upperRr, Vector3.forward, 12)); uvOff = legPos[i] + new Vector3(0, -.35f, 0); legLo[i] = Save(Loft("Vaca_Perna_Inf_" + i, lowerR, Vector3.forward, 10)); }
        AssetDatabase.SaveAssets();
        // ===== aplicar =====
        var farm = GameObject.Find("Fazenda").transform; int cowI = 0; int nCow = 0, nCh = 0, trisAll = 0;
        foreach (var fa in farm.GetComponentsInChildren<FarmAnimal>(true))
        {
            var root = fa.transform; bool isCow = root.GetComponent<Cow>() != null;
            Material chMat = galB;
            if (!isCow) { var old = root.Find("Corpo"); if (old != null) { var r0 = old.GetComponent<Renderer>(); if (r0 != null && r0.sharedMaterial != null && r0.sharedMaterial.name.Contains("Marrom")) chMat = galM; } }
            var oldLife = root.GetComponent<AnimalLife>(); if (oldLife != null) Object.DestroyImmediate(oldLife);
            Clear(root);
            var life = root.gameObject.AddComponent<AnimalLife>();
            if (isCow)
            {
                var fur = cowMats[cowI++ % 3];
                var vis = Part(root, "Visual", null, null, Vector3.zero);
                Part(vis.transform, "Corpo", body, fur, Vector3.zero); Part(vis.transform, "Ubere", udder, rosa, new Vector3(0, .52f, -.32f));
                Part(vis.transform, "Tetas", teats, rosa, new Vector3(0, .43f, -.32f));
                var hd = fa.head;
                Part(hd, "Cabeca_Malha", head, fur, Vector3.zero); Part(hd, "Focinho", muzzle, rosa, new Vector3(0, -.085f, .545f));
                Part(hd, "Narina_E", nostril, preto, new Vector3(-.04f, -.07f, .612f)); Part(hd, "Narina_D", nostril, preto, new Vector3(.04f, -.07f, .612f));
                foreach (float sx in new[] { -1f, 1f })
                {
                    string sd = sx < 0 ? "E" : "D"; var eye = Part(hd, "Olho_" + sd, iris, preto, new Vector3(sx * .128f, .07f, .30f));
                    Part(eye.transform, "Brilho", glint, brilho, new Vector3(sx * .014f, .014f, .02f));
                    Part(hd, "Chifre_" + sd, sx < 0 ? hornL : hornR, chifre, new Vector3(sx * .09f, .16f, .2f));
                }
                var eL = Part(hd, "Orelha_E", earL_, preto, new Vector3(-.13f, .11f, .18f)); var eR = Part(hd, "Orelha_D", earR_, preto, new Vector3(.13f, .11f, .18f));
                var tl = Part(root, "Cauda", tail, fur, new Vector3(0, 1.08f, -.86f)); Part(tl.transform, "Tufo", tuft, preto, new Vector3(0, -.45f, -.035f));
                var knees = new Transform[4];
                for (int i = 0; i < 4; i++)
                {
                    bool front = i < 2; var leg = fa.legs[i];
                    var up = legUp[i]; var lo = legLo[i];
                    Part(leg, "Perna_Sup", up, fur, Vector3.zero);
                    var kn = Part(leg, "Joelho", null, null, new Vector3(0, -.35f, front ? .015f : .065f)); knees[i] = kn.transform;
                    Part(kn.transform, "Perna_Inf", lo, fur, Vector3.zero); Part(kn.transform, "Casco", hoof, preto, Vector3.zero);
                }
                life.species = AnimalLife.Species.Cow; life.visual = vis.transform; life.tail = tl.transform; life.earL = eL.transform; life.earR = eR.transform; life.knees = knees; life.voicePitch = 0.92f + 0.08f * cowI;
                nCow++;
            }
            else
            {
                var vis = Part(root, "Visual", null, null, Vector3.zero);
                Part(vis.transform, "Corpo", gBody, chMat, Vector3.zero); Part(vis.transform, "Rabo", gTail, chMat, Vector3.zero);
                var hd = fa.head;
                Part(hd, "Pescoco", gNeck, chMat, Vector3.zero); Part(hd, "Cranio", gSkull, chMat, new Vector3(0, .17f, .075f));
                Part(hd, "Bico", gBeak, bico, Vector3.zero); Part(hd, "Crista", gComb, crista, Vector3.zero); Part(hd, "Barbela", gWattle, crista, new Vector3(0, .125f, .135f));
                foreach (float sx in new[] { -1f, 1f })
                {
                    var eye = Part(hd, sx < 0 ? "Olho_E" : "Olho_D", gIris, bico, new Vector3(sx * .046f, .18f, .095f));
                    Part(eye.transform, "Pupila", gPupil, preto, new Vector3(sx * .009f, 0, .003f));
                }
                var wl = Part(root, "Asa_E", gWingL, chMat, new Vector3(-.135f, .30f, .04f)); var wr = Part(root, "Asa_D", gWingR, chMat, new Vector3(.135f, .30f, .04f));
                foreach (var leg in fa.legs) { Part(leg, "Coxa", gThigh, chMat, Vector3.zero); Part(leg, "Canela", gShank, bico, Vector3.zero); Part(leg, "Pe", gFoot, bico, Vector3.zero); }
                life.species = AnimalLife.Species.Chicken; life.visual = vis.transform; life.wings = new[] { wl.transform, wr.transform }; life.voicePitch = 1f + 0.05f * nCh; nCh++;
            }
            int tr = 0; foreach (var mf in root.GetComponentsInChildren<MeshFilter>()) tr += mf.sharedMesh.triangles.Length / 3; trisAll += tr;
            var b = new Bounds(root.position, Vector3.zero); foreach (var rr in root.GetComponentsInChildren<Renderer>()) b.Encapsulate(rr.bounds);
            sb.AppendLine(root.name + ": partes=" + root.GetComponentsInChildren<Renderer>().Length + " tris=" + tr + " tamanho=" + b.size.ToString("F2") + " base_y=" + b.min.y.ToString("F3"));
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveOpenScenes(); AssetDatabase.SaveAssets();
        sb.AppendLine("vacas=" + nCow + " galinhas=" + nCh + " triangulos totais dos animais=" + trisAll);
        return sb.ToString();
    }
    static R[] WingR(float sx) { return new[] { new R(0, -.01f, 0, .014f, .045f), new R(sx * .004f, -.03f, -.06f, .02f, .08f), new R(sx * .006f, -.045f, -.13f, .018f, .075f), new R(sx * .004f, -.055f, -.20f, .01f, .04f), new R(0, -.06f, -.25f, .004f, .012f) }; }
}
