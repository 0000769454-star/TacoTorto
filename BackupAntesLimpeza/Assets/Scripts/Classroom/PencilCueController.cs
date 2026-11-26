using UnityEngine;

namespace TacoTorto.Classroom
{
    /// <summary>
    /// Controla o taco de sinuca no formato de um lápis escolar 3D.
    /// Gerencia mira em 360°, medidor de força (puxar o lápis para trás), linha de trajetória projetada e disparo.
    /// </summary>
    public class PencilCueController : MonoBehaviour
    {
        [Header("Alvo")]
        public PaperBall cueBall;

        [Header("Parâmetros do Lápis")]
        public Transform pencilModel;          // Objeto visual do lápis
        public float baseDistance = 0.08f;     // Distância de repouso da bolinha
        public float maxPullDistance = 0.35f;  // Recuo máximo ao carregar força
        public float maxShotForce = 1.8f;      // Força máxima aplicada na bolinha de papel

        [Header("Guia de Mira")]
        public LineRenderer aimLine;
        public float aimLineLength = 2.0f;

        [Header("Controles")]
        public float mouseSensitivity = 3.0f;

        float currentAngle = 0f;
        float currentPower = 0f; // 0 a 1
        bool isCharging = false;
        bool isShootingAnimation = false;

        void Awake()
        {
            if (aimLine == null)
            {
                aimLine = gameObject.AddComponent<LineRenderer>();
                aimLine.startWidth = 0.008f;
                aimLine.endWidth = 0.002f;
                aimLine.positionCount = 2;
                aimLine.material = new Material(Shader.Find("Sprites/Default"));
                aimLine.startColor = new Color(1f, 0.9f, 0.3f, 0.85f);
                aimLine.endColor = new Color(1f, 0.4f, 0.1f, 0.15f);
            }
        }

        void Update()
        {
            if (ClassroomGameManager.Instance == null ||
                (ClassroomGameManager.Instance.CurrentState != GameState.Aiming &&
                 ClassroomGameManager.Instance.CurrentState != GameState.ChargingPower))
            {
                if (aimLine != null) aimLine.enabled = false;
                return;
            }

            if (cueBall == null || cueBall.isPocketed) return;

            HandleAiming();
            HandlePowerAndShot();
            UpdateAimLine();
            UpdatePencilTransform();
        }

        void HandleAiming()
        {
            if (isCharging || isShootingAnimation) return;

            // Rotação pelo mouse (horizontal) ou teclas A/D / Setas
            float mouseX = Input.GetAxis("Mouse X");
            float keyH = Input.GetAxis("Horizontal");

            float delta = (mouseX * mouseSensitivity) + (keyH * 90f * Time.deltaTime);
            currentAngle += delta;
        }

        void HandlePowerAndShot()
        {
            if (isShootingAnimation) return;

            // Carregamento via Botão Esquerdo do Mouse ou Barra de Espaço
            if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space))
            {
                isCharging = true;
                currentPower = 0f;
                ClassroomGameManager.Instance.SetState(GameState.ChargingPower);
            }

            if (isCharging)
            {
                // Carrega de forma oscilante (ping-pong) suave
                currentPower += Time.deltaTime * 0.95f;
                if (currentPower > 1f) currentPower = 1f;

                // Atualiza UI de força
                ClassroomGameManager.Instance.classroomUI?.SetPower(currentPower);

                if (Input.GetMouseButtonUp(0) || Input.GetKeyUp(KeyCode.Space))
                {
                    FireShot();
                }
            }
        }

        void FireShot()
        {
            isCharging = false;
            isShootingAnimation = true;
            ClassroomGameManager.Instance.SetState(GameState.Shooting);

            StartCoroutine(AnimatePencilStrike(currentPower));
        }

        System.Collections.IEnumerator AnimatePencilStrike(float power)
        {
            // Avanço rápido do lápis até encostar na bolinha branca
            Vector3 cuePos = cueBall.transform.position;
            Vector3 aimDir = Quaternion.Euler(0, currentAngle, 0) * Vector3.forward;

            float strikeDuration = 0.06f;
            float elapsed = 0f;

            Vector3 startPencilPos = pencilModel.localPosition;
            Vector3 hitPencilPos = -Vector3.forward * baseDistance;

            while (elapsed < strikeDuration)
            {
                elapsed += Time.deltaTime;
                pencilModel.localPosition = Vector3.Lerp(startPencilPos, hitPencilPos, elapsed / strikeDuration);
                yield return null;
            }

            // Impacto físico
            ClassroomAudioManager.Instance?.PlayPencilHit(0.5f + power * 0.5f);

            Vector3 impulse = aimDir * (Mathf.Max(0.2f, power) * maxShotForce);
            cueBall.Rigidbody.AddForce(impulse, ForceMode.Impulse);

            if (aimLine != null) aimLine.enabled = false;
            ClassroomGameManager.Instance.classroomUI?.SetPower(0f);
            ClassroomGameManager.Instance.OnShotFired();

            // Recuo do lápis pós-impacto
            yield return new WaitForSeconds(0.12f);

            isShootingAnimation = false;
            currentPower = 0f;
        }

        void UpdateAimLine()
        {
            if (aimLine == null) return;
            aimLine.enabled = true;

            Vector3 origin = cueBall.transform.position;
            Vector3 dir = Quaternion.Euler(0, currentAngle, 0) * Vector3.forward;

            aimLine.SetPosition(0, origin + Vector3.up * 0.005f);

            // Raycast contra bolinhas ou tabelas
            Ray ray = new Ray(origin, dir);
            if (Physics.SphereCast(ray, cueBall.radius, out RaycastHit hit, aimLineLength))
            {
                aimLine.SetPosition(1, hit.point + Vector3.up * 0.005f);
            }
            else
            {
                aimLine.SetPosition(1, origin + dir * aimLineLength + Vector3.up * 0.005f);
            }
        }

        void UpdatePencilTransform()
        {
            // Centraliza o pivô do controlador na bolinha branca
            transform.position = cueBall.transform.position;
            transform.rotation = Quaternion.Euler(0, currentAngle, 0);

            if (!isShootingAnimation && pencilModel != null)
            {
                // Puxa o lápis para trás conforme a força carregada
                float pull = baseDistance + (currentPower * maxPullDistance);
                pencilModel.localPosition = new Vector3(0, 0.015f, -pull);
                // Leve inclinação natural de segurar o lápis
                pencilModel.localRotation = Quaternion.Euler(9f, 0, 0);
            }
        }
    }
}
