using UnityEngine;
using UnityEngine.InputSystem;

namespace Rancho
{
    /// <summary>
    /// Controle do jogador humano: na SUA vez, Tab alterna entre mirar e andar pela area.
    /// Andando: WASD move (relativo a camera), Shift corre, botao direito + mouse (ou Q/E) gira a camera.
    /// Ao voltar para a mira, o personagem caminha ate a posicao atras do taco.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerWalker : MonoBehaviour
    {
        public RanchoCharacter character;
        public GameCameraRig cameraRig;
        public CueController cue;

        [Header("Movimento")]
        public float walkSpeed = 2.6f;
        public float runSpeed = 4.4f;
        public float turnSpeed = 540f;
        public float gravity = -18f;

        [Header("Area permitida")]
        public Vector2 areaX = new Vector2(-14f, 14f);
        public Vector2 areaZ = new Vector2(-9f, 12f);

        [Header("Camera ao andar")]
        public float mouseYawSensitivity = 0.18f;
        public float keyYawSpeed = 90f;

        public bool Walking { get; private set; }

        CharacterController cc;
        float camYaw, vy;
        GUIStyle hintStyle;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
        }

        void Start()
        {
            var g = BilliardGame.Instance;
            if (g != null)
            {
                if (cue == null) cue = g.cue;
                if (cameraRig == null) cameraRig = g.cameraRig;
            }
            if (character == null) character = GetComponent<RanchoCharacter>();
        }

        bool MyTurn
        {
            get
            {
                var g = BilliardGame.Instance;
                return g != null && cue != null && g.Current == 0 && g.Phase == BilliardGame.State.Aiming
                       && cue.State == CueController.CueState.Aiming;
            }
        }

        void Update()
        {
            var kb = Keyboard.current;
            bool myTurn = MyTurn;

            if (kb != null && kb.tabKey.wasPressedThisFrame && myTurn)
            {
                if (Walking) StopWalking(); else StartWalking();
            }
            if (Walking && !myTurn) StopWalking();

            if (Walking) Move();

            // So libera mira/tacada quando o personagem chegou na posicao de tacada.
            if (cue != null)
                cue.InputEnabled = myTurn && !Walking && character != null && character.InPosition;
        }

        void StartWalking()
        {
            Walking = true;
            camYaw = transform.eulerAngles.y;
            vy = 0f;
            if (character != null) character.overrideFree = true;
            if (cameraRig != null)
            {
                cameraRig.walkYaw = camYaw;
                cameraRig.walkTarget = transform;
            }
        }

        void StopWalking()
        {
            Walking = false;
            if (character != null) character.overrideFree = false;
            if (cameraRig != null) cameraRig.walkTarget = null;
        }

        void Move()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null) return;

            // camera orbital
            float yawIn = 0f;
            if (kb.qKey.isPressed) yawIn -= keyYawSpeed * Time.deltaTime;
            if (kb.eKey.isPressed) yawIn += keyYawSpeed * Time.deltaTime;
            if (mouse != null && mouse.rightButton.isPressed) yawIn += mouse.delta.ReadValue().x * mouseYawSensitivity;
            camYaw = Mathf.Repeat(camYaw + yawIn, 360f);
            if (cameraRig != null) cameraRig.walkYaw = camYaw;

            // direcao de movimento relativa a camera
            float h = 0f, v = 0f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1f;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h -= 1f;

            Quaternion cy = Quaternion.Euler(0f, camYaw, 0f);
            Vector3 wish = cy * new Vector3(h, 0f, v);
            if (wish.sqrMagnitude > 1f) wish.Normalize();

            float speed = kb.leftShiftKey.isPressed ? runSpeed : walkSpeed;
            Vector3 motion = wish * speed * Time.deltaTime;

            if (wish.sqrMagnitude > 0.01f)
            {
                Quaternion want = Quaternion.LookRotation(wish, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, want, turnSpeed * Time.deltaTime);
            }

            if (cc.isGrounded && vy < 0f) vy = -2f;
            vy += gravity * Time.deltaTime;
            motion.y = vy * Time.deltaTime;

            // mantem dentro da area
            Vector3 p = transform.position;
            float nx = Mathf.Clamp(p.x + motion.x, areaX.x, areaX.y);
            float nz = Mathf.Clamp(p.z + motion.z, areaZ.x, areaZ.y);
            motion.x = nx - p.x;
            motion.z = nz - p.z;

            if (cc.enabled) cc.Move(motion);
        }

        void OnGUI()
        {
            var g = BilliardGame.Instance;
            if (g == null || g.Phase == BilliardGame.State.GameOver) return;
            bool myTurn = MyTurn;
            if (!myTurn) return;

            if (hintStyle == null)
                hintStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.UpperLeft, wordWrap = true };

            float s = Screen.height / 720f;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));

            string text = Walking
                ? "ANDANDO\nWASD: andar  •  Shift: correr\nBotão direito + mouse ou Q/E: girar câmera\nTab: voltar para a mira"
                : (character != null && !character.InPosition
                    ? "Indo para a mesa..."
                    : "Tab: andar pela área");

            Rect r = new Rect(14f, 14f, 340f, 90f);
            Color old = GUI.color;
            GUI.color = new Color(0.08f, 0.05f, 0.03f, 0.55f);
            GUI.DrawTexture(new Rect(r.x - 6f, r.y - 4f, 352f, Walking ? 82f : 28f), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 1f, 1f, 0.95f);
            GUI.Label(r, text, hintStyle);
            GUI.color = old;
        }
    }
}
