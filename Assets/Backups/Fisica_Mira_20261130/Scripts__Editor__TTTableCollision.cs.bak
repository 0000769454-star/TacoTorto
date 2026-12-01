using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TacoTorto.Game;

/// <summary>
/// Gera os colisores das bordas da mesa a partir de TableGeometry: polígonos extrudados (MeshCollider estático)
/// com a face da borracha exatamente onde está a borracha visível e as bocas anguladas das caçapas.
/// </summary>
public static class TTTableCollision
{
    const string MeshFolder = "Assets/Generated";

    [MenuItem("Taco Torto/Game/Rebuild Table Collision")]
    public static string Rebuild()
    {
        var fis = GameObject.Find("Salao/Mesa/Fisica");
        if (fis == null) return "Salao/Mesa/Fisica não encontrado.";
        var feltMat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>("Assets/PhysicsMaterials/Feltro.asset");
        var cushionMat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>("Assets/PhysicsMaterials/Tabela.asset");
        Build(fis.transform, feltMat, cushionMat);
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        return "Colisores reconstruídos.";
    }

    public static void Build(Transform fisica, PhysicsMaterial feltMat, PhysicsMaterial cushionMat)
    {
        if (cushionMat != null) { cushionMat.bounceCombine = PhysicsMaterialCombine.Multiply; EditorUtility.SetDirty(cushionMat); }
        if (feltMat != null) { feltMat.bounceCombine = PhysicsMaterialCombine.Minimum; EditorUtility.SetDirty(feltMat); }

        for (int i = fisica.childCount - 1; i >= 0; i--)
        {
            var c = fisica.GetChild(i).gameObject;
            if (c.name.StartsWith("Tabela") || c.name.StartsWith("Ponta_Tabela") || c.name.StartsWith("Borda_") || c.name.StartsWith("Fundo_") || c.name == "Superficie_Feltro")
                Object.DestroyImmediate(c);
        }

        if (!AssetDatabase.IsValidFolder(MeshFolder)) AssetDatabase.CreateFolder("Assets", "Generated");

        // feltro: grosso (evita atravessamento por tacadas fortes), topo exato em FeltY
        var felt = new GameObject("Superficie_Feltro");
        felt.transform.SetParent(fisica, false);
        felt.isStatic = true;
        felt.transform.position = new Vector3(0f, TableLayout.FeltY - 0.05f, 0f);
        var fbc = felt.AddComponent<BoxCollider>();
        fbc.size = new Vector3(TableLayout.HalfX * 2f + 0.5f, 0.10f, TableLayout.HalfZ * 2f + 0.5f);
        fbc.sharedMaterial = feltMat;
        felt.AddComponent<TableSurface>().kind = TableSurfaceKind.Felt;

        foreach (var kv in TableGeometry.RailPolygons())
        {
            var mesh = Extrude(kv.Value, TableGeometry.ColliderY0, TableGeometry.ColliderY1, kv.Key);
            string path = MeshFolder + "/Col_" + kv.Key + ".asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old != null) { EditorUtility.CopySerialized(mesh, old); mesh = old; EditorUtility.SetDirty(old); }
            else AssetDatabase.CreateAsset(mesh, path);

            var go = new GameObject(kv.Key);
            go.transform.SetParent(fisica, false);
            go.isStatic = true;
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
            mc.sharedMaterial = cushionMat;
            go.AddComponent<TableSurface>().kind = TableSurfaceKind.Cushion;
        }

        // caçapas: raios de captura vêm da geometria
        var cac = fisica.parent.Find("Cacapas");
        if (cac != null)
            foreach (var pk in TableGeometry.Pockets)
            {
                var t = cac.GetChild(pk.index);
                var pc = t.GetComponent<PocketController>();
                if (pc != null) { pc.captureRadius = pk.capture; pc.isSide = pk.isSide; EditorUtility.SetDirty(pc); }
            }
        AssetDatabase.SaveAssets();
    }

    // ---------- extrusão com triangulação por 'ear clipping' ----------
    static Mesh Extrude(Vector2[] poly, float y0, float y1, string name)
    {
        var verts = new List<Vector3>(); var tris = new List<int>();
        int n = poly.Length;
        // tampa de cima / de baixo
        var idx = new List<int>(); for (int i = 0; i < n; i++) idx.Add(i);
        var cap = new List<int>();
        int guard = 0;
        while (idx.Count > 3 && guard++ < 1000)
        {
            bool clipped = false;
            for (int k = 0; k < idx.Count; k++)
            {
                int ia = idx[(k + idx.Count - 1) % idx.Count], ib = idx[k], ic = idx[(k + 1) % idx.Count];
                Vector2 a = poly[ia], b = poly[ib], c = poly[ic];
                if (Cross(b - a, c - b) <= 1e-8f) continue;
                bool inside = false;
                foreach (int j in idx)
                {
                    if (j == ia || j == ib || j == ic) continue;
                    if (InTri(poly[j], a, b, c)) { inside = true; break; }
                }
                if (inside) continue;
                cap.Add(ia); cap.Add(ib); cap.Add(ic);
                idx.RemoveAt(k); clipped = true; break;
            }
            if (!clipped) break;
        }
        if (idx.Count == 3) { cap.Add(idx[0]); cap.Add(idx[1]); cap.Add(idx[2]); }

        for (int i = 0; i < n; i++) verts.Add(new Vector3(poly[i].x, y1, poly[i].y));
        for (int i = 0; i < n; i++) verts.Add(new Vector3(poly[i].x, y0, poly[i].y));
        for (int i = 0; i < cap.Count; i += 3)
        {   // anti-horário visto de cima => normal para cima (Unity: sentido horário). Inverte a ordem.
            tris.Add(cap[i]); tris.Add(cap[i + 2]); tris.Add(cap[i + 1]);
            tris.Add(n + cap[i]); tris.Add(n + cap[i + 1]); tris.Add(n + cap[i + 2]);
        }
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            // lado: normal para fora do polígono (anti-horário => fora = direita)
            tris.Add(i); tris.Add(j); tris.Add(n + j);
            tris.Add(i); tris.Add(n + j); tris.Add(n + i);
        }
        var m = new Mesh { name = "Col_" + name };
        m.SetVertices(verts); m.SetTriangles(tris, 0);
        m.RecalculateBounds(); m.RecalculateNormals();
        return m;
    }

    static float Cross(Vector2 u, Vector2 v) { return u.x * v.y - u.y * v.x; }
    static bool InTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = Cross(b - a, p - a), d2 = Cross(c - b, p - b), d3 = Cross(a - c, p - c);
        return d1 >= 0f && d2 >= 0f && d3 >= 0f;
    }
}
