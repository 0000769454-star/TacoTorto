using System;
using System.Collections;
using UnityEngine;

namespace TacoTorto.Gameplay
{
    /// <summary>Bolinha de papel: o "ball" do jogo. Física via Rigidbody + SphereCollider.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class PaperBall : MonoBehaviour
    {
        public const float Radius = 0.055f;
        public const float MaxSpeed = 12f;
        public const float Mass = 0.08f;          // bolinha de papel: leve e ágil
        public const float Drag = 0.17f;          // amortecimento linear/angular (iguais: a rolagem continua acoplada)
        public const float RollDecel = 0.2f;      // resistência de rolamento do quadro, em m/s² (força constante, sem overshoot)
        const float StopSpeed = 0.03f, StopSpin = 0.8f;

        /// <summary>Distância até parar partindo da velocidade v: v' = -(Drag*v + RollDecel). Usada pela IA para calibrar a força.</summary>
        public static float StopDistance(float v)
        {
            if (v <= 0f) return 0f;
            return v / Drag - (RollDecel / (Drag * Drag)) * Mathf.Log(1f + Drag * v / RollDecel);
        }

        /// <summary>Velocidade inicial necessária para a bolinha rolar 'dist' metros até parar (inverso de StopDistance).</summary>
        public static float SpeedForStopDistance(float dist)
        {
            float lo = 0f, hi = 30f;
            for (int i = 0; i < 40; i++)
            {
                float mid = 0.5f * (lo + hi);
                if (StopDistance(mid) < dist) lo = mid; else hi = mid;
            }
            return 0.5f * (lo + hi);
        }

        public bool isCue;
        public string label = "Bolinha";

        public Rigidbody Body { get; private set; }
        public bool Pocketed { get; private set; }

        SphereCollider col;
        Vector3 baseScale;
        static int nextSerial;
        int serial;

void Awake()
        {
            serial = nextSerial++;
            Body = GetComponent<Rigidbody>();
            col = GetComponent<SphereCollider>();
            baseScale = transform.localScale;
            Body.mass = Mass;
            Body.linearDamping = Drag;
            Body.angularDamping = Drag;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.maxAngularVelocity = 220f;   // rolando a 6,5 m/s a bolinha gira ~118 rad/s
            Body.maxDepenetrationVelocity = 3f;
            Body.solverIterations = 12;
            Body.solverVelocityIterations = 4;
        }

        public bool IsMoving => !Pocketed && HorizontalSqrSpeed() > 0.0016f;

        // A velocidade vertical residual do contato com a mesa não conta como movimento.
        float HorizontalSqrSpeed() { Vector3 v = Body.linearVelocity; return v.x * v.x + v.z * v.z; }

void FixedUpdate()
        {
            if (Pocketed) return;
            float dt = Time.fixedDeltaTime;
            Vector3 v = Body.linearVelocity;
            float sp = v.magnitude;
            if (sp > MaxSpeed) { v *= MaxSpeed / sp; Body.linearVelocity = v; }

            Vector3 hv = new Vector3(v.x, 0f, v.z);
            float hs = hv.magnitude;
            Vector3 w = Body.angularVelocity;

            // parada natural: quase sem velocidade e sem giro, assenta de vez (sem tremedeira)
            if (hs < StopSpeed && w.sqrMagnitude < StopSpin * StopSpin)
            {
                Body.linearVelocity = new Vector3(0f, v.y, 0f);
                Body.angularVelocity = Vector3.zero;
                return;
            }

            // resistência de rolamento: força e torque opostos ao movimento, limitados para nunca inverter a velocidade
            if (hs > 1e-4f)
            {
                float a = Mathf.Min(RollDecel, hs / dt);
                Body.AddForce(-hv / hs * a, ForceMode.Acceleration);
                Vector3 wh = new Vector3(w.x, 0f, w.z);
                float ws = wh.magnitude;
                if (ws > 1e-3f)
                    Body.AddTorque(-wh / ws * Mathf.Min(a / Radius, ws / dt), ForceMode.Acceleration);
            }
        }

        void OnCollisionEnter(Collision c)
        {
            float v = c.relativeVelocity.magnitude;
            if (v < 0.15f) return;
            // entre duas bolinhas só uma toca o som
            if (c.rigidbody != null)
            {
                var other = c.rigidbody.GetComponent<PaperBall>();
                if (other != null && other.serial < serial) return;
            }
            ClassroomAmbience.PaperHit(transform.position, Mathf.Clamp01(v / 3f));
        }

        /// <summary>Entra no tênis: encolhe até a boca do tênis e some.</summary>
        public void CaptureInto(Transform mouth)
        {
            if (Pocketed) return;
            Pocketed = true;
            StartCoroutine(CaptureRoutine(mouth));
        }

        IEnumerator CaptureRoutine(Transform mouth)
        {
            // Cai no buraco: sem puxão para a boca. Mantém só o embalo que já tinha (que morre rápido dentro do tênis),
            // cai com a gravidade, encolhe um pouco e some dentro do tênis.
            col.enabled = false;
            Body.interpolation = RigidbodyInterpolation.None;
            Vector3 hv = Body.linearVelocity; hv.y = 0f;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Body.isKinematic = true;
            Vector3 pos = transform.position;
            Vector3 center = mouth.position;
            float vy = 0f, floorY = center.y - 0.16f;
            const float Dur = 0.45f;
            for (float t = 0f; t < Dur; t += Time.deltaTime)
            {
                float dt = Time.deltaTime;
                hv *= Mathf.Exp(-22f * dt);
                vy -= 9.81f * dt;
                pos += (hv + Vector3.up * vy) * dt;
                Vector3 off = pos - center; off.y = 0f;
                if (off.magnitude > 0.06f) { off = off.normalized * 0.06f; pos.x = center.x + off.x; pos.z = center.z + off.z; }
                if (pos.y < floorY) pos.y = floorY;
                transform.position = pos;
                transform.localScale = baseScale * Mathf.Lerp(1f, 0.75f, t / Dur);
                yield return null;
            }
            gameObject.SetActive(false);
        }

        /// <summary>Saiu do mundo: some sem animação.</summary>
        public void MarkLost()
        {
            Pocketed = true;
            Body.linearVelocity = Vector3.zero;
            gameObject.SetActive(false);
        }

public void Respawn(Vector3 pos)
        {
            StopAllCoroutines();
            gameObject.SetActive(true);
            Pocketed = false;
            col.enabled = true;
            Body.isKinematic = false;
            Body.interpolation = RigidbodyInterpolation.None;
            transform.localScale = baseScale;
            Quaternion rot = UnityEngine.Random.rotation;
            transform.SetPositionAndRotation(pos, rot);
            // O Rigidbody guardava a pose antiga (boca do tênis): sem isto a bolinha era
            // devolvida para lá e engolida de novo logo após o rearme.
            Body.position = pos;
            Body.rotation = rot;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Physics.SyncTransforms();
            Body.interpolation = RigidbodyInterpolation.Interpolate;
        }
    }
}
