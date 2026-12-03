
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
public static class FerdTimeline
{
    static StringBuilder sb; static float t0; static Rancho.RanchoCharacter fe, pl; static Rancho.BilliardGame g;
    static float maxTorso = 0f, minHeadErr = 999f, headErrAtAim = -1f, tPos = -1f, tShot = -1f, tRest = -1f, restDist = -1f, restYaw = -1f;
    static async Task<bool> WaitFor(System.Func<bool> c, int ms) { float end = Time.realtimeSinceStartup + ms / 1000f; while (Time.realtimeSinceStartup < end) { if (c()) return true; await Task.Delay(15); } return c(); }
    static void Row(string tag)
    {
        var bf = System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic;
        float ik = (float)typeof(Rancho.RanchoCharacter).GetField("ikW", bf).GetValue(fe);
        float tx = Mathf.DeltaAngle(0f, fe.torso.localEulerAngles.x);
        Vector3 bp = g.cue.Target != null ? g.cue.Target.Position : Vector3.zero;
        Vector3 look = bp + g.cue.Dir * 0.4f; float headErr = Vector3.Angle(fe.head.forward, look - fe.head.position);
        float t = Time.realtimeSinceStartup - t0;
        if (ik > 0.95f) { if (headErrAtAim < 0f) headErrAtAim = headErr; minHeadErr = Mathf.Min(minHeadErr, headErr); }
        maxTorso = Mathf.Max(maxTorso, tx);
        float rd = fe.restSpot != null ? Vector3.Distance(new Vector3(fe.transform.position.x, 0, fe.transform.position.z), new Vector3(fe.restSpot.position.x, 0, fe.restSpot.position.z)) : -1f;
        sb.AppendLine(t.ToString("F2") + " " + tag + " | use=" + fe.UsingCue + " inPos=" + fe.InPosition + " rest=" + fe.Resting + " cue=" + g.cue.State + " phase=" + g.Phase + " | ikW=" + ik.ToString("F2") + " torsoX=" + tx.ToString("F0") + " cabecaErr=" + headErr.ToString("F0") + "deg v=" + fe.Speed.ToString("F2") + " distRepouso=" + rd.ToString("F2"));
    }
    // Parte 1: espera a vez do Ferdinando, forca Overview (so runtime), grava ate a mira estar plena e congela.
    public static Task<string> Start() { return StartCore(true); }
    public static async Task<string> Full() { var a = await StartCore(false); var b = await Finish(); return a + "\n=== TACADA E RETORNO ===\n" + b; }
    static async Task<string> StartCore(bool freeze)
    {
        g = Rancho.BilliardGame.Instance; sb = new StringBuilder();
        foreach (var c in Object.FindObjectsByType<Rancho.RanchoCharacter>()) { if (c.playerIndex == 0) pl = c; else fe = c; }
        await WaitFor(() => g.Current == 0 && g.Phase == Rancho.BilliardGame.State.Aiming && g.cue.InputEnabled && pl.InPosition, 30000);
        await Task.Delay(800);
        g.cue.Shoot(0.6f);
        await WaitFor(() => g.Current == 1 && g.Phase == Rancho.BilliardGame.State.Aiming, 60000);
        g.cameraRig.SetMode(Rancho.GameCameraRig.Mode.Overview);   // apenas runtime, para enxergar a preparacao
        t0 = Time.realtimeSinceStartup; bool frozen = false; float last = -1f;
        while (Time.realtimeSinceStartup - t0 < 20f && g.Current == 1 && g.Phase == Rancho.BilliardGame.State.Aiming)
        {
            float t = Time.realtimeSinceStartup - t0;
            if (t - last >= 0.1f) { Row("prep"); last = t; }
            if (tPos < 0f && fe.InPosition) tPos = t;
            var bf = System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic;
            float ik = (float)typeof(Rancho.RanchoCharacter).GetField("ikW", bf).GetValue(fe);
            if (freeze && fe.UsingCue && fe.InPosition && ik >= 0.99f && g.cue.State.ToString() == "Aiming") { Time.timeScale = 0f; frozen = true; Row("CONGELADO"); break; }
            await Task.Delay(15);
        }
        return (frozen ? "congelado na mira plena" : "NAO congelou (a vez acabou antes)") + " | tEntrouPosicao=" + tPos.ToString("F2") + "s\n" + sb;
    }
    // Parte 2: descongela e grava tacada + retorno ate ficar parado no ponto de espera.
    public static async Task<string> Finish()
    {
        Time.timeScale = 1f; sb = new StringBuilder(); float last = -1f; float t1 = Time.realtimeSinceStartup;
        float tEnd = t1 + 40f;
        while (Time.realtimeSinceStartup < tEnd)
        {
            float t = Time.realtimeSinceStartup - t0;
            bool shot = g.Phase != Rancho.BilliardGame.State.Aiming || g.Current != 1;
            if (tShot < 0f && (g.Phase == Rancho.BilliardGame.State.Shooting)) tShot = t;
            if (t - last >= ((tShot > 0f && t - tShot < 1.2f) || (fe.Resting && fe.Speed > 0.02f) ? 0.1f : 0.5f)) { Row(g.Phase == Rancho.BilliardGame.State.Shooting ? "bolas" : "pos"); last = t; }
            if (tShot > 0f && fe.Resting && fe.Speed < 0.02f && !fe.UsingCue && t - tShot > 1f && Vector3.Distance(new Vector3(fe.transform.position.x,0,fe.transform.position.z), new Vector3(fe.restSpot.position.x,0,fe.restSpot.position.z)) < 0.05f)
            {
                tRest = t;
                restDist = Vector3.Distance(new Vector3(fe.transform.position.x,0,fe.transform.position.z), new Vector3(fe.restSpot.position.x,0,fe.restSpot.position.z));
                restYaw = Mathf.Abs(Mathf.DeltaAngle(fe.transform.eulerAngles.y, fe.restSpot.eulerAngles.y));
                Row("PARADO");
                break;
            }
            await Task.Delay(15);
        }
        string head = "RESUMO: tacadaEm=" + tShot.ToString("F2") + "s paradoNoRepousoEm=" + tRest.ToString("F2") + "s distFinalRepouso=" + (restDist*100f).ToString("F1") + "cm erroYawFinal=" + restYaw.ToString("F1") + "deg inclinacaoMaximaTronco=" + maxTorso.ToString("F0") + "deg erroCabecaNaMira(1a/min)=" + headErrAtAim.ToString("F0") + "/" + minHeadErr.ToString("F0") + "deg\n";
        return head + sb;
    }
}