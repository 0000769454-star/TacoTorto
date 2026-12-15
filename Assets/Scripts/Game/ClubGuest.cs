using UnityEngine;

namespace TacoTorto.Game
{
    /// <summary>
    /// Convidada do clube: fica em pé com a taça de vinho, respira, olha ao redor e de tempos em tempos bebe.
    /// O movimento vem de captura de movimento (clipes "Idle" e "Drink"); aqui só se decide QUANDO beber, acrescenta-se
    /// o piscar dos olhos e um leve acompanhar da partida com a cabeça. Puramente visual: não tem colisor nem toca no jogo.
    /// </summary>
    [DefaultExecutionOrder(60)]
    public class ClubGuest : MonoBehaviour
    {
        public Animator animator;
        public SkinnedMeshRenderer face;
        public Transform head, neck, glass, mouth;
        [Tooltip("Intervalo entre um gole e outro (segundos).")]
        public Vector2 drinkEvery = new Vector2(9f, 18f);
        [Range(0f, 1f)] public float lookWeight = 0.45f;
        public float maxYaw = 38f;
        [Tooltip("Borda da taça (espaço local da taça) que encosta nos lábios.")]
        public Vector3 rimLocal = new Vector3(0f, 0.222f, 0f);

        /// <summary>Conversando com o jogador: para onde ela olha (nulo = acompanha a partida).</summary>
        [System.NonSerialized] public Transform lookTarget;
        /// <summary>Taça pousada: não leva a mão à boca.</summary>
        [System.NonSerialized] public bool holdDrink;

        static readonly int DrinkHash = Animator.StringToHash("Drink");
        static readonly int IdleHash = Animator.StringToHash("Idle");
        int blinkL = -1, blinkR = -1;
        float nextDrink, nextBlink, blinkT = -1f, look, yaw, pitch;

        public bool IsDrinking
        {
            get { return animator != null && (animator.GetCurrentAnimatorStateInfo(0).shortNameHash == DrinkHash || (animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).shortNameHash == DrinkHash)); }
        }

        void Start()
        {
            if (face != null && face.sharedMesh != null)
                for (int i = 0; i < face.sharedMesh.blendShapeCount; i++)
                {
                    string n = face.sharedMesh.GetBlendShapeName(i);
                    if (n.EndsWith("EyeBlinkLeft")) blinkL = i; else if (n.EndsWith("EyeBlinkRight")) blinkR = i;
                }
            nextDrink = Time.time + Random.Range(4f, 7f); nextBlink = Time.time + 2f;
        }

        void Update()
        {
            if (animator != null && !holdDrink && Time.time >= nextDrink && !IsDrinking)
            {
                animator.CrossFadeInFixedTime(DrinkHash, 0.7f);
                nextDrink = Time.time + 11.9f + Random.Range(drinkEvery.x, drinkEvery.y);
            }
            if (Time.time >= nextBlink) { blinkT = 0f; nextBlink = Time.time + Random.Range(2.2f, 5.5f); }
            if (blinkT >= 0f)
            {
                blinkT += Time.deltaTime / 0.17f; float w = blinkT >= 1f ? 0f : Mathf.Sin(blinkT * Mathf.PI) * 100f;
                if (blinkL >= 0) face.SetBlendShapeWeight(blinkL, w); if (blinkR >= 0) face.SetBlendShapeWeight(blinkR, w);
                if (blinkT >= 1f) blinkT = -1f;
            }
        }

        void LateUpdate()
        {
            if (head == null || Time.deltaTime <= 0f) return;
            // acompanha a bola branca com a cabeça; ao beber, a captura de movimento manda sozinha
            look = Mathf.MoveTowards(look, IsDrinking ? 0f : (lookTarget != null ? 0.95f : lookWeight), Time.deltaTime * 0.8f);
            var mm = MatchManager.Instance;
            Vector3 p = lookTarget != null ? lookTarget.position : (mm != null && mm.CueBall != null && mm.CueBall.Body != null ? mm.CueBall.Body.position : new Vector3(0f, 0.85f, 0f));
            Vector3 l = transform.InverseTransformDirection(p - head.position);
            float ty = Mathf.Clamp(Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg, -maxYaw, maxYaw);
            float tp = Mathf.Clamp(-Mathf.Atan2(l.y, new Vector2(l.x, l.z).magnitude) * Mathf.Rad2Deg, lookTarget != null ? -14f : -5f, 16f);
            float k = 1f - Mathf.Exp(-2.2f * Time.deltaTime); yaw = Mathf.Lerp(yaw, ty, k); pitch = Mathf.Lerp(pitch, tp, k);
            Quaternion q = Quaternion.AngleAxis(yaw * look * 0.5f, transform.up) * Quaternion.AngleAxis(pitch * look * 0.5f, transform.right);
            if (neck != null)
            {
                // os braços são filhos do pescoço neste esqueleto: giro só a cabeça para não mover a taça
                head.rotation = q * q * head.rotation;
            }
            else head.rotation = q * q * head.rotation;
        }
    }
}
