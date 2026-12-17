using UnityEngine;

namespace Rancho
{
    /// <summary>
    /// Liga o comportamento da vaca (FarmAnimal / AnimalLife) as animacoes do modelo rigado:
    /// parada = Idle, andando = Walk (velocidade da animacao acompanha a velocidade real), pastando = Eating.
    /// </summary>
    [DisallowMultipleComponent]
    public class CowAnimatorDriver : MonoBehaviour
    {
        public Animator animator;
        [Tooltip("Velocidade (m/s) em que o clip Walk toca a 1x.")]
        public float walkSpeedRef = 0.9f;

        static readonly int WalkingId = Animator.StringToHash("Walking");
        static readonly int GrazingId = Animator.StringToHash("Grazing");
        static readonly int WalkSpeedId = Animator.StringToHash("WalkSpeed");

        FarmAnimal fa;
        AnimalLife life;
        Vector3 last;
        float smooth;

        void Awake()
        {
            fa = GetComponent<FarmAnimal>();
            life = GetComponent<AnimalLife>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            last = transform.position;
        }

        void Start()
        {
            if (animator != null)
            {
                animator.applyRootMotion = false;
                // Cada vaca comeca num ponto diferente da animacao, para nao ficarem sincronizadas.
                animator.Play(0, 0, Random.value);
            }
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || animator == null) return;

            Vector3 d = transform.position - last;
            d.y = 0f;
            last = transform.position;
            smooth = Mathf.Lerp(smooth, d.magnitude / dt, 1f - Mathf.Exp(-10f * dt));

            bool moving = smooth > 0.08f;
            bool busy = fa != null && fa.hold;
            bool grazing = life != null && life.Grazing && !moving && !busy;

            animator.SetBool(WalkingId, moving);
            animator.SetBool(GrazingId, grazing);
            animator.SetFloat(WalkSpeedId, Mathf.Clamp(smooth / Mathf.Max(0.01f, walkSpeedRef), 0.5f, 1.6f));
        }
    }
}
