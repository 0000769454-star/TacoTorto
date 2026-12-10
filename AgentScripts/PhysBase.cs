
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
public class PhysRec : MonoBehaviour
{
    public Rigidbody rb; public List<float[]> d = new List<float[]>();
    void FixedUpdate() { d.Add(new float[] { Time.fixedTime, rb.position.x, rb.position.z, rb.linearVelocity.x, rb.linearVelocity.z, rb.angularVelocity.magnitude, rb.angularVelocity.x, rb.angularVelocity.z }); }
}
public static class PhysBase
{
    static Rancho.BilliardGame g; static Rancho.DungBall cb; static Rancho.DungBall[] obj;
    static void Place(Rancho.DungBall b, float x, float z, float vx, float vz)
    {
        var y = cb.transform.position.y;
        b.gameObject.SetActive(true);
        var rb = b.Body; rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
        rb.position = new Vector3(x, y, z); b.transform.position = new Vector3(x, y, z); b.transform.rotation = Quaternion.identity; rb.rotation = Quaternion.identity;
        rb.linearVelocity = new Vector3(vx, 0f, vz);
    }
    static void Park(Rancho.DungBall b, float x) { Place(b, x, 5f, 0, 0); b.Body.isKinematic = true; }
    static async Task Settle(int ms) { await Task.Delay(ms); }
    static float Sp(float[] s) { return Mathf.Sqrt(s[3] * s[3] + s[4] * s[4]); }
    static string Decel(List<float[]> d, float v0)
    {
        var sb = new StringBuilder();
        // tempo para cruzar bandas de velocidade e desaceleracao media dentro de +-0.1 m/s
        foreach (float v in new[] { 0.9f, 0.6f, 0.3f, 0.12f })
        {
            if (v > v0 - 0.05f) continue;
            float tHi = -1, tLo = -1;
            foreach (var s in d) { float sp = Sp(s); if (tHi < 0 && sp <= v + 0.1f) tHi = s[0]; if (tLo < 0 && sp <= Mathf.Max(0.02f, v - 0.1f)) { tLo = s[0]; break; } }
            if (tHi > 0 && tLo > tHi) sb.Append("a(" + v.ToString("F2") + "m/s)=" + (0.2f / (tLo - tHi)).ToString("F2") + "m/s2  ");
        }
        return sb.ToString();
    }
    public static async Task<string> Run()
    {
        g = Rancho.BilliardGame.Instance; var sb = new StringBuilder();
        cb = g.cueBall; obj = g.objectBalls;
        var rc = cb.gameObject.AddComponent<PhysRec>(); rc.rb = cb.Body;
        var r1 = obj[0].gameObject.AddComponent<PhysRec>(); r1.rb = obj[0].Body;
        sb.AppendLine("fixedDt=" + Time.fixedDeltaTime + " linDamp=" + cb.Body.linearDamping + " angDamp=" + cb.Body.angularDamping);
        // ---------- A) desaceleracao: bola sozinha, v0 = 1.0 e 2.0 m/s ao longo de +x (sem tocar na borda para 1.0)
        foreach (float v0 in new[] { 1.0f, 2.0f })
        {
            for (int i = 1; i < obj.Length; i++) Park(obj[i], 3f + i); Park(obj[0], 4f);
            rc.d.Clear();
            Place(cb, -1.1f, 0f, v0, 0f);
            float tmax = Time.realtimeSinceStartup + 20f;
            await Task.Delay(300);
            while (Time.realtimeSinceStartup < tmax && cb.Body.linearVelocity.sqrMagnitude > 0.0001f) await Task.Delay(50);
            var d = rc.d; float tEnd = d[d.Count - 1][0]; float t0 = d[0][0];
            float dist = 0; for (int i = 1; i < d.Count; i++) dist += Mathf.Sqrt(Mathf.Pow(d[i][1] - d[i - 1][1], 2) + Mathf.Pow(d[i][2] - d[i - 1][2], 2));
            float t05 = -1, t1 = -1; foreach (var s in d) { if (t05 < 0 && s[0] - t0 >= 0.5f) t05 = Sp(s); if (t1 < 0 && s[0] - t0 >= 1.0f) t1 = Sp(s); }
            float xFinal = d[d.Count - 1][1];
            // maior omega e quando atinge rolamento (omega*R ~ v)
            float R = Rancho.DungBall.Radius; float tRoll = -1; foreach (var s in d) { float sp = Sp(s); if (sp > 0.05f && Mathf.Abs(s[5] * R - sp) < 0.05f * sp) { tRoll = s[0] - t0; break; } }
            sb.AppendLine("A v0=" + v0.ToString("F1") + ": para em " + (tEnd - t0).ToString("F2") + "s, percorre " + dist.ToString("F2") + "m (x final " + xFinal.ToString("F2") + ") | v(0.5s)=" + t05.ToString("F2") + " v(1s)=" + t1.ToString("F2") + " | tempo p/ rolar sem deslizar=" + tRoll.ToString("F2") + "s | " + Decel(d, v0));
        }
        // ---------- B) borda: perpendicular e a 45 graus, v=2 m/s a partir de x=0.6
        foreach (var vel in new[] { new Vector2(2f, 0f), new Vector2(1.5f, 1.2f) })
        {
            Park(obj[0], 4f);
            rc.d.Clear(); Place(cb, 0.6f, -0.2f, vel.x, vel.y);
            await Task.Delay(1200);
            var d = rc.d; float vin = 0, vout = 0, tin = 0, tout = 0, vtIn = 0, vtOut = 0;
            for (int i = 1; i < d.Count; i++) if (d[i - 1][3] > 0.05f && d[i][3] < 0f) { vin = d[i - 1][3]; vout = -d[i][3]; vtIn = d[i - 1][4]; vtOut = d[i][4]; break; }
            sb.AppendLine("B vel=(" + vel.x.ToString("F1") + "," + vel.y.ToString("F1") + ") borda direita: vn_antes=" + vin.ToString("F2") + " vn_depois=" + vout.ToString("F2") + " => restituicao efetiva e=" + (vin > 0 ? (vout / vin).ToString("F2") : "n/d") + " | vt_antes=" + vtIn.ToString("F2") + " vt_depois=" + vtOut.ToString("F2") + " (retencao tangencial " + (Mathf.Abs(vtIn) > 0.01f ? (vtOut / vtIn).ToString("F2") : "n/d") + ")");
        }
        // ---------- C) bola-bola frontal: branca a 2 m/s contra bola parada
        foreach (float v0 in new[] { 2.0f, 0.8f })
        {
            Park(obj[1], 3.5f); Park(obj[2], 4.5f);
            rc.d.Clear(); r1.d.Clear();
            Place(obj[0], 0.0f, 0.0f, 0f, 0f); Place(cb, -0.6f, 0.0f, v0, 0f);
            await Task.Delay(900);
            float vObjMax = 0, vCueAfter = 0, vCueBefore = 0; float tHit = -1;
            foreach (var s in r1.d) { float sp = Sp(s); if (sp > 0.02f && tHit < 0) tHit = s[0]; vObjMax = Mathf.Max(vObjMax, s[3]); }
            foreach (var s in rc.d) { if (tHit > 0 && s[0] >= tHit + 0.03f && vCueAfter == 0) vCueAfter = s[3]; if (tHit > 0 && s[0] < tHit) vCueBefore = s[3]; }
            sb.AppendLine("C frontal v0=" + v0.ToString("F1") + ": branca antes=" + vCueBefore.ToString("F2") + " -> branca depois=" + vCueAfter.ToString("F2") + " (" + (vCueBefore > 0 ? (vCueAfter / vCueBefore * 100f).ToString("F0") : "n/d") + "% retida) | alvo vmax=" + vObjMax.ToString("F2") + " (" + (vCueBefore > 0 ? (vObjMax / vCueBefore * 100f).ToString("F0") : "n/d") + "% transferida)");
        }
        // ---------- D) bola-bola cortada: contato de ~30 graus (offset lateral 0.5*diametro)
        {
            Park(obj[1], 3.5f); Park(obj[2], 4.5f);
            rc.d.Clear(); r1.d.Clear(); float Rr = Rancho.DungBall.Radius;
            Place(obj[0], 0.0f, 0.0f, 0f, 0f); Place(cb, -0.6f, Rr * 1.0f, 2f, 0f);
            await Task.Delay(900);
            var s1 = r1.d[r1.d.Count - 1]; float vObj = 0; Vector2 dirObj = Vector2.zero; foreach (var s in r1.d) if (Sp(s) > vObj) { vObj = Sp(s); dirObj = new Vector2(s[3], s[4]); }
            Vector2 cueAfter = new Vector2(rc.d[rc.d.Count - 1][3], rc.d[rc.d.Count - 1][4]);
            float angObj = Mathf.Atan2(dirObj.y, dirObj.x) * Mathf.Rad2Deg;
            // angulo da branca logo apos o choque
            float tHit = -1; foreach (var s in r1.d) if (Sp(s) > 0.02f) { tHit = s[0]; break; }
            Vector2 cA = Vector2.zero; foreach (var s in rc.d) if (tHit > 0 && s[0] >= tHit + 0.03f) { cA = new Vector2(s[3], s[4]); break; }
            sb.AppendLine("D corte (b=1R): alvo vmax=" + vObj.ToString("F2") + " ang=" + angObj.ToString("F0") + "deg | branca apos=" + cA.magnitude.ToString("F2") + " ang=" + (Mathf.Atan2(cA.y, cA.x) * Mathf.Rad2Deg).ToString("F0") + "deg (separacao teorica ~90deg sem atrito)");
        }
        Object.Destroy(rc); Object.Destroy(r1);
        typeof(Rancho.BilliardGame).GetMethod("ResetGame", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).Invoke(g, null);
        sb.AppendLine("(jogo reiniciado ao fim: placar " + g.Scores[0] + "x" + g.Scores[1] + ")");
        return sb.ToString();
    }
}