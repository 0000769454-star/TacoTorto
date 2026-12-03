
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public static class Stage1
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
    static string Pen(Rancho.RanchoCharacter p, Rancho.CueController cue)
    {
        var cr = cue.cueRoot; int total = 0; string who = ""; int unknown = 0;
        foreach (var r in p.GetComponentsInChildren<Renderer>())
        {
            if (r.name.StartsWith("Mao") || r.name.StartsWith("Antebraco")) continue;
            var mf = r.GetComponent<MeshFilter>(); if (mf != null && mf.sharedMesh != null) { string mn = mf.sharedMesh.name; if (!(mn.StartsWith("Cube")||mn.StartsWith("Sphere")||mn.StartsWith("Cylinder")||mn.StartsWith("Capsule"))) unknown++; }
            int cnt = 0; for (float s = 0.05f; s <= 2.2f; s += 0.02f) if (Inside(r, cr.position - cr.forward * s)) cnt++;
            if (cnt > 0) { total += cnt; who += r.name + "=" + cnt*2 + "cm "; }
        }
        return p.name + ": taco dentro do corpo " + total*2 + "cm " + who + "(malhas nao testadas: " + unknown + ") inPos=" + p.InPosition;
    }
    public static async Task<string> Run()
    {
        var g = Rancho.BilliardGame.Instance; var kb = Keyboard.current; var sb = new StringBuilder(); var cue = g.cue;
        Rancho.RanchoCharacter pl = null, fe = null;
        foreach (var c in Object.FindObjectsByType<Rancho.RanchoCharacter>()) { if (c.playerIndex == 0) pl = c; else fe = c; }
        int shots = 0; cue.ShotFired += () => shots++;
        bool ready = await WaitFor(() => g.Current == 0 && g.Phase == Rancho.BilliardGame.State.Aiming && cue.InputEnabled, 25000);
        sb.AppendLine("pronto: " + ready + " minShotPower=" + cue.minShotPower);
        await Task.Delay(1500);
        sb.AppendLine("PENETRACAO (jogador): " + Pen(pl, cue));

        // T1: Espaco segurado antes de entrar em posicao (Tab -> Espaco -> Tab)
        InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Tab)); await Task.Delay(120);
        InputSystem.QueueStateEvent(kb, new KeyboardState()); await Task.Delay(200);
        InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Space)); await Task.Delay(150);
        InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Space, Key.Tab)); await Task.Delay(120);
        InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Space));
        bool en = await WaitFor(() => cue.InputEnabled, 25000);
        await Task.Delay(700);
        float pw = cue.Power; var st = cue.State;
        InputSystem.QueueStateEvent(kb, new KeyboardState()); await Task.Delay(700);
        sb.AppendLine("T1 (Espaco ja segurado ao habilitar): inputEn=" + en + " Power durante=" + pw.ToString("F2") + " estado apos soltar=" + cue.State + " tiros=" + shots + "  -> esperado: Power 0, sem tiro");

        // T2: toque curto (~80ms)
        await Task.Delay(300);
        InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Space)); await Task.Delay(80);
        InputSystem.QueueStateEvent(kb, new KeyboardState()); await Task.Delay(900);
        sb.AppendLine("T2 (toque ~80ms): tiros=" + shots + " cue=" + cue.State + " Phase=" + g.Phase + "  -> esperado: sem tiro");

        // T3: carga normal ~0.6s
        InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Space)); await Task.Delay(600);
        float p3 = cue.Power;
        InputSystem.QueueStateEvent(kb, new KeyboardState());
        await WaitFor(() => shots > 0, 4000);
        sb.AppendLine("T3 (carga normal): Power=" + p3.ToString("F2") + " tiros=" + shots + " Phase=" + g.Phase + "  -> esperado: 1 tiro");

        // Ferdinando: espera a vez dele
        bool fturn = await WaitFor(() => g.Current == 1 && g.Phase == Rancho.BilliardGame.State.Aiming && fe.InPosition, 40000);
        await Task.Delay(1200);
        sb.AppendLine("vez do Ferdinando alcancada: " + fturn);
        sb.AppendLine("PENETRACAO (Ferdinando): " + Pen(fe, cue));
        return sb.ToString();
    }
}