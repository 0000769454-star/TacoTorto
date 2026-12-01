using System.Collections.Generic;
using UnityEngine;

namespace TacoTorto.Game
{
    /// <summary>Uma caçapa: centro, 'joelhos' (pontas das borrachas que formam a boca) e paredes reais, tudo no plano XZ (x,z).</summary>
    public class PocketInfo
    {
        public int index;
        public bool isSide;
        public Vector2 center;
        public Vector2 knuckleA, knuckleB;
        public Vector2 mouthCenter;
        public Vector2 outward;           // da boca para dentro da caçapa
        public float capture;
        public List<Vector2[]> walls = new List<Vector2[]>(); // segmentos [a,b] que a bola não pode atravessar

        public float MouthWidth { get { return Vector2.Distance(knuckleA, knuckleB); } }
    }

    /// <summary>
    /// Geometria real da mesa (bordas com bocas anguladas das caçapas). Fonte única de verdade:
    /// o construtor de colisores gera as malhas a partir daqui e a mira/IA calcula trajetórias com as mesmas paredes.
    /// </summary>
    public static class TableGeometry
    {
        public const float SideKx = 0.077f;        // a borracha lateral termina a 0,077 do centro
        public const float CornerKx = 1.175f;      // fim da borracha longa perto da caçapa de canto
        public const float CornerKz = 0.572f;      // fim da borracha curta perto da caçapa de canto
        public const float Xout = 1.465f, Zout = 0.83f;
        public const float WallSum = 2.07f;        // parede do fundo da caçapa de canto: x+z = 2,07
        public const float SideJawX = 0.150f, SideJawZ = 0.80f;
        public const float SideWallZ = 0.84f;
        public const float JawAngleDeg = 60f;
        public const float ColliderY0 = 0.74f, ColliderY1 = 0.88f;

        static readonly Vector2 K1 = new Vector2(CornerKx, TableLayout.HalfZ);
        static readonly Vector2 K2 = new Vector2(TableLayout.HalfX, CornerKz);

        static Vector2 JawEnd(Vector2 k, Vector2 u)
        {
            float s = (WallSum - (k.x + k.y)) / (u.x + u.y);
            return k + u * s;
        }

        public static Vector2 J1 { get { float a = JawAngleDeg * Mathf.Deg2Rad; return JawEnd(K1, new Vector2(Mathf.Cos(a), Mathf.Sin(a))); } }
        public static Vector2 J2 { get { float a = JawAngleDeg * Mathf.Deg2Rad; return JawEnd(K2, new Vector2(Mathf.Sin(a), Mathf.Cos(a))); } }

        static Vector2[] Mirror(Vector2[] pts, int sx, int sz)
        {
            var r = new Vector2[pts.Length];
            for (int i = 0; i < pts.Length; i++) r[i] = new Vector2(pts[i].x * sx, pts[i].y * sz);
            if (sx * sz < 0) System.Array.Reverse(r);
            return r;
        }

        /// <summary>Polígonos (anti-horário, vistos de cima) dos sólidos das bordas. Nome + pontos (x,z).</summary>
        public static List<KeyValuePair<string, Vector2[]>> RailPolygons()
        {
            var res = new List<KeyValuePair<string, Vector2[]>>();
            Vector2 j1 = J1, j2 = J2;
            string[] zn = { null, "N", "S" };

            var longRail = new[]
            {
                new Vector2(SideKx, TableLayout.HalfZ), K1, j1, new Vector2(j1.x, Zout),
                new Vector2(SideJawX, Zout), new Vector2(SideJawX, SideJawZ)
            };
            foreach (int sz in new[] { 1, -1 })
                foreach (int sx in new[] { 1, -1 })
                    res.Add(new KeyValuePair<string, Vector2[]>("Borda_" + (sz > 0 ? "N" : "S") + (sx > 0 ? "_Leste" : "_Oeste"), Mirror(longRail, sx, sz)));

            var shortRail = new[]
            {
                new Vector2(TableLayout.HalfX, CornerKz), new Vector2(TableLayout.HalfX, -CornerKz),
                new Vector2(j2.x, -j2.y), new Vector2(Xout, -j2.y), new Vector2(Xout, j2.y), new Vector2(j2.x, j2.y)
            };
            foreach (int sx in new[] { 1, -1 })
                res.Add(new KeyValuePair<string, Vector2[]>("Borda_" + (sx > 0 ? "L" : "O"), Mirror(shortRail, sx, 1)));

            Vector2 n = new Vector2(0.7071f, 0.7071f) * 0.05f;
            var cornerWall = new[] { j1, j2, j2 + n, j1 + n };
            foreach (int sz in new[] { 1, -1 })
                foreach (int sx in new[] { 1, -1 })
                    res.Add(new KeyValuePair<string, Vector2[]>("Fundo_Canto_" + (sx > 0 ? "L" : "O") + (sz > 0 ? "N" : "S"), Mirror(cornerWall, sx, sz)));

            var sideWall = new[] { new Vector2(-SideJawX, SideJawZ), new Vector2(SideJawX, SideJawZ), new Vector2(SideJawX, SideWallZ), new Vector2(-SideJawX, SideWallZ) };
            foreach (int sz in new[] { 1, -1 })
                res.Add(new KeyValuePair<string, Vector2[]>("Fundo_Lateral_" + (sz > 0 ? "N" : "S"), Mirror(sideWall, 1, sz)));
            return res;
        }

        static PocketInfo[] pockets;
        public static PocketInfo[] Pockets
        {
            get { if (pockets == null) pockets = BuildPockets(); return pockets; }
        }

        static void Seg(PocketInfo p, Vector2 a, Vector2 b) { p.walls.Add(new[] { a, b }); }

        static PocketInfo[] BuildPockets()
        {
            var list = new List<PocketInfo>();
            Vector2 j1 = J1, j2 = J2;
            for (int i = 0; i < TableLayout.PocketPositions.Length; i++)
            {
                Vector3 c3 = TableLayout.PocketPositions[i];
                var p = new PocketInfo { index = i, center = new Vector2(c3.x, c3.z), isSide = Mathf.Abs(c3.x) < 0.01f };
                if (!p.isSide)
                {
                    int sx = c3.x > 0 ? 1 : -1, sz = c3.z > 0 ? 1 : -1;
                    Vector2 k1 = new Vector2(K1.x * sx, K1.y * sz), k2 = new Vector2(K2.x * sx, K2.y * sz);
                    Vector2 e1 = new Vector2(j1.x * sx, j1.y * sz), e2 = new Vector2(j2.x * sx, j2.y * sz);
                    p.knuckleA = k1; p.knuckleB = k2;
                    p.outward = new Vector2(sx, sz).normalized;
                    p.capture = 0.075f;
                    Seg(p, k1, e1); Seg(p, k2, e2); Seg(p, e1, e2);
                    Seg(p, k1, new Vector2(k1.x - 0.35f * sx, k1.y));
                    Seg(p, k2, new Vector2(k2.x, k2.y - 0.35f * sz));
                }
                else
                {
                    int sz = c3.z > 0 ? 1 : -1;
                    Vector2 ka = new Vector2(-SideKx, TableLayout.HalfZ * sz), kb = new Vector2(SideKx, TableLayout.HalfZ * sz);
                    Vector2 ea = new Vector2(-SideJawX, SideJawZ * sz), eb = new Vector2(SideJawX, SideJawZ * sz);
                    p.knuckleA = ka; p.knuckleB = kb;
                    p.outward = new Vector2(0f, sz);
                    p.capture = 0.07f;
                    Seg(p, ka, ea); Seg(p, kb, eb); Seg(p, ea, eb);
                    Seg(p, ka, new Vector2(ka.x - 0.35f, ka.y));
                    Seg(p, kb, new Vector2(kb.x + 0.35f, kb.y));
                }
                p.mouthCenter = (p.knuckleA + p.knuckleB) * 0.5f;
                list.Add(p);
            }
            return list.ToArray();
        }

        /// <summary>Contorno do feltro jogável (octógono com os cantos cortados na linha das bocas), anti-horário visto de cima. Colisor e visual usam o mesmo.</summary>
        public static Vector2[] FloorPolygon()
        {
            Vector2 a = K1, b = K2;
            return new[]
            {
                new Vector2(a.x, -a.y), new Vector2(b.x, -b.y), new Vector2(b.x, b.y), new Vector2(a.x, a.y),
                new Vector2(-a.x, a.y), new Vector2(-b.x, b.y), new Vector2(-b.x, -b.y), new Vector2(-a.x, -a.y)
            };
        }

        // ---------------- utilidades 2D ----------------
        public static float PointSegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a; float l2 = ab.sqrMagnitude;
            float t = l2 > 1e-9f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / l2) : 0f;
            return Vector2.Distance(p, a + ab * t);
        }

        static bool SegCross(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            float d1 = Cross(b - a, c - a), d2 = Cross(b - a, d - a), d3 = Cross(d - c, a - c), d4 = Cross(d - c, b - c);
            return d1 * d2 < 0f && d3 * d4 < 0f;
        }
        static float Cross(Vector2 u, Vector2 v) { return u.x * v.y - u.y * v.x; }

        public static float SegSegDist(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            if (SegCross(a, b, c, d)) return 0f;
            return Mathf.Min(Mathf.Min(PointSegDist(a, c, d), PointSegDist(b, c, d)), Mathf.Min(PointSegDist(c, a, b), PointSegDist(d, a, b)));
        }

        /// <summary>Menor distância do trajeto do CENTRO da bola (a→b) às paredes da caçapa. Precisa ser >= raio da bola.</summary>
        public static float PathClearance(Vector2 a, Vector2 b, PocketInfo pk)
        {
            float best = float.MaxValue;
            foreach (var w in pk.walls) best = Mathf.Min(best, SegSegDist(a, b, w[0], w[1]));
            return best;
        }

        /// <summary>
        /// Ponto-alvo para o centro de uma bola em 'from' entrar na caçapa: varre a boca entre os dois joelhos e escolhe o
        /// ponto com maior folga (não a posição visual da caçapa). Retorna false se nenhum trajeto livre existe.
        /// </summary>
        public static bool PocketTarget(Vector2 from, PocketInfo pk, out Vector2 target, out float clearance)
        {
            float need = TableLayout.BallRadius + 0.004f;
            float bestScore = float.MinValue; target = pk.center; clearance = 0f; bool ok = false;
            for (int i = 0; i <= 20; i++)
            {
                float t = i / 20f;
                Vector2 m = Vector2.Lerp(pk.knuckleA, pk.knuckleB, t);
                Vector2 tgt = m + pk.outward * 0.075f;
                // não pode ir 'de costas' para a boca
                if (Vector2.Dot(tgt - from, pk.outward) <= 0.02f) continue;
                float cl = PathClearance(from, tgt, pk);
                if (cl < need) continue;
                float score = Mathf.Min(cl, 0.05f) - 0.03f * Mathf.Abs(t - 0.5f);
                if (score > bestScore) { bestScore = score; target = tgt; clearance = cl; ok = true; }
            }
            return ok;
        }

        /// <summary>true se uma bola em 'pos' andando na direção 'dir' (unitária, plano XZ) entra em alguma caçapa.</summary>
        public static bool WillEnterPocket(Vector2 pos, Vector2 dir, out PocketInfo hit)
        {
            hit = null; float bestT = float.MaxValue;
            foreach (var pk in Pockets)
            {
                float t = Vector2.Dot(pk.center - pos, dir);
                if (t <= 0f) continue;
                Vector2 q = pos + dir * t;
                if (Vector2.Distance(q, pk.center) > pk.capture * 0.9f) continue;
                if (PathClearance(pos, q, pk) < TableLayout.BallRadius * 0.98f) continue;
                if (t < bestT) { bestT = t; hit = pk; }
            }
            return hit != null;
        }

        /// <summary>O ponto (centro de bola) está na região das bocas, onde passar da linha da borracha é legítimo?</summary>
        public static bool NearMouth(Vector2 p, float slack)
        {
            foreach (var pk in Pockets)
                if (Vector2.Distance(p, pk.center) < (pk.isSide ? 0.17f : 0.24f) + slack) return true;
            return false;
        }
    }
}
