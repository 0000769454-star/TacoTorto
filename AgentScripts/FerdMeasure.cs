
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
public static class FerdMeasure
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
    public static async Task<string> Run(float margin, float lean)
    {
        var g = Rancho.BilliardGame.Instance; var cue = g.cue; var sb = new StringBuilder();
        Rancho.RanchoCharacter fe = null;
        foreach (var c in Object.FindObjectsByType<Rancho.RanchoCharacter>()) if (c.playerIndex == 1) fe = c;
        float oM = fe.tableMargin, oL = fe.leanDegrees;
        fe.tableMargin = margin; fe.leanDegrees = lean;
        int shots = 0; cue.ShotFired += () => shots++;
        await WaitFor(() => g.Current == 0 && g.Phase == Rancho.BilliardGame.State.Aiming && cue.InputEnabled, 25000);
        await Task.Delay(500);
        var shoot = typeof(Rancho.CueController).GetMethod("Shoot", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        shoot.Invoke(cue, new object[] { 0.6f });
        await WaitFor(() => g.Current == 1 && g.Phase == Rancho.BilliardGame.State.Aiming, 45000);
        string last = "sem amostra"; int n = 0;
        float end = Time.realtimeSinceStartup + 20f;
        int shotsBefore = shots;
        while (Time.realtimeSinceStartup < end && g.Current == 1 && g.Phase == Rancho.BilliardGame.State.Aiming)
        {
            if (fe.InPosition && fe.UsingCue)
            {
                var cr = cue.cueRoot; Vector3 bp = cue.Target.Position;
                float topY = fe.felt != null ? fe.felt.position.y + fe.felt.lossyScale.y * 0.5f : bp.y - 0.04f;
                Vector3 bridge = new Vector3(bp.x, topY + 0.04f, bp.z) - cue.Dir * 0.30f;
                float lErr = Vector3.Distance(fe.handL.position, bridge);
                float reach = (fe.upperArmLength + fe.foreArmLength) * fe.transform.lossyScale.y;
                float need = Vector3.Distance(fe.shoulderL.position, bridge);
                last = "mao E a " + (lErr*100f).ToString("F1") + "cm da ponte (alcance " + need.ToString("F2") + "/" + reach.ToString("F2") + ") | taco no corpo " + Pen(fe, cr) + "cm | pos=" + fe.transform.position;
                n++;
            }
            await Task.Delay(100);
        }
        sb.AppendLine("Ferdinando margem=" + margin.ToString("F2") + " lean=" + lean.ToString("F0") + " (amostras=" + n + "): ultima amostra antes da tacada -> " + last);
        fe.tableMargin = oM; fe.leanDegrees = oL;
        return sb.ToString();
    }
}