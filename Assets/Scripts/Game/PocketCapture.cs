using System.Collections.Generic;
using UnityEngine;

namespace TacoTorto.Game
{
    /// <summary>
    /// Funis das caçapas e a regra ÚNICA de captura. A bola é encaçapada quando o CENTRO dela passa da linha da boca
    /// (entre os dois joelhos das borrachas) e está dentro do funil. Física, previsão da mira e IA usam esta mesma regra,
    /// e o feltro (visual e colisor) termina exatamente nessa linha, então o buraco que se vê é o buraco que existe.
    /// </summary>
    public static class PocketCapture
    {
        /// <summary>Folga: o centro da bola precisa passar da linha da boca por esta distância (m).</summary>
        public const float CaptureDepth = 0.006f;
        /// <summary>Altura do fundo visual da caçapa (topo do avental da mesa).</summary>
        public const float PitY = 0.745f;

        public class Funnel
        {
            public int index;
            public bool isSide;
            public Vector2[] poly;          // quadrilátero convexo: joelho A, joelho B, fundo B, fundo A
            public Vector2 mouthA, mouthB, mouthMid;
            public Vector2 mouthNormal;     // aponta da mesa para dentro da caçapa
            public Vector2 center;          // centro do funil
            public Vector2[][] innerWalls;  // paredes reais onde a bola cai (joelho A->fundo A, joelho B->fundo B, fundo)
        }

        static Funnel[] funnels;
        public static Funnel[] Funnels { get { if (funnels == null) funnels = Build(); return funnels; } }

        static Funnel[] Build()
        {
            var pks = TableGeometry.Pockets;
            var list = new Funnel[pks.Length];
            Vector2 j1 = TableGeometry.J1, j2 = TableGeometry.J2;
            for (int i = 0; i < pks.Length; i++)
            {
                var pk = pks[i];
                var f = new Funnel { index = i, isSide = pk.isSide };
                Vector2 eA, eB;
                if (!pk.isSide)
                {
                    int sx = pk.center.x > 0f ? 1 : -1, sz = pk.center.y > 0f ? 1 : -1;
                    eA = new Vector2(j1.x * sx, j1.y * sz);   // fundo do lado do joelho A (borracha longa)
                    eB = new Vector2(j2.x * sx, j2.y * sz);   // fundo do lado do joelho B (borracha curta)
                }
                else
                {
                    int sz = pk.center.y > 0f ? 1 : -1;
                    eA = new Vector2(-TableGeometry.SideJawX, TableGeometry.SideJawZ * sz);
                    eB = new Vector2(TableGeometry.SideJawX, TableGeometry.SideJawZ * sz);
                }
                f.poly = new[] { pk.knuckleA, pk.knuckleB, eB, eA };
                f.mouthA = pk.knuckleA; f.mouthB = pk.knuckleB;
                f.mouthMid = (pk.knuckleA + pk.knuckleB) * 0.5f;
                Vector2 m = f.mouthB - f.mouthA;
                Vector2 n = new Vector2(-m.y, m.x).normalized;
                Vector2 c = Vector2.zero; foreach (var v in f.poly) c += v; c /= f.poly.Length;
                if (Vector2.Dot(n, c - f.mouthMid) < 0f) n = -n;
                f.mouthNormal = n; f.center = c;
                f.innerWalls = new[]
                {
                    new[] { pk.knuckleA, eA },
                    new[] { pk.knuckleB, eB },
                    new[] { eA, eB },
                };
                list[i] = f;
            }
            return list;
        }

        /// <summary>Ponto dentro de um polígono convexo (qualquer orientação).</summary>
        public static bool Contains(Vector2[] poly, Vector2 p)
        {
            bool pos = false, neg = false;
            for (int i = 0; i < poly.Length; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % poly.Length];
                float c = (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
                if (c > 0f) pos = true; else if (c < 0f) neg = true;
                if (pos && neg) return false;
            }
            return true;
        }

        /// <summary>Funil que captura uma bola com o centro em p (plano XZ), ou null.</summary>
        public static Funnel Capturing(Vector2 p)
        {
            var fs = Funnels;
            for (int i = 0; i < fs.Length; i++)
            {
                var f = fs[i];
                if (Vector2.Dot(p - f.mouthMid, f.mouthNormal) < CaptureDepth) continue;
                if (Contains(f.poly, p)) return f;
            }
            return null;
        }

        /// <summary>Funil mais próximo de um ponto.</summary>
        public static Funnel Nearest(Vector2 p)
        {
            Funnel best = null; float bd = float.MaxValue;
            foreach (var f in Funnels)
            {
                float d = (f.center - p).sqrMagnitude;
                if (d < bd) { bd = d; best = f; }
            }
            return best;
        }

        /// <summary>
        /// Mantém o centro de uma bola sobre o feltro: se estiver além da linha da boca de alguma caçapa de canto, recua para dentro.
        /// (As bocas laterais ficam sobre a própria linha da borracha, que o clamp retangular já respeita.)
        /// </summary>
        public static Vector2 KeepOnFelt(Vector2 p, float margin)
        {
            foreach (var f in Funnels)
            {
                if (f.isSide) continue;
                float d = Vector2.Dot(p - f.mouthMid, f.mouthNormal);
                if (d > -margin) p -= f.mouthNormal * (d + margin);
            }
            return p;
        }
    }
}
