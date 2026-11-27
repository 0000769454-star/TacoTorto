using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TacoTorto.Game;

namespace TacoTorto.EditorTools
{
    /// <summary>
    /// Constrói o corpo de gel contínuo (sem juntas): um campo de distância (SDF) com união suave de formas
    /// (tronco, cabeça, braços, pernas) vira UMA malha lisa (surface nets) com pele ligada aos ossos-guia do StylizedHumanoid.
    /// Também cria o rosto e liga o CharacterExpressionController. O modelo antigo (Bolha_*) é removido; taco, núcleo e bolhinhas ficam.
    /// </summary>
    public static class TTGelBody
    {
        const string MatDir = "Assets/Materials/Bolha";
        const string MeshDir = "Assets/Models/Gel";

        [MenuItem("Taco Torto/Aplicar corpo de gel (sem juntas)")]
        public static void RunMenu() { Debug.Log(Run()); }

        // ============================================================== SDF
        static float Smin(float a, float b, float k)
        {
            float h = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k;
            return Mathf.Min(a, b) - h * h * k * 0.25f;
        }

        static float RoundCone(Vector3 p, Vector3 a, Vector3 b, float r1, float r2)
        {
            Vector3 ba = b - a;
            float l2 = Vector3.Dot(ba, ba);
            float rr = r1 - r2;
            float a2 = l2 - rr * rr;
            float il2 = 1f / l2;
            Vector3 pa = p - a;
            float y = Vector3.Dot(pa, ba);
            float z = y - l2;
            Vector3 xv = pa * l2 - ba * y;
            float x2 = Vector3.Dot(xv, xv);
            float y2 = y * y * l2;
            float z2 = z * z * l2;
            float k = Mathf.Sign(rr) * rr * rr * x2;
            if (Mathf.Sign(z) * a2 * z2 > k) return Mathf.Sqrt(x2 + z2) * il2 - r2;
            if (Mathf.Sign(y) * a2 * y2 < k) return Mathf.Sqrt(x2 + y2) * il2 - r1;
            return (Mathf.Sqrt(x2 * a2 * il2) + y * rr) * il2 - r1;
        }

        static float Ellipsoid(Vector3 p, Vector3 c, Vector3 r)
        {
            Vector3 q = p - c;
            float k0 = new Vector3(q.x / r.x, q.y / r.y, q.z / r.z).magnitude;
            float k1 = new Vector3(q.x / (r.x * r.x), q.y / (r.y * r.y), q.z / (r.z * r.z)).magnitude;
            if (k1 < 1e-6f) return -Mathf.Min(r.x, Mathf.Min(r.y, r.z));
            return k0 * (k0 - 1f) / k1;
        }

        const int NReg = 14;   // 0 tronco, 1 cabeça, 2-4 braço E (alto, ante, mão), 5-7 braço D, 8-10 perna E, 11-13 perna D

        class Spec
        {
            public bool opp;
            public float hy, sh, zs;
            public float rp0, rp1, rc, rn, rYoke, rNeck, hr, hcY;
            public float[] armR; public Vector3 handR; public float thumbR;
            public float[] thighR, shinR; public float footR1, footR2;
            public float upperLen, foreLen, thighLen, shinLen, hipHalf;
            public Vector3[] S = new Vector3[2], E = new Vector3[2], W = new Vector3[2];
            public Quaternion[] rotU = new Quaternion[2], rotF = new Quaternion[2], rotH = new Quaternion[2];
            public Matrix4x4[] handInv = new Matrix4x4[2];
            public Vector3[] hip = new Vector3[2], knee = new Vector3[2], ankle = new Vector3[2];
            public Vector3 headBone, headCenter;
            public float[] reg = new float[NReg];

            public float Eval(Vector3 p)
            {
                Vector3 q = new Vector3(p.x, p.y, p.z / zs);
                float d = RoundCone(q, new Vector3(0, hy - 0.01f, 0), new Vector3(0, hy + 0.15f, 0), rp0, rp1);
                d = Smin(d, RoundCone(q, new Vector3(0, hy + 0.15f, 0), new Vector3(0, hy + 0.34f, 0), rp1, rc), 0.04f);
                d = Smin(d, RoundCone(q, new Vector3(0, hy + 0.34f, 0), new Vector3(0, hy + 0.44f, 0), rc, rn), 0.04f);
                d = Smin(d, RoundCone(q, new Vector3(-(sh - 0.03f), hy + 0.445f, 0), new Vector3(sh - 0.03f, hy + 0.445f, 0), rYoke, rYoke), 0.05f);
                d *= zs;
                if (opp) d = Smin(d, Ellipsoid(p, new Vector3(0, hy + 0.12f, 0.07f), new Vector3(0.155f, 0.16f, 0.13f)), 0.08f);
                d = Smin(d, RoundCone(p, new Vector3(0, hy + 0.46f, 0), headBone, rNeck, rNeck * 0.95f), 0.04f);
                reg[0] = d;
                float head = Ellipsoid(p, headCenter, new Vector3(hr, hr * 1.04f, hr));
                reg[1] = head;
                float total = Smin(d, head, 0.05f);

                for (int s = 0; s < 2; s++)
                {
                    float up = RoundCone(p, S[s], E[s], armR[0], armR[1]);
                    float fo = RoundCone(p, E[s], W[s], armR[1], armR[2]);
                    Vector3 hp = handInv[s].MultiplyPoint3x4(p);
                    float sx = s == 0 ? 1f : -1f;
                    float ha = Ellipsoid(hp, new Vector3(0, 0, handR.z * 0.95f), handR);
                    float th = RoundCone(hp, new Vector3(sx * 0.024f, 0, 0.03f), new Vector3(sx * 0.052f, 0, 0.082f), thumbR, thumbR * 0.75f);
                    ha = Smin(ha, th, 0.02f);
                    reg[2 + s * 3] = up; reg[3 + s * 3] = fo; reg[4 + s * 3] = ha;
                    float arm = Smin(Smin(up, fo, 0.025f), ha, 0.02f);
                    total = Smin(total, arm, 0.05f);

                    float t1 = RoundCone(p, hip[s], knee[s], thighR[0], thighR[1]);
                    float t2 = RoundCone(p, knee[s], ankle[s], shinR[0], shinR[1]);
                    float t3 = RoundCone(p - ankle[s], new Vector3(0, -0.01f, 0), new Vector3(0, -0.035f, 0.14f), footR1, footR2);
                    reg[8 + s * 3] = t1; reg[9 + s * 3] = t2; reg[10 + s * 3] = t3;
                    float leg = Smin(Smin(t1, t2, 0.02f), t3, 0.02f);
                    total = Smin(total, leg, 0.06f);
                }
                return total;
            }
        }

        static Spec MakeSpec(StylizedHumanoid b, bool opp)
        {
            var s = new Spec { opp = opp };
            s.hy = b.hipsHeight; s.sh = 0.19f; s.hipHalf = b.hipHalf;
            s.upperLen = b.upperLen; s.foreLen = b.foreLen; s.thighLen = b.thighLen; s.shinLen = b.shinLen;
            if (!opp)
            {
                s.zs = 0.74f; s.rp0 = 0.122f; s.rp1 = 0.098f; s.rc = 0.126f; s.rn = 0.098f; s.rYoke = 0.055f; s.rNeck = 0.042f; s.hr = 0.124f; s.hcY = 0.115f;
                s.armR = new[] { 0.044f, 0.037f, 0.029f }; s.handR = new Vector3(0.040f, 0.022f, 0.070f); s.thumbR = 0.016f;
                s.thighR = new[] { 0.068f, 0.052f }; s.shinR = new[] { 0.052f, 0.038f }; s.footR1 = 0.042f; s.footR2 = 0.036f;
            }
            else
            {
                s.zs = 0.80f; s.rp0 = 0.138f; s.rp1 = 0.115f; s.rc = 0.146f; s.rn = 0.108f; s.rYoke = 0.060f; s.rNeck = 0.048f; s.hr = 0.140f; s.hcY = 0.120f;
                s.armR = new[] { 0.049f, 0.041f, 0.033f }; s.handR = new Vector3(0.046f, 0.026f, 0.078f); s.thumbR = 0.018f;
                s.thighR = new[] { 0.075f, 0.057f }; s.shinR = new[] { 0.057f, 0.042f }; s.footR1 = 0.047f; s.footR2 = 0.040f;
            }
            s.headBone = new Vector3(0f, s.hy + 0.58f, 0.005f);
            s.headCenter = s.headBone + new Vector3(0f, s.hcY, 0f);
            for (int i = 0; i < 2; i++)
            {
                float sgn = i == 0 ? -1f : 1f;
                s.S[i] = new Vector3(sgn * s.sh, s.hy + 0.47f, 0f);
                Vector3 dU = new Vector3(sgn * 0.26f, -1f, 0.02f).normalized;
                Vector3 dF = new Vector3(sgn * 0.20f, -1f, 0.12f).normalized;
                s.E[i] = s.S[i] + dU * s.upperLen;
                s.W[i] = s.E[i] + dF * s.foreLen;
                Vector3 pole = new Vector3(sgn * 0.45f, -0.08f, -0.70f);
                s.rotU[i] = Quaternion.LookRotation(dU, Vector3.ProjectOnPlane(pole, dU).normalized);
                s.rotF[i] = Quaternion.LookRotation(dF, Vector3.ProjectOnPlane(pole, dF).normalized);
                Vector3 restUp = new Vector3(sgn * 0.94f, 0f, 0.22f);
                s.rotH[i] = Quaternion.LookRotation(dF, Vector3.ProjectOnPlane(restUp, dF).normalized);
                s.handInv[i] = Matrix4x4.TRS(s.W[i], s.rotH[i], Vector3.one).inverse;
                s.hip[i] = new Vector3(sgn * s.hipHalf, s.hy, 0f);
                s.knee[i] = s.hip[i] + Vector3.down * s.thighLen;
                s.ankle[i] = s.knee[i] + Vector3.down * s.shinLen;
            }
            return s;
        }

        // ============================================================== surface nets
        static void SurfaceNets(System.Func<Vector3, float> f, Vector3 min, Vector3 max, float h, List<Vector3> verts, List<int> tris)
        {
            int nx = Mathf.CeilToInt((max.x - min.x) / h) + 1, ny = Mathf.CeilToInt((max.y - min.y) / h) + 1, nz = Mathf.CeilToInt((max.z - min.z) / h) + 1;
            var val = new float[nx * ny * nz];
            for (int z = 0; z < nz; z++)
                for (int y = 0; y < ny; y++)
                    for (int x = 0; x < nx; x++)
                        val[x + nx * (y + ny * z)] = f(min + new Vector3(x, y, z) * h);

            var cellV = new int[nx * ny * nz];
            for (int i = 0; i < cellV.Length; i++) cellV[i] = -1;
            int[] cx = { 0, 1, 0, 1, 0, 1, 0, 1 }, cy = { 0, 0, 1, 1, 0, 0, 1, 1 }, cz = { 0, 0, 0, 0, 1, 1, 1, 1 };
            int[,] edges = { { 0, 1 }, { 2, 3 }, { 4, 5 }, { 6, 7 }, { 0, 2 }, { 1, 3 }, { 4, 6 }, { 5, 7 }, { 0, 4 }, { 1, 5 }, { 2, 6 }, { 3, 7 } };
            var c = new float[8];
            for (int z = 0; z < nz - 1; z++)
                for (int y = 0; y < ny - 1; y++)
                    for (int x = 0; x < nx - 1; x++)
                    {
                        int neg = 0;
                        for (int k = 0; k < 8; k++) { c[k] = val[(x + cx[k]) + nx * ((y + cy[k]) + ny * (z + cz[k]))]; if (c[k] < 0f) neg++; }
                        if (neg == 0 || neg == 8) continue;
                        Vector3 sum = Vector3.zero; int n = 0;
                        for (int e = 0; e < 12; e++)
                        {
                            int a = edges[e, 0], bb = edges[e, 1];
                            if ((c[a] < 0f) == (c[bb] < 0f)) continue;
                            float t = c[a] / (c[a] - c[bb]);
                            Vector3 pa = min + new Vector3(x + cx[a], y + cy[a], z + cz[a]) * h;
                            Vector3 pb = min + new Vector3(x + cx[bb], y + cy[bb], z + cz[bb]) * h;
                            sum += Vector3.Lerp(pa, pb, t); n++;
                        }
                        cellV[x + nx * (y + ny * z)] = verts.Count;
                        verts.Add(sum / n);
                    }

            for (int z = 1; z < nz - 1; z++)
                for (int y = 1; y < ny - 1; y++)
                    for (int x = 1; x < nx - 1; x++)
                    {
                        float v0 = val[x + nx * (y + ny * z)];
                        float vx = val[(x + 1) + nx * (y + ny * z)];
                        if ((v0 < 0f) != (vx < 0f))
                            Quad(verts, tris, cellV[x + nx * ((y - 1) + ny * (z - 1))], cellV[x + nx * (y + ny * (z - 1))], cellV[x + nx * (y + ny * z)], cellV[x + nx * ((y - 1) + ny * z)], v0 < 0f ? Vector3.right : Vector3.left);
                        float vy = val[x + nx * ((y + 1) + ny * z)];
                        if ((v0 < 0f) != (vy < 0f))
                            Quad(verts, tris, cellV[(x - 1) + nx * (y + ny * (z - 1))], cellV[x + nx * (y + ny * (z - 1))], cellV[x + nx * (y + ny * z)], cellV[(x - 1) + nx * (y + ny * z)], v0 < 0f ? Vector3.up : Vector3.down);
                        float vz = val[x + nx * (y + ny * (z + 1))];
                        if ((v0 < 0f) != (vz < 0f))
                            Quad(verts, tris, cellV[(x - 1) + nx * ((y - 1) + ny * z)], cellV[x + nx * ((y - 1) + ny * z)], cellV[x + nx * (y + ny * z)], cellV[(x - 1) + nx * (y + ny * z)], v0 < 0f ? Vector3.forward : Vector3.back);
                    }
        }

        static void Quad(List<Vector3> verts, List<int> tris, int a, int b, int c, int d, Vector3 outward)
        {
            if (a < 0 || b < 0 || c < 0 || d < 0) return;
            Vector3 n = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);
            if (Vector3.Dot(n, outward) >= 0f) { tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(a); tris.Add(c); tris.Add(d); }
            else { tris.Add(a); tris.Add(c); tris.Add(b); tris.Add(a); tris.Add(d); tris.Add(c); }
        }

        static Vector3 Grad(Spec s, Vector3 p)
        {
            const float e = 0.003f;
            return new Vector3(
                s.Eval(p + new Vector3(e, 0, 0)) - s.Eval(p - new Vector3(e, 0, 0)),
                s.Eval(p + new Vector3(0, e, 0)) - s.Eval(p - new Vector3(0, e, 0)),
                s.Eval(p + new Vector3(0, 0, e)) - s.Eval(p - new Vector3(0, 0, e)));
        }

        // ============================================================== materiais e utilitários
        static Material Lit(string name, Color color, float smooth, Color emission)
        {
            string path = MatDir + "/" + name + ".mat";
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            m.shader = sh;
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Cull", 0f);
            if (emission.maxColorComponent > 0.001f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static Transform Prim(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Vector3 euler, Material mat, List<Renderer> list)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = pos; t.localRotation = Quaternion.Euler(euler); t.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (list != null) list.Add(r);
            return t;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        static bool IsKept(Transform t, Transform root)
        {
            for (var p = t; p != null && p != root; p = p.parent)
                if (p.name.StartsWith("Bolha_Taco")) return true;
            return t.name.StartsWith("Bolha_Nucleo") || t.name.StartsWith("Bolha_Bolhinha");
        }

        static void CleanOld(Transform root)
        {
            var kill = new List<GameObject>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t == root) continue;
                if (!(t.name.StartsWith("Bolha_") || t.name.StartsWith("Gel_"))) continue;
                if (IsKept(t, root)) continue;
                kill.Add(t.gameObject);
            }
            foreach (var g in kill) if (g != null) Object.DestroyImmediate(g);
        }

        static void SetRest(Transform root, Transform bone, Vector3 localPos, Quaternion localRot)
        {
            bone.position = root.TransformPoint(localPos);
            bone.rotation = root.rotation * localRot;
        }

        // ============================================================== construção de um personagem
        static string Build(StylizedHumanoid b, bool opp, Material glass)
        {
            var root = b.transform;
            CleanOld(root);
            b.shoulderHalf = 0.19f;
            var sp = MakeSpec(b, opp);

            Transform sp1 = new GameObject("Gel_Coluna1").transform; sp1.SetParent(b.hips, false);
            Transform sp2 = new GameObject("Gel_Coluna2").transform; sp2.SetParent(b.hips, false);
            sp1.localPosition = new Vector3(0, 0.10f, 0); sp2.localPosition = new Vector3(0, 0.22f, 0);

            b.hips.localPosition = new Vector3(0, sp.hy, 0); b.hips.localRotation = Quaternion.identity;
            b.waist.localPosition = Vector3.zero; b.waist.localRotation = Quaternion.identity;
            b.head.localPosition = new Vector3(0, 0.58f, 0.005f); b.head.rotation = root.rotation;
            Transform[] up = { b.upperArmL, b.upperArmR }, fo = { b.foreArmL, b.foreArmR }, ha = { b.handL, b.handR };
            Transform[] th = { b.thighL, b.thighR }, sh = { b.shinL, b.shinR }, ft = { b.footL, b.footR };
            Quaternion legRot = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            for (int i = 0; i < 2; i++)
            {
                SetRest(root, up[i], sp.S[i], sp.rotU[i]); SetRest(root, fo[i], sp.E[i], sp.rotF[i]); SetRest(root, ha[i], sp.W[i], sp.rotH[i]);
                SetRest(root, th[i], sp.hip[i], legRot); SetRest(root, sh[i], sp.knee[i], legRot); SetRest(root, ft[i], sp.ankle[i], Quaternion.identity);
            }
            Transform[] bones = { b.hips, sp1, sp2, b.waist, b.head, up[0], fo[0], ha[0], up[1], fo[1], ha[1], th[0], sh[0], ft[0], th[1], sh[1], ft[1] };
            var bind = new Matrix4x4[bones.Length];
            for (int i = 0; i < bones.Length; i++) bind[i] = bones[i].worldToLocalMatrix * root.localToWorldMatrix;

            var verts = new List<Vector3>(); var tris = new List<int>();
            Vector3 min = new Vector3(-0.50f, -0.02f, -0.35f);
            Vector3 max = new Vector3(0.50f, sp.hy + 0.58f + sp.hcY * 2f + 0.10f, 0.40f);
            SurfaceNets(sp.Eval, min, max, 0.016f, verts, tris);
            int nv = verts.Count;
            for (int i = 0; i < nv; i++)
            {
                Vector3 p = verts[i];
                for (int it = 0; it < 2; it++)
                {
                    float d = sp.Eval(p); Vector3 g = Grad(sp, p);
                    if (g.sqrMagnitude > 1e-9f) p -= g.normalized * d * 0.8f;
                }
                verts[i] = p;
            }
            var normals = new Vector3[nv];
            var weights = new BoneWeight[nv];
            var wHead = new float[nv]; var wFore = new float[nv];
            float lambda = 0.022f;
            float[] soft = { 1f, 1.8f, 1.3f, 1f, 1f, 1.3f, 1f, 1f, 1.3f, 1f, 1f, 1.3f, 1f, 1f };
            int[] bone0 = { -1, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16 };
            float[] bw = new float[bones.Length];
            float[] knots = { sp.hy, sp.hy + 0.10f, sp.hy + 0.22f, sp.hy + 0.34f };
            for (int i = 0; i < nv; i++)
            {
                Vector3 p = verts[i];
                normals[i] = Grad(sp, p).normalized;
                sp.Eval(p);
                float gmin = float.MaxValue;
                for (int r = 0; r < NReg; r++) gmin = Mathf.Min(gmin, sp.reg[r]);
                for (int k = 0; k < bw.Length; k++) bw[k] = 0f;
                for (int r = 0; r < NReg; r++)
                {
                    float w = Mathf.Exp(-(sp.reg[r] - gmin) / (lambda * soft[r]));
                    if (r == 0)
                    {
                        float y = p.y;
                        if (y <= knots[0]) bw[0] += w;
                        else if (y >= knots[3]) bw[3] += w;
                        else
                        {
                            int seg = y < knots[1] ? 0 : (y < knots[2] ? 1 : 2);
                            float t = (y - knots[seg]) / (knots[seg + 1] - knots[seg]);
                            bw[seg] += w * (1f - t); bw[seg + 1] += w * t;
                        }
                    }
                    else bw[bone0[r]] += w;
                }
                int[] idx = new int[4]; float[] wv = new float[4];
                for (int s = 0; s < 4; s++)
                {
                    int best = -1; float bv = 0f;
                    for (int k = 0; k < bw.Length; k++) if (bw[k] > bv) { bv = bw[k]; best = k; }
                    if (best < 0) { idx[s] = 0; wv[s] = 0f; continue; }
                    idx[s] = best; wv[s] = bv; bw[best] = 0f;
                }
                float tot = wv[0] + wv[1] + wv[2] + wv[3];
                if (tot < 1e-6f) { idx[0] = 0; wv[0] = 1f; tot = 1f; }
                for (int s = 0; s < 4; s++) wv[s] /= tot;
                var bwt = new BoneWeight();
                bwt.boneIndex0 = idx[0]; bwt.weight0 = wv[0]; bwt.boneIndex1 = idx[1]; bwt.weight1 = wv[1];
                bwt.boneIndex2 = idx[2]; bwt.weight2 = wv[2]; bwt.boneIndex3 = idx[3]; bwt.weight3 = wv[3];
                weights[i] = bwt;
                for (int s = 0; s < 4; s++)
                {
                    if (wv[s] <= 0f) continue;
                    if (idx[s] == 4) wHead[i] += wv[s];
                    if (idx[s] == 6 || idx[s] == 7 || idx[s] == 9 || idx[s] == 10) wFore[i] += wv[s];
                }
            }

            var tHead = new List<int>(); var tFore = new List<int>(); var tBody = new List<int>();
            for (int i = 0; i < tris.Count; i += 3)
            {
                int a = tris[i], bI = tris[i + 1], c = tris[i + 2];
                float hh = (wHead[a] + wHead[bI] + wHead[c]) / 3f;
                float ff = (wFore[a] + wFore[bI] + wFore[c]) / 3f;
                var dst = hh > 0.5f ? tHead : (ff > 0.5f ? tFore : tBody);
                dst.Add(a); dst.Add(bI); dst.Add(c);
            }

            EnsureFolder(MeshDir);
            string tag = opp ? "Ze" : "Jogador";
            var rHead = MakePart(root, "Gel_Cabeca", tag, verts, normals, weights, tHead, bones, bind, glass);
            var rFore = MakePart(root, "Gel_Antebracos", tag, verts, normals, weights, tFore, bones, bind, glass);
            var rBody = MakePart(root, "Gel_Corpo", tag, verts, normals, weights, tBody, bones, bind, glass);

            var faceRenderers = new List<Renderer>();
            var ctrl = BuildFace(b, sp, opp, faceRenderers);

            if (opp)
            {
                var scarf = Lit("M_Bolha_Cachecol", new Color(0.72f, 0.08f, 0.10f), 0.25f, Color.black);
                Prim("Gel_Cachecol", PrimitiveType.Cylinder, b.waist, new Vector3(0, 0.49f, 0f), new Vector3(0.17f, 0.02f, 0.15f), Vector3.zero, scarf, null);
                Prim("Gel_CachecolNo", PrimitiveType.Sphere, b.waist, new Vector3(0.035f, 0.47f, 0.075f), Vector3.one * 0.06f, Vector3.zero, scarf, null);
                Prim("Gel_CachecolPonta", PrimitiveType.Capsule, b.waist, new Vector3(0.05f, 0.40f, 0.085f), new Vector3(0.035f, 0.05f, 0.022f), new Vector3(10, 0, -10), scarf, null);
            }

            var orbs = new List<Transform>(); var homes = new List<Vector3>(); var phases = new List<float>();
            foreach (var t in b.waist.GetComponentsInChildren<Transform>(true))
            {
                if (!(t.name.StartsWith("Bolha_Nucleo") || t.name.StartsWith("Bolha_Bolhinha"))) continue;
                Vector3 lp = t.localPosition; lp.x *= 0.5f; lp.z *= 0.5f; lp.z = Mathf.Min(lp.z, 0.03f);
                t.localPosition = lp;
                orbs.Add(t); homes.Add(lp); phases.Add(orbs.Count * 1.7f);
            }

            b.bodyRenderers = new Renderer[] { rBody, rHead, rFore };
            b.armRenderers = new Renderer[] { rFore };
            EditorUtility.SetDirty(b);
            var bc = b.GetComponent<BubbleCharacter>();
            if (bc == null) bc = b.gameObject.AddComponent<BubbleCharacter>();
            bc.body = b; bc.bodyBlob = null; bc.bodyBlobRenderer = null;
            var heads = new List<Renderer> { rHead }; heads.AddRange(faceRenderers);
            bc.headParts = heads.ToArray();
            bc.firstPersonHidden = new Renderer[] { rBody };
            bc.modeReference = rFore;
            bc.hideDistance = opp ? 0.30f : 0.60f;
            bc.spine1 = sp1; bc.spine2 = sp2;
            bc.orbs = orbs.ToArray(); bc.orbHome = homes.ToArray(); bc.orbPhase = phases.ToArray();
            bc.isOpponent = opp;
            EditorUtility.SetDirty(bc);
            EditorUtility.SetDirty(ctrl);

            return b.name + ": " + nv + " vértices; triângulos corpo/cabeça/antebraços = " + (tBody.Count / 3) + "/" + (tHead.Count / 3) + "/" + (tFore.Count / 3);
        }

        static SkinnedMeshRenderer MakePart(Transform root, string name, string tag, List<Vector3> verts, Vector3[] normals, BoneWeight[] weights,
            List<int> tris, Transform[] bones, Matrix4x4[] bind, Material mat)
        {
            var map = new Dictionary<int, int>();
            var v = new List<Vector3>(); var n = new List<Vector3>(); var w = new List<BoneWeight>(); var t = new List<int>();
            for (int i = 0; i < tris.Count; i++)
            {
                int o = tris[i];
                int ni;
                if (!map.TryGetValue(o, out ni)) { ni = v.Count; map[o] = ni; v.Add(verts[o]); n.Add(normals[o]); w.Add(weights[o]); }
                t.Add(ni);
            }
            var mesh = new Mesh { name = name + "_" + tag, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.boneWeights = w.ToArray(); mesh.bindposes = bind; mesh.SetTriangles(t, 0);
            mesh.bounds = new Bounds(new Vector3(0, 0.9f, 0), new Vector3(1.2f, 2.0f, 1.0f));
            string path = MeshDir + "/" + name + "_" + tag + ".asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);

            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var r = go.AddComponent<SkinnedMeshRenderer>();
            r.sharedMesh = mesh; r.bones = bones; r.rootBone = bones[0];
            r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.On; r.receiveShadows = false;
            r.updateWhenOffscreen = true; r.quality = SkinQuality.Bone4;
            return r;
        }

        // ============================================================== rosto
        static CharacterExpressionController BuildFace(StylizedHumanoid b, Spec sp, bool opp, List<Renderer> faceR)
        {
            var white = Lit("M_Gel_Esclera", new Color(0.97f, 0.98f, 1f), 0.8f, new Color(0.30f, 0.32f, 0.36f));
            var pup = Lit("M_Gel_Pupila", new Color(0.02f, 0.03f, 0.07f), 0.9f, Color.black);
            var brow = Lit(opp ? "M_Gel_SobrancelhaZe" : "M_Gel_SobrancelhaJogador", opp ? new Color(0.10f, 0.05f, 0.03f) : new Color(0.05f, 0.09f, 0.22f), 0.3f, Color.black);
            var mouthM = Lit("M_Gel_Boca", new Color(0.07f, 0.02f, 0.04f), 0.5f, new Color(0.10f, 0.02f, 0.03f));
            var must = Lit("M_Bolha_Bigode", new Color(0.10f, 0.06f, 0.04f), 0.35f, Color.black);

            var old = b.head.Find("Gel_Rosto"); if (old != null) Object.DestroyImmediate(old.gameObject);
            Transform face = new GameObject("Gel_Rosto").transform; face.SetParent(b.head, false);
            face.localPosition = Vector3.zero; face.localRotation = Quaternion.identity;

            float hr = sp.hr, hc = sp.hcY;
            Vector3 eyeSize = opp ? new Vector3(0.068f, 0.080f, 0.032f) : new Vector3(0.060f, 0.072f, 0.030f);
            float ex = opp ? 0.052f : 0.046f, ey = hc + 0.012f;
            float ez = Mathf.Sqrt(Mathf.Max(0.0001f, hr * hr - ex * ex - 0.012f * 0.012f)) - eyeSize.z * 0.5f - 0.004f;
            float browLen = opp ? 0.072f : 0.060f, browTh = opp ? 0.017f : 0.012f;
            float by = ey + eyeSize.y * 0.5f + 0.024f;
            float bz = ez - 0.002f;
            float pupilSize = opp ? 0.038f : 0.034f;

            Transform[] eye = new Transform[2], pu = new Transform[2], br = new Transform[2];
            for (int s = 0; s < 2; s++)
            {
                float sgn = s == 0 ? -1f : 1f; string side = s == 0 ? "E" : "D";
                eye[s] = new GameObject("Gel_Olho" + side).transform; eye[s].SetParent(face, false);
                eye[s].localPosition = new Vector3(sgn * ex, ey, ez);
                Prim("Gel_Esclera" + side, PrimitiveType.Sphere, eye[s], Vector3.zero, eyeSize, Vector3.zero, white, faceR);
                pu[s] = Prim("Gel_Pupila" + side, PrimitiveType.Sphere, eye[s], new Vector3(0, 0, eyeSize.z * 0.45f), new Vector3(pupilSize, pupilSize, pupilSize * 0.55f), Vector3.zero, pup, faceR);
                br[s] = new GameObject("Gel_Sobrancelha" + side).transform; br[s].SetParent(face, false);
                br[s].localPosition = new Vector3(sgn * (ex + 0.002f), by, bz);
                Prim("Gel_SobrancelhaPeca" + side, PrimitiveType.Capsule, br[s], Vector3.zero, new Vector3(browTh, browLen * 0.5f, browTh * 0.8f), new Vector3(0, 0, 90), brow, faceR);
            }

            float my = hc - 0.056f;
            float mz = Mathf.Sqrt(Mathf.Max(0.0001f, hr * hr - 0.045f * 0.045f - 0.056f * 0.056f)) - 0.014f;
            var mgo = new GameObject("Gel_Boca"); mgo.transform.SetParent(face, false);
            mgo.transform.localPosition = new Vector3(0, my, mz);
            var mf = mgo.AddComponent<MeshFilter>();
            var mr = mgo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mouthM; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            faceR.Add(mr);

            Transform[] mu = new Transform[2];
            if (opp)
            {
                for (int s = 0; s < 2; s++)
                {
                    float sgn = s == 0 ? -1f : 1f; string side = s == 0 ? "E" : "D";
                    mu[s] = new GameObject("Gel_Bigode" + side).transform; mu[s].SetParent(face, false);
                    mu[s].localPosition = new Vector3(sgn * 0.034f, my + 0.036f, mz + 0.008f);
                    Prim("Gel_BigodePeca" + side, PrimitiveType.Capsule, mu[s], Vector3.zero, new Vector3(0.020f, 0.036f, 0.022f), new Vector3(0, 0, 90), must, faceR);
                }
            }

            var ctrl = b.GetComponent<CharacterExpressionController>();
            if (ctrl == null) ctrl = b.gameObject.AddComponent<CharacterExpressionController>();
            ctrl.body = b; ctrl.isOpponent = opp;
            ctrl.eyeL = eye[0]; ctrl.eyeR = eye[1]; ctrl.pupilL = pu[0]; ctrl.pupilR = pu[1];
            ctrl.browL = br[0]; ctrl.browR = br[1]; ctrl.mouth = mf;
            ctrl.mustacheL = opp ? mu[0] : null; ctrl.mustacheR = opp ? mu[1] : null;
            ctrl.eyeSize = eyeSize; ctrl.pupilSize = pupilSize;
            ctrl.mouthHalfWidth = opp ? 0.044f : 0.038f; ctrl.mouthHeight = opp ? 0.032f : 0.028f; ctrl.mouthOpenHeight = opp ? 0.055f : 0.048f;
            ctrl.intensity = opp ? 1.15f : 1f;
            return ctrl;
        }

        // ============================================================== entrada
        public static string Run()
        {
            if (EditorApplication.isPlaying) return "Saia do Play Mode antes de aplicar.";
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "Game") return "A cena ativa não é 'Game': " + scene.name;
            var log = new System.Text.StringBuilder();
            EnsureFolder(MatDir);

            var glassP = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Bolha_Jogador.mat");
            var glassZ = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/M_Bolha_Ze.mat");
            if (glassP == null || glassZ == null) return "Materiais M_Bolha_Jogador/M_Bolha_Ze não encontrados.";

            var jog = GameObject.Find("Jogador"); var ze = GameObject.Find("ZeDoTaco");
            if (jog == null || ze == null) return "Jogador ou ZeDoTaco não encontrados na cena.";
            var bj = jog.GetComponentInChildren<StylizedHumanoid>(true);
            var bz = ze.GetComponent<StylizedHumanoid>();
            if (bj == null || bz == null) return "StylizedHumanoid não encontrado.";

            log.AppendLine(Build(bj, false, glassP));
            log.AppendLine(Build(bz, true, glassZ));

            var dir = Object.FindFirstObjectByType<ExpressionDirector>();
            if (dir == null) dir = new GameObject("ExpressionDirector").AddComponent<ExpressionDirector>();
            dir.player = bj.GetComponent<CharacterExpressionController>();
            dir.ze = bz.GetComponent<CharacterExpressionController>();
            EditorUtility.SetDirty(dir);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.AppendLine("Cena Game salva.");
            return log.ToString();
        }
    }
}
