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

        void UpdateAimLine()
        {
            if (aimLine == null) return;
            Vector3 o = Target.transform.position;
            Vector3 end = o + AimDir * 3f;
            bool hit = Physics.SphereCast(o, PaperBall.Radius * 0.96f, AimDir, out RaycastHit h, 3f, aimMask, QueryTriggerInteraction.Ignore);
            if (hit) end = o + AimDir * h.distance;
            aimLine.positionCount = 2;
            aimLine.SetPosition(0, o);
            aimLine.SetPosition(1, end);
            if (ghost != null)
            {
                ghost.gameObject.SetActive(hit);
                ghost.position = end;
            }
        }
    }
}
