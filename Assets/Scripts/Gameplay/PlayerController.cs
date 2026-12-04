using UnityEngine;
using UnityEngine.InputSystem;

namespace TacoTorto.Gameplay
{
    /// <summary>
    /// Controle do jogador humano. Livre: WASD anda, Shift corre, mouse gira a câmera, E (perto da mesa) entra em mira.
    /// Em mira: mouse (ou A/D) gira a mira, segurar ESPAÇO/botão esquerdo carrega a força (vai e volta), soltar dá a tacada;
    /// E ou botão direito cancela.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        public float walkSpeed = 2.7f, runSpeed = 4.9f;
        public float LastInputTime { get; private set; }

        float chargePhase;
        bool charging;
        float vy;

        public void TouchInput() { LastInputTime = Time.time; }

        public bool CanAim
        {
            get
            {
                var m = MatchController.Instance;
                if (m == null || m.paused || !m.IsHumanTurn || m.phase != MatchPhase.Free) return false;
                var b = m.board;
                if (b.cueBall == null || b.cueBall.Pocketed || b.AnyMoving()) return false;
                Vector3 d = b.cueBall.transform.position - m.ControlledActor.transform.position;
                d.y = 0f;
                return d.magnitude < 3.4f;
            }
        }

        void Update()
        {
            var m = MatchController.Instance;
            if (m == null || m.paused || m.phase == MatchPhase.GameOver) return;
            var kb = Keyboard.current;
            var ms = Mouse.current;
            if (kb == null) return;

            var actor = m.ControlledActor;
            if (actor == null) return;

            if (m.phase == MatchPhase.Aiming && m.IsHumanTurn)
            {
                AimUpdate(m, actor, kb, ms);
                return;
            }

            // Antes da partida: anda até a mesa do professor e aperta E para pegar o lápis
            if (m.phase == MatchPhase.Pickup)
            {
                if (m.station != null && m.station.Taking(actor.Index)) return;
                Walk(m, actor, kb);
                if (kb.eKey.wasPressedThisFrame) m.TryPickPencil(actor.Index);
                return;
            }

            // Livre: pode andar também enquanto a bolinha rola ou o rival joga
            Walk(m, actor, kb);
            if (kb.eKey.wasPressedThisFrame && CanAim) BeginAim(m, actor);
        }

        void Walk(MatchController m, CartoonActor actor, Keyboard kb)
        {
            float h = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
            float v = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
            float dt = Time.deltaTime;

            vy = actor.Controller.isGrounded ? -1f : vy - 18f * dt;
            Vector3 move = Vector3.zero;
            if (h != 0f || v != 0f)
            {
                LastInputTime = Time.time;
                float yaw = (m.rig != null && m.rig.mode == GameCameraRig.Mode.Third) ? m.rig.Yaw : 0f;
                Quaternion q = Quaternion.Euler(0f, yaw, 0f);
                Vector3 dir = (q * Vector3.forward * v + q * Vector3.right * h).normalized;
                float sp = kb.leftShiftKey.isPressed ? runSpeed : walkSpeed;
                move = dir * sp;
                actor.FaceDir(dir, 16f);
            }
            actor.Controller.Move((move + Vector3.up * vy) * dt);
        }

        void BeginAim(MatchController m, CartoonActor actor)
        {
            var b = m.board;
            Vector3 cuePos = b.cueBall.transform.position;
            Vector3 dir = Vector3.right;
            float best = float.MaxValue;
            foreach (var ball in b.gameBalls)
            {
                if (ball == null || ball.Pocketed) continue;
                Vector3 d = ball.transform.position - cuePos; d.y = 0f;
                if (d.magnitude < best) { best = d.magnitude; dir = d; }
            }
            m.EnterAim();
            if (m.rig != null) m.rig.SetMode(GameCameraRig.Mode.Top);   // E para tacar: a câmera superior entra sozinha
            m.cue.Show(b.cueBall, dir);
            actor.SetCueStance(true);
            chargePhase = 0f;
            charging = false;
            LastInputTime = Time.time;
        }

        void AimUpdate(MatchController m, CartoonActor actor, Keyboard kb, Mouse ms)
        {
            var cue = m.cue;
            var b = m.board;
            float dt = Time.deltaTime;
            if (!cue.Visible) return;

            // posiciona o jogador atrás da bolinha, na linha da mira
            Vector3 stand = CartoonActor.CueStand(b.StandSpot(b.cueBall.transform.position, cue.AimDir, 0.40f), cue.AimDir);
            actor.StepToward(stand, 5f, dt);
            actor.FaceDir(cue.AimDir, 12f);

            if (cue.Striking) return;

            float dx = ms != null ? ms.delta.ReadValue().x : 0f;
            float fine = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
            if (dx != 0f || fine != 0f) LastInputTime = Time.time;
            cue.Rotate(dx * 0.07f + fine * 30f * dt);

            bool down = kb.spaceKey.isPressed || (ms != null && ms.leftButton.isPressed);
            bool released = kb.spaceKey.wasReleasedThisFrame || (ms != null && ms.leftButton.wasReleasedThisFrame);
            if (down)
            {
                charging = true;
                chargePhase += dt / 1.15f;
                cue.SetPower(Mathf.PingPong(chargePhase, 1f));
                LastInputTime = Time.time;
            }
            else if (released && charging)
            {
                charging = false;
                chargePhase = 0f;
                if (cue.Power > 0.05f) cue.Strike(); else cue.SetPower(0f);
            }

            if (kb.eKey.wasPressedThisFrame || (ms != null && ms.rightButton.wasPressedThisFrame))
            {
                charging = false;
                chargePhase = 0f;
                m.CancelAim();
                if (m.rig != null) m.rig.SetMode(GameCameraRig.Mode.Third);   // cancelou a mira: volta para a 3ª pessoa
            }
        }
    }
}
