using System.Collections.Generic;
using UnityEngine;

namespace TacoTorto.Gameplay
{
    /// <summary>
    /// Personagem cartoon montado com primitivas (sem modelos externos) + animação procedural:
    /// andar, correr, postura de tacada, tacada, comemorar e emburrar.
    /// </summary>
    public class CartoonActor : MonoBehaviour
    {
        public enum Kind { Chaves, Girafales }

        public Kind kind;
        public string displayName = "";
        public float Height { get; private set; }
        public float Speed { get; private set; }
        public CharacterController Controller { get; private set; }

        Transform model, body, head, armL, armR, legL, legR;
        Vector3 lastPos;
        float phase, moveBlend, strikeT = 1f, stanceBlend, mood, moodTarget, moodUntil;
        bool stance;

        static readonly Dictionary<Color, Material> mats = new Dictionary<Color, Material>();
        static Shader lit;

        static Material Mat(Color c)
        {
            if (!mats.TryGetValue(c, out var m) || m == null)
            {
                if (lit == null) lit = Shader.Find("Universal Render Pipeline/Lit");
                m = new Material(lit);
                m.SetColor("_BaseColor", c);
                m.SetFloat("_Smoothness", 0.15f);
                mats[c] = m;
            }
            return m;
        }

        static GameObject Part(PrimitiveType t, Transform parent, Vector3 lp, Vector3 scale, Color c, Vector3 euler = default)
        {
            var g = GameObject.CreatePrimitive(t);
            var col = g.GetComponent<Collider>();
            if (col != null) Destroy(col);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = lp;
            g.transform.localScale = scale;
            g.transform.localEulerAngles = euler;
            g.GetComponent<Renderer>().sharedMaterial = Mat(c);
            return g;
        }

        static Transform Pivot(string n, Transform parent, Vector3 lp)
        {
            var g = new GameObject(n);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = lp;
            return g.transform;
        }

        public static CartoonActor Spawn(Kind k, string label, Vector3 pos, Quaternion rot, Transform parent)
        {
            var go = new GameObject(label);
            go.SetActive(false);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot);
            var a = go.AddComponent<CartoonActor>();
            a.kind = k;
            a.displayName = label;
            go.SetActive(true);
            return a;
        }

        void Awake()
        {
            bool c = kind == Kind.Chaves;
            Height = c ? 1.25f : 2.13f;
            Controller = gameObject.AddComponent<CharacterController>();
            Controller.height = Height;
            Controller.radius = c ? 0.2f : 0.25f;
            Controller.center = new Vector3(0f, Height * 0.5f, 0f);
            Controller.stepOffset = 0.1f;
            Controller.skinWidth = 0.03f;

            model = new GameObject("Modelo").transform;
            model.SetParent(transform, false);
            if (c) BuildChaves(); else BuildGirafales();
            foreach (var t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = BoardTable.LayerActor;
            lastPos = transform.position;
        }

        void BuildChaves()
        {
            Color skin = new Color(1f, 0.80f, 0.65f), white = new Color(0.96f, 0.96f, 0.94f), red = new Color(0.85f, 0.15f, 0.15f);
            Color green = new Color(0.18f, 0.62f, 0.25f), beige = new Color(0.85f, 0.75f, 0.55f), susp = new Color(0.45f, 0.22f, 0.12f);
            Color shoe = new Color(0.30f, 0.20f, 0.12f), dark = new Color(0.08f, 0.06f, 0.06f);

            legL = Pivot("PernaE", model, new Vector3(-0.075f, 0.50f, 0));
            legR = Pivot("PernaD", model, new Vector3(0.075f, 0.50f, 0));
            foreach (var leg in new[] { legL, legR })
            {
                Part(PrimitiveType.Cylinder, leg, new Vector3(0, -0.07f, 0), new Vector3(0.115f, 0.09f, 0.115f), beige);
                Part(PrimitiveType.Cylinder, leg, new Vector3(0, -0.26f, 0), new Vector3(0.08f, 0.14f, 0.08f), skin);
                Part(PrimitiveType.Cube, leg, new Vector3(0, -0.45f, 0.03f), new Vector3(0.11f, 0.07f, 0.19f), shoe);
            }

            body = Pivot("Corpo", model, new Vector3(0, 0.50f, 0));
            Part(PrimitiveType.Cube, body, new Vector3(0, 0.19f, 0), new Vector3(0.28f, 0.38f, 0.19f), white);
            for (int i = 0; i < 4; i++)
                Part(PrimitiveType.Cube, body, new Vector3(0, 0.09f + i * 0.09f, 0), new Vector3(0.285f, 0.035f, 0.195f), red);
            Part(PrimitiveType.Cube, body, new Vector3(0, 0.02f, 0), new Vector3(0.285f, 0.12f, 0.2f), beige);
            Part(PrimitiveType.Cube, body, new Vector3(-0.075f, 0.22f, 0.099f), new Vector3(0.035f, 0.34f, 0.012f), susp);
            Part(PrimitiveType.Cube, body, new Vector3(0.075f, 0.22f, 0.099f), new Vector3(0.035f, 0.34f, 0.012f), susp);

            head = Pivot("Cabeca", body, new Vector3(0, 0.38f, 0));
            Part(PrimitiveType.Sphere, head, new Vector3(0, 0.17f, 0), new Vector3(0.34f, 0.34f, 0.34f), skin);
            Part(PrimitiveType.Sphere, head, new Vector3(-0.07f, 0.19f, 0.145f), new Vector3(0.075f, 0.09f, 0.04f), Color.white);
            Part(PrimitiveType.Sphere, head, new Vector3(0.07f, 0.19f, 0.145f), new Vector3(0.075f, 0.09f, 0.04f), Color.white);
            Part(PrimitiveType.Sphere, head, new Vector3(-0.07f, 0.19f, 0.165f), new Vector3(0.035f, 0.045f, 0.02f), dark);
            Part(PrimitiveType.Sphere, head, new Vector3(0.07f, 0.19f, 0.165f), new Vector3(0.035f, 0.045f, 0.02f), dark);
            Part(PrimitiveType.Sphere, head, new Vector3(0, 0.14f, 0.17f), new Vector3(0.06f, 0.06f, 0.06f), new Color(0.95f, 0.6f, 0.5f));
            Part(PrimitiveType.Cube, head, new Vector3(0, 0.08f, 0.158f), new Vector3(0.09f, 0.015f, 0.02f), dark);
            Part(PrimitiveType.Sphere, head, new Vector3(-0.17f, 0.15f, 0), new Vector3(0.05f, 0.07f, 0.04f), skin);
            Part(PrimitiveType.Sphere, head, new Vector3(0.17f, 0.15f, 0), new Vector3(0.05f, 0.07f, 0.04f), skin);
            Part(PrimitiveType.Sphere, head, new Vector3(0, 0.27f, 0), new Vector3(0.355f, 0.2f, 0.355f), green);
            Part(PrimitiveType.Cube, head, new Vector3(0, 0.24f, 0.16f), new Vector3(0.18f, 0.02f, 0.13f), green, new Vector3(12, 0, 0));
            Part(PrimitiveType.Sphere, head, new Vector3(0, 0.37f, 0), new Vector3(0.03f, 0.03f, 0.03f), green);

            armL = Pivot("BracoE", body, new Vector3(-0.17f, 0.35f, 0));
            armR = Pivot("BracoD", body, new Vector3(0.17f, 0.35f, 0));
            foreach (var arm in new[] { armL, armR })
            {
                Part(PrimitiveType.Cylinder, arm, new Vector3(0, -0.07f, 0), new Vector3(0.08f, 0.07f, 0.08f), white);
                Part(PrimitiveType.Cylinder, arm, new Vector3(0, -0.19f, 0), new Vector3(0.06f, 0.06f, 0.06f), skin);
                Part(PrimitiveType.Sphere, arm, new Vector3(0, -0.27f, 0), new Vector3(0.075f, 0.075f, 0.075f), skin);
            }
        }

        void BuildGirafales()
        {
            Color skin = new Color(0.98f, 0.80f, 0.66f), suit = new Color(0.18f, 0.20f, 0.28f), white = new Color(0.96f, 0.96f, 0.94f);
            Color tie = new Color(0.70f, 0.10f, 0.10f), black = new Color(0.09f, 0.09f, 0.11f);

            legL = Pivot("PernaE", model, new Vector3(-0.10f, 0.99f, 0));
            legR = Pivot("PernaD", model, new Vector3(0.10f, 0.99f, 0));
            foreach (var leg in new[] { legL, legR })
            {
                Part(PrimitiveType.Cylinder, leg, new Vector3(0, -0.46f, 0), new Vector3(0.13f, 0.46f, 0.13f), suit);
                Part(PrimitiveType.Cube, leg, new Vector3(0, -0.955f, 0.05f), new Vector3(0.13f, 0.08f, 0.28f), black);
            }

            body = Pivot("Corpo", model, new Vector3(0, 0.99f, 0));
            Part(PrimitiveType.Cube, body, new Vector3(0, 0.34f, 0), new Vector3(0.40f, 0.68f, 0.24f), suit);
            Part(PrimitiveType.Cube, body, new Vector3(0, 0.40f, 0.122f), new Vector3(0.12f, 0.46f, 0.01f), white);
            Part(PrimitiveType.Cube, body, new Vector3(0, 0.42f, 0.13f), new Vector3(0.04f, 0.40f, 0.01f), tie);

            head = Pivot("Cabeca", body, new Vector3(0, 0.70f, 0));
            Part(PrimitiveType.Sphere, head, new Vector3(0, 0.15f, 0), new Vector3(0.30f, 0.32f, 0.30f), skin);
            Part(PrimitiveType.Sphere, head, new Vector3(-0.06f, 0.19f, 0.13f), new Vector3(0.07f, 0.08f, 0.04f), Color.white);
            Part(PrimitiveType.Sphere, head, new Vector3(0.06f, 0.19f, 0.13f), new Vector3(0.07f, 0.08f, 0.04f), Color.white);
            Part(PrimitiveType.Sphere, head, new Vector3(-0.06f, 0.19f, 0.15f), new Vector3(0.03f, 0.04f, 0.02f), black);
            Part(PrimitiveType.Sphere, head, new Vector3(0.06f, 0.19f, 0.15f), new Vector3(0.03f, 0.04f, 0.02f), black);
            Part(PrimitiveType.Sphere, head, new Vector3(0, 0.13f, 0.16f), new Vector3(0.07f, 0.10f, 0.07f), new Color(0.92f, 0.65f, 0.55f));
            Part(PrimitiveType.Cube, head, new Vector3(0, 0.08f, 0.15f), new Vector3(0.17f, 0.03f, 0.04f), black);
            Part(PrimitiveType.Cylinder, head, new Vector3(0, 0.30f, 0), new Vector3(0.40f, 0.012f, 0.40f), black);
            Part(PrimitiveType.Cylinder, head, new Vector3(0, 0.38f, 0), new Vector3(0.24f, 0.07f, 0.24f), black);

            armL = Pivot("BracoE", body, new Vector3(-0.26f, 0.62f, 0));
            armR = Pivot("BracoD", body, new Vector3(0.26f, 0.62f, 0));
            foreach (var arm in new[] { armL, armR })
            {
                Part(PrimitiveType.Cylinder, arm, new Vector3(0, -0.28f, 0), new Vector3(0.075f, 0.28f, 0.075f), suit);
                Part(PrimitiveType.Sphere, arm, new Vector3(0, -0.60f, 0), new Vector3(0.09f, 0.09f, 0.09f), skin);
            }
        }

        // ---------- API ----------
        public void Warp(Vector3 p, Quaternion r)
        {
            Controller.enabled = false;
            transform.SetPositionAndRotation(p, r);
            Controller.enabled = true;
            lastPos = p;
        }

        public void SetCueStance(bool on) { stance = on; }
        public void PlayStrike() { strikeT = 0f; }
        public void Celebrate(bool persistent) { moodTarget = 1f; moodUntil = persistent ? 0f : Time.time + 1.4f; }
        public void Sulk(bool persistent) { moodTarget = -1f; moodUntil = persistent ? 0f : Time.time + 1.6f; }
        public void ResetMood() { moodTarget = 0f; moodUntil = 0f; }

        public void FaceDir(Vector3 d, float k)
        {
            d.y = 0f;
            if (d.sqrMagnitude < 1e-4f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d.normalized), 1f - Mathf.Exp(-k * Time.deltaTime));
        }

        /// <summary>Anda em direção ao alvo (com colisão). Retorna a distância que ainda faltava antes do passo.</summary>
        public float StepToward(Vector3 target, float speed, float dt)
        {
            Vector3 d = target - transform.position;
            d.y = 0f;
            float dist = d.magnitude;
            if (dist > 0.001f)
            {
                Vector3 step = d / dist * Mathf.Min(dist, speed * dt);
                Controller.Move(step + Vector3.down * 0.02f);
                FaceDir(d, 14f);
            }
            return dist;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || model == null) return;

            Vector3 d = transform.position - lastPos;
            d.y = 0f;
            lastPos = transform.position;
            Speed = Mathf.Min(d.magnitude / dt, 7f);
            moveBlend = Mathf.Lerp(moveBlend, Mathf.Clamp01(Speed / 2f), 1f - Mathf.Exp(-14f * dt));
            phase += Speed * dt * (kind == Kind.Chaves ? 4.6f : 3.2f);

            float run = Mathf.Clamp01((Speed - 3f) / 2f);
            float s = Mathf.Sin(phase) * Mathf.Lerp(32f, 52f, run) * moveBlend;

            if (moodUntil > 0f && Time.time > moodUntil) { moodTarget = 0f; moodUntil = 0f; }
            mood = Mathf.MoveTowards(mood, moodTarget, dt * 3f);
            stanceBlend = Mathf.MoveTowards(stanceBlend, stance ? 1f : 0f, dt * 5f);
            if (strikeT < 1f) strikeT = Mathf.Min(1f, strikeT + dt / 0.35f);

            float t = Time.time;
            float cel = Mathf.Max(0f, mood), sul = Mathf.Max(0f, -mood);

            legL.localRotation = Quaternion.Euler(s, 0, 0);
            legR.localRotation = Quaternion.Euler(-s, 0, 0);

            float aL = -s * 0.8f, aR = s * 0.8f;
            float cueR = -65f;
            if (strikeT < 1f) cueR = Mathf.Lerp(-65f, -105f, Mathf.Sin(strikeT * Mathf.PI));
            aR = Mathf.Lerp(aR, cueR, stanceBlend);
            aL = Mathf.Lerp(aL, -35f, stanceBlend);
            aL = Mathf.Lerp(aL, -165f + Mathf.Sin(t * 14f) * 18f, cel);
            aR = Mathf.Lerp(aR, -165f - Mathf.Sin(t * 14f) * 18f, cel);
            aL = Mathf.Lerp(aL, 6f, sul);
            aR = Mathf.Lerp(aR, 6f, sul);
            armL.localRotation = Quaternion.Euler(aL, 0, 12f * cel);
            armR.localRotation = Quaternion.Euler(aR, 0, -12f * cel);

            body.localRotation = Quaternion.Euler(14f * stanceBlend + 10f * sul + Mathf.Sin(phase * 2f) * 2f * moveBlend, 0, 0);
            head.localRotation = Quaternion.Euler(16f * sul - 5f * stanceBlend, 0, 0);
            model.localPosition = new Vector3(0,
                Mathf.Abs(Mathf.Sin(phase)) * 0.035f * moveBlend + Mathf.Max(0f, Mathf.Sin(t * 14f)) * 0.12f * cel + Mathf.Sin(t * 2f) * 0.004f, 0);
        }
    }
}
