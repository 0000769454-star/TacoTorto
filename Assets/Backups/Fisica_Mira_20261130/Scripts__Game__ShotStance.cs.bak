using System.Collections.Generic;
using UnityEngine;

namespace TacoTorto.Game
{
    /// <summary>
    /// Postura de tacada compartilhada pelo jogador e pelo Zé: onde ficam os quadris,
    /// como o corpo se inclina e onde as mãos pegam o taco (mão de trás) e fazem a ponte (mão da frente).
    /// </summary>
    public static class ShotStance
    {
        public const float Bend = 72f;
        const float HipsBehind = 1.20f;
        const float OutsideX = 1.47f + 0.28f;
        const float OutsideZ = 0.83f + 0.28f;

        /// <summary>Posição (no chão) dos quadris para uma tacada, sempre fora da mesa.</summary>
        public static Vector3 Hips(Vector3 ball, Vector3 dir, out float bridge)
        {
            dir.y = 0f; dir.Normalize();
            float d = HipsBehind;
            Vector3 h = ball - dir * d;
            for (int i = 0; i < 60 && Mathf.Abs(h.x) < OutsideX && Mathf.Abs(h.z) < OutsideZ; i++)
            {
                d += 0.05f;
                h = ball - dir * d;
            }
            h.y = 0f;
            bridge = Mathf.Clamp(d - 0.45f - 0.60f, 0.17f, 0.50f);
            return h;
        }

        /// <summary>Mãos: esquerda (0) faz a ponte no feltro; direita (1) segura o taco.</summary>
        public static void Hands(StylizedHumanoid h, Transform cue, Vector3 ball, Vector3 dir, float bridge, float gripS, bool bridgeOn, bool gripOn)
        {
            dir.y = 0f; dir.Normalize();
            Vector3 lat = Vector3.Cross(Vector3.up, dir);
            if (bridgeOn)
            {
                Vector3 wrist = ball - dir * (bridge + 0.09f);
                wrist.y = TableLayout.FeltY + 0.052f;
                h.SetHand(0, wrist, Vector3.up, 0.5f, 0.9f, -lat * 0.8f + Vector3.down * 0.5f - dir * 0.2f);
            }
            else h.ReleaseHand(0);

            if (gripOn && cue != null)
            {
                Vector3 grip = cue.position + cue.up * gripS + Vector3.up * 0.035f;
                h.SetHand(1, grip, Vector3.Lerp(Vector3.up, lat, 0.5f), 0.85f, 0.3f, lat * 0.8f + Vector3.down * 0.4f - dir * 0.3f);
            }
            else h.ReleaseHand(1);
        }
    }

    /// <summary>Caminho ao redor da mesa: evita atravessar a mesa ao ir de um lado ao outro.</summary>
    public static class TableRing
    {
        const float RX = 2.05f, RZ = 1.40f;       // retângulo do anel de circulação
        const float BlockX = 1.47f + 0.30f, BlockZ = 0.83f + 0.30f;

        static readonly Vector3[] Corners =
        {
            new Vector3(RX, 0f, RZ), new Vector3(RX, 0f, -RZ), new Vector3(-RX, 0f, -RZ), new Vector3(-RX, 0f, RZ),
        };

        static float Perimeter => 4f * (RX + RZ);

        public static bool Clear(Vector3 a, Vector3 b)
        {
            for (int i = 0; i <= 28; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, i / 28f);
                if (Mathf.Abs(p.x) < BlockX && Mathf.Abs(p.z) < BlockZ) return false;
            }
            return true;
        }

public static List<Vector3> Path(Vector3 from, Vector3 to)
        {
            from.y = to.y = 0f;
            var result = new List<Vector3>();
            if (Clear(from, to)) { result.Add(to); return result; }

            float sa = Project(from, out Vector3 pa);
            float sb = Project(to, out Vector3 pb);
            result.Add(pa);

            float P = Perimeter;
            float fwd = (sb - sa + P) % P;
            bool forward = fwd <= P * 0.5f;
            float arc = forward ? fwd : P - fwd;
            float[] cp = { 0f, 2f * RZ, 2f * RZ + 2f * RX, 4f * RZ + 2f * RX };

            var found = new List<KeyValuePair<float, int>>();
            for (int i = 0; i < 4; i++)
            {
                float d = forward ? (cp[i] - sa + P) % P : (sa - cp[i] + P) % P;
                if (d > 0.001f && d < arc - 0.001f) found.Add(new KeyValuePair<float, int>(d, i));
            }
            found.Sort((x, y) => x.Key.CompareTo(y.Key));
            foreach (var kv in found) result.Add(Corners[kv.Value]);

            result.Add(pb);
            result.Add(to);
            return result;
        }

        // projeta um ponto na borda do retângulo; devolve o parâmetro de perímetro
        static float Project(Vector3 p, out Vector3 onRing)
        {
            float bestD = float.MaxValue; float bestS = 0f; onRing = Corners[0];
            float acc = 0f;
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = Corners[i], b = Corners[(i + 1) % 4];
                Vector3 ab = b - a; float len = ab.magnitude;
                float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / (len * len));
                Vector3 q = a + ab * t;
                float d = (p - q).sqrMagnitude;
                if (d < bestD) { bestD = d; bestS = acc + t * len; onRing = q; }
                acc += len;
            }
            return bestS;
        }
    }
}
