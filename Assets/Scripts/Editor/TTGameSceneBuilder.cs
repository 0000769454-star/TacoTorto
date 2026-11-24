using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TacoTorto.Game;

/// <summary>
/// Monta a física da cena "Game" sobre a mesa e as bolas já existentes no salão.
/// Reexecutável: apaga e recria apenas o que ele mesmo gera (Fisica, Cacapas, Jogo).
/// </summary>
public static class TTGameSceneBuilder
{
    const string MatFolder = "Assets/PhysicsMaterials";
    const float CushionH = 0.14f;
    const float TipRadius = 0.02f;

    [MenuItem("Taco Torto/Game/Build Table Physics")]
    public static string BuildTablePhysics()
    {
        var log = new System.Text.StringBuilder();
        var mesa = GameObject.Find("Salao/Mesa");
        var bolas = GameObject.Find("Salao/Bolas");
        if (mesa == null || bolas == null) return "Mesa ou Bolas não encontradas na cena ativa.";

        var feltMat = GetMaterial("Feltro", 0.30f, 0.35f, 0f, PhysicsMaterialCombine.Average, PhysicsMaterialCombine.Minimum);
        var cushionMat = GetMaterial("Tabela", 0.15f, 0.15f, 0.70f, PhysicsMaterialCombine.Average, PhysicsMaterialCombine.Average);
        var ballMat = GetMaterial("Bola", 0.20f, 0.20f, 0.92f, PhysicsMaterialCombine.Average, PhysicsMaterialCombine.Average);

        foreach (var n in new[] { "Fisica", "Cacapas" })
        {
            var old = mesa.transform.Find(n);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }

        // ---------- Feltro e tabelas ----------
        var fisica = new GameObject("Fisica");
        fisica.transform.SetParent(mesa.transform, false);

        var felt = NewChild(fisica.transform, "Superficie_Feltro", new Vector3(0f, TableLayout.FeltY - 0.01f, 0f));
        var fbc = felt.AddComponent<BoxCollider>();
        fbc.size = new Vector3(TableLayout.HalfX * 2f + 0.1f, 0.02f, TableLayout.HalfZ * 2f + 0.1f);
        fbc.sharedMaterial = feltMat;
        felt.AddComponent<TableSurface>().kind = TableSurfaceKind.Felt;

        float hx = TableLayout.HalfX, hz = TableLayout.HalfZ;
        float a = TableLayout.SideHalfGap, b = hx - TableLayout.CornerGap;
        float cy = TableLayout.BallY - 0.02f; // centro vertical das tabelas

        foreach (int s in new[] { 1, -1 })
        {
            // tabelas longas (norte/sul), duas por lado, com vão na caçapa do meio
            foreach (int side in new[] { 1, -1 })
            {
                string nm = "Tabela_" + (s > 0 ? "N" : "S") + (side > 0 ? "_Leste" : "_Oeste");
                Segment(fisica.transform, nm,
                    new Vector3(side * (a + b) * 0.5f, cy, s * (hz + TableLayout.CushionThickness * 0.5f)),
                    new Vector3(b - a, CushionH, TableLayout.CushionThickness), cushionMat);
                Tip(fisica.transform, new Vector3(side * a, TableLayout.BallY, s * (hz + TipRadius)), cushionMat);
                Tip(fisica.transform, new Vector3(side * b, TableLayout.BallY, s * (hz + TipRadius)), cushionMat);
            }
            // tabelas curtas (leste/oeste)
            float zEnd = hz - TableLayout.CornerGap;
            Segment(fisica.transform, "Tabela_" + (s > 0 ? "L" : "O"),
                new Vector3(s * (hx + TableLayout.CushionThickness * 0.5f), cy, 0f),
                new Vector3(TableLayout.CushionThickness, CushionH, zEnd * 2f), cushionMat);
            Tip(fisica.transform, new Vector3(s * (hx + TipRadius), TableLayout.BallY, zEnd), cushionMat);
            Tip(fisica.transform, new Vector3(s * (hx + TipRadius), TableLayout.BallY, -zEnd), cushionMat);
        }
        log.AppendLine("Colliders de feltro e tabelas criados.");

        // ---------- Caçapas ----------
        var cacapas = new GameObject("Cacapas");
        cacapas.transform.SetParent(mesa.transform, false);
        for (int i = 0; i < TableLayout.PocketPositions.Length; i++)
        {
            var p = TableLayout.PocketPositions[i];
            bool side = Mathf.Abs(p.x) < 0.01f;
            var g = NewChild(cacapas.transform, (side ? "Cacapa_Lateral_" : "Cacapa_Canto_") + i, p);
            g.AddComponent<SphereCollider>();
            var pc = g.AddComponent<PocketController>();
            pc.isSide = side;
            pc.captureRadius = side ? 0.07f : 0.075f;
        }
        log.AppendLine("6 caçapas criadas.");

        // ---------- Bolas do Bolinho: branca + duas coloridas ----------
        var keep = new Dictionary<string, KeyValuePair<BallKind, int>>
        {
            { "Bola_Branca", new KeyValuePair<BallKind, int>(BallKind.Cue, 0) },
            { "Bola_1", new KeyValuePair<BallKind, int>(BallKind.Colored, 1) },
            { "Bola_3", new KeyValuePair<BallKind, int>(BallKind.Colored, 3) },
        };
        for (int i = bolas.transform.childCount - 1; i >= 0; i--)
        {
            var c = bolas.transform.GetChild(i).gameObject;
            if (!keep.ContainsKey(c.name)) Object.DestroyImmediate(c);
        }

        BallController cue = null;
        var colored = new List<BallController>();
        foreach (var kv in keep)
        {
            var t = bolas.transform.Find(kv.Key);
            if (t == null) { log.AppendLine("AVISO: " + kv.Key + " não existe."); continue; }
            var go = t.gameObject;
            foreach (var oldBc in go.GetComponents<BallController>()) Object.DestroyImmediate(oldBc);
            foreach (var oldRb in go.GetComponents<Rigidbody>()) Object.DestroyImmediate(oldRb);
            foreach (var oldCol in go.GetComponents<Collider>()) Object.DestroyImmediate(oldCol);

            var sc = go.AddComponent<SphereCollider>();
            sc.radius = 0.5f; // malha unitária escalada para 0,06 => raio real 0,03
            sc.sharedMaterial = ballMat;
            var ball = go.AddComponent<BallController>();
            ball.kind = kv.Value.Key;
            ball.number = kv.Value.Value;
            if (ball.kind == BallKind.Cue) cue = ball; else colored.Add(ball);
        }
        log.AppendLine("Bolas: branca=" + (cue != null) + ", coloridas=" + colored.Count);

        // ---------- Gerenciadores ----------
        var root = GameObject.Find("Jogo");
        if (root == null) root = new GameObject("Jogo");
        var gm = root.GetComponent<GameManager>();
        if (gm == null) root.AddComponent<GameManager>();
        var mm = root.GetComponent<MatchManager>();
        if (mm == null) mm = root.AddComponent<MatchManager>();

        var so = new SerializedObject(mm);
        so.FindProperty("cueBall").objectReferenceValue = cue;
        var list = so.FindProperty("coloredBalls");
        list.arraySize = colored.Count;
        for (int i = 0; i < colored.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = colored[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("Cena salva: " + scene.name);
        return log.ToString();
    }

    static GameObject NewChild(Transform parent, string name, Vector3 worldPos)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.position = worldPos;
        g.isStatic = true;
        return g;
    }

    static void Segment(Transform parent, string name, Vector3 center, Vector3 size, PhysicsMaterial mat)
    {
        var g = NewChild(parent, name, center);
        var bc = g.AddComponent<BoxCollider>();
        bc.size = size;
        bc.sharedMaterial = mat;
        g.AddComponent<TableSurface>().kind = TableSurfaceKind.Cushion;
    }

    static void Tip(Transform parent, Vector3 center, PhysicsMaterial mat)
    {
        var g = NewChild(parent, "Ponta_Tabela", center);
        var sc = g.AddComponent<SphereCollider>();
        sc.radius = TipRadius;
        sc.sharedMaterial = mat;
        g.AddComponent<TableSurface>().kind = TableSurfaceKind.Cushion;
    }

    static PhysicsMaterial GetMaterial(string name, float dyn, float stat, float bounce,
        PhysicsMaterialCombine friction, PhysicsMaterialCombine bounceCombine)
    {
        if (!AssetDatabase.IsValidFolder(MatFolder)) AssetDatabase.CreateFolder("Assets", "PhysicsMaterials");
        string path = MatFolder + "/" + name + ".asset";
        var m = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
        if (m == null)
        {
            m = new PhysicsMaterial(name);
            AssetDatabase.CreateAsset(m, path);
        }
        m.dynamicFriction = dyn;
        m.staticFriction = stat;
        m.bounciness = bounce;
        m.frictionCombine = friction;
        m.bounceCombine = bounceCombine;
        EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssets();
        return m;
    }
}
