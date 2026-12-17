using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rancho
{
    /// <summary>
    /// Taco de galho: mira, carga de forca, animacao da tacada e linha de mira.
    /// Serve tanto para o jogador (teclado/mouse) quanto para o Ferdinando (IA),
    /// que usa SetYaw() e Shoot().
    /// </summary>
    public class CueController : MonoBehaviour
    {
        public enum CueState { Hidden, Aiming, Striking }

        [Header("Visual")]
        public Transform cueRoot;          // pivo na PONTA do taco; o corpo se estende para -Z
        public LineRenderer aimLine;
        public LineRenderer objectLine;
        public Transform ghostMarker;

        [Header("Tacada")]
        public float maxSpeed = 5.5f;      // m/s da bola branca com forca maxima
        public float tiltDegrees = 6f;
        public float chargeSeconds = 1.1f;
        public float restGap = 0.03f;
        public float minPull = 0.04f;
        public float maxPull = 0.32f;

        [Header("Controles")]
        public float keyTurnSpeed = 60f;   // graus/s com A/D
        

        [Header("Suavizacao da mira")]
        [Tooltip("Multiplica as velocidades acima. Menor = mira mais lenta.")]
        public float aimSpeedScale = 0.4f;
        [Tooltip("Tempo segurando A/D para chegar na velocidade maxima.")]
        public float keyRampSeconds = 0.8f;
        [Tooltip("Quanto maior, mais rapido a mira acompanha o comando.")]
        public float aimResponse = 9f;

        /// <summary>Permite desligar os comandos (ex.: enquanto o jogador anda pela area).</summary>
        public bool InputEnabled = true;

        float turnHold, turnVel, mouseBuffer;
        bool armed;   // so permite carregar a forca depois que Espaco/botao esquerdo foram soltos com a mira liberada
public float mouseSensitivity = 0.12f;
        [Tooltip("Forca minima (0-1) para a tacada sair ao soltar. Evita tacada por clique acidental.")]
        public float minShotPower = 0.12f;

        [Header("Efeito")]
        [Tooltip("Quanto cada toque em Z (recuo) ou X (topo) muda o efeito.")]
        public float spinStep = 0.25f;
        /// <summary>-1 = recuo maximo, 0 = sem efeito, +1 = topo maximo. Volta a 0 a cada vez.</summary>
        public float Spin { get; private set; }
        public void SetSpin(float value) => Spin = Mathf.Clamp(value, -1f, 1f);

        public event Action ShotFired;

        public CueState State { get; private set; } = CueState.Hidden;
        public float Yaw { get; private set; }
        public float Power { get; private set; }
        public bool HumanControl { get; private set; }
        public DungBall Target { get; private set; }

        public Vector3 Dir => new Vector3(Mathf.Sin(Yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(Yaw * Mathf.Deg2Rad));

        bool charging;
        float pullBack;

        // ---------- API ----------
        public void Begin(DungBall ball, bool human, float yawDegrees)
        {
            StopAllCoroutines();
            Target = ball;
            HumanControl = human;
            Yaw = Mathf.Repeat(yawDegrees, 360f);
            Power = 0f;
            Spin = 0f;
            charging = false;
            pullBack = restGap;
            
            turnHold = turnVel = mouseBuffer = 0f; armed = false;
State = CueState.Aiming;
            if (cueRoot) cueRoot.gameObject.SetActive(true);
            Refresh();
        }

        public void Hide()
        {
            State = CueState.Hidden;
            charging = false;
            Power = 0f;
            if (cueRoot) cueRoot.gameObject.SetActive(false);
            SetLinesActive(false);
        }

        public void Cancel()
        {
            StopAllCoroutines();
            Hide();
        }

        public void SetYaw(float degrees)
        {
            Yaw = Mathf.Repeat(degrees, 360f);
        }

        public void Shoot(float power01)
        {
            if (State != CueState.Aiming || Target == null) return;
            StartCoroutine(Strike(Mathf.Clamp01(power01)));
        }

        // ---------- Loop ----------
        void Update()
        {
            if (State != CueState.Aiming || Target == null) return;

            if (HumanControl) ReadInput();

            pullBack = charging ? Mathf.Lerp(minPull, maxPull, Power) : restGap;
            Refresh();
        }

void ReadInput()
        {
            if (!InputEnabled)
            {
                charging = false;
                Power = 0f;
                turnHold = turnVel = mouseBuffer = 0f; armed = false;
                return;
            }

            var kb = Keyboard.current;
            var mouse = Mouse.current;

            float fine = (kb != null && kb.leftShiftKey.isPressed) ? 0.25f : 1f;

            float turn = 0f;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) turn -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) turn += 1f;
            }

            // Teclado: acelera aos poucos e suaviza a velocidade angular.
            turnHold = Mathf.Abs(turn) > 0.01f ? turnHold + Time.deltaTime : 0f;
            float ramp = Mathf.Lerp(0.25f, 1f, Mathf.Clamp01(turnHold / Mathf.Max(0.05f, keyRampSeconds)));
            float targetVel = turn * keyTurnSpeed * aimSpeedScale * ramp * fine;
            float k = 1f - Mathf.Exp(-aimResponse * Time.deltaTime);
            turnVel = Mathf.Lerp(turnVel, targetVel, k);
            Yaw += turnVel * Time.deltaTime;

            // Mouse: acumula o movimento e aplica de forma suavizada.
            if (mouse != null && mouse.rightButton.isPressed)
                mouseBuffer += mouse.delta.ReadValue().x * mouseSensitivity * aimSpeedScale * fine;
            float step = mouseBuffer * k;
            mouseBuffer -= step;
            Yaw += step;

            Yaw = Mathf.Repeat(Yaw, 360f);

            if (kb != null)
            {
                if (kb.zKey.wasPressedThisFrame) SetSpin(Spin - spinStep);
                if (kb.xKey.wasPressedThisFrame) SetSpin(Spin + spinStep);
            }

            bool hold = (kb != null && kb.spaceKey.isPressed) || (mouse != null && mouse.leftButton.isPressed && !HelpGuide.PointerOverUI);
            if (!hold) armed = true;
            if (hold && (charging || armed))
            {
                charging = true;
                Power = Mathf.Min(1f, Power + Time.deltaTime / Mathf.Max(0.1f, chargeSeconds));
            }
            else if (charging)
            {
                charging = false;
                if (Power >= minShotPower) Shoot(Power);
                else Power = 0f;
            }
        }

        // ---------- Tacada ----------
        IEnumerator Strike(float p)
        {
            State = CueState.Striking;
            charging = false;
            Power = p;
            SetLinesActive(false);

            float target = Mathf.Lerp(minPull, maxPull, p);
            float start = pullBack;
            float t = 0f;
            const float pullTime = 0.30f;
            while (t < pullTime)
            {
                t += Time.deltaTime;
                pullBack = Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t / pullTime));
                PlaceCue();
                yield return null;
            }

            t = 0f;
            const float strikeTime = 0.08f;
            while (t < strikeTime)
            {
                t += Time.deltaTime;
                pullBack = Mathf.Lerp(target, 0f, t / strikeTime);
                PlaceCue();
                yield return null;
            }
            pullBack = 0f;
            PlaceCue();

            // A bola sai exatamente na direcao da mira, com velocidade proporcional a forca.
            float speed = Mathf.Max(0.3f, p * maxSpeed);
            Target.Body.linearVelocity = Dir * speed;
            Target.ApplySpin(Spin, Dir, speed);
            ShotFired?.Invoke();

            yield return new WaitForSeconds(0.35f);
            Hide();
        }

        // ---------- HUD ----------
        void OnGUI()
        {
            if (State != CueState.Aiming || !HumanControl || !InputEnabled) return;
            float s = Screen.height / 720f;
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            string name = Spin > 0.001f ? "topo " + Mathf.RoundToInt(Spin * 100f) + "%" : Spin < -0.001f ? "recuo " + Mathf.RoundToInt(-Spin * 100f) + "%" : "sem efeito";
            GUI.Box(new Rect(16f, 720f - 44f, 210f, 28f), "Efeito: " + name);
            GUI.matrix = old;
        }

        // ---------- Visual ----------
        void Refresh()
        {
            PlaceCue();
            UpdateAimLine();
        }

        void PlaceCue()
        {
            if (cueRoot == null || Target == null) return;
            Vector3 dir = Dir;
            Vector3 tip = Target.Position - dir * (DungBall.Radius + 0.004f + pullBack);
            cueRoot.position = tip;
            cueRoot.rotation = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(tiltDegrees, 0f, 0f);
        }

        void SetLinesActive(bool on)
        {
            if (aimLine) aimLine.gameObject.SetActive(on);
            if (objectLine) objectLine.gameObject.SetActive(on);
            if (ghostMarker) ghostMarker.gameObject.SetActive(on);
        }

        void UpdateAimLine()
        {
            if (aimLine == null || Target == null) return;

            Vector3 origin = Target.Position;
            Vector3 dir = Dir;
            const float maxDist = 3f;

            float best = maxDist;
            RaycastHit bestHit = default;
            bool found = false;

            var hits = Physics.SphereCastAll(origin, DungBall.Radius * 0.98f, dir, maxDist, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i];
                if (h.collider.attachedRigidbody == Target.Body) continue;
                if (h.distance < best)
                {
                    best = h.distance;
                    bestHit = h;
                    found = true;
                }
            }

            Vector3 end = origin + dir * best;
            SetLinesActive(true);

            aimLine.positionCount = 2;
            aimLine.SetPosition(0, origin);
            aimLine.SetPosition(1, end);

            if (ghostMarker)
            {
                ghostMarker.position = end;
                ghostMarker.localScale = new Vector3(DungBall.Radius * 2f, 0.002f, DungBall.Radius * 2f);
            }

            bool hitBall = false;
            if (found && objectLine != null)
            {
                var hb = bestHit.collider.GetComponentInParent<DungBall>();
                if (hb != null)
                {
                    Vector3 d2 = hb.Position - end;
                    d2.y = 0f;
                    if (d2.sqrMagnitude > 1e-6f)
                    {
                        d2.Normalize();
                        objectLine.positionCount = 2;
                        objectLine.SetPosition(0, hb.Position);
                        objectLine.SetPosition(1, hb.Position + d2 * 0.4f);
                        hitBall = true;
                    }
                }
            }
            if (objectLine) objectLine.gameObject.SetActive(hitBall);
        }
    }
}
