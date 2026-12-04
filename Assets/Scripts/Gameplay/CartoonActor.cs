using UnityEngine;

namespace TacoTorto.Gameplay
{
    /// <summary>
    /// Jogador cartunesco arredondado (ver ToonKit) + animação procedural: andar, correr, pegar o lápis,
    /// postura de tacada (mãos presas ao lápis-taco), tacada, comemorar e emburrar.
    /// </summary>
    public class CartoonActor : MonoBehaviour
    {
        public enum Kind { PlayerOne, PlayerTwo }

        public Kind kind;
        public string displayName = "";
        public float Height { get; private set; }
        public float Speed { get; private set; }
        public CharacterController Controller { get; private set; }
        public bool HasPencil { get; private set; }
        public Vector3 HandPosition => rig.handR.position;
        public int Index => kind == Kind.PlayerOne ? 0 : 1;

        const float CueSideOffset = 0.19f;

        ToonRig rig;
        Transform model, heldPencil;
        Vector3 lastPos;
        float phase, moveBlend, strikeT = 1f, stanceBlend, reachBlend, mood, moodTarget, moodUntil;
        bool stance, reach;
        float popStart = -10f;
        int lastStep;

        public static ToonLook LookOf(Kind k)
        {
            if (k == Kind.PlayerOne)
                return new ToonLook { hairStyle = 0 };
            return new ToonLook
            {
                skin = new Color(0.72f, 0.50f, 0.36f), hair = new Color(0.10f, 0.07f, 0.06f),
                shirt = new Color(0.20f, 0.68f, 0.42f), pants = new Color(0.34f, 0.26f, 0.20f),
                shoes = new Color(0.98f, 0.72f, 0.12f), hairStyle = 3, glasses = true
            };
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
            Height = kind == Kind.PlayerOne ? 1.5f : 1.55f;
            Controller = gameObject.AddComponent<CharacterController>();
            Controller.height = Height;
            Controller.radius = 0.2f;
            Controller.center = new Vector3(0f, Height * 0.5f, 0f);
            Controller.stepOffset = 0.1f;
            Controller.skinWidth = 0.03f;

            model = new GameObject("Modelo").transform;
            model.SetParent(transform, false);
            rig = ToonKit.Build(model, LookOf(kind), ToonKit.RuntimeMaterial);
            model.localScale = Vector3.one * (Height / 1.5f);

            heldPencil = ToonKit.Pencil(rig.handR, ToonKit.PencilPaint[Index], 0.62f, 0.024f, ToonKit.RuntimeMaterial);
            heldPencil.localRotation = Quaternion.Euler(35f, 0f, 0f);
            heldPencil.localPosition = heldPencil.localRotation * new Vector3(0f, 0f, 0.10f);
            heldPencil.gameObject.SetActive(false);

            foreach (var t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = BoardTable.LayerActor;
            lastPos = transform.position;
        }

        // ---------- API ----------
        public void Warp(Vector3 p, Quaternion r)
        {
            Controller.enabled = false;
            transform.SetPositionAndRotation(p, r);
            Controller.enabled = true;
            lastPos = p;
        }

        public void GivePencil() { HasPencil = true; }
        public void RemovePencil() { HasPencil = false; reach = false; if (heldPencil != null) heldPencil.gameObject.SetActive(false); }
        public void SetReach(bool on) { reach = on; }
        public void SetCueStance(bool on) { stance = on; }
        public void PlayStrike() { strikeT = 0f; }
        public void Celebrate(bool persistent) { moodTarget = 1f; moodUntil = persistent ? 0f : Time.time + 1.4f; popStart = Time.time; }
        public void Sulk(bool persistent) { moodTarget = -1f; moodUntil = persistent ? 0f : Time.time + 1.6f; }
        public void ResetMood() { moodTarget = 0f; moodUntil = 0f; }

        /// <summary>Desloca o ponto de tacada para a esquerda, deixando a mão direita sobre a linha do lápis.</summary>
        public static Vector3 CueStand(Vector3 stand, Vector3 dir) => stand - Vector3.Cross(Vector3.up, dir).normalized * CueSideOffset;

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
            phase += Speed * dt * 4.1f;
            // passo a cada vez que o pé toca o chão (mínimo do balanço |sen(fase)|)
            int stepIdx = Mathf.FloorToInt(phase / Mathf.PI);
            if (stepIdx != lastStep)
            {
                lastStep = stepIdx;
                if (moveBlend > 0.35f && Speed > 0.5f) ClassroomAmbience.Step(transform.position, Speed);
            }

            float run = Mathf.Clamp01((Speed - 3f) / 2f);
            float s = Mathf.Sin(phase) * Mathf.Lerp(32f, 52f, run) * moveBlend;

            if (moodUntil > 0f && Time.time > moodUntil) { moodTarget = 0f; moodUntil = 0f; }
            mood = Mathf.MoveTowards(mood, moodTarget, dt * 3f);
            stanceBlend = Mathf.MoveTowards(stanceBlend, stance ? 1f : 0f, dt * 5f);
            reachBlend = Mathf.MoveTowards(reachBlend, reach ? 1f : 0f, dt * 5f);
            if (strikeT < 1f) strikeT = Mathf.Min(1f, strikeT + dt / 0.35f);

            float t = Time.time;
            float cel = Mathf.Max(0f, mood), sul = Mathf.Max(0f, -mood);

            rig.legL.localRotation = Quaternion.Euler(s, 0, 0);
            rig.legR.localRotation = Quaternion.Euler(-s, 0, 0);
            rig.kneeL.localRotation = Quaternion.Euler(Mathf.Max(0f, s) * 0.7f, 0, 0);
            rig.kneeR.localRotation = Quaternion.Euler(Mathf.Max(0f, -s) * 0.7f, 0, 0);

            float aL = -s * 0.8f, aR = s * 0.8f;
            if (HasPencil) aR = Mathf.Lerp(-28f, -28f + s * 0.4f, moveBlend);
            float cueR = -65f;
            if (strikeT < 1f) cueR = Mathf.Lerp(-65f, -105f, Mathf.Sin(strikeT * Mathf.PI));
            aR = Mathf.Lerp(aR, cueR, stanceBlend);
            aL = Mathf.Lerp(aL, -45f, stanceBlend);
            aR = Mathf.Lerp(aR, -75f, reachBlend);
            aL = Mathf.Lerp(aL, -165f + Mathf.Sin(t * 14f) * 18f, cel);
            aR = Mathf.Lerp(aR, -165f - Mathf.Sin(t * 14f) * 18f, cel);
            aL = Mathf.Lerp(aL, 6f, sul);
            aR = Mathf.Lerp(aR, 6f, sul);
            rig.armL.localScale = rig.armR.localScale = Vector3.one;
            rig.armL.localRotation = Quaternion.Euler(aL, 0, -8f - 6f * cel);
            rig.armR.localRotation = Quaternion.Euler(aR, 0, 8f + 6f * cel);

            rig.body.localRotation = Quaternion.Euler(16f * stanceBlend + 18f * reachBlend + 10f * sul + Mathf.Sin(phase * 2f) * 2f * moveBlend, 0, 0);
            rig.head.localRotation = Quaternion.Euler(16f * sul - 8f * stanceBlend, 0, Mathf.Sin(t * 1.3f) * 2f);
            model.localPosition = new Vector3(0,
                Mathf.Abs(Mathf.Sin(phase)) * 0.035f * moveBlend + Mathf.Max(0f, Mathf.Sin(t * 14f)) * 0.12f * cel + Mathf.Sin(t * 2f) * 0.004f + Mathf.Sin(Mathf.Clamp01((t - popStart) / 0.5f) * Mathf.PI) * 0.22f, 0);
        }

        // As mãos seguem o lápis-taco depois que ele foi posicionado no quadro (PencilCue atualiza em Update).
        void LateUpdate()
        {
            if (rig == null) return;
            var m = MatchController.Instance;
            var cue = m != null ? m.cue : null;
            bool onCue = stance && cue != null && cue.Visible && cue.Target != null && m.ActorOf(m.current) == this;
            if (heldPencil != null)
            {
                bool show = HasPencil && !onCue;
                if (heldPencil.gameObject.activeSelf != show) heldPencil.gameObject.SetActive(show);
            }
            if (!onCue) return;

            Vector3 f = cue.pencil.forward;
            Vector3 contact = cue.Target.transform.position - cue.AimDir * (PaperBall.Radius + 0.04f);
            float back = Mathf.Clamp(Vector3.Dot(contact - rig.armR.position, f) - 0.16f, 0.35f, 2.4f);
            cue.SetReachLength(back + 0.32f);
            Reach(rig.armR, cue.pencil.position - f * back);
            Reach(rig.armL, cue.pencil.position - f * Mathf.Max(0.18f, back - 0.30f));
        }

        void Reach(Transform arm, Vector3 target)
        {
            Vector3 d = target - arm.position;
            float len = d.magnitude;
            if (len < 0.01f) return;
            arm.rotation = Quaternion.FromToRotation(Vector3.down, d / len);
            arm.localScale = new Vector3(1f, Mathf.Clamp(len / (ToonKit.ArmLength * model.localScale.y), 0.75f, 1.45f), 1f);
        }
    }
}
