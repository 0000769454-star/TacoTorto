
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;
public static class CuePen
{
    static bool Inside(Renderer r, Vector3 wp)
    {
        var mf = r.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) return false;
        string n = mf.sharedMesh.name;
        Vector3 l = r.transform.InverseTransformPoint(wp);
        if (n.StartsWith("Cube")) return Mathf.Abs(l.x) <= 0.5f && Mathf.Abs(l.y) <= 0.5f && Mathf.Abs(l.z) <= 0.5f;
        if (n.StartsWith("Sphere")) return l.magnitude <= 0.5f;
        if (n.StartsWith("Cylinder")) return Mathf.Abs(l.y) <= 1f && new Vector2(l.x, l.z).magnitude <= 0.5f;
        if (n.StartsWith("Capsule")) { float y = Mathf.Abs(l.y); float cy = Mathf.Max(0f, y - 0.5f); return new Vector2(l.x, l.z).magnitude * 0f + Mathf.Sqrt(l.x*l.x + l.z*l.z + cy*cy) <= 0.5f && y <= 1f; }
        return false;
    }
    public static async Task<string> Run(float offset, int settleMs)
    {
        var g = Rancho.BilliardGame.Instance;
        Rancho.RanchoCharacter p = null;
        foreach (var c in Object.FindObjectsByType<Rancho.RanchoCharacter>()) if (c.playerIndex == 0) p = c;
        float old = p.cueSideOffset;
        if (offset >= 0f) p.cueSideOffset = offset;
        await Task.Delay(settleMs);
        var cr = g.cue.cueRoot;
        var sb = new StringBuilder();
        sb.AppendLine("cueSideOffset=" + p.cueSideOffset + " inPos=" + p.InPosition);
        var hits = new Dictionary<string,int>(); int total = 0; var unknown = new HashSet<string>();
        foreach (var r in p.GetComponentsInChildren<Renderer>())
        {
            string rn = r.name;
            if (rn.StartsWith("Mao") || rn.StartsWith("Antebraco")) continue; // maos agarram o taco: contato esperado
            var mf = r.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null) { string mn = mf.sharedMesh.name; if (!(mn.StartsWith("Cube")||mn.StartsWith("Sphere")||mn.StartsWith("Cylinder")||mn.StartsWith("Capsule"))) unknown.Add(rn + "(" + mn + ")"); }
            for (float s = 0.05f; s <= 2.2f; s += 0.02f)
            {
                Vector3 wp = cr.position - cr.forward * s;
                if (Inside(r, wp)) { string key = rn + "@back~" + (Mathf.Round(s*5f)/5f).ToString("F1"); if (!hits.ContainsKey(rn)) hits[rn] = 0; hits[rn]++; total++; }
            }
        }
        sb.AppendLine("amostras do taco DENTRO do corpo (2cm cada): " + total);
        foreach (var kv in hits) sb.AppendLine("  " + kv.Key + ": " + kv.Value + " amostras (~" + (kv.Value*2) + "cm de haste dentro)");
        if (unknown.Count > 0) sb.AppendLine("malhas nao-primitivas (nao testadas): " + string.Join(", ", unknown));
        if (offset >= 0f) p.cueSideOffset = old;
        return sb.ToString();
    }
}