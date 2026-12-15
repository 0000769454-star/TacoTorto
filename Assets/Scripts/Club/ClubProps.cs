using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TacoTorto.Club
{
    /// <summary>
    /// Objetos do bar modelados por código (malhas de revolução): copos, garrafas, coqueteleira, utensílios e frutas.
    /// Todo objeto nasce com a origem na base.
    /// </summary>
    public static class ClubProps
    {
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();

        // materiais base salvos em Resources (assim as variantes de shader entram no build)
        static Material Base(string name) => Resources.Load<Material>("Club/" + name);

        static Material Get(string kind, Color c, float smooth, float metal = 0f, float emission = 0f)
        {
            string key = kind + ColorUtility.ToHtmlStringRGBA(c) + smooth + metal + emission;
            Material m;
            if (mats.TryGetValue(key, out m) && m != null) return m;
            var b = Base(kind == "glass" ? "mat_clube_vidro" : "mat_clube_opaco");
            m = b != null ? new Material(b) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            if (emission > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * emission); }
            mats[key] = m;
            return m;
        }

        public static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString(h, out c); return c; }
        public static Material Solid(string hex, float smooth = 0.4f, float metal = 0f) => Get("opaque", Hex(hex), smooth, metal);
        public static Material Solid(Color c, float smooth = 0.4f, float metal = 0f) => Get("opaque", c, smooth, metal);
        public static Material Glass(Color c) => Get("glass", c, 0.95f);
        public static Material Metal(string hex, float smooth = 0.8f) => Get("opaque", Hex(hex), smooth, 0.9f);
        public static Material Glow(string hex, float k) => Get("opaque", Hex(hex), 0.3f, 0f, k);

        // ------------------------------------------------------------------ malhas
        /// <summary>Sólido de revolução: perfil (raio, altura) de baixo para cima.</summary>
        public static Mesh Lathe(string key, Vector2[] profile, int seg = 24)
        {
            Mesh m;
            if (key != null && meshes.TryGetValue(key, out m) && m != null) return m;
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < profile.Length - 1; i++)
            {
                int start = v.Count;
                for (int s = 0; s <= seg; s++)
                {
                    float a = s / (float)seg * Mathf.PI * 2f, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
                    v.Add(new Vector3(cs * profile[i].x, profile[i].y, sn * profile[i].x));
                    v.Add(new Vector3(cs * profile[i + 1].x, profile[i + 1].y, sn * profile[i + 1].x));
                }
                for (int s = 0; s < seg; s++)
                {
                    int k = start + s * 2;
                    t.Add(k); t.Add(k + 1); t.Add(k + 2); t.Add(k + 2); t.Add(k + 1); t.Add(k + 3);
                }
            }
            m = new Mesh { name = key ?? "lathe" };
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            if (key != null) meshes[key] = m;
            return m;
        }

        public static GameObject Part(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos = default(Vector3), Quaternion? rot = null, Vector3? scale = null)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localRotation = rot ?? Quaternion.identity; g.transform.localScale = scale ?? Vector3.one;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return g;
        }

        public static GameObject Prim(Transform parent, PrimitiveType type, string name, Material mat, Vector3 pos, Vector3 scale, Quaternion? rot = null)
        {
            var g = GameObject.CreatePrimitive(type);
            var col = g.GetComponent<Collider>(); if (col != null) Object.DestroyImmediate(col);
            g.name = name; g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localRotation = rot ?? Quaternion.identity;
            g.GetComponent<Renderer>().sharedMaterial = mat;
            return g;
        }

        static GameObject Root(string name) => new GameObject(name);
        static Vector2 V(float r, float y) => new Vector2(r, y);

        // ------------------------------------------------------------------ garrafas
        public static GameObject Bottle(string label, Color liquid)
        {
            var g = Root("Garrafa_" + label);
            var glass = liquid; glass.a = 0.55f;
            var body = Lathe("bottle", new[] { V(0f, 0f), V(0.036f, 0.002f), V(0.038f, 0.02f), V(0.038f, 0.17f), V(0.032f, 0.19f), V(0.016f, 0.215f), V(0.0135f, 0.265f), V(0.016f, 0.268f), V(0.0155f, 0.278f) });
            var fill = Lathe("bottle_fill", new[] { V(0f, 0.006f), V(0.0345f, 0.01f), V(0.0345f, 0.168f), V(0.028f, 0.186f), V(0f, 0.188f) });
            Part(g.transform, "Liquido", fill, Solid(Color.Lerp(liquid, Color.black, 0.15f), 0.85f));
            Part(g.transform, "Vidro", body, Glass(glass));
            Part(g.transform, "Tampa", Lathe("cap", new[] { V(0.0165f, 0.265f), V(0.0165f, 0.29f), V(0f, 0.29f) }), Metal("#B58A45"));
            Part(g.transform, "Rotulo", Lathe("label", new[] { V(0.0386f, 0.055f), V(0.0386f, 0.135f) }), Solid("#E9E0C8", 0.2f));
            var tx = new GameObject("Nome"); tx.transform.SetParent(g.transform, false);
            tx.transform.localPosition = new Vector3(0f, 0.095f, 0.0394f); tx.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var tm = tx.AddComponent<TextMeshPro>();
            if (ClubUI.TitleFont != null) tm.font = ClubUI.TitleFont;
            tm.text = label; tm.color = Hex("#3A2414"); tm.alignment = TextAlignmentOptions.Center;
            tm.enableAutoSizing = true; tm.fontSizeMin = 0.03f; tm.fontSizeMax = 0.14f;
            tm.rectTransform.sizeDelta = new Vector2(0.064f, 0.06f);
            return g;
        }

        // ------------------------------------------------------------------ copos
        public class GlassProp
        {
            public GameObject root; public Transform liquid; public MeshFilter liquidMesh; public Renderer liquidRend;
            public Vector2[] inner; public float height, rimRadius; public GlassType type;
            float level = -1f; Mesh mesh;

            /// <summary>Nível do líquido de 0 a 1.</summary>
            public float Level => Mathf.Max(0f, level);
            public void SetLiquid(float k, Color color)
            {
                k = Mathf.Clamp01(k);
                var c = color; if (liquidRend != null) liquidRend.sharedMaterial = Solid(c, 0.9f);
                if (Mathf.Abs(k - level) < 0.004f) return;
                level = k;
                liquid.gameObject.SetActive(k > 0.01f);
                if (k <= 0.01f) return;
                // corta o perfil interno na altura do nível
                float y0 = inner[0].y, y1 = y0 + (inner[inner.Length - 1].y - y0) * k;
                var p = new List<Vector2> { new Vector2(0f, y0) };
                p.Add(inner[0]);
                float r = inner[0].x;
                for (int i = 1; i < inner.Length; i++)
                {
                    if (inner[i].y <= y1) { p.Add(inner[i]); r = inner[i].x; continue; }
                    r = Mathf.Lerp(inner[i - 1].x, inner[i].x, Mathf.InverseLerp(inner[i - 1].y, inner[i].y, y1));
                    break;
                }
                p.Add(new Vector2(r, y1)); p.Add(new Vector2(0f, y1));
                if (mesh != null) Object.Destroy(mesh);
                mesh = Lathe(null, p.ToArray()); liquidMesh.sharedMesh = mesh;
            }
            public float SurfaceY { get { float y0 = inner[0].y; return y0 + (inner[inner.Length - 1].y - y0) * Mathf.Max(0f, level); } }
        }

        public static GlassProp MakeGlass(GlassType type)
        {
            Vector2[] outer, inner; Material mat = Glass(new Color(0.82f, 0.9f, 0.92f, 0.22f)); bool stem = false;
            switch (type)
            {
                case GlassType.Highball:
                    outer = new[] { V(0f, 0f), V(0.031f, 0f), V(0.034f, 0.15f) };
                    inner = new[] { V(0.028f, 0.01f), V(0.031f, 0.135f) }; break;
                case GlassType.Rocks:
                    outer = new[] { V(0f, 0f), V(0.038f, 0f), V(0.043f, 0.09f) };
                    inner = new[] { V(0.034f, 0.016f), V(0.039f, 0.075f) }; break;
                case GlassType.Copper:
                    outer = new[] { V(0f, 0f), V(0.038f, 0f), V(0.047f, 0.03f), V(0.045f, 0.09f), V(0.042f, 0.11f) };
                    inner = new[] { V(0.036f, 0.01f), V(0.043f, 0.035f), V(0.041f, 0.09f), V(0.039f, 0.103f) }; mat = Metal("#C56A3A", 0.72f); break;
                case GlassType.Balloon:
                    stem = true;
                    outer = new[] { V(0f, 0.085f), V(0.03f, 0.092f), V(0.052f, 0.13f), V(0.053f, 0.16f), V(0.042f, 0.2f) };
                    inner = new[] { V(0.012f, 0.092f), V(0.048f, 0.13f), V(0.049f, 0.16f), V(0.041f, 0.185f) }; break;
                case GlassType.Wine:
                    stem = true;
                    outer = new[] { V(0f, 0.09f), V(0.026f, 0.098f), V(0.044f, 0.13f), V(0.042f, 0.165f), V(0.033f, 0.2f) };
                    inner = new[] { V(0.01f, 0.098f), V(0.04f, 0.13f), V(0.039f, 0.165f), V(0.033f, 0.188f) }; break;
                case GlassType.Margarita:
                    stem = true;
                    outer = new[] { V(0f, 0.095f), V(0.025f, 0.105f), V(0.028f, 0.122f), V(0.058f, 0.138f), V(0.062f, 0.155f) };
                    inner = new[] { V(0.01f, 0.105f), V(0.025f, 0.122f), V(0.054f, 0.14f), V(0.058f, 0.152f) }; break;
                case GlassType.Coupe:
                    stem = true;
                    outer = new[] { V(0f, 0.095f), V(0.03f, 0.102f), V(0.05f, 0.122f), V(0.054f, 0.142f) };
                    inner = new[] { V(0.008f, 0.102f), V(0.046f, 0.122f), V(0.051f, 0.14f) }; break;
                case GlassType.Hurricane:
                    stem = true;
                    outer = new[] { V(0f, 0.04f), V(0.022f, 0.05f), V(0.04f, 0.085f), V(0.028f, 0.135f), V(0.044f, 0.205f) };
                    inner = new[] { V(0.008f, 0.05f), V(0.036f, 0.085f), V(0.025f, 0.135f), V(0.041f, 0.195f) }; break;
                default: // Cocktail
                    stem = true;
                    outer = new[] { V(0f, 0.095f), V(0.004f, 0.098f), V(0.058f, 0.17f) };
                    inner = new[] { V(0.002f, 0.1f), V(0.052f, 0.163f) }; break;
            }
            var gp = new GlassProp { root = Root("Copo_" + type), inner = inner, type = type };
            gp.height = outer[outer.Length - 1].y; gp.rimRadius = outer[outer.Length - 1].x;
            var liq = new GameObject("Liquido"); liq.transform.SetParent(gp.root.transform, false);
            gp.liquid = liq.transform; gp.liquidMesh = liq.AddComponent<MeshFilter>(); gp.liquidRend = liq.AddComponent<MeshRenderer>();
            gp.liquidRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            liq.SetActive(false);
            Part(gp.root.transform, "Parede", Lathe("glass_" + type, outer), mat);
            if (stem)
            {
                float top = outer[0].y;
                Part(gp.root.transform, "Pe", Lathe("stem_" + type, new[] { V(0f, 0f), V(0.034f, 0f), V(0.033f, 0.004f), V(0.006f, 0.012f), V(0.0042f, top * 0.6f), V(0.005f, top) }), mat);
            }
            if (type == GlassType.Copper)
                for (int i = 0; i < 7; i++)
                {
                    float a = Mathf.Lerp(-70f, 70f, i / 6f) * Mathf.Deg2Rad;
                    Prim(gp.root.transform, PrimitiveType.Sphere, "Alca", mat, new Vector3(0.044f + Mathf.Cos(a) * 0.026f, 0.055f + Mathf.Sin(a) * 0.033f, 0f), Vector3.one * 0.016f);
                }
            return gp;
        }

        public static GameObject Salt(GlassProp g)
        {
            var root = Root("Sal"); root.transform.SetParent(g.root.transform, false);
            var m = Solid("#F7F4EC", 0.15f);
            for (int i = 0; i < 40; i++)
            {
                float a = i / 40f * Mathf.PI * 2f;
                Prim(root.transform, PrimitiveType.Sphere, "grao", m, new Vector3(Mathf.Cos(a) * g.rimRadius, g.height, Mathf.Sin(a) * g.rimRadius), Vector3.one * 0.0065f);
            }
            return root;
        }

        // ------------------------------------------------------------------ utensílios
        public static GameObject Shaker()
        {
            var g = Root("Coqueteleira"); var m = Metal("#C9CCD2", 0.86f);
            Part(g.transform, "Corpo", Lathe("shaker_b", new[] { V(0f, 0f), V(0.034f, 0f), V(0.043f, 0.15f), V(0.041f, 0.152f) }), m);
            var lid = Part(g.transform, "Tampa", Lathe("shaker_t", new[] { V(0.043f, 0f), V(0.036f, 0.035f), V(0.018f, 0.05f), V(0.018f, 0.075f), V(0f, 0.08f) }), m, new Vector3(0f, 0.148f, 0f));
            lid.name = "Tampa";
            return g;
        }

        public static GameObject MixingGlass(out GlassProp gp)
        {
            gp = MakeGlass(GlassType.Highball); gp.root.name = "Copo_Mistura"; gp.root.transform.localScale = new Vector3(1.3f, 1.1f, 1.3f);
            return gp.root;
        }

        public static GameObject Spoon()
        {
            var g = Root("Colher"); var m = Metal("#D4D7DC", 0.9f);
            Prim(g.transform, PrimitiveType.Cylinder, "Cabo", m, new Vector3(0f, 0.12f, 0f), new Vector3(0.006f, 0.11f, 0.006f));
            Prim(g.transform, PrimitiveType.Sphere, "Concha", m, new Vector3(0f, 0.008f, 0f), new Vector3(0.022f, 0.03f, 0.008f));
            return g;
        }

        public static GameObject Muddler()
        {
            var g = Root("Macerador");
            Part(g.transform, "Corpo", Lathe("muddler", new[] { V(0f, 0f), V(0.019f, 0f), V(0.019f, 0.03f), V(0.012f, 0.05f), V(0.011f, 0.2f), V(0.015f, 0.215f), V(0f, 0.22f) }), Solid("#8A5A32", 0.45f));
            return g;
        }

        public static GameObject Knife()
        {
            var g = Root("Faca");
            Prim(g.transform, PrimitiveType.Cube, "Cabo", Solid("#2A1A10", 0.5f), new Vector3(0f, 0.01f, -0.045f), new Vector3(0.018f, 0.022f, 0.09f));
            Prim(g.transform, PrimitiveType.Cube, "Lamina", Metal("#DADDE2", 0.92f), new Vector3(0f, 0.008f, 0.055f), new Vector3(0.0025f, 0.026f, 0.11f));
            return g;
        }

        public static GameObject Board()
        {
            var g = Root("Tabua");
            Prim(g.transform, PrimitiveType.Cube, "Madeira", Solid("#A87848", 0.35f), new Vector3(0f, 0.011f, 0f), new Vector3(0.26f, 0.022f, 0.17f));
            return g;
        }

        public static GameObject Jigger()
        {
            var g = Root("Dosador");
            Part(g.transform, "Corpo", Lathe("jigger", new[] { V(0f, 0f), V(0.022f, 0f), V(0.008f, 0.04f), V(0.027f, 0.09f), V(0.024f, 0.09f) }), Metal("#C9CCD2", 0.86f));
            return g;
        }

        public static GameObject Blender()
        {
            var g = Root("Liquidificador");
            Part(g.transform, "Base", Lathe("blender_b", new[] { V(0f, 0f), V(0.075f, 0f), V(0.07f, 0.06f), V(0.05f, 0.1f), V(0f, 0.1f) }), Metal("#8A2A22", 0.7f));
            Part(g.transform, "Jarra", Lathe("blender_j", new[] { V(0.04f, 0.1f), V(0.062f, 0.27f) }), Glass(new Color(0.8f, 0.9f, 0.92f, 0.24f)));
            Part(g.transform, "Tampa", Lathe("blender_l", new[] { V(0.064f, 0.27f), V(0.06f, 0.285f), V(0f, 0.29f) }), Solid("#1A1410", 0.5f));
            return g;
        }

        public static GameObject SugarBowl()
        {
            var g = Root("Acucareiro");
            Part(g.transform, "Pote", Lathe("sugar", new[] { V(0f, 0f), V(0.03f, 0f), V(0.042f, 0.04f), V(0.038f, 0.05f) }), Solid("#EDE6D6", 0.7f));
            Part(g.transform, "Acucar", Lathe("sugar_f", new[] { V(0.038f, 0.043f), V(0f, 0.062f) }), Solid("#FBF8F0", 0.15f));
            return g;
        }

        public static GameObject IceBucket()
        {
            var g = Root("Balde_Gelo");
            Part(g.transform, "Balde", Lathe("bucket", new[] { V(0f, 0f), V(0.065f, 0f), V(0.08f, 0.12f), V(0.086f, 0.125f) }), Metal("#C9CCD2", 0.8f));
            for (int i = 0; i < 9; i++)
            {
                var c = IceCube(); c.transform.SetParent(g.transform, false);
                c.transform.localPosition = new Vector3((i % 3 - 1) * 0.036f, 0.105f + (i % 2) * 0.012f, (i / 3 - 1) * 0.036f);
                c.transform.localRotation = Quaternion.Euler(i * 23f, i * 57f, i * 11f);
            }
            return g;
        }

        public static GameObject IceCube()
        {
            var g = Root("Gelo");
            Prim(g.transform, PrimitiveType.Cube, "Cubo", Glass(new Color(0.86f, 0.94f, 1f, 0.5f)), Vector3.zero, Vector3.one * 0.026f);
            return g;
        }

        public static GameObject CoffeeCup()
        {
            var g = Root("Xicara_Espresso"); var m = Solid("#EFEAE0", 0.75f);
            Part(g.transform, "Xicara", Lathe("cup", new[] { V(0f, 0f), V(0.02f, 0f), V(0.03f, 0.055f), V(0.027f, 0.055f), V(0.018f, 0.012f) }), m);
            Part(g.transform, "Cafe", Lathe("cup_f", new[] { V(0.026f, 0.044f), V(0f, 0.044f) }), Solid("#3A1E0C", 0.6f));
            return g;
        }

        // ------------------------------------------------------------------ frutas e guarnições
        static GameObject Ball(string name, string hex, Vector3 scale)
        {
            var g = Root(name);
            Prim(g.transform, PrimitiveType.Sphere, "Fruta", Solid(hex, 0.45f), new Vector3(0f, scale.y * 0.5f, 0f), scale);
            return g;
        }
        public static GameObject Lime() => Ball("Limao", "#5E9B2E", new Vector3(0.052f, 0.048f, 0.052f));
        public static GameObject Lemon() => Ball("Limao_Siciliano", "#E8C93C", new Vector3(0.05f, 0.05f, 0.068f));
        public static GameObject Orange() => Ball("Laranja", "#E8861C", new Vector3(0.064f, 0.062f, 0.064f));

        static Mesh Disc(float r, float h) => Lathe("disc" + r + "_" + h, new[] { V(0f, 0f), V(r, 0f), V(r, h), V(0f, h) }, 20);

        /// <summary>Fatia redonda (limão ou laranja): casca, polpa e miolo.</summary>
        public static GameObject Slice(string peel, string pulp, float r)
        {
            var g = Root("Fatia");
            Part(g.transform, "Casca", Disc(r, 0.006f), Solid(peel, 0.45f));
            Part(g.transform, "Polpa", Disc(r * 0.82f, 0.0068f), Solid(pulp, 0.55f));
            Part(g.transform, "Miolo", Disc(r * 0.16f, 0.0075f), Solid("#F4EFD8", 0.4f));
            return g;
        }
        public static GameObject LimeSlice() => Slice("#4F8A24", "#B8D865", 0.024f);
        public static GameObject OrangeSlice() => Slice("#D86A10", "#F5A33A", 0.032f);
        public static GameObject LimeWedge()
        {
            var g = Root("Gomo_Limao");
            Prim(g.transform, PrimitiveType.Sphere, "Casca", Solid("#4F8A24", 0.45f), Vector3.zero, new Vector3(0.042f, 0.022f, 0.018f));
            Prim(g.transform, PrimitiveType.Sphere, "Polpa", Solid("#C4DE74", 0.55f), new Vector3(0f, 0.005f, 0f), new Vector3(0.036f, 0.016f, 0.015f));
            return g;
        }
        public static GameObject Cherry()
        {
            var g = Root("Cereja");
            Prim(g.transform, PrimitiveType.Sphere, "Fruta", Solid("#8E0E20", 0.85f), new Vector3(0f, 0.01f, 0f), Vector3.one * 0.022f);
            Prim(g.transform, PrimitiveType.Cylinder, "Cabo", Solid("#5A4A20", 0.3f), new Vector3(0.006f, 0.03f, 0f), new Vector3(0.0025f, 0.012f, 0.0025f), Quaternion.Euler(0f, 0f, -22f));
            return g;
        }
        public static GameObject Olive()
        {
            var g = Root("Azeitona");
            Prim(g.transform, PrimitiveType.Sphere, "Fruta", Solid("#6B7A24", 0.7f), Vector3.zero, new Vector3(0.018f, 0.018f, 0.024f));
            Prim(g.transform, PrimitiveType.Cylinder, "Palito", Solid("#C8A468", 0.3f), new Vector3(0f, 0.03f, 0f), new Vector3(0.0022f, 0.035f, 0.0022f));
            return g;
        }
        public static GameObject Mint()
        {
            var g = Root("Hortela"); var leaf = Solid("#2F7D32", 0.3f);
            Prim(g.transform, PrimitiveType.Cylinder, "Talo", leaf, new Vector3(0f, 0.025f, 0f), new Vector3(0.0035f, 0.028f, 0.0035f));
            for (int i = 0; i < 9; i++)
            {
                float a = i * 137f;
                Prim(g.transform, PrimitiveType.Sphere, "Folha", leaf, Quaternion.Euler(0f, a, 0f) * new Vector3(0.013f, 0f, 0f) + Vector3.up * (0.022f + i * 0.0045f),
                    new Vector3(0.026f, 0.005f, 0.015f), Quaternion.Euler(0f, a, 24f));
            }
            return g;
        }
        public static GameObject PineappleWedge()
        {
            var g = Root("Abacaxi");
            Part(g.transform, "Polpa", Disc(0.032f, 0.012f), Solid("#F1CE3E", 0.35f), Vector3.zero, Quaternion.Euler(90f, 0f, 0f));
            for (int i = 0; i < 3; i++)
                Prim(g.transform, PrimitiveType.Sphere, "Folha", Solid("#3E7A30", 0.3f), new Vector3(-0.012f + i * 0.012f, 0.045f, 0f), new Vector3(0.008f, 0.05f, 0.004f), Quaternion.Euler(0f, 0f, 24f - i * 24f));
            return g;
        }
        public static GameObject CoffeeBeans()
        {
            var g = Root("Graos"); var m = Solid("#2A1206", 0.6f);
            for (int i = 0; i < 3; i++)
                Prim(g.transform, PrimitiveType.Sphere, "Grao", m, Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(0.011f, 0f, 0f), new Vector3(0.014f, 0.007f, 0.01f), Quaternion.Euler(0f, i * 120f + 90f, 0f));
            return g;
        }
        public static GameObject LemonTwist()
        {
            var g = Root("Casca_Limao"); var m = Solid("#EFD24A", 0.45f);
            for (int i = 0; i < 14; i++)
            {
                float a = i * 34f;
                Prim(g.transform, PrimitiveType.Cube, "c", m, Quaternion.Euler(0f, a, 0f) * new Vector3(0.008f, 0f, 0f) + Vector3.up * i * 0.0022f, new Vector3(0.004f, 0.0045f, 0.011f), Quaternion.Euler(0f, a, 0f));
            }
            return g;
        }

        /// <summary>Coloca a guarnição da receita no copo já cheio.</summary>
        public static void Decorate(GlassProp g, Garnish garnish)
        {
            float r = g.rimRadius, h = g.height, s = g.SurfaceY;
            var t = g.root.transform;
            System.Action<GameObject, Vector3, Quaternion> add = (o, p, q) => { o.transform.SetParent(t, false); o.transform.localPosition = p; o.transform.localRotation = q; };
            switch (garnish)
            {
                case Garnish.LimeWedge: add(LimeWedge(), new Vector3(r, h, 0f), Quaternion.Euler(0f, 0f, 70f)); break;
                case Garnish.LimeWheel: add(LimeSlice(), new Vector3(r - 0.004f, h - 0.012f, 0f), Quaternion.Euler(90f, 0f, 0f)); break;
                case Garnish.OrangeSlice: add(OrangeSlice(), new Vector3(r - 0.006f, h - 0.02f, 0f), Quaternion.Euler(90f, 0f, 0f)); break;
                case Garnish.Mint: add(Mint(), new Vector3(0.008f, h - 0.03f, 0f), Quaternion.Euler(0f, 0f, -8f)); break;
                case Garnish.Cherry: add(Cherry(), new Vector3(0.006f, Mathf.Max(s - 0.012f, 0.02f), 0f), Quaternion.identity); break;
                case Garnish.Olive: add(Olive(), new Vector3(0.012f, s - 0.018f, 0f), Quaternion.Euler(0f, 0f, -38f)); break;
                case Garnish.LemonTwist: add(LemonTwist(), new Vector3(0f, s - 0.008f, 0f), Quaternion.identity); break;
                case Garnish.Pineapple: add(PineappleWedge(), new Vector3(r, h, 0f), Quaternion.Euler(0f, 0f, -18f)); add(Cherry(), new Vector3(-0.008f, s - 0.01f, 0f), Quaternion.identity); break;
                case Garnish.CoffeeBeans: add(CoffeeBeans(), new Vector3(0f, s + 0.002f, 0f), Quaternion.identity); break;
                case Garnish.Salt: add(Salt(g), Vector3.zero, Quaternion.identity); break;
            }
        }
    }
}
