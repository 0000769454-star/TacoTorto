using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using TacoTorto.Core;

namespace TacoTorto.Gameplay
{
    /// TEMPORÁRIO: roteiro de testes em Play Mode. Removido ao final da sessão.
    public class TacoTortoPlaytest : MonoBehaviour
    {
        public static readonly StringBuilder Log = new StringBuilder();
        public static bool Busy;
        MatchController m; BoardTable b;

        static void L(string s) { Log.AppendLine(s); }
        static string F(float f) { return f.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture); }
        static string V(Vector3 v) { return "(" + F(v.x) + "," + F(v.y) + "," + F(v.z) + ")"; }

        public void Run(string name) { if (!Busy) StartCoroutine(Wrap(name)); }

        IEnumerator Wrap(string name)
        {
            Busy = true;
            L("== " + name);
            m = MatchController.Instance; b = m.board;
            IEnumerator r = null;
            switch (name)
            {
                case "info": r = Info(); break;
                case "pickup": r = PickupTest(); break;
                case "camera": r = CameraTest(); break;
                case "shots": r = ShotsTest(); break;
                case "collisions": r = CollisionsTest(); break;
                case "player_win": r = PlayerWinTest(); break;
                case "ai_win": r = AiWinTest(); break;
                case "restart": r = RestartTest(); break;
            }
            if (r != null) yield return r;
            L("== fim " + name);
            Busy = false;
        }

        static void BeginTurn(MatchController mc, int p)
        {
            mc.SkipPickup();
            typeof(MatchController).GetMethod("BeginTurn", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(mc, new object[] { p });
        }

        IEnumerator PressKey(Key k)
        {
            var kb = Keyboard.current;
            InputSystem.QueueStateEvent(kb, new KeyboardState(k));
            yield return null; yield return null;
            InputSystem.QueueStateEvent(kb, new KeyboardState());
            yield return null;
        }

        void Shoot(Vector3 dir, float speed)
        {
            m.SkipPickup();
            m.EnterAim();
            m.cue.Show(b.cueBall, dir);
            m.cue.SetPower(PencilCue.SpeedToPower(speed));
            m.cue.Strike();
        }

        void LogHud()
        {
            foreach (var t in FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                string n = t.gameObject.name;
                if (n == "Titulo" || n == "Sub" || n == "PontosE" || n == "PontosD" || n == "Rodada")
                    L("  HUD " + (t.transform.parent != null ? t.transform.parent.name : "?") + "/" + n + " ativo=" + t.gameObject.activeInHierarchy + " texto=\"" + t.text.Replace("\n", " | ") + "\"");
            }
        }

// ---------------- pegar o lápis ----------------
        IEnumerator PickupTest()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            m.Restart();
            yield return new WaitForSeconds(0.3f);
            L("reiniciou: phase=" + m.phase + " lapis=" + m.playerOne.HasPencil + "/" + m.playerTwo.HasPencil);
            yield return PressKey(Key.E);
            L("E longe da mesa: phase=" + m.phase + " lapis J1=" + m.playerOne.HasPencil + " CanAim=" + m.human.CanAim);
            float t = 0f;
            while (!m.playerTwo.HasPencil && t < 20f) { yield return null; t += Time.deltaTime; }
            L("IA pegou sozinha=" + m.playerTwo.HasPencil + " em " + F(t) + "s; phase ainda=" + m.phase);
            yield return new WaitForSeconds(2f);
            L("sem o jogador, 2s depois: phase=" + m.phase);
            Vector3 s = m.station.StandPoint(0);
            m.playerOne.Warp(s, Quaternion.identity);
            yield return new WaitForSeconds(0.3f);
            L("perto: CanPick=" + m.CanPickPencil(0));
            yield return PressKey(Key.E);
            yield return new WaitForSeconds(2.8f);
            L("apos E: lapis J1=" + m.playerOne.HasPencil + " phase=" + m.phase + " vez=" + m.current);
            m.Restart();
            yield return new WaitForSeconds(0.3f);
            L("jogar de novo: phase=" + m.phase + " lapis=" + m.playerOne.HasPencil + "/" + m.playerTwo.HasPencil);
            // caminho real: o jogador anda do ponto inicial até a mesa
            Vector3[] path = { new Vector3(-1.9f, 0f, 1.6f), m.station.StandPoint(0) };
            float limit = Time.time + 12f;
            foreach (var p in path)
                while (m.playerOne.StepToward(p, 2.7f, Time.deltaTime) > 0.1f && Time.time < limit) yield return null;
            L("andou até a mesa: pos=" + V(m.playerOne.transform.position) + " CanPick=" + m.CanPickPencil(0));
        }


        // ---------------- info ----------------
        IEnumerator Info()
        {
            L("vsComputer=" + m.vsComputer + " BestOf=" + MatchSetup.BestOf + " fixedDt=" + F(Time.fixedDeltaTime) + " phase=" + m.phase + " current=" + m.current + " dificuldade=" + MatchSetup.Difficulty);
            L("board halfX=" + b.halfX + " halfZ=" + b.halfZ + " surfaceY=" + b.surfaceY + " frame=" + b.frameWidth);
            for (int i = 0; i < b.pockets.Length; i++) L("pocket " + i + " mouth=" + V(b.pockets[i].mouth.position) + " r=" + b.pockets[i].captureRadius);
            L("branca=" + V(b.cueBall.transform.position));
            for (int i = 0; i < b.gameBalls.Length; i++) L("bola " + i + "=" + V(b.gameBalls[i].transform.position));
            var rb = b.cueBall.Body;
            L("branca rb mass=" + rb.mass + " ld=" + rb.linearDamping + " ad=" + rb.angularDamping + " I=" + V(rb.inertiaTensor) + " (esperado 2/5mR2=" + F(0.4f * rb.mass * PaperBall.Radius * PaperBall.Radius) + ") maxAng=" + rb.maxAngularVelocity);
            yield break;
        }

        // ---------------- câmera ----------------
        void LogFrame(Camera cam)
        {
            var actor = m.ControlledActor;
            Vector3 feet = actor.transform.position;
            Vector3 head = feet + Vector3.up * actor.Height;
            Vector3 pivot = feet + Vector3.up * actor.Height * 0.8f;
            Vector3 vh = cam.WorldToViewportPoint(head), vf = cam.WorldToViewportPoint(feet);
            L("  cam pos=" + V(cam.transform.position) + " rotX=" + F(cam.transform.eulerAngles.x) + " dist ao pivô=" + F((cam.transform.position - pivot).magnitude) + " fov=" + F(cam.fieldOfView)
              + " | cabeça vp=(" + F(vh.x) + "," + F(vh.y) + ") pés vp=(" + F(vf.x) + "," + F(vf.y) + ") altura=" + F(actor.Height));
        }

        IEnumerator CameraTest()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var rig = m.rig; var cam = rig.GetComponent<Camera>();
            L("teclado=" + (Keyboard.current != null));
            yield return new WaitForSeconds(1.5f);
            L("inicio modo=" + rig.mode); LogFrame(cam);
            for (int i = 1; i <= 4; i++)
            {
                var before = rig.mode;
                yield return PressKey(Key.C);
                yield return new WaitForSeconds(1.3f);
                L("C #" + i + ": " + before + " -> " + rig.mode); LogFrame(cam);
            }
            // C enquanto mira
            m.EnterAim(); m.cue.Show(b.cueBall, Vector3.right);
            yield return new WaitForSeconds(1.0f);
            L("mirando: modo=" + rig.mode); LogFrame(cam);
            yield return PressKey(Key.C); yield return new WaitForSeconds(1.3f);
            L("mirando + C: modo=" + rig.mode); LogFrame(cam);
            yield return PressKey(Key.C); yield return new WaitForSeconds(1.3f);
            L("mirando + C de novo: modo=" + rig.mode); LogFrame(cam);
            m.CancelAim();
            yield return new WaitForSeconds(0.8f);
            L("cancelou a mira: modo=" + rig.mode); LogFrame(cam);
        }

        // ---------------- tacadas ----------------
        static float Theo(float v0, float t)
        {
            float A = PaperBall.RollDecel, D = PaperBall.Drag;
            return Mathf.Max(0f, (v0 + A / D) * Mathf.Exp(-D * t) - A / D);
        }

        IEnumerator Track(string name, PaperBall ball, float cmd, float maxT, bool expectZ)
        {
            var rb = ball.Body; float R = PaperBall.Radius;
            float yRest = b.surfaceY + R + 0.002f;
            float t = 0, peak = 0, path = 0, stopT = -1, ydev = 0, nextSample = 0.25f, rollRatio = -1, stillFor = 0f;
            int bounces = 0, jitter = 0, reversals = 0;
            Vector3 prevPos = rb.position, prevHv = Vector3.zero; float prevSp = 0f;
            var samples = new StringBuilder();
            var bl = new StringBuilder();
            while (t < maxT)
            {
                yield return new WaitForFixedUpdate();
                t += Time.fixedDeltaTime;
                Vector3 v = rb.linearVelocity; Vector3 hv = new Vector3(v.x, 0, v.z); float sp = hv.magnitude;
                Vector3 pos = rb.position;
                path += Vector3.Distance(new Vector3(pos.x, 0, pos.z), new Vector3(prevPos.x, 0, prevPos.z));
                if (sp > peak) peak = sp;
                if (ball.Pocketed) { L(name + ": ENCAÇAPADA em t=" + F(t) + "s (pico=" + F(peak) + ", caminho=" + F(path) + "m)"); yield break; }
                ydev = Mathf.Max(ydev, Mathf.Abs(pos.y - yRest));
                if (rollRatio < 0 && sp > 0.3f) { Vector3 w = rb.angularVelocity; rollRatio = new Vector3(w.x, 0, w.z).magnitude / (sp / R); }
                if (t >= nextSample && t <= 3.01f)
                {
                    samples.Append("t=" + F(t) + " v=" + F(sp) + " teo=" + F(Theo(cmd, t)) + "; ");
                    nextSample += 0.5f;
                }
                if (prevSp > 0.3f && Vector3.Dot(hv, prevHv) < 0f)
                {
                    bounces++;
                    if (bounces <= 3) bl.Append("[antes=" + F(prevSp) + " depois=" + F(sp) + " e=" + F(sp / prevSp) + "] ");
                }
                if (sp < 0.15f)
                {
                    if (sp > prevSp + 0.002f && prevSp > 0f) jitter++;
                    if (sp > 0.01f && prevSp > 0.01f && Vector3.Dot(hv, prevHv) < 0f) reversals++;
                }
                if (sp < 0.001f && peak > 0.3f) { stillFor += Time.fixedDeltaTime; if (stopT < 0) stopT = t; if (stillFor > 0.5f) break; }
                else stillFor = 0f;
                prevPos = pos; prevHv = hv; prevSp = sp;
            }
            L(name + ": pico=" + F(peak) + " (cmd " + F(cmd) + ") caminho=" + F(path) + "m paradaEm=" + F(stopT) + "s rolagem(ω/(v/R))=" + F(rollRatio) + " rebotes=" + bounces + " " + bl
              + " tremedeira(acelerações<0,15)=" + jitter + " inversões=" + reversals + " desvioY=" + F(ydev * 1000f) + "mm");
            L("   v(t): " + samples);
        }

        IEnumerator ShotsTest()
        {
            float[] speeds = { 0.9f, 2.4f, 5.4f };
            string[] names = { "FRACA", "MÉDIA", "FORTE" };
            for (int i = 0; i < speeds.Length; i++)
            {
                m.Restart(); yield return new WaitForSeconds(0.6f);
                b.cueBall.Respawn(b.BallPos(-1.0f, -0.25f));
                yield return new WaitForFixedUpdate();
                float cmd = speeds[i];
                L(names[i] + " cmd=" + F(cmd) + " m/s; modelo prevê parada em " + F(PaperBall.StopDistance(cmd)) + " m (sem rebotes)");
                Shoot(Vector3.right, cmd);
                yield return Track("tacada " + names[i], b.cueBall, cmd, 30f, false);
            }
            L("checagem inversa SpeedForStopDistance(StopDistance(2.4))=" + F(PaperBall.SpeedForStopDistance(PaperBall.StopDistance(2.4f))));
        }

        // ---------------- colisões ----------------
        IEnumerator CollisionsTest()
        {
            float R = PaperBall.Radius;
            foreach (float zoff in new float[] { 0f, R })
            {
                m.Restart(); yield return new WaitForSeconds(0.5f);
                b.gameBalls[1].Respawn(b.BallPos(0.9f, 0.40f));
                b.gameBalls[2].Respawn(b.BallPos(0.9f, -0.40f));
                b.gameBalls[0].Respawn(b.BallPos(0.0f, zoff));
                b.cueBall.Respawn(b.BallPos(-0.5f, 0f));
                yield return new WaitForFixedUpdate();
                float v0 = 1.5f;
                Shoot(Vector3.right, v0);
                var tgt = b.gameBalls[0]; var cue = b.cueBall;
                Vector3 preV = Vector3.zero; bool hit = false; float t = 0;
                while (t < 6f && !hit)
                {
                    yield return new WaitForFixedUpdate(); t += Time.fixedDeltaTime;
                    if (new Vector3(tgt.Body.linearVelocity.x, 0, tgt.Body.linearVelocity.z).magnitude > 0.05f) hit = true; else preV = cue.Body.linearVelocity;
                }
                for (int i = 0; i < 4; i++) yield return new WaitForFixedUpdate();
                Vector3 vc = cue.Body.linearVelocity, vt = tgt.Body.linearVelocity; vc.y = vt.y = 0; preV.y = 0;
                float keBefore = preV.sqrMagnitude, keAfter = vc.sqrMagnitude + vt.sqrMagnitude;
                L("corte " + (zoff == 0 ? "frontal" : "30°") + ": vAntes=" + F(preV.magnitude) + " branca depois=" + V(vc) + " alvo depois=" + V(vt)
                  + " | momento antes=" + F(preV.magnitude) + " depois=" + F((vc + vt).magnitude) + " | energia depois/antes=" + F(keAfter / Mathf.Max(keBefore, 1e-6f))
                  + " | ângulo alvo=" + F(Vector3.Angle(Vector3.right, vt)) + "° branca=" + F(Vector3.Angle(Vector3.right, vc)) + "° entre elas=" + F(Vector3.Angle(vc, vt)) + "°");
                yield return new WaitForSeconds(0.3f);
            }

            // quebra: todos os pares, sobreposição e saída da mesa
            var pairs = new HashSet<string>();
            float minDist = 9f, ydev = 0f; bool escaped = false;
            float[] zs = { 0f, 0.05f, -0.05f, 0.09f, -0.09f };
            foreach (float z in zs)
            {
                m.Restart(); yield return new WaitForSeconds(0.5f);
                b.cueBall.Respawn(b.BallPos(-0.55f, z));
                yield return new WaitForFixedUpdate();
                Shoot(Vector3.right, 3.2f);
                var all = new List<PaperBall> { b.cueBall, b.gameBalls[0], b.gameBalls[1], b.gameBalls[2] };
                float t = 0, still = 0; float yRest = b.surfaceY + R + 0.002f;
                while (t < 20f)
                {
                    yield return new WaitForFixedUpdate(); t += Time.fixedDeltaTime;
                    bool moving = false;
                    for (int i = 0; i < all.Count; i++)
                    {
                        if (all[i].Pocketed) continue;
                        if (all[i].IsMoving) moving = true;
                        Vector3 pi = all[i].transform.position;
                        ydev = Mathf.Max(ydev, Mathf.Abs(pi.y - yRest));
                        for (int j = i + 1; j < all.Count; j++)
                        {
                            if (all[j].Pocketed) continue;
                            float d = Vector3.Distance(pi, all[j].transform.position);
                            minDist = Mathf.Min(minDist, d);
                            if (d <= 2f * R + 0.004f) pairs.Add(i + "-" + j);
                        }
                    }
                    if (t > 0.6f && !moving) still += Time.fixedDeltaTime; else still = 0f;
                    if (still > 0.6f) break;
                }
                int pocketed = 0; foreach (var g in b.gameBalls) if (g.Pocketed) pocketed++;
                L("quebra z=" + F(z) + ": duração=" + F(t) + "s encaçapadas=" + pocketed + " branca caiu=" + b.cueBall.Pocketed);
            }
            var names = new[] { "branca", "b0", "b1", "b2" };
            var sbp = new StringBuilder();
            foreach (var p in pairs) { var s = p.Split('-'); sbp.Append(names[int.Parse(s[0])] + "×" + names[int.Parse(s[1])] + " "); }
            L("pares que colidiram (" + pairs.Count + "/6): " + sbp + "| menor distância entre centros=" + F(minDist) + " (2R=" + F(2 * R) + ") | desvio Y máx=" + F(ydev * 1000f) + "mm");
        }

        // ---------------- vitória do jogador ----------------
        Vector3 Inward(int pocket) { Vector3 d = b.Center - b.pockets[pocket].mouth.position; d.y = 0; return d.normalized; }

        IEnumerator WaitTurnEnd(float timeout)
        {
            float t = 0;
            yield return new WaitForSeconds(0.8f);
            while (t < timeout)
            {
                yield return null; t += Time.deltaTime;
                if (m.phase == MatchPhase.GameOver) yield break;
                if (m.phase == MatchPhase.Free && !b.AnyMoving()) yield break;
            }
            L("  TIMEOUT esperando fim da jogada, phase=" + m.phase);
        }

        List<int> CornerPockets()
        {
            var l = new List<int>();
            for (int i = 0; i < b.pockets.Length; i++)
            {
                Vector3 p = b.pockets[i].mouth.position;
                if (Mathf.Abs(p.x) > 0.6f && Mathf.Abs(p.z) > 0.3f) l.Add(i);
            }
            return l;
        }

IEnumerator PlayerWinTest()
        {
            var corners = CornerPockets();
            L("cantos=" + corners.Count);
            m.Restart(); yield return new WaitForSeconds(0.6f);
            L("início: phase=" + m.phase + " vez=" + m.current + " restam=" + m.BallsRemaining + "/" + m.TotalGameBalls);
            for (int i = 0; i < 3; i++)
            {
                Vector3 mp = b.pockets[corners[i]].mouth.position; Vector3 inw = Inward(corners[i]);
                b.gameBalls[i].Respawn(b.BallPos(mp.x + inw.x * 0.45f, mp.z + inw.z * 0.45f));
            }
            yield return new WaitForFixedUpdate();
            for (int k = 0; k < 3; k++)
            {
                Vector3 bp = b.gameBalls[k].transform.position;
                Vector3 inward = Inward(corners[k]);
                b.cueBall.Respawn(b.BallPos(bp.x + inward.x * 0.35f, bp.z + inward.z * 0.35f));
                yield return new WaitForFixedUpdate();
                L("tacada " + (k + 1) + ": bola " + k + " em " + V(bp) + " -> caçapa " + corners[k] + "; branca em " + V(b.cueBall.transform.position) + " restam=" + m.BallsRemaining + " vez=" + m.current);
                Shoot(-inward, 1.0f);
                yield return WaitTurnEnd(15f);
                L("  depois: phase=" + m.phase + " vez=" + m.current + " placar=" + m.score[0] + "x" + m.score[1] + " restam=" + m.BallsRemaining + " branca Pocketed=" + b.cueBall.Pocketed + " vencedor=" + m.lastWinner);
                if (m.phase == MatchPhase.GameOver) break;
            }
            yield return new WaitForSeconds(0.5f);
            L("final: phase=" + m.phase + " lastWinner=" + m.lastWinner + " roundWins=" + m.roundWins[0] + "x" + m.roundWins[1]);
            LogHud();
        }

        // ---------------- vitória da IA ----------------
        IEnumerator AiWinTest()
        {
            if (!m.vsComputer) { L("PULADO: modo 2 jogadores"); yield break; }
            var corners = CornerPockets();
            for (int attempt = 1; attempt <= 6; attempt++)
            {
                m.Restart(); yield return new WaitForSeconds(0.6f);
                b.gameBalls[0].MarkLost();
                b.gameBalls[1].MarkLost();
                int c = corners[attempt % corners.Count];
                Vector3 mp = b.pockets[c].mouth.position; Vector3 inw = Inward(c);
                b.gameBalls[2].Respawn(b.BallPos(mp.x + inw.x * 0.5f, mp.z + inw.z * 0.5f));
                b.cueBall.Respawn(b.BallPos(-0.3f + 0.1f * attempt, -0.2f));
                yield return new WaitForFixedUpdate();
                L("tentativa " + attempt + ": restam=" + m.BallsRemaining + ", vez da IA, alvo perto da caçapa " + c);
                BeginTurn(m, 1);
                float t = 0;
                while (t < 40f)
                {
                    yield return null; t += Time.deltaTime;
                    if (m.phase == MatchPhase.GameOver) break;
                    if (m.phase == MatchPhase.Free && m.current == 0 && t > 3f) break; // errou e passou a vez
                }
                L("  resultado: phase=" + m.phase + " vez=" + m.current + " placar=" + m.score[0] + "x" + m.score[1] + " restam=" + m.BallsRemaining + " vencedor=" + m.lastWinner + " (t=" + F(t) + "s)");
                if (m.phase == MatchPhase.GameOver) { yield return new WaitForSeconds(0.5f); LogHud(); break; }
            }
        }

        // ---------------- reinício ----------------
        IEnumerator RestartTest()
        {
            L("antes: phase=" + m.phase + " placar=" + m.score[0] + "x" + m.score[1] + " restam=" + m.BallsRemaining + " lastWinner=" + m.lastWinner);
            m.Restart();
            yield return new WaitForSeconds(0.8f);
            int act = 0; foreach (var g in b.gameBalls) if (g.gameObject.activeSelf && !g.Pocketed) act++;
            L("depois: phase=" + m.phase + " vez=" + m.current + " placar=" + m.score[0] + "x" + m.score[1] + " rodadas=" + m.roundWins[0] + "x" + m.roundWins[1] + " restam=" + m.BallsRemaining + " ativas=" + act + " branca=" + V(b.cueBall.transform.position) + " lastWinner=" + m.lastWinner);
            LogHud();
            // reinício no meio da tacada
            Shoot(Vector3.right, 2.0f);
            yield return new WaitForSeconds(0.6f);
            L("no meio da tacada: phase=" + m.phase);
            m.Restart();
            yield return new WaitForSeconds(1.0f);
            L("reiniciou no meio: phase=" + m.phase + " vez=" + m.current + " restam=" + m.BallsRemaining + " branca=" + V(b.cueBall.transform.position) + " movendo=" + b.AnyMoving());
        }
    }
}
