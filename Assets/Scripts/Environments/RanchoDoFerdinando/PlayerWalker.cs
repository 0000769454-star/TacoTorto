using UnityEngine;
using UnityEngine.InputSystem;

namespace Rancho
{
    /// <summary>Modos de jogo do jogador humano (derivados do estado real da partida).</summary>
    public enum PlayerMode
    {
        Exploration,   // caminhando pelo rancho (Tab)
        Positioning,   // indo ate a posicao de tacada
        Aiming,        // controlando direcao e forca
        Striking,      // tacada em execucao: controles bloqueados
        Result,        // bolas rolando / jogada sendo resolvida
        Return         // vez do adversario; o controle volta quando a vez recomecar
    }

    /// <summary>
    /// Controle do jogador humano: na SUA vez, Tab alterna entre mirar e andar pela area.
    /// Andando: WASD move (relativo a camera), Shift corre e o MOUSE gira a camera (cursor travado).
    /// Ao voltar para a mira, o personagem caminha ate a posicao atras do taco.
    /// Com a jukebox aberta, exploracao e mira ficam bloqueadas.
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

        [Header("Camera ao andar (mouse)")]
        [Tooltip("Graus por pixel de movimento horizontal do mouse.")]
        public float mouseYawSensitivity = 0.12f;
        [Tooltip("Graus por pixel de movimento vertical do mouse.")]
        public float mousePitchSensitivity = 0.10f;
        public bool invertY = false;
        public float minPitch = -20f;
        public float maxPitch = 60f;

        public bool Walking { get; private set; }

        /// <summary>Modo atual do jogador (para HUD, testes e outros sistemas).</summary>
        public PlayerMode Mode
        {
            get
            {
                var g = BilliardGame.Instance;
                if (g == null || cue == null) return PlayerMode.Return;
                if (Walking) return PlayerMode.Exploration;
                if (g.Current != 0 || g.Phase == BilliardGame.State.GameOver) return PlayerMode.Return;
                if (cue.State == CueController.CueState.Striking) return PlayerMode.Striking;
                if (g.Phase != BilliardGame.State.Aiming) return PlayerMode.Result;
                if (character != null && !character.InPosition) return PlayerMode.Positioning;
                return PlayerMode.Aiming;
            }
        }

        CharacterController cc;
        float camYaw, camPitch, vy;
        GUIStyle hintStyle, modeStyle;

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

        void OnDisable()
        {
            if (Walking) StopWalking();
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

        static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        void Update()
        {
            var kb = Keyboard.current;
            bool myTurn = MyTurn;
            bool locked = Jukebox.IsOpen || PauseMenu.IsOpen;

            if (!locked && kb != null && kb.tabKey.wasPressedThisFrame && myTurn)
            {
                if (Walking) StopWalking(); else StartWalking();
            }
            // Fora da minha vez (ou durante a tacada) a exploracao termina sozinha.
            if (Walking && !myTurn) StopWalking();

            if (Walking)
            {
                // Jukebox aberta = cursor livre para clicar; fechada = cursor travado para a camera.
                SetCursorLocked(!locked);
                if (!locked) Move();
            }

            // So libera mira/tacada quando o personagem chegou na posicao de tacada.
            if (cue != null)
                cue.InputEnabled = myTurn && !locked && !Walking && character != null && character.InPosition;
        }

        void StartWalking()
        {
            Walking = true;
            camYaw = transform.eulerAngles.y;
            camPitch = cameraRig != null ? Mathf.Clamp(cameraRig.walkPitch, minPitch, maxPitch) : 14f;
            vy = 0f;
            if (character != null) character.overrideFree = true;
            if (cameraRig != null)
            {
                cameraRig.walkYaw = camYaw;
                cameraRig.walkPitch = camPitch;
                cameraRig.walkTarget = transform;
            }
            SetCursorLocked(true);
        }

        void StopWalking()
        {
            Walking = false;
            if (character != null) character.overrideFree = false;
            if (cameraRig != null) cameraRig.walkTarget = null;
            SetCursorLocked(false);
        }

        void Move()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null) return;

            // camera orbital controlada pelo mouse (sem precisar de botao)
            if (mouse != null)
            {
                Vector2 d = mouse.delta.ReadValue();
                camYaw = Mathf.Repeat(camYaw + d.x * mouseYawSensitivity, 360f);
                float py = invertY ? d.y : -d.y;
                camPitch = Mathf.Clamp(camPitch + py * mousePitchSensitivity, minPitch, maxPitch);
            }
            if (cameraRig != null)
            {
                cameraRig.walkYaw = camYaw;
                cameraRig.walkPitch = camPitch;
            }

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

        static string ModeLabel(PlayerMode m)
        {
            switch (m)
            {
                case PlayerMode.Exploration: return "EXPLORAÇÃO";
                case PlayerMode.Positioning: return "POSICIONAMENTO";
                case PlayerMode.Aiming: return "MIRA";
                case PlayerMode.Striking: return "TACADA";
                case PlayerMode.Result: return "RESULTADO";
                default: return "RETORNO · vez do Ferdinando";
            }
        }

        void OnGUI()
        {
            var g = BilliardGame.Instance;
            if (g == null || g.Phase == BilliardGame.State.GameOver) return;

            if (hintStyle == null)
            {
                hintStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.UpperLeft, wordWrap = true };
                modeStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperLeft };
            }

            float s = Screen.height / 720f;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));
            Color old = GUI.color;

            // rotulo do modo (sempre visivel)
            string label = "Modo: " + ModeLabel(Mode);
            GUI.color = new Color(0.08f, 0.05f, 0.03f, 0.55f);
            GUI.DrawTexture(new Rect(8f, 8f, 300f, 24f), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.85f, 0.5f, 1f);
            GUI.Label(new Rect(14f, 10f, 290f, 22f), label, modeStyle);

            if (MyTurn && !Jukebox.IsOpen)
            {
                string text = Walking
                    ? "WASD: andar  •  Shift: correr\nMouse: girar a câmera\nTab: voltar para a mira"
                    : (character != null && !character.InPosition
                        ? "Indo para a mesa..."
                        : "Tab: andar pela área");
                int lines = Walking ? 3 : 1;
                float h = 8f + lines * 20f;
                GUI.color = new Color(0.08f, 0.05f, 0.03f, 0.55f);
                GUI.DrawTexture(new Rect(8f, 36f, 352f, h), Texture2D.whiteTexture);
                GUI.color = new Color(1f, 1f, 1f, 0.95f);
                GUI.Label(new Rect(14f, 38f, 340f, h), text, hintStyle);
            }
            GUI.color = old;
        }
    }
}
