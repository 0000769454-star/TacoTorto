
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public class CalRec : MonoBehaviour
{
    public Rigidbody rb; public Rigidbody other;
    public List<float[]> d = new List<float[]>();
    void FixedUpdate()
    {
        var o = other != null ? other.position : Vector3.zero;
        var ov = other != null ? other.linearVelocity : Vector3.zero;
        d.Add(new float[] { Time.fixedTime, rb.position.x, rb.position.z, rb.linearVelocity.x, rb.linearVelocity.z, o.x, o.z, ov.x, ov.z });
    }
}

public static class Cal
{
    static float Sp(float[] s) { return Mathf.Sqrt(s[3] * s[3] + s[4] * s[4]); }
    static float OSp(float[] s) { return Mathf.Sqrt(s[7] * s[7] + s[8] * s[8]); }

    static void Place(Rancho.DungBall b, float x, float z, float vx, float vz)
    {
        var y = b.transform.position.y; b.gameObject.SetActive(true);
        var rb = b.Body; rb.isKinematic = false; rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
        rb.position = new Vector3(x, y, z); b.transform.position = new Vector3(x, y, z);
        b.transform.rotation = Quaternion.identity; rb.rotation = Quaternion.identity;
        rb.linearVelocity = new Vector3(vx, 0f, vz);
    }

    public static async Task<string> Run()
    {
        var g = Rancho.BilliardGame.Instance; var cb = g.cueBall; var sb = new StringBuilder();
        float R = Rancho.DungBall.Radius;
        sb.AppendLine("cue.rollingDecel=" + cb.rollingDecel + " linearDamping=" + cb.Body.linearDamping + " angDamp=" + cb.Body.angularDamping + " maxAng=" + cb.Body.maxAngularVelocity);

        var rc = cb.gameObject.AddComponent<CalRec>(); rc.rb = cb.Body;
        float[] dts = { 0.2f, 0.4f, 0.6f, 0.8f, 1.0f, 1.2f, 1.4f, 1.6f, 1.8f, 2.0f, 2.2f };
        sb.AppendLine("A) BOLA LIVRE: v0 -> velocidade apos d metros (ate a borda, x<1.05); '-' = nao alcancou");
        sb.Append("  d(m):    "); foreach (var t in dts) sb.Append(t.ToString("F1").PadLeft(6)); sb.AppendLine("   Dstop");
        foreach (float v0 in new[] { 0.5f, 0.8f, 1.0f, 1.3f, 1.6f, 2.0f, 2.5f, 3.0f, 4.0f, 5.5f })
        {
            for (int i = 0; i < g.objectBalls.Length; i++) { Place(g.objectBalls[i], 3f + i, 5f, 0, 0); g.objectBalls[i].Body.isKinematic = true; }
            rc.d.Clear(); Place(cb, -1.15f, 0f, v0, 0f);
            float tmax = Time.realtimeSinceStartup + 20f; await Task.Delay(200);
            while (Time.realtimeSinceStartup < tmax && cb.Body.linearVelocity.sqrMagnitude > 0.0001f && cb.Body.position.x < 1.05f) await Task.Delay(30);
            bool reachedBorder = cb.Body.position.x >= 1.05f;
            var d = rc.d; float cum = 0; var row = new StringBuilder();
            var cumList = new List<float>(); cumList.Add(0);
            for (int i = 1; i < d.Count; i++) { cum += Mathf.Sqrt(Mathf.Pow(d[i][1] - d[i - 1][1], 2) + Mathf.Pow(d[i][2] - d[i - 1][2], 2)); cumList.Add(cum); }
            foreach (var t in dts)
            {
                float v = -1;
                for (int i = 0; i < d.Count; i++) if (cumList[i] >= t && d[i][1] < 1.05f) { v = Sp(d[i]); break; }
                row.Append((v < 0 ? "-" : v.ToString("F2")).PadLeft(6));
            }
            string stop = reachedBorder ? ">" + cum.ToString("F2") : cum.ToString("F2");
            sb.AppendLine("  v0=" + v0.ToString("F1").PadRight(4) + row + "   " + stop);
            if (reachedBorder) { Place(cb, 0f, 0f, 0f, 0f); await Task.Delay(100); }
        }
        Object.Destroy(rc);

        sb.AppendLine("B) COLISAO: velocidade da branca no impacto, do alvo logo apos, razao; alvo anda para -x");
        sb.AppendLine("  cut  v0   v_imp  v_alvo  v_alvo/(v_imp*cos)  alvo_dist(m)  branca_v_apos");
        foreach (float cutDeg in new[] { 0f, 30f, 60f })
        {
            foreach (float v0 in new[] { 1.5f, 2.5f, 4.0f })
            {
                for (int i = 0; i < g.objectBalls.Length; i++) { Place(g.objectBalls[i], 3f + i, 5f, 0, 0); g.objectBalls[i].Body.isKinematic = true; }
                var ob = g.objectBalls[0]; ob.Body.isKinematic = false;
                var rc2 = cb.gameObject.AddComponent<CalRec>(); rc2.rb = cb.Body; rc2.other = ob.Body;
                float th = cutDeg * Mathf.Deg2Rad;
                Vector3 O = new Vector3(0.5f, ob.transform.position.y, 0f);
                Vector3 G = O + new Vector3(2f * R, 0, 0);
                Vector3 uCG = new Vector3(-Mathf.Cos(th), 0, Mathf.Sin(th));
                Vector3 start = G - uCG * 0.30f;
                Place(ob, O.x, O.z, 0, 0);
                Place(cb, start.x, start.z, uCG.x * v0, uCG.z * v0);
                rc2.d.Clear();
                await Task.Delay(200);
                float tm2 = Time.realtimeSinceStartup + 14f;
                while (Time.realtimeSinceStartup < tm2 && (cb.Body.linearVelocity.sqrMagnitude > 0.0004f || ob.Body.linearVelocity.sqrMagnitude > 0.0004f) && ob.Body.position.x > -1.1f) await Task.Delay(30);
                var d = rc2.d; float vimp = -1; int ci = -1;
                for (int i = 1; i < d.Count; i++)
                {
                    float dist = Mathf.Sqrt(Mathf.Pow(d[i][1] - d[i][5], 2) + Mathf.Pow(d[i][2] - d[i][6], 2));
                    if (dist <= 2f * R + 0.006f) { vimp = Sp(d[i - 1]); ci = i; break; }
                }
                float vo = 0f; float vcAfter = 0f;
                if (ci >= 0) { for (int i = ci; i < Mathf.Min(d.Count, ci + 12); i++) vo = Mathf.Max(vo, OSp(d[i])); vcAfter = Sp(d[Mathf.Min(d.Count - 1, ci + 12)]); }
                float odist = 0; for (int i = 1; i < d.Count; i++) odist += Mathf.Sqrt(Mathf.Pow(d[i][5] - d[i - 1][5], 2) + Mathf.Pow(d[i][6] - d[i - 1][6], 2));
                bool border = ob.Body.position.x <= -1.1f;
                float ratio = vimp > 0 ? vo / (vimp * Mathf.Cos(th)) : -1;
                sb.AppendLine("  " + cutDeg.ToString("F0").PadLeft(3) + "  " + v0.ToString("F1") + "  " + vimp.ToString("F2") + "   " + vo.ToString("F2") + "      " + ratio.ToString("F2") + "            " + (border ? ">" : "") + odist.ToString("F2") + "         " + vcAfter.ToString("F2"));
                Object.Destroy(rc2);
            }
        }
        typeof(Rancho.BilliardGame).GetMethod("ResetGame", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).Invoke(g, null);
        return sb.ToString();
    }
}
