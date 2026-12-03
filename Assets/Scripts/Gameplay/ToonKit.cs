using System;
using System.Collections.Generic;
using UnityEngine;

namespace TacoTorto.Gameplay
{
    [Serializable]
    public class ToonLook
    {
        public Color skin = new Color(0.98f, 0.79f, 0.64f);
        public Color hair = new Color(0.28f, 0.16f, 0.09f);
        public Color shirt = new Color(0.18f, 0.45f, 0.85f);
        public Color pants = new Color(0.20f, 0.24f, 0.38f);
        public Color shoes = new Color(0.85f, 0.25f, 0.20f);
        public int hairStyle;
        public bool glasses;
    }

    public class ToonRig
    {
        public Transform body, head, armL, armR, legL, legR, kneeL, kneeR, handR;
    }

    /// <summary>Monta bonecos cartunescos arredondados e lápis. Usado pelos jogadores, alunos e mesa do professor.</summary>
    public static class ToonKit
    {
        public const float HipY = 0.62f, ArmLength = 0.42f;

        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static Mesh sphere;

        static Mesh Sphere
        {
            get { if (sphere == null) sphere = Resources.GetBuiltinResource<Mesh>("New-Sphere.fbx"); return sphere; }
        }

        static Mesh Cached(string key, Func<Mesh> make)
        {
            if (!meshes.TryGetValue(key, out var m) || m == null) { m = make(); m.name = key; meshes[key] = m; }
            return m;
        }

        static Mesh Limb(float r0, float r1, float len) => Cached("Limb_" + r0 + "_" + r1 + "_" + len, () => SoftShapes.Limb(r0, r1, len));

        public static Transform Pivot(string n, Transform parent, Vector3 lp)
        {
            var g = new GameObject(n);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = lp;
            return g.transform;
        }

        public static Transform Part(string n, Mesh mesh, Material mat, Transform parent, Vector3 lp, Vector3 scale, Vector3 euler = default)
        {
            var g = new GameObject(n, typeof(MeshFilter), typeof(MeshRenderer));
            g.transform.SetParent(parent, false);
            g.transform.localPosition = lp;
            g.transform.localScale = scale;
            g.transform.localEulerAngles = euler;
            g.GetComponent<MeshFilter>().sharedMesh = mesh;
            g.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return g.transform;
        }

        static Transform Ball(Func<Color, Material> mat, Color c, Transform p, Vector3 lp, Vector3 s, Vector3 e = default)
            => Part("Forma", Sphere, mat(c), p, lp, s, e);

        public static ToonRig Build(Transform root, ToonLook k, Func<Color, Material> mat)
        {
            var r = new ToonRig();
            Color white = new Color(0.97f, 0.97f, 0.95f), dark = new Color(0.10f, 0.07f, 0.07f), cheek = new Color(0.96f, 0.58f, 0.52f), mouth = new Color(0.50f, 0.15f, 0.14f);

            for (int side = -1; side <= 1; side += 2)
            {
                var leg = Pivot(side < 0 ? "PernaE" : "PernaD", root, new Vector3(side * 0.085f, HipY, 0));
                Part("Coxa", Limb(0.082f, 0.068f, 0.28f), mat(k.pants), leg, Vector3.zero, Vector3.one);
                var knee = Pivot("Joelho", leg, new Vector3(0, -0.28f, 0));
                Part("Canela", Limb(0.068f, 0.056f, 0.27f), mat(k.pants), knee, Vector3.zero, Vector3.one);
                Ball(mat, k.shoes, knee, new Vector3(0, -0.29f, 0.04f), new Vector3(0.15f, 0.11f, 0.23f));
                Ball(mat, white, knee, new Vector3(0, -0.322f, 0.04f), new Vector3(0.158f, 0.045f, 0.238f));
                if (side < 0) { r.legL = leg; r.kneeL = knee; } else { r.legR = leg; r.kneeR = knee; }
            }

            r.body = Pivot("Corpo", root, new Vector3(0, HipY, 0));
            Mesh torso = Cached("Torso", () => SoftShapes.Lathe(new[]
            {
                new Vector2(0f, -0.07f), new Vector2(0.10f, -0.06f), new Vector2(0.158f, -0.02f), new Vector2(0.170f, 0.06f),
                new Vector2(0.160f, 0.16f), new Vector2(0.165f, 0.26f), new Vector2(0.160f, 0.34f), new Vector2(0.125f, 0.41f),
                new Vector2(0.065f, 0.445f), new Vector2(0f, 0.45f)
            }));
            Part("Tronco", torso, mat(k.shirt), r.body, Vector3.zero, new Vector3(1.05f, 1f, 0.82f));
            Ball(mat, k.pants, r.body, new Vector3(0, 0.0f, 0), new Vector3(0.352f, 0.15f, 0.28f));
            Ball(mat, white, r.body, new Vector3(0, 0.43f, 0.025f), new Vector3(0.17f, 0.045f, 0.15f));
            Ball(mat, k.skin, r.body, new Vector3(0, 0.45f, 0), new Vector3(0.11f, 0.10f, 0.11f));

            r.head = Pivot("Cabeca", r.body, new Vector3(0, 0.45f, 0));
            Ball(mat, k.skin, r.head, new Vector3(0, 0.21f, 0), new Vector3(0.40f, 0.39f, 0.38f));
            for (int side = -1; side <= 1; side += 2)
            {
                Ball(mat, white, r.head, new Vector3(side * 0.075f, 0.225f, 0.166f), new Vector3(0.088f, 0.108f, 0.045f), new Vector3(0, side * 20f, 0));
                Ball(mat, dark, r.head, new Vector3(side * 0.075f, 0.218f, 0.188f), new Vector3(0.045f, 0.058f, 0.022f), new Vector3(0, side * 20f, 0));
                Ball(mat, white, r.head, new Vector3(side * 0.075f + 0.012f, 0.238f, 0.200f), new Vector3(0.015f, 0.017f, 0.008f));
                Ball(mat, k.hair, r.head, new Vector3(side * 0.078f, 0.298f, 0.168f), new Vector3(0.080f, 0.018f, 0.030f), new Vector3(0, side * 22f, -side * 8f));
                Ball(mat, cheek, r.head, new Vector3(side * 0.118f, 0.145f, 0.140f), new Vector3(0.062f, 0.036f, 0.025f), new Vector3(0, side * 40f, 0));
                Ball(mat, k.skin, r.head, new Vector3(side * 0.198f, 0.19f, 0), new Vector3(0.050f, 0.082f, 0.055f));
                if (k.glasses)
                {
                    Mesh rim = Cached("Aro", () => Torus(0.060f, 0.007f));
                    Part("Aro", rim, mat(dark), r.head, new Vector3(side * 0.075f, 0.222f, 0.205f), Vector3.one, new Vector3(90, side * 12f, 0));
                }
            }
            if (k.glasses) Ball(mat, dark, r.head, new Vector3(0, 0.23f, 0.21f), new Vector3(0.036f, 0.010f, 0.010f));
            Ball(mat, k.skin * 0.95f + new Color(0, 0, 0, 0.05f), r.head, new Vector3(0, 0.167f, 0.188f), new Vector3(0.052f, 0.046f, 0.046f));
            Ball(mat, mouth, r.head, new Vector3(0, 0.105f, 0.166f), new Vector3(0.085f, 0.030f, 0.032f));
            Ball(mat, k.skin, r.head, new Vector3(0, 0.119f, 0.168f), new Vector3(0.090f, 0.022f, 0.036f));

            Ball(mat, k.hair, r.head, new Vector3(0, 0.285f, -0.030f), new Vector3(0.425f, 0.275f, 0.395f));
            Ball(mat, k.hair, r.head, new Vector3(0, 0.215f, -0.070f), new Vector3(0.405f, 0.33f, 0.30f));
            switch (k.hairStyle)
            {
                case 0: // topete bagunçado
                    Ball(mat, k.hair, r.head, new Vector3(-0.075f, 0.370f, 0.105f), new Vector3(0.18f, 0.085f, 0.13f), new Vector3(0, 0, 18));
                    Ball(mat, k.hair, r.head, new Vector3(0.060f, 0.385f, 0.095f), new Vector3(0.20f, 0.090f, 0.14f), new Vector3(0, 0, -14));
                    Ball(mat, k.hair, r.head, new Vector3(0.02f, 0.425f, -0.02f), new Vector3(0.09f, 0.10f, 0.09f), new Vector3(0, 0, -30));
                    break;
                case 1: // marias-chiquinhas
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Ball(mat, k.hair, r.head, new Vector3(side * 0.225f, 0.24f, -0.07f), new Vector3(0.15f, 0.20f, 0.15f), new Vector3(0, 0, side * 28f));
                        Ball(mat, k.shoes, r.head, new Vector3(side * 0.19f, 0.31f, -0.065f), new Vector3(0.07f, 0.07f, 0.07f));
                    }
                    Ball(mat, k.hair, r.head, new Vector3(0.03f, 0.365f, 0.100f), new Vector3(0.27f, 0.08f, 0.13f), new Vector3(0, 0, -8));
                    break;
                case 2: // coque
                    Ball(mat, k.hair, r.head, new Vector3(0, 0.44f, -0.08f), new Vector3(0.17f, 0.16f, 0.17f));
                    Ball(mat, k.hair, r.head, new Vector3(-0.04f, 0.365f, 0.095f), new Vector3(0.26f, 0.085f, 0.14f), new Vector3(0, 0, 12));
                    break;
                case 3: // cacheado
                    for (int i = 0; i < 11; i++)
                    {
                        float a = i * Mathf.PI * 2f / 11f;
                        Ball(mat, k.hair, r.head, new Vector3(Mathf.Cos(a) * 0.15f, 0.365f + Mathf.Sin(a * 3f) * 0.012f, Mathf.Sin(a) * 0.13f - 0.015f), Vector3.one * 0.125f);
                    }
                    break;
                default: // franja lisa
                    Ball(mat, k.hair, r.head, new Vector3(0, 0.350f, 0.085f), new Vector3(0.34f, 0.095f, 0.17f));
                    break;
            }

            for (int side = -1; side <= 1; side += 2)
            {
                var arm = Pivot(side < 0 ? "BracoE" : "BracoD", r.body, new Vector3(side * 0.185f, 0.355f, 0));
                Ball(mat, k.shirt, arm, new Vector3(-side * 0.012f, -0.01f, 0), new Vector3(0.125f, 0.12f, 0.12f));
                Part("Manga", Limb(0.058f, 0.050f, 0.18f), mat(k.shirt), arm, Vector3.zero, Vector3.one);
                Part("Antebraco", Limb(0.043f, 0.036f, 0.21f), mat(k.skin), arm, new Vector3(0, -0.18f, 0), Vector3.one);
                var hand = Pivot("Mao", arm, new Vector3(0, -ArmLength, 0));
                Ball(mat, k.skin, hand, Vector3.zero, new Vector3(0.095f, 0.10f, 0.095f));
                Ball(mat, k.skin, hand, new Vector3(-side * 0.035f, 0.005f, 0.035f), new Vector3(0.040f, 0.055f, 0.040f));
                if (side < 0) r.armL = arm; else { r.armR = arm; r.handR = hand; }
            }
            return r;
        }

        static Mesh Torus(float radius, float tube)
        {
            var p = new Vector2[13];
            for (int i = 0; i < p.Length; i++)
            {
                float a = i * Mathf.PI * 2f / (p.Length - 1);
                p[i] = new Vector2(radius + Mathf.Cos(a) * tube, Mathf.Sin(a) * tube);
            }
            return SoftShapes.Lathe(p, 24);
        }

        /// <summary>Lápis ao longo de +Z, centrado na origem.</summary>
        public static Transform Pencil(Transform parent, Color paint, float length, float radius, Func<Color, Material> mat)
        {
            var root = Pivot("Lapis_Boneco", parent, Vector3.zero);
            var axis = Pivot("Eixo", root, Vector3.zero);
            axis.localEulerAngles = new Vector3(90, 0, 0);
            float h = length * 0.5f, r = radius;
            string key = "_" + length + "_" + radius;
            Mesh body = Cached("LapisCorpo" + key, () => SoftShapes.Lathe(new[] { new Vector2(0, -h * 0.72f), new Vector2(r, -h * 0.72f), new Vector2(r, 0), new Vector2(r, h * 0.62f), new Vector2(0, h * 0.62f) }, 8));
            Mesh wood = Cached("LapisMadeira" + key, () => SoftShapes.Lathe(new[] { new Vector2(r * 0.99f, h * 0.62f), new Vector2(r * 0.65f, h * 0.75f), new Vector2(r * 0.32f, h * 0.88f) }, 12));
            Mesh tip = Cached("LapisPonta" + key, () => SoftShapes.Lathe(new[] { new Vector2(r * 0.33f, h * 0.88f), new Vector2(r * 0.16f, h * 0.95f), new Vector2(0, h) }, 12));
            Mesh metal = Cached("LapisMetal" + key, () => SoftShapes.Lathe(new[] { new Vector2(r * 1.1f, -h * 0.85f), new Vector2(r * 1.1f, -h * 0.72f), new Vector2(0, -h * 0.72f) }, 16));
            Mesh rubber = Cached("LapisBorracha" + key, () => SoftShapes.Lathe(new[] { new Vector2(0, -h), new Vector2(r * 0.75f, -h * 0.985f), new Vector2(r, -h * 0.95f), new Vector2(r, -h * 0.85f) }, 16));
            Part("Corpo", body, mat(paint), axis, Vector3.zero, Vector3.one);
            Part("Madeira", wood, mat(new Color(0.88f, 0.68f, 0.46f)), axis, Vector3.zero, Vector3.one);
            Part("Grafite", tip, mat(new Color(0.15f, 0.15f, 0.17f)), axis, Vector3.zero, Vector3.one);
            Part("Metal", metal, mat(new Color(0.75f, 0.76f, 0.80f)), axis, Vector3.zero, Vector3.one);
            Part("Borracha", rubber, mat(new Color(0.95f, 0.48f, 0.55f)), axis, Vector3.zero, Vector3.one);
            return root;
        }

        public static readonly Color[] PencilPaint = { new Color(0.98f, 0.76f, 0.08f), new Color(0.88f, 0.18f, 0.16f) };

        static readonly Dictionary<Color, Material> runtimeMats = new Dictionary<Color, Material>();

        public static Material RuntimeMaterial(Color c)
        {
            if (!runtimeMats.TryGetValue(c, out var m) || m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                m.SetColor("_BaseColor", c);
                m.SetFloat("_Smoothness", 0.25f);
                runtimeMats[c] = m;
            }
            return m;
        }
    }
}
