using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Gera a aula de matemática em giz no quadro e os números aderidos à superfície das bolinhas de papel.</summary>
public static class TacoTortoChalkAndNumbers
{
    const string TexDir = "Assets/Textures/Generated", MatDir = "Assets/Materials", MeshDir = "Assets/Models/Soft";

    // Fonte de traços numa grade 4 x 6 ("largura|traço;traço", pontos "x,y").
    static readonly Dictionary<char, string> Font = new Dictionary<char, string>
    {
        {'0',"4|1,0 3,0 4,1 4,5 3,6 1,6 0,5 0,1 1,0"}, {'1',"4|1,4.8 2.4,6 2.4,0;1,0 3.6,0"},
        {'2',"4|0,5 1,6 3,6 4,5 4,4 0,0 4,0"}, {'3',"4|0,6 4,6 2,3.6 3,3.6 4,2.6 4,1 3,0 1,0 0,1"},
        {'4',"4|3,0 3,6 0,2 4,2"}, {'5',"4|4,6 0,6 0,3.5 3,3.5 4,2.5 4,1 3,0 0,0"},
        {'6',"4|4,5 3,6 1,6 0,5 0,1 1,0 3,0 4,1 4,2.5 3,3.5 0,3"}, {'7',"4|0,6 4,6 1.5,0"},
        {'8',"4|1,3.2 0,4.2 0,5 1,6 3,6 4,5 4,4.2 3,3.2 1,3.2 0,2.2 0,1 1,0 3,0 4,1 4,2.2 3,3.2"},
        {'9',"4|4,3 1,2.7 0,3.6 0,5 1,6 3,6 4,5 4,1 3,0 1,0"},
        {'M',"4|0,0 0,6 2,3 4,6 4,0"}, {'A',"4|0,0 2,6 4,0;0.8,2.2 3.2,2.2"}, {'Á',"4|0,0 2,6 4,0;0.8,2.2 3.2,2.2;1.8,7 3,8.2"},
        {'T',"4|0,6 4,6;2,6 2,0"}, {'E',"4|4,6 0,6 0,0 4,0;0,3 3,3"}, {'I',"2|1,0 1,6;0,6 2,6;0,0 2,0"},
        {'C',"4|4,5 3,6 1,6 0,5 0,1 1,0 3,0 4,1"}, {'B',"4|0,0 0,6 3,6 4,5 4,4 3,3 0,3;3,3 4,2 4,1 3,0 0,0"},
        {'H',"4|0,0 0,6;4,0 4,6;0,3 4,3"},
        {'x',"3.4|0,4 3.4,0;3.4,4 0,0"}, {'r',"3|0,0 0,4;0,2.6 1.4,4 3,3.6"},
        {'a',"3.4|0.3,3.4 1.2,4 2.6,4 3.2,3.2 3.2,0;3.2,2.2 1,2.2 0,1.4 0,0.7 1,0 2.2,0 3.2,0.9"},
        {'b',"3.4|0,6 0,0;0,3 1,4 2.4,4 3.4,3 3.4,1 2.4,0 1,0 0,1"},
        {'c',"3.2|3.2,3.4 2.2,4 1,4 0,3 0,1 1,0 2.2,0 3.2,0.6"},
        {'+',"3.4|0,2.8 3.4,2.8;1.7,1.1 1.7,4.5"}, {'-',"3|0,2.8 3,2.8"}, {'=',"3.4|0,3.6 3.4,3.6;0,2 3.4,2"},
        {'×',"3|0,1.3 3,4.3;0,4.3 3,1.3"}, {'/',"3|0,0 3,6"},
        {'π',"4.4|0,3.4 0.8,4.2 4.4,4.2;1.3,4.2 1,0;3.1,4.2 3.1,0.8 3.9,0.1 4.4,0.6"},
        {'√',"3|0,2.6 0.8,3 1.7,0 3,7"}, {'²',"1.8|0,7 0.6,7.5 1.3,7.5 1.8,7 1.8,6.4 0,4.6 1.8,4.6"},
    };

    class Canvas
    {
        public readonly int w, h;
        public readonly Color32[] px;
        readonly System.Random rnd = new System.Random(7);
        public Canvas(int w, int h) { this.w = w; this.h = h; px = new Color32[w * h]; }

        public void Dot(Vector2 p, float r, Color c, bool chalk)
        {
            for (int y = Mathf.FloorToInt(p.y - r - 1); y <= p.y + r + 1; y++)
                for (int x = Mathf.FloorToInt(p.x - r - 1); x <= p.x + r + 1; x++)
                {
                    if (x < 0 || y < 0 || x >= w || y >= h) continue;
                    float a = Mathf.Clamp01(r + 0.5f - Vector2.Distance(p, new Vector2(x, y)));
                    if (a <= 0f) continue;
                    if (chalk)
                    {
                        float grain = Mathf.Repeat(Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f, 1f);
                        if (grain < 0.16f) a *= 0.2f; else a *= 0.72f + 0.28f * grain;
                    }
                    int i = y * w + x;
                    if (a * 255f > px[i].a || !chalk && a > 0.5f)
                    {
                        Color under = px[i];
                        Color o = !chalk && under.a > 0.5f ? Color.Lerp(under, c, a) : c;
                        o.a = Mathf.Max(a, under.a);
                        px[i] = o;
                    }
                }
        }

        public void Line(Vector2 a, Vector2 b, float r, Color c, bool chalk)
        {
            int steps = Mathf.CeilToInt(Vector2.Distance(a, b) / 1.2f) + 1;
            for (int i = 0; i <= steps; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, (float)i / steps);
                if (chalk) p += new Vector2((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f) * 1.6f;
                Dot(p, r, c, chalk);
            }
        }

        public void Poly(float r, Color c, bool chalk, params float[] xy)
        {
            for (int i = 0; i + 3 < xy.Length; i += 2) Line(new Vector2(xy[i], xy[i + 1]), new Vector2(xy[i + 2], xy[i + 3]), r, c, chalk);
        }

        public void Circle(Vector2 o, float radius, float r, Color c, bool chalk)
        {
            Vector2 prev = o + Vector2.right * radius;
            for (int i = 1; i <= 48; i++)
            {
                float a = i * Mathf.PI * 2f / 48f;
                Vector2 p = o + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                Line(prev, p, r, c, chalk);
                prev = p;
            }
        }

        public static float Width(string s, float height)
        {
            float u = height / 6f, x = 0f;
            foreach (char ch in s) x += (Font.TryGetValue(ch, out var g) ? float.Parse(g.Split('|')[0], System.Globalization.CultureInfo.InvariantCulture) + 1.5f : 2.4f) * u;
            return x - 1.5f * u;
        }

        public void Text(string s, float x, float y, float height, float r, Color c, bool chalk)
        {
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            float u = height / 6f;
            foreach (char ch in s)
            {
                if (!Font.TryGetValue(ch, out var g)) { x += 2.4f * u; continue; }
                var parts = g.Split('|');
                foreach (var stroke in parts[1].Split(';'))
                {
                    var pts = stroke.Split(' ');
                    for (int i = 0; i + 1 < pts.Length; i++)
                    {
                        var a = pts[i].Split(','); var b = pts[i + 1].Split(',');
                        Line(new Vector2(x + float.Parse(a[0], inv) * u, y + float.Parse(a[1], inv) * u),
                             new Vector2(x + float.Parse(b[0], inv) * u, y + float.Parse(b[1], inv) * u), r, c, chalk);
                    }
                }
                x += (float.Parse(parts[0], inv) + 1.5f) * u;
            }
        }
    }

    static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Textures")) AssetDatabase.CreateFolder("Assets", "Textures");
        if (!AssetDatabase.IsValidFolder(TexDir)) AssetDatabase.CreateFolder("Assets/Textures", "Generated");
        if (!AssetDatabase.IsValidFolder(MeshDir)) AssetDatabase.CreateFolder("Assets/Models", "Soft");
    }

    static Texture2D SaveTexture(Canvas cv, string name)
    {
        var t = new Texture2D(cv.w, cv.h, TextureFormat.RGBA32, false);
        t.SetPixels32(cv.px);
        t.Apply();
        string path = TexDir + "/" + name + ".png";
        File.WriteAllBytes(path, t.EncodeToPNG());
        Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.alphaIsTransparency = true;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.anisoLevel = 8;
        imp.mipMapsPreserveCoverage = cv.w == cv.h;
        imp.maxTextureSize = 2048;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material LoadOrCreate(string name, string shader)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        return m;
    }

    [MenuItem("Taco Torto/3 - Quadro de matematica e numeros das bolinhas")]
    public static void Build()
    {
        EnsureFolders();
        Blackboard();
        Numbers();
        TacoTortoVisualUpgrade.Save();
    }

    static void Blackboard()
    {
        var c = new Canvas(2048, 744);
        Color w = new Color(0.97f, 0.97f, 0.94f), y = new Color(1f, 0.90f, 0.45f), p = new Color(1f, 0.70f, 0.72f), b = new Color(0.62f, 0.86f, 1f);
        const float R = 4.6f;

        float tw = Canvas.Width("MATEMÁTICA", 78);
        c.Text("MATEMÁTICA", 1024 - tw / 2f, 610, 78, 6f, y, true);
        c.Poly(4f, y, true, 1024 - tw / 2f, 585, 1024, 578, 1024 + tw / 2f, 588);

        c.Text("7 × 8 = 56", 80, 465, 62, R, w, true);
        c.Text("125 + 378 = 503", 80, 345, 58, R, w, true);
        c.Text("2x + 5 = 17", 80, 225, 62, R, w, true);
        c.Text("x = 6", 170, 95, 62, R, w, true);
        c.Poly(3.5f, p, true, 140, 70, 450, 70, 450, 185, 140, 185, 140, 70);

        // círculo e área
        c.Text("A = π r²", 840, 465, 62, R, w, true);
        c.Circle(new Vector2(945, 295), 105, R, w, true);
        c.Dot(new Vector2(945, 295), 8, y, true);
        c.Line(new Vector2(945, 295), new Vector2(1048, 295), 4f, y, true);
        c.Text("r", 983, 308, 40, 3.5f, y, true);

        // triângulo retângulo e Pitágoras
        c.Poly(R, b, true, 1180, 220, 1420, 220, 1180, 430, 1180, 220);
        c.Poly(3f, b, true, 1180, 250, 1210, 250, 1210, 220);
        c.Text("a", 1135, 305, 44, 3.5f, w, true);
        c.Text("b", 1285, 160, 44, 3.5f, w, true);
        c.Text("c", 1315, 340, 44, 3.5f, w, true);
        c.Text("a² + b² = c²", 850, 60, 56, R, w, true);

        c.Text("√144 = 12", 1520, 465, 58, R, w, true);
        c.Text("9² = 81", 1520, 355, 58, R, w, true);
        c.Text("3/4 + 1/4 = 1", 1500, 245, 50, R, w, true);

        // desenhos escolares: sol, casinha, estrela, carinha e flor
        Vector2 sun = new Vector2(1850, 645);
        c.Circle(sun, 42, 4f, y, true);
        for (int i = 0; i < 10; i++)
        {
            Vector2 d = new Vector2(Mathf.Cos(i * 0.628f), Mathf.Sin(i * 0.628f));
            c.Line(sun + d * 56f, sun + d * 82f, 3.5f, y, true);
        }
        c.Poly(4f, w, true, 1530, 50, 1530, 140, 1680, 140, 1680, 50, 1530, 50);
        c.Poly(4f, p, true, 1515, 138, 1605, 205, 1695, 138);
        c.Poly(3.5f, w, true, 1585, 50, 1585, 105, 1620, 105, 1620, 50);
        var star = new List<float>();
        for (int i = 0; i <= 10; i++)
        {
            float a = Mathf.PI / 2f + i * Mathf.PI / 5f, rr = i % 2 == 0 ? 62f : 27f;
            star.Add(1780 + Mathf.Cos(a) * rr); star.Add(125 + Mathf.Sin(a) * rr);
        }
        c.Poly(4f, y, true, star.ToArray());
        c.Circle(new Vector2(1940, 125), 55, 4f, b, true);
        c.Dot(new Vector2(1920, 142), 7, b, true);
        c.Dot(new Vector2(1960, 142), 7, b, true);
        c.Poly(4f, b, true, 1912, 108, 1928, 94, 1950, 93, 1968, 108);
        Vector2 flower = new Vector2(190, 650);
        c.Circle(flower, 17, 3.5f, y, true);
        for (int i = 0; i < 6; i++) c.Circle(flower + new Vector2(Mathf.Cos(i * 1.047f), Mathf.Sin(i * 1.047f)) * 35f, 18, 3f, p, true);
        c.Poly(3.5f, w, true, 330, 615, 480, 690, 505, 672, 355, 597, 330, 615, 310, 588, 355, 597);

        var tex = SaveTexture(c, "quadro_matematica");
        var m = LoadOrCreate("mat_giz_quadro", "Universal Render Pipeline/Unlit");
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Surface", 1f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(m);

        var parent = GameObject.Find("Sala").transform.Find("QuadroParede");
        var lousa = parent.Find("Lousa").GetComponent<Renderer>().bounds;
        var old = parent.Find("Escrita_Giz");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var q = new GameObject("Escrita_Giz", typeof(MeshFilter), typeof(MeshRenderer));
        q.transform.SetParent(parent, false);
        q.transform.position = new Vector3(lousa.center.x, lousa.center.y, lousa.min.z - 0.004f);
        q.transform.localScale = new Vector3(lousa.size.x * 0.97f, lousa.size.y * 0.97f, 1f);
        q.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        var mr = q.GetComponent<MeshRenderer>();
        mr.sharedMaterial = m;
        mr.shadowCastingMode = ShadowCastingMode.Off;
    }

public static void Numbers()
    {
        var balls = GameObject.Find("Bolinhas").transform;
        var source = balls.GetChild(0).GetComponent<MeshFilter>().sharedMesh;
        string meshPath = MeshDir + "/NumerosBolinha.asset";
        var patches = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if (patches == null) { patches = Patches(source); AssetDatabase.CreateAsset(patches, meshPath); }

        // Bola branca: totalmente branca e SEM número.
        var cue = balls.Find("Bolinha_Branca");
        var cueNum = cue.Find("Numero");
        if (cueNum != null) Object.DestroyImmediate(cueNum.gameObject);
        var white = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/mat_paper_white.mat");
        if (white != null) { white.SetColor("_BaseColor", Color.white); EditorUtility.SetDirty(white); }

        // Bolinhas 1..3: cores bem distintas e número centralizado em selo branco.
        string[] names = { null, "Bolinha_1", "Bolinha_2", "Bolinha_3" };
        Color[] bodies = { Color.white, new Color(1f, 0.82f, 0.05f), new Color(0.08f, 0.38f, 1f), new Color(0.95f, 0.10f, 0.08f) };
        for (int i = 1; i < names.Length; i++)
        {
            var c = new Canvas(256, 256);
            Color ring = Color.Lerp(bodies[i], Color.black, 0.45f);
            for (int y = 0; y < 256; y++)
                for (int x = 0; x < 256; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(127.5f, 127.5f));
                    if (d <= 112f) c.px[y * 256 + x] = d > 100f ? ring : new Color(1f, 1f, 1f);
                }
            string s = i.ToString();
            c.Text(s, 128 - Canvas.Width(s, 120) / 2f, 68, 120, 14f, new Color(0.05f, 0.05f, 0.10f), false);
            var tex = SaveTexture(c, "numero_" + i);

            var m = LoadOrCreate("mat_numero_" + i, "Universal Render Pipeline/Lit");
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 0.05f);
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.45f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_EMISSION");
            m.SetTexture("_EmissionMap", tex);
            m.SetColor("_EmissionColor", new Color(0.22f, 0.22f, 0.22f));
            m.renderQueue = (int)RenderQueue.AlphaTest;
            EditorUtility.SetDirty(m);

            // material próprio do corpo (cópia do papel creme, mantendo o amassado)
            string bodyPath = MatDir + "/mat_paper_ball_" + i + ".mat";
            var bodyMat = AssetDatabase.LoadAssetAtPath<Material>(bodyPath);
            if (bodyMat == null)
            {
                AssetDatabase.CopyAsset(MatDir + "/mat_paper_cream.mat", bodyPath);
                bodyMat = AssetDatabase.LoadAssetAtPath<Material>(bodyPath);
            }
            bodyMat.SetColor("_BaseColor", bodies[i]);
            EditorUtility.SetDirty(bodyMat);

            var ball = balls.Find(names[i]);
            ball.GetComponent<MeshRenderer>().sharedMaterial = bodyMat;
            var old = ball.Find("Numero");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var go = new GameObject("Numero", typeof(MeshFilter), typeof(MeshRenderer));
            go.layer = ball.gameObject.layer;
            go.transform.SetParent(ball, false);
            go.GetComponent<MeshFilter>().sharedMesh = patches;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }
        AssetDatabase.SaveAssets();
    }

    /// <summary>Seis selos curvos (um por lado) projetados sobre o relevo do papel amassado: sempre há um número à vista.</summary>
    static Mesh Patches(Mesh ball)
    {
        var bv = ball.vertices;
        var bt = ball.triangles;
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tris = new List<int>();
        Vector3[] dirs = { Vector3.up, Vector3.down, Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
        const int N = 14;
        float spread = Mathf.Tan(34f * Mathf.Deg2Rad);
        foreach (var d in dirs)
        {
            Vector3 up = Mathf.Abs(d.y) > 0.5f ? Vector3.forward : Vector3.up;
            Vector3 right = Vector3.Cross(up, -d);
            int start = v.Count;
            for (int j = 0; j <= N; j++)
                for (int i = 0; i <= N; i++)
                {
                    float a = 2f * i / N - 1f, b = 2f * j / N - 1f;
                    Vector3 dir = (d + right * a * spread + up * b * spread).normalized;
                    float far = 0f;
                    Vector3 normal = dir;
                    for (int t = 0; t < bt.Length; t += 3)
                    {
                        Vector3 p0 = bv[bt[t]], e1 = bv[bt[t + 1]] - p0, e2 = bv[bt[t + 2]] - p0;
                        Vector3 h = Vector3.Cross(dir, e2);
                        float det = Vector3.Dot(e1, h);
                        if (Mathf.Abs(det) < 1e-9f) continue;
                        Vector3 s = -p0;
                        float u = Vector3.Dot(s, h) / det;
                        if (u < -0.001f || u > 1.001f) continue;
                        Vector3 q = Vector3.Cross(s, e1);
                        float w = Vector3.Dot(dir, q) / det;
                        if (w < -0.001f || u + w > 1.001f) continue;
                        float dist = Vector3.Dot(e2, q) / det;
                        if (dist > far)
                        {
                            far = dist;
                            normal = Vector3.Cross(e1, e2).normalized;
                            if (Vector3.Dot(normal, dir) < 0f) normal = -normal;
                        }
                    }
                    if (far <= 0f) far = 0.5f;
                    v.Add(dir * (far * 1.018f + 0.004f));
                    n.Add(Vector3.Slerp(dir, normal, 0.5f));
                    uv.Add(new Vector2((float)i / N, (float)j / N));
                }
            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++)
                {
                    int p = start + j * (N + 1) + i;
                    AddTri(v, tris, d, p, p + N + 1, p + 1);
                    AddTri(v, tris, d, p + 1, p + N + 1, p + N + 2);
                }
        }
        var m = new Mesh { name = "NumerosBolinha" };
        m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tris, 0);
        m.RecalculateBounds(); m.RecalculateTangents();
        return m;
    }

    static void AddTri(List<Vector3> v, List<int> t, Vector3 outward, int a, int b, int c)
    {
        if (Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), outward) < 0f) { int s = b; b = c; c = s; }
        t.Add(a); t.Add(b); t.Add(c);
    }
}
