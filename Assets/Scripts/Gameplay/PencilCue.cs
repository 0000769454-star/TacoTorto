using System;
using System.Collections;
using UnityEngine;

namespace TacoTorto.Gameplay
{
    /// <summary>
    /// O lápis que faz o papel de taco. A ponta de grafite fica na origem do objeto 'pencil'
    /// e o corpo se estende para -Z. Cuida da pose, da carga de força, da animação da tacada,
    /// do impulso na bolinha branca e da linha de mira.
    /// </summary>
    public class PencilCue : MonoBehaviour
    {
        public Transform pencil;
        public Transform ghost;
        public LineRenderer aimLine;
        public float length = 1.25f;
        public float tiltDeg = 9f;
        public LayerMask aimMask = (1 << BoardTable.LayerBall) | (1 << BoardTable.LayerTable);

        public PaperBall Target { get; private set; }
        public Vector3 AimDir { get; private set; } = Vector3.right;
        public float Power { get; private set; }
        public bool Visible { get; private set; }
        public bool Striking { get; private set; }

        public event Action<float> Struck;

        const float Gap = 0.04f;
        float pull;

        public static float PowerToSpeed(float p) => 0.6f + 4.8f * Mathf.Pow(Mathf.Clamp01(p), 1.25f);
        public static float SpeedToPower(float s) => Mathf.Clamp01(Mathf.Pow(Mathf.Max(0f, s - 0.6f) / 4.8f, 1f / 1.25f));

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0;
            return v.sqrMagnitude < 1e-6f ? Vector3.right : v.normalized;
        }

void Awake() { CacheParts(); SetVisuals(false); }

Transform body, ferrule, eraser;
        Vector3 bodyPos, bodyScale, ferrulePos, eraserPos;
        float bodyLength = 1f;
        const float ModelLength = 1.115f;

        void CacheParts()
        {
            if (pencil == null) return;
            body = pencil.Find("Corpo");
            ferrule = pencil.Find("Metal");
            eraser = pencil.Find("Borracha");
            if (body != null) { bodyPos = body.localPosition; bodyScale = body.localScale; bodyLength = Mathf.Max(0.1f, bodyScale.y * 2f); }
            if (ferrule != null) ferrulePos = ferrule.localPosition;
            if (eraser != null) eraserPos = eraser.localPosition;
        }

        /// <summary>Alonga o corpo do lápis (a ponta não se move) até ele chegar na mão de quem está tacando.</summary>
        public void SetReachLength(float wanted)
        {
            float extra = Mathf.Max(0f, wanted - ModelLength);
            Vector3 shift = Vector3.back * extra;
            if (body != null)
            {
                body.localPosition = bodyPos + shift * 0.5f;
                body.localScale = new Vector3(bodyScale.x, bodyScale.y * (1f + extra / bodyLength), bodyScale.z);
            }
            if (ferrule != null) ferrule.localPosition = ferrulePos + shift;
            if (eraser != null) eraser.localPosition = eraserPos + shift;
        }

        /// <summary>Pinta o taco com a cor do lápis de quem está jogando.</summary>
        public void SetPaint(Color c)
        {
            if (body == null) return;
            body.GetComponent<Renderer>().sharedMaterial = ToonKit.RuntimeMaterial(c);
        }


        public void Show(PaperBall cue, Vector3 dir)
        {
            Target = cue;
            AimDir = Flat(dir);
            Power = 0f;
            pull = 0f;
            Striking = false;
            Visible = true;
            SetVisuals(true);
            ApplyPose();
        }

        public void Hide()
        {
            StopAllCoroutines();
            Striking = false;
            Visible = false;
            SetVisuals(false);
        }

        void SetVisuals(bool on)
        {
            if (pencil != null) pencil.gameObject.SetActive(on);
            if (aimLine != null) aimLine.gameObject.SetActive(on);
            if (ghost != null) ghost.gameObject.SetActive(on);
        }

        public void SetAim(Vector3 dir) { AimDir = Flat(dir); }
        public void Rotate(float degrees) { AimDir = Quaternion.AngleAxis(degrees, Vector3.up) * AimDir; }

        public void SetPower(float p)
        {
            Power = Mathf.Clamp01(p);
            if (!Striking) pull = Mathf.Lerp(0f, 0.38f, Power);
        }

        public void Strike()
        {
            if (Striking || !Visible || Target == null) return;
            StartCoroutine(StrikeRoutine(PowerToSpeed(Power)));
        }

        IEnumerator StrikeRoutine(float speed)
        {
            Striking = true;
            if (aimLine != null) aimLine.gameObject.SetActive(false);
            if (ghost != null) ghost.gameObject.SetActive(false);

            float p0 = pull;
            float dur = Mathf.Lerp(0.16f, 0.08f, Power);
            for (float t = 0; t < 1f; t += Time.deltaTime / dur)
            {
                pull = Mathf.Lerp(p0, -Gap, t * t);
                ApplyPose();
                yield return null;
            }
            pull = -Gap;
            ApplyPose();

            // Tacada como impulso real aplicado a 0,4R acima do centro da bolinha: a bolinha sai já rolando (v = ωR),
            // sem efeito de recuo, e a velocidade inicial é proporcional à força escolhida.
            var body = Target.Body;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            Vector3 tipPoint = body.worldCenterOfMass + Vector3.up * (0.4f * PaperBall.Radius);
            body.AddForceAtPosition(AimDir * (speed * body.mass), tipPoint, ForceMode.Impulse);
            ClassroomAmbience.PencilTap(Target.transform.position, Power);
            Struck?.Invoke(speed);

            yield return new WaitForSeconds(0.3f);
            float s = pull;
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.5f)
            {
                pull = Mathf.Lerp(s, 0.45f, t);
                ApplyPose();
                yield return null;
            }
            Visible = false;
            Striking = false;
            SetVisuals(false);
        }

        void ApplyPose()
        {
            if (Target == null || pencil == null) return;
            Vector3 c = Target.transform.position;
            float tilt = tiltDeg * Mathf.Deg2Rad;
            Vector3 f = (AimDir * Mathf.Cos(tilt) + Vector3.down * Mathf.Sin(tilt)).normalized;
            Vector3 tip = c - AimDir * (PaperBall.Radius + Gap + pull);
            pencil.position = tip;
            pencil.rotation = Quaternion.LookRotation(f, Vector3.up);
        }

        void Update()
        {
            if (!Visible || Target == null) return;
            if (!Striking) { ApplyPose(); UpdateAimLine(); }
        }

        // ---------- projeção da trajetória ----------
        const float AimRange = 3f;
        const float Restitution = 0.755f;       // coeficiente medido entre bolinhas
        const float TargetLen = 0.7f, CueLen = 0.45f, BounceLen = 0.55f;
        LineRenderer projTarget, projCue, projBounce;

        LineRenderer MakeProjLine(string n, Color c)
        {
            var go = new GameObject(n);
            go.transform.SetParent(aimLine.transform, false);
            var l = go.AddComponent<LineRenderer>();
            l.sharedMaterial = aimLine.sharedMaterial;
            l.useWorldSpace = true;
            l.alignment = aimLine.alignment;
            l.textureMode = aimLine.textureMode;
            l.numCapVertices = 2;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.receiveShadows = false;
            l.startWidth = aimLine.startWidth;
            l.endWidth = aimLine.endWidth * 0.6f;
            l.startColor = c;
            l.endColor = new Color(c.r, c.g, c.b, 0f);
            l.positionCount = 0;
            return l;
        }

        void EnsureProjLines()
        {
            if (projTarget != null || aimLine == null) return;
            projTarget = MakeProjLine("ProjAlvo", new Color(1f, 0.85f, 0.3f, 1f));
            projCue = MakeProjLine("ProjBranca", new Color(1f, 1f, 1f, 0.7f));
            projBounce = MakeProjLine("ProjRebote", new Color(1f, 1f, 1f, 0.6f));
        }

        static void SetSeg(LineRenderer l, Vector3 a, Vector3 b)
        {
            l.positionCount = 2;
            l.SetPosition(0, a);
            l.SetPosition(1, b);
            l.enabled = true;
        }

        static void ClearSeg(LineRenderer l) { l.positionCount = 0; l.enabled = false; }

        void UpdateAimLine()
        {
            if (aimLine == null) return;
            EnsureProjLines();
            Vector3 o = Target.transform.position;
            Vector3 end = o + AimDir * AimRange;
            bool hit = Physics.SphereCast(o, PaperBall.Radius * 0.96f, AimDir, out RaycastHit h, AimRange, aimMask, QueryTriggerInteraction.Ignore);
            if (hit) end = o + AimDir * h.distance;
            aimLine.positionCount = 2;
            aimLine.SetPosition(0, o);
            aimLine.SetPosition(1, end);
            if (ghost != null)
            {
                ghost.gameObject.SetActive(hit);
                ghost.position = end;
            }

            ClearSeg(projTarget); ClearSeg(projCue); ClearSeg(projBounce);
            if (!hit) return;

            PaperBall other = h.collider.attachedRigidbody != null ? h.collider.attachedRigidbody.GetComponent<PaperBall>() : null;
            if (other != null && other != Target)
            {
                // choque com outra bolinha: a alvo sai pela linha dos centros; a branca desvia pela tangente
                Vector3 n = other.transform.position - end; n.y = 0f;
                if (n.sqrMagnitude < 1e-6f) return;
                n.Normalize();
                float along = Vector3.Dot(AimDir, n);                 // componente normal da velocidade (cos do ângulo)
                if (along <= 0.02f) return;
                Vector3 tangent = AimDir - n * along;                 // componente tangencial (a branca conserva)
                float kT = (1f + Restitution) * 0.5f * along;         // fração da velocidade que vai para a alvo
                Vector3 cueV = tangent + n * ((1f - Restitution) * 0.5f * along);
                Vector3 oc = other.transform.position;
                SetSeg(projTarget, oc, oc + n * (TargetLen * Mathf.Clamp01(kT)));
                if (cueV.sqrMagnitude > 0.0025f)
                    SetSeg(projCue, end, end + cueV.normalized * (CueLen * Mathf.Clamp01(cueV.magnitude)));
            }
            else
            {
                // borda do quadro: mostra o rebote (reflexão com perda leve)
                Vector3 nrm = h.normal; nrm.y = 0f;
                if (nrm.sqrMagnitude < 0.25f) return;
                nrm.Normalize();
                Vector3 r = Vector3.Reflect(AimDir, nrm);
                float len = BounceLen;
                if (Physics.SphereCast(end, PaperBall.Radius * 0.96f, r, out RaycastHit h2, BounceLen, aimMask, QueryTriggerInteraction.Ignore))
                    len = h2.distance;
                SetSeg(projBounce, end, end + r * len);
            }
        }
    }
}
