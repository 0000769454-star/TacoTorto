
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
public static class HandSweep
{
    static async Task<bool> WaitFor(System.Func<bool> c, int ms) { float end = Time.realtimeSinceStartup + ms / 1000f; while (Time.realtimeSinceStartup < end) { if (c()) return true; await Task.Delay(30); } return c(); }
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
    static int Pen(Rancho.RanchoCharacter p, Transform cr)
    {
        int total = 0;
        foreach (var r in p.GetComponentsInChildren<Renderer>())
        {
            if (r.name.StartsWith("Mao") || r.name.StartsWith("Antebraco")) continue;
            for (float s = 0.05f; s <= 2.2f; s += 0.02f) if (Inside(r, cr.position - cr.forward * s)) total++;
        }
        return total * 2;
    }
    public static async Task<string> Run(float[] margins, float[] leans, int settleMs)
    {
        var g = Rancho.BilliardGame.Instance; var sb = new StringBuilder();
        Rancho.RanchoCharacter p = null;
        foreach (var c in Object.FindObjectsByType<Rancho.RanchoCharacter>()) if (c.playerIndex == 0) p = c;
        float oM = p.tableMargin, oL = p.leanDegrees;
        await WaitFor(() => g.Current == 0 && g.Phase == Rancho.BilliardGame.State.Aiming && p.InPosition, 25000);
        await Task.Delay(1500);
        foreach (var lean in leans) foreach (var m in margins)
        {
            p.tableMargin = m; p.leanDegrees = lean;
            await Task.Delay(settleMs);
            var cr = g.cue.cueRoot; Vector3 bp = g.cue.Target.Position;
            float topY = p.felt != null ? p.felt.position.y + p.felt.lossyScale.y * 0.5f : bp.y - 0.04f;
            Vector3 bridge = new Vector3(bp.x, topY + 0.04f, bp.z) - g.cue.Dir * 0.30f;
            float lErr = Vector3.Distance(p.handL.position, bridge);
            float reach = (p.upperArmLength + p.foreArmLength) * p.transform.lossyScale.y;
            float need = Vector3.Distance(p.shoulderL.position, bridge);
            sb.AppendLine("margem=" + m.ToString("F2") + " lean=" + lean.ToString("F0") + " | mao E a " + (lErr*100f).ToString("F1") + "cm da ponte (alcance " + need.ToString("F2") + "/" + reach.ToString("F2") + ") | taco no corpo " + Pen(p, cr) + "cm | inPos=" + p.InPosition + " pos=" + p.transform.position);
        }
        p.tableMargin = oM; p.leanDegrees = oL;
        sb.AppendLine("restaurado: margem=" + oM + " lean=" + oL);
        return sb.ToString();
    }
}