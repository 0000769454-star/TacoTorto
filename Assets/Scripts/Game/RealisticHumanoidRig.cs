using System.Collections.Generic;
using UnityEngine;

namespace TacoTorto.Game
{
    /// <summary>
    /// Veste um modelo humano realista (rig Humanoid) com o esqueleto-guia do StylizedHumanoid.
    /// Mede os eixos reais de cada osso do FBX no bind pose (incluindo cabeça, pescoço, coluna, membros, mãos e todos os dedos
    /// com o polegar) para evitar qualquer torção ou inversão entre rigs diferentes (Beard_man vs civilian_girl).
    /// </summary>
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    public class RealisticHumanoidRig : MonoBehaviour
    {
        public StylizedHumanoid driver;
        public Animator modelAnimator;
        [Tooltip("Escala o modelo para que as pernas tenham o mesmo comprimento do esqueleto-guia.")]
        public bool autoScale = true;
        [Range(0f, 1f)] public float neckFollow = 0.45f;
        public float handRollL, handRollR;
        public float fingerCurlScale = 1f;
        [Tooltip("Ajuste vertical em pé. NaN = automático (pé do modelo no chão).")]
        public float standLift = float.NaN;
        public float seatedLift = 0f;

        struct AimBone { public Transform t; public Vector3 dir, rf; }

        class Limb
        {
            public AimBone upper, lower, hand;
            public Transform foot;
            public float l1, l2;
            public Quaternion footBindRel = Quaternion.identity;
        }

        class Finger { public Transform t; public Quaternion rest; public Vector3 axis; public float w; public int grp, joint; public Vector3 spreadAxis, liftAxis, abdAxis; }

        Transform root, hips, neck, head;
        AimBone headAim, neckAim;
        bool hasNeckAim;
        Transform[] clav = new Transform[2]; Quaternion[] clavRest = new Quaternion[2];
        Transform[] spine; Quaternion[] spineRest; Quaternion neckRest = Quaternion.identity;
        Quaternion hipsBindRel;
        Vector3 hipsOffsetLocal; float autoLift;
        readonly Limb[] arms = new Limb[2];
        readonly Limb[] legs = new Limb[2];
        readonly List<Finger>[] fingers = { new List<Finger>(), new List<Finger>() };
        bool ready;

        static Transform Bone(Animator a, HumanBodyBones b) { return a.GetBoneTransform(b); }

        static AimBone Mk(Transform bone, Transform child, Vector3 refWorld)
        {
            return MkDir(bone, (child.position - bone.position).normalized, refWorld);
        }

        static AimBone MkDir(Transform bone, Vector3 dirWorld, Vector3 refWorld)
        {
            var ab = new AimBone { t = bone };
            ab.dir = bone.InverseTransformDirection(dirWorld.normalized);
            ab.rf = bone.InverseTransformDirection(refWorld.normalized);
            return ab;
        }

        // vetor "costas da mão" do modelo, deduzido da geometria dos dedos (mesma convenção do guia)
        static Vector3 BackOfHand(Transform hand, Transform mid, Transform index, Transform little, int side)
        {
            Vector3 f = (mid.position - hand.position).normalized;
            Vector3 t = Vector3.ProjectOnPlane(index.position - little.position, f).normalized;
            Vector3 x = side == 0 ? t : -t;
            return Vector3.Cross(f, x).normalized;
        }

        void Init()
        {
            ready = false;
            if (driver == null) driver = GetComponent<StylizedHumanoid>();
            if (modelAnimator == null) modelAnimator = GetComponentInChildren<Animator>();
            var a = modelAnimator;
            if (driver == null || driver.hips == null || a == null || a.avatar == null || !a.avatar.isHuman)
            {
                Debug.LogWarning("RealisticHumanoidRig: falta o guia ou o Animator Humanoid em " + name, this);
                enabled = false; return;
            }
            root = driver.transform;

            var upL = Bone(a, HumanBodyBones.LeftUpperLeg); var loL = Bone(a, HumanBodyBones.LeftLowerLeg); var ftL = Bone(a, HumanBodyBones.LeftFoot);
            var upR = Bone(a, HumanBodyBones.RightUpperLeg); var loR = Bone(a, HumanBodyBones.RightLowerLeg); var ftR = Bone(a, HumanBodyBones.RightFoot);
            hips = Bone(a, HumanBodyBones.Hips); head = Bone(a, HumanBodyBones.Head); neck = Bone(a, HumanBodyBones.Neck);
            if (upL == null || loL == null || ftL == null || upR == null || loR == null || ftR == null || hips == null || head == null)
            {
                Debug.LogWarning("RealisticHumanoidRig: ossos obrigatórios ausentes em " + name, this);
                enabled = false; return;
            }

            if (autoScale)
            {
                float leg = Vector3.Distance(upL.position, loL.position) + Vector3.Distance(loL.position, ftL.position);
                float want = driver.thighLen + driver.shinLen;
                if (leg > 0.1f) a.transform.localScale = a.transform.localScale * (want / leg);
            }

            Quaternion rootInv = Quaternion.Inverse(root.rotation);
            hipsBindRel = rootInv * hips.rotation;

            // Mede os eixos reais da cabeça e pescoço no bind pose ereto: rosto olha para root.forward, topo para Vector3.up
            headAim = MkDir(head, root.forward, Vector3.up);
            if (neck != null)
            {
                neckRest = neck.localRotation;
                Vector3 nDir = (head.position - neck.position);
                if (nDir.sqrMagnitude > 1e-5f)
                {
                    neckAim = MkDir(neck, nDir.normalized, root.forward);
                    hasNeckAim = true;
                }
            }

            var sp = new List<Transform>();
            foreach (var hb in new[] { HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest })
            { var t = Bone(a, hb); if (t != null) sp.Add(t); }
            spine = sp.ToArray();
            spineRest = new Quaternion[spine.Length];
            for (int i = 0; i < spine.Length; i++) spineRest[i] = spine[i].localRotation;

            clav[0] = Bone(a, HumanBodyBones.LeftShoulder); clav[1] = Bone(a, HumanBodyBones.RightShoulder);
            for (int ci = 0; ci < 2; ci++) if (clav[ci] != null) clavRest[ci] = clav[ci].localRotation;

            Vector3 midThigh = (upL.position + upR.position) * 0.5f;
            hipsOffsetLocal = root.InverseTransformVector(hips.position - midThigh);
            autoLift = ((ftL.position + ftR.position) * 0.5f - root.position).y - 0.07f;

            Vector3 back = -root.forward, fwd = root.forward;
            for (int s = 0; s < 2; s++)
            {
                bool left = s == 0;
                var leg = new Limb();
                var u = left ? upL : upR; var l = left ? loL : loR; var f = left ? ftL : ftR;
                leg.upper = Mk(u, l, fwd); leg.lower = Mk(l, f, fwd);
                leg.l1 = Vector3.Distance(u.position, l.position); leg.l2 = Vector3.Distance(l.position, f.position);
                leg.foot = f; leg.footBindRel = rootInv * f.rotation;
                legs[s] = leg;

                var au = Bone(a, left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
                var al = Bone(a, left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
                var ah = Bone(a, left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                var mid = Bone(a, left ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
                var idx = Bone(a, left ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal);
                var lit = Bone(a, left ? HumanBodyBones.LeftLittleProximal : HumanBodyBones.RightLittleProximal);
                if (au == null || al == null || ah == null || mid == null || idx == null || lit == null)
                {
                    Debug.LogWarning("RealisticHumanoidRig: braço/mão incompletos em " + name, this);
                    enabled = false; return;
                }
                var arm = new Limb();
                Vector3 backHand = BackOfHand(ah, mid, idx, lit, s);
                Vector3 littleSide = Vector3.ProjectOnPlane(lit.position - idx.position, backHand).normalized;
                arm.upper = Mk(au, al, back); arm.lower = Mk(al, ah, back); arm.hand = Mk(ah, mid, backHand);
                arm.l1 = Vector3.Distance(au.position, al.position); arm.l2 = Vector3.Distance(al.position, ah.position);
                arms[s] = arm;

                // 4 dedos principais (Index, Middle, Ring, Little): flexão fecha em direção à palma (-backHand)
                fingers[s].Clear();
                HumanBodyBones baseBone = left ? HumanBodyBones.LeftThumbProximal : HumanBodyBones.RightThumbProximal;
                float[] weights = { 56f, 76f, 44f };
                for (int fi = 0; fi < 4; fi++)
                {
                    for (int j = 0; j < 3; j++)
                    {
                        var bt = Bone(a, (HumanBodyBones)((int)baseBone + 3 * (1 + fi) + j));
                        if (bt == null) continue;
                        Transform other = j < 2 ? Bone(a, (HumanBodyBones)((int)baseBone + 3 * (1 + fi) + j + 1)) : null;
                        Vector3 fd;
                        if (other != null) fd = other.position - bt.position;
                        else
                        {
                            var prev = Bone(a, (HumanBodyBones)((int)baseBone + 3 * (1 + fi) + j - 1));
                            fd = prev != null ? bt.position - prev.position : (mid.position - ah.position);
                        }
                        if (fd.sqrMagnitude < 1e-6f) continue;
                        fd.Normalize();
                        Vector3 axis = Vector3.Cross(backHand, fd).normalized;
                        if (axis.sqrMagnitude < 1e-6f) continue;
                        // garante que rotação positiva dobra em direção à palma (-backHand)
                        if (Vector3.Dot(Quaternion.AngleAxis(25f, axis) * fd, backHand) > 0f) axis = -axis;
                        Vector3 spW = backHand;
                        if (Vector3.Dot(Quaternion.AngleAxis(25f, spW) * fd, littleSide) < Vector3.Dot(fd, littleSide)) spW = -spW;
                        fingers[s].Add(new Finger { t = bt, rest = bt.localRotation, axis = bt.InverseTransformDirection(axis), w = weights[j], grp = fi + 1, joint = j, spreadAxis = bt.InverseTransformDirection(spW) });
                    }
                }

                // Polegar: dobra suavemente em direção à palma e ao centro dos dedos
                Vector3 palmCenter = (mid.position + lit.position) * 0.5f - backHand * 0.04f;
                float[] thumbW = { 30f, 38f, 26f };
                for (int j = 0; j < 3; j++)
                {
                    var bt = Bone(a, (HumanBodyBones)((int)baseBone + j));
                    if (bt == null) continue;
                    Transform other = j < 2 ? Bone(a, (HumanBodyBones)((int)baseBone + j + 1)) : null;
                    Vector3 fd = other != null ? other.position - bt.position : (bt.position - ah.position);
                    if (fd.sqrMagnitude < 1e-6f) continue;
                    fd.Normalize();
                    Vector3 toPalm = (palmCenter - bt.position).normalized;
                    Vector3 axis = Vector3.Cross(fd, toPalm).normalized;
                    if (axis.sqrMagnitude < 1e-6f) continue;
                    if (Vector3.Dot(Quaternion.AngleAxis(25f, axis) * fd, toPalm) < 0f) axis = -axis;
                    Vector3 liftW = Vector3.Cross(fd, backHand).normalized;
                    if (liftW.sqrMagnitude < 1e-6f) liftW = Vector3.Cross(fd, Vector3.up).normalized;
                    if (Vector3.Dot(Quaternion.AngleAxis(25f, liftW) * fd, backHand) < Vector3.Dot(fd, backHand)) liftW = -liftW;
                    Vector3 awayDir = Vector3.ProjectOnPlane(bt.position - idx.position, backHand).normalized;
                    Vector3 abdW = backHand;
                    if (Vector3.Dot(Quaternion.AngleAxis(25f, abdW) * fd, awayDir) < Vector3.Dot(fd, awayDir)) abdW = -abdW;
                    fingers[s].Add(new Finger { t = bt, rest = bt.localRotation, axis = bt.InverseTransformDirection(axis), w = thumbW[j], grp = 0, joint = j, liftAxis = bt.InverseTransformDirection(liftW), abdAxis = bt.InverseTransformDirection(abdW) });
                }
            }

            a.enabled = false;
            ready = true;
        }

        void LateUpdate()
        {
            if (!ready) { Init(); if (!ready) return; }
            var d = driver;
            if (d == null || d.hips == null) return;

            float lift = d.seated ? seatedLift : (float.IsNaN(standLift) ? autoLift : standLift);
            Vector3 liftV = Vector3.up * lift;

            // ---- quadril e coluna ----
            hips.position = d.hips.position + root.TransformVector(hipsOffsetLocal) + liftV;
            Quaternion hipsWorld = d.hips.rotation * hipsBindRel;
            hips.rotation = hipsWorld;

            Quaternion waistDelta = d.waist.rotation * Quaternion.Inverse(d.hips.rotation);
            if (spine.Length == 1)
            {
                // modelo com 1 osso de coluna (Beard_man): divide inclinação suave entre quadril (18%) e coluna (82%)
                hips.rotation = Quaternion.Slerp(Quaternion.identity, waistDelta, 0.18f) * hipsWorld;
                spine[0].localRotation = spineRest[0];
                spine[0].rotation = Quaternion.Slerp(Quaternion.identity, waistDelta, 0.82f) * spine[0].rotation;
            }
            else if (spine.Length > 1)
            {
                float k = 1f / spine.Length;
                Quaternion part = Quaternion.Slerp(Quaternion.identity, waistDelta, k);
                for (int i = 0; i < spine.Length; i++)
                {
                    spine[i].localRotation = spineRest[i];
                    spine[i].rotation = part * spine[i].rotation;
                }
            }

            // ---- ombros ----
            for (int ci = 0; ci < 2; ci++)
            {
                if (clav[ci] == null) continue;
                clav[ci].localRotation = clavRest[ci];
                float sw = d.ArmSwing(ci) * 0.14f;
                clav[ci].rotation = Quaternion.AngleAxis(ci == 0 ? sw : -sw, Vector3.up) * clav[ci].rotation;
            }

            // ---- pescoço e cabeça (sem nunca torcer) ----
            if (neck != null)
            {
                neck.localRotation = neckRest;
                if (hasNeckAim)
                {
                    Vector3 torsoUp = d.waist.up;
                    Vector3 neckWantDir = Vector3.Slerp(torsoUp, Vector3.up, neckFollow).normalized;
                    Vector3 neckWantFwd = Vector3.Slerp(d.waist.forward, d.head.forward, neckFollow).normalized;
                    Aim(neckAim, neckWantDir, neckWantFwd);
                }
            }
            Aim(headAim, d.head.forward, d.head.up);

            // ---- pernas ----
            for (int s = 0; s < 2; s++)
            {
                var leg = legs[s];
                Transform dt = s == 0 ? d.thighL : d.thighR, ds = s == 0 ? d.shinL : d.shinR, df = s == 0 ? d.footL : d.footR;
                Vector3 pole = PoleOf(dt.position, ds.position, df.position, root.forward);
                Solve(leg, df.position + liftV, pole);
                leg.foot.rotation = df.rotation * leg.footBindRel;
            }

            // ---- braços e mãos ----
            for (int s = 0; s < 2; s++)
            {
                var arm = arms[s];
                Transform du = s == 0 ? d.upperArmL : d.upperArmR, dfa = s == 0 ? d.foreArmL : d.foreArmR, dh = s == 0 ? d.handL : d.handR;
                Vector3 fallback = (s == 0 ? -root.right : root.right) * 0.35f - root.forward * 0.6f - Vector3.up * 0.15f;
                Vector3 pole = PoleOf(du.position, dfa.position, dh.position, fallback);
                Solve(arm, dh.position, pole);
                float roll = s == 0 ? handRollL : handRollR;
                Aim(arm.hand, dh.forward, Quaternion.AngleAxis(roll, dh.forward) * dh.up);
                Curl(s);
            }
        }

        static Vector3 PoleOf(Vector3 s, Vector3 e, Vector3 h, Vector3 fallback)
        {
            Vector3 line = h - s;
            Vector3 p = Vector3.zero;
            if (line.sqrMagnitude > 1e-6f) p = Vector3.ProjectOnPlane(e - s, line.normalized);
            if (p.sqrMagnitude < 1e-5f) p = fallback;
            return p.normalized;
        }

        void Solve(Limb L, Vector3 target, Vector3 pole)
        {
            Vector3 S = L.upper.t.position;
            Vector3 to = target - S;
            float dist = to.magnitude;
            Vector3 dir = dist > 1e-5f ? to / dist : Vector3.down;
            dist = Mathf.Clamp(dist, Mathf.Abs(L.l1 - L.l2) + 0.02f, (L.l1 + L.l2) * 0.999f);
            float cosA = Mathf.Clamp((L.l1 * L.l1 + dist * dist - L.l2 * L.l2) / (2f * L.l1 * dist), -1f, 1f);
            float sinA = Mathf.Sqrt(1f - cosA * cosA);
            Vector3 perp = Vector3.ProjectOnPlane(pole, dir);
            if (perp.sqrMagnitude < 1e-6f) perp = Vector3.ProjectOnPlane(root.forward, dir);
            perp.Normalize();
            Vector3 E = S + dir * (L.l1 * cosA) + perp * (L.l1 * sinA);
            Vector3 H = S + dir * dist;
            Aim(L.upper, (E - S).normalized, perp);
            Aim(L.lower, (H - L.lower.t.position).normalized, perp);
        }

static void Aim(AimBone b, Vector3 dir, Vector3 up)
        {
            Transform t = b.t;
            if (t == null) return;   // osso ausente: nunca deixa uma exceção abortar o resto da pose (pernas, braços)
            Vector3 cur = t.TransformDirection(b.dir);
            t.rotation = Quaternion.FromToRotation(cur, dir) * t.rotation;
            Vector3 r = Vector3.ProjectOnPlane(t.TransformDirection(b.rf), dir);
            Vector3 u = Vector3.ProjectOnPlane(up, dir);
            if (r.sqrMagnitude > 1e-6f && u.sqrMagnitude > 1e-6f)
                t.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(r, u, dir), dir) * t.rotation;
        }

void Curl(int s)
        {
            var list = fingers[s];
            var fp = driver.GetFingerPose(s);
            float w = fp != null ? driver.GetFingerPoseWeight(s) : 0f;
            float baseCurl = Mathf.Clamp(driver.GetHandCurl(s), -0.1f, 1.25f);
            bool custom = fp != null && w > 0.001f;
            for (int i = 0; i < list.Count; i++)
            {
                var f = list[i];
                float c = baseCurl;
                Quaternion q = f.rest;
                if (custom)
                {
                    c = Mathf.Lerp(baseCurl, fp.curl[f.grp], w);
                    if (f.grp == 0)
                    {
                        if (f.joint == 0)
                            q = q * Quaternion.AngleAxis(fp.thumbAbduct * w, f.abdAxis) * Quaternion.AngleAxis(fp.thumbLift * w, f.liftAxis);
                    }
                    else if (f.joint == 0)
                        q = q * Quaternion.AngleAxis(fp.spread[f.grp] * w, f.spreadAxis);
                }
                f.t.localRotation = q * Quaternion.AngleAxis(f.w * c * fingerCurlScale, f.axis);
            }
        }
    }
}
