using UnityEngine;

namespace TacoTorto.Menu
{
    /// <summary>
    /// Câmera cinematográfica do menu: deriva lentamente ao redor de uma pose base
    /// e muda suavemente de pose quando o menu troca de tela.
    /// </summary>
    public class MenuCameraRig : MonoBehaviour
    {
        [System.Serializable]
        public struct Pose
        {
            public Vector3 position;
            public Vector3 lookAt;
            public float fov;
        }

        [SerializeField] Camera cam;
        [SerializeField] Pose mainPose = new Pose { position = new Vector3(-2.6f, 2.15f, -3.3f), lookAt = new Vector3(0.6f, 0.85f, 0f), fov = 38f };
        [SerializeField] Pose subPose = new Pose { position = new Vector3(-2.2f, 2.5f, -3.0f), lookAt = new Vector3(0.9f, 0.8f, 0f), fov = 36f };
        [SerializeField] float swayAmount = 0.1f;
        [SerializeField] float swaySpeed = 0.09f;
        [SerializeField] float blendSpeed = 2.2f;

        Pose target;
        Vector3 pos, look;
        float fov;

        void Awake()
        {
            if (cam == null) cam = GetComponent<Camera>();
            target = mainPose;
            pos = mainPose.position; look = mainPose.lookAt; fov = mainPose.fov;
        }

        public void SetMainPose() { target = mainPose; }
        public void SetSubPose() { target = subPose; }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            float k = 1f - Mathf.Exp(-blendSpeed * dt);
            pos = Vector3.Lerp(pos, target.position, k);
            look = Vector3.Lerp(look, target.lookAt, k);
            fov = Mathf.Lerp(fov, target.fov, k);

            float t = Time.unscaledTime * swaySpeed * Mathf.PI * 2f;
            Vector3 sway = new Vector3(Mathf.Sin(t) * 1f, Mathf.Sin(t * 1.37f + 1.2f) * 0.35f, Mathf.Cos(t * 0.83f) * 0.7f) * swayAmount;
            Vector3 lookSway = new Vector3(Mathf.Sin(t * 0.7f + 2f), Mathf.Sin(t * 1.1f) * 0.3f, 0f) * (swayAmount * 0.5f);

            transform.position = pos + sway;
            transform.rotation = Quaternion.LookRotation((look + lookSway) - transform.position, Vector3.up);
            if (cam != null) cam.fieldOfView = fov;
        }
    }
}
