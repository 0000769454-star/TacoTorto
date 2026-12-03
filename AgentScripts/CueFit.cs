
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
public static class CueFit
{
    static bool Inside(Renderer r, Vector3 wp)
    {
        var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) return false;
        string n = mf.sharedMesh.name; Vector3 l = r.transform.InverseTransformPoint(wp);
        if (n.StartsWith("Cube")) return Mathf.Abs(l.x) <= 0.5f && Mathf.Abs(l.y) <= 0.5f && Mathf.Abs(l.z) <= 0.5f;
        if (n.StartsWith("Sphere")) return l.magnitude <= 0.5f;
        if (n.StartsWith("Cylinder")) return Mathf.Abs(l.y) <= 1f && new Vector2(l.x, l.z).magnitude <= 0.5f;
        if (n.StartsWith("Capsule")) { float y = Mathf.Abs(l.y); float cy = Mathf.Max(0f, y - 0.5f); return Mathf.Sqrt(l.x*l.x + l.z*l.z + cy*cy) <= 0.5f && y <= 1f; }
        return false;
    }
    public static async Task<string> Run(float[] offs, float[] stands, float[] leans, int settleMs)
    {
        var g = Rancho.BilliardGame.Instance;
        Rancho.RanchoCharacter p = null;
        foreach (var c in Object.FindObjectsByType<Rancho.RanchoCharacter>()) if (c.playerIndex == 0) p = c;
        float o0 = p.cueSideOffset, s0 = p.standDistance, l0 = p.leanDegrees; var sb = new StringBuilder();
        for (int a = 0; a < offs.Length; a++)
        {
            p.cueSideOffset = offs[a]; p.standDistance = stands[a]; p.leanDegrees = leans[a];
            await Task.Delay(settleMs);
            var cr = g.cue.cueRoot; Vector3 tip = cr.position; Vector3 cf = cr.forward;
            int total = 0; string who = "";
            foreach (var r in p.GetComponentsInChildren<Renderer>())
            {
                if (r.name.StartsWith("Mao") || r.name.StartsWith("Antebraco")) continue;
                int cnt = 0;
                for (float s = 0.05f; s <= 2.2f; s += 0.02f) if (Inside(r, tip - cf * s)) cnt++;
                if (cnt > 0) { total += cnt; who += r.name + "=" + cnt*2 + "cm "; }
            }
            float topY = p.felt != null ? p.felt.position.y + p.felt.lossyScale.y * 0.5f : g.cue.Target.Position.y - 0.04f;
            Vector3 bp = g.cue.Target.Position;
            Vector3 bridge = new Vector3(bp.x, topY + 0.04f, bp.z) - g.cue.Dir * 0.30f;
            float lErr = Vector3.Distance(p.handL.position, bridge);
            float t = Vector3.Dot(p.handR.position - tip, cf);
            float rErr = Vector3.Distance(p.handR.position, tip + cf * t);
            sb.AppendLine("off=" + offs[a].ToString("F2") + " stand=" + stands[a].ToString("F2") + " lean=" + leans[a].ToString("F0") + " inPos=" + p.InPosition + " | taco dentro do corpo: " + (total*2) + "cm " + who + "| maoE-ponte " + (lErr*100f).ToString("F1") + "cm | maoD-taco " + (rErr*100f).ToString("F1") + "cm");
        }
        p.cueSideOffset = o0; p.standDistance = s0; p.leanDegrees = l0;
        return sb.ToString();
    }
}