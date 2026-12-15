
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class RochasBuilder
{
    static float N3(float x, float y, float z) { return (Mathf.PerlinNoise(x, y) + Mathf.PerlinNoise(y + 17.3f, z + 5.1f) + Mathf.PerlinNoise(z + 41.7f, x + 9.2f)) / 3f; }
    static Mesh MakeRock(int seed, string name)
    {
        var rnd = new System.Random(seed);
        var v = new List<Vector3>(); var f = new List<int[]>();
        float t = (1f + Mathf.Sqrt(5f)) / 2f;
        foreach (var p in new[]{ new Vector3(-1,t,0), new Vector3(1,t,0), new Vector3(-1,-t,0), new Vector3(1,-t,0), new Vector3(0,-1,t), new Vector3(0,1,t), new Vector3(0,-1,-t), new Vector3(0,1,-t), new Vector3(t,0,-1), new Vector3(t,0,1), new Vector3(-t,0,-1), new Vector3(-t,0,1) }) v.Add(p.normalized);
        int[][] tris = { new[]{0,11,5}, new[]{0,5,1}, new[]{0,1,7}, new[]{0,7,10}, new[]{0,10,11}, new[]{1,5,9}, new[]{5,11,4}, new[]{11,10,2}, new[]{10,7,6}, new[]{7,1,8}, new[]{3,9,4}, new[]{3,4,2}, new[]{3,2,6}, new[]{3,6,8}, new[]{3,8,9}, new[]{4,9,5}, new[]{2,4,11}, new[]{6,2,10}, new[]{8,6,7}, new[]{9,8,1} };
        f.AddRange(tris);
        for (int s = 0; s < 2; s++)
        {
            var cache = new Dictionary<long,int>(); var nf = new List<int[]>();
            System.Func<int,int,int> mid = (a, b) => { long k = a < b ? ((long)a << 32) + b : ((long)b << 32) + a; if (cache.TryGetValue(k, out int r)) return r; v.Add(((v[a] + v[b]) * 0.5f).normalized); cache[k] = v.Count - 1; return v.Count - 1; };
            foreach (var tr in f) { int a = mid(tr[0], tr[1]), b = mid(tr[1], tr[2]), c = mid(tr[2], tr[0]); nf.Add(new[]{tr[0],a,c}); nf.Add(new[]{tr[1],b,a}); nf.Add(new[]{tr[2],c,b}); nf.Add(new[]{a,b,c}); }
            f = nf;
        }
        float ox = (float)rnd.NextDouble() * 50f, oy = (float)rnd.NextDouble() * 50f, oz = (float)rnd.NextDouble() * 50f;
        float sx = 0.85f + (float)rnd.NextDouble() * 0.5f, sz = 0.85f + (float)rnd.NextDouble() * 0.5f;
        var dv = new Vector3[v.Count];
        for (int i = 0; i < v.Count; i++)
        {
            var p = v[i];
            float big = N3(p.x * 1.3f + ox, p.y * 1.3f + oy, p.z * 1.3f + oz);
            float small = N3(p.x * 4.1f + oz, p.y * 4.1f + ox, p.z * 4.1f + oy);
            float r = 0.72f + 0.55f * big + 0.18f * small;
            var q = p * r; q.x *= sx; q.z *= sz;
            if (q.y < -0.5f) q.y = -0.5f + (q.y + 0.5f) * 0.15f;
            dv[i] = q;
        }
        var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var idx = new List<int>(); var cols = new List<Color>();
        foreach (var tr in f)
        {
            var a = dv[tr[0]]; var b = dv[tr[1]]; var c = dv[tr[2]];
            var n = Vector3.Cross(b - a, c - a).normalized;
            var ax = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
            foreach (var p in new[]{a, b, c})
            {
                verts.Add(p); idx.Add(verts.Count - 1);
                uvs.Add(ax.y >= ax.x && ax.y >= ax.z ? new Vector2(p.x, p.z) : ax.x >= ax.z ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y));
                float top = Mathf.Clamp01(n.y * 0.5f + 0.5f); cols.Add(new Color(top, top, top, 1f));
            }
        }
        var m = new Mesh { name = name }; m.SetVertices(verts); m.SetUVs(0, uvs); m.SetColors(cols); m.SetTriangles(idx, 0);
        m.RecalculateNormals(); m.RecalculateBounds(); m.RecalculateTangents(); return m;
    }
    static Texture2D MakeTex(string path)
    {
        const int S = 256; var tex = new Texture2D(S, S, TextureFormat.RGB24, true);
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
        {
            float u = x / (float)S, w = y / (float)S;
            float n1 = Mathf.PerlinNoise(u * 6f, w * 6f), n2 = Mathf.PerlinNoise(u * 24f + 7f, w * 24f + 3f), n3 = Mathf.PerlinNoise(u * 90f + 1f, w * 90f + 9f);
            float vein = Mathf.Abs(Mathf.PerlinNoise(u * 9f + 30f, w * 3f + 12f) - 0.5f) < 0.025f ? -0.12f : 0f;
            float g = 0.62f + (n1 - 0.5f) * 0.34f + (n2 - 0.5f) * 0.2f + (n3 - 0.5f) * 0.12f + vein;
            float warm = (n2 - 0.5f) * 0.05f;
            tex.SetPixel(x, y, new Color(g + warm, g, g - warm * 0.8f));
        }
        tex.Apply();
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path); imp.wrapMode = TextureWrapMode.Repeat; imp.anisoLevel = 4; imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    public static string Run()
    {
        var sb = new System.Text.StringBuilder();
        string dirM = "Assets/Models/Rancho", dirT = "Assets/Textures/Rancho", dirMat = "Assets/Materials/Environments/RanchoDoFerdinando";
        System.IO.Directory.CreateDirectory(dirM); System.IO.Directory.CreateDirectory(dirT); AssetDatabase.Refresh();
        var tex = MakeTex(dirT + "/Rocha_Albedo.png");
        var meshes = new List<Mesh>();
        for (int i = 0; i < 6; i++) { string p = dirM + "/Rocha_" + i + ".asset"; AssetDatabase.DeleteAsset(p); var m = MakeRock(1000 + i * 77, "Rocha_" + i); AssetDatabase.CreateAsset(m, p); meshes.Add(m); }
        var baseMat = AssetDatabase.LoadAssetAtPath<Material>(dirMat + "/Pedra.mat");
        var tints = new[]{ new Color(0.82f, 0.80f, 0.76f), new Color(0.68f, 0.68f, 0.70f), new Color(0.86f, 0.78f, 0.66f) };
        var mats = new List<Material>();
        for (int i = 0; i < 3; i++) { string p = dirMat + "/Rocha_" + i + ".mat"; AssetDatabase.DeleteAsset(p); var m = new Material(baseMat) { name = "Rocha_" + i }; m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", new Vector2(1.2f, 1.2f)); m.SetColor("_BaseColor", tints[i]); m.SetFloat("_Smoothness", 0.12f); m.enableInstancing = true; AssetDatabase.CreateAsset(m, p); mats.Add(m); }
        var veg = GameObject.Find("Ambiente").transform.Find("Vegetacao");
        var rnd = new System.Random(4242); int n = 0, tris = 0;
        foreach (var r in veg.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r.sharedMaterial == null || r.sharedMaterial.name != "Pedra") continue;
            var mf = r.GetComponent<MeshFilter>(); var tr = r.transform; float baseS = tr.localScale.x;
            var mesh = meshes[n % meshes.Count]; mf.sharedMesh = mesh; r.sharedMaterial = mats[rnd.Next(mats.Count)];
            float s = baseS * (0.7f + (float)rnd.NextDouble() * 0.55f); float sy = 0.65f + (float)rnd.NextDouble() * 0.5f;
            tr.localScale = new Vector3(s, s * sy, s);
            tr.rotation = Quaternion.Euler(0f, (float)rnd.NextDouble() * 360f, 0f) * Quaternion.Euler((float)(rnd.NextDouble() - 0.5) * 8f, 0f, (float)(rnd.NextDouble() - 0.5) * 8f);
            var p = tr.position; p.y = 0.5f * s * sy * 0.8f; tr.position = p;
            r.gameObject.isStatic = true; tris += mesh.triangles.Length / 3; n++;
        }
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveOpenScenes();
        sb.AppendLine("pedras trocadas=" + n + " triangulos nas pedras=" + tris + " (antes: " + n * 760 + " em esferas)");
        return sb.ToString();
    }
}
