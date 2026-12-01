using UnityEngine;
using UnityEngine.Rendering;

namespace TacoTorto.Game
{
    /// <summary>
    /// Representação visual de bolha translúcida dos personagens (Jogador e Zé do Taco).
    /// As peças de vidro são filhas dos ossos-guia do StylizedHumanoid, então todo o movimento (caminhada, IK dos braços,
    /// inclinação na tacada) continua vindo dos scripts existentes — este componente só cuida do "visual vivo":
    /// gelatina leve no corpo, bolhinhas internas, esconder a cabeça quando a câmera está dentro dela (primeira pessoa)
    /// e o taco de sinuca que o Zé segura quando está parado.
    /// Roda depois do StylizedHumanoid (60) e do PlayerController/ZeController (50).
    /// </summary>
    [DefaultExecutionOrder(220)]
    [DisallowMultipleComponent]
    public class BubbleCharacter : MonoBehaviour
    {
        [Header("Referências")]
        public StylizedHumanoid body;
        public Transform bodyBlob;
        public Renderer bodyBlobRenderer;
        [Tooltip("Peças da cabeça (cabeça, olhos, brilhos, bigode...). Escondidas quando a câmera está dentro/perto delas.")]
        public Renderer[] headParts;
        [Tooltip("Distância câmera → osso da cabeça abaixo da qual a cabeça some (só sombra).")]
        public float hideDistance = 0.6f;
        [Tooltip("Peças que também somem (só sombra) quando a câmera está na cabeça: corpo, ombros, braços superiores e detalhes internos. Antebraços e mãos continuam visíveis.")]
        public Renderer[] firstPersonHidden;
        [Tooltip("Renderer que nunca é alterado por este script: copia o modo de sombra definido pelo PlayerController.")]
        public Renderer modeReference;

        [Header("Detalhes internos")]
        public Transform[] orbs;
        public Vector3[] orbHome;
        public float[] orbPhase;
        public float orbRadius = 0.05f;

        [Header("Gelatina")]
        public float jellyIdle = 0.010f;
        public float jellyWalk = 0.020f;

        [Header("Corpo de gel (malha única com pele)")]
        [Tooltip("Ossos de coluna extras: distribuem a inclinação do tronco ao longo do corpo (o gel dobra suave, sem junta).")]
        public Transform spine1;
        public Transform spine2;
        [Range(0f, 1f)] public float spine1Share = 0.30f;
        [Range(0f, 1f)] public float spine2Share = 0.62f;

        [Header("Zé: taco de sinuca em repouso")]
        public bool isOpponent;
        public Transform idleCue;
        public Transform idleCueHand;
        public float idleCueHalfLength = 0.72f;

        Vector3 bodyBase = Vector3.one;
        bool init;
        bool headHidden;

        void Start()
        {
            if (bodyBlob != null) bodyBase = bodyBlob.localScale;
            init = true;
        }

        void LateUpdate()
        {
            if (!init || body == null) return;
            float t = Time.time;
            float gait = body.Gait;

            // ---- gelatina: respira parado e "quica" levemente ao andar (squash & stretch sutil) ----
            if (bodyBlob != null)
            {
                float freq = 1.5f + body.Speed * 3.4f;
                float a = Mathf.Lerp(jellyIdle, jellyWalk, gait);
                float s = Mathf.Sin(t * freq + (isOpponent ? 1.3f : 0f));
                bodyBlob.localScale = new Vector3(bodyBase.x * (1f - a * 0.5f * s), bodyBase.y * (1f + a * s), bodyBase.z * (1f - a * 0.5f * s));
            }

            // ---- corpo de gel: a coluna acompanha o tronco de forma graduada e "respira" como gelatina ----
            if (spine1 != null && spine2 != null && body.waist != null)
            {
                Quaternion w = body.waist.localRotation;
                float freq2 = 1.5f + body.Speed * 3.4f;
                float a2 = Mathf.Lerp(jellyIdle, jellyWalk, gait);
                float s2 = Mathf.Sin(t * freq2 + (isOpponent ? 1.3f : 0f));
                float s3 = Mathf.Sin(t * freq2 + (isOpponent ? 1.3f : 0f) - 0.9f);
                spine1.localRotation = Quaternion.Slerp(Quaternion.identity, w, spine1Share);
                spine2.localRotation = Quaternion.Slerp(Quaternion.identity, w, spine2Share);
                spine1.localScale = new Vector3(1f - a2 * 0.5f * s2, 1f + a2 * s2, 1f - a2 * 0.5f * s2);
                spine2.localScale = new Vector3(1f - a2 * 0.5f * s3, 1f + a2 * s3, 1f - a2 * 0.5f * s3);
            }

            // ---- bolhinhas e núcleo interno flutuando devagar ----
            if (orbs != null)
            {
                for (int i = 0; i < orbs.Length; i++)
                {
                    if (orbs[i] == null) continue;
                    float ph = (orbPhase != null && i < orbPhase.Length) ? orbPhase[i] : i * 1.7f;
                    Vector3 home = (orbHome != null && i < orbHome.Length) ? orbHome[i] : orbs[i].localPosition;
                    Vector3 off = new Vector3(Mathf.Sin(t * 0.9f + ph) * 0.05f, Mathf.Sin(t * 1.3f + ph * 1.7f) * 0.07f, Mathf.Cos(t * 0.7f + ph * 0.6f) * 0.04f);
                    orbs[i].localPosition = home + off;
                }
            }

            // ---- primeira pessoa: câmera dentro da cabeça => cabeça só projeta sombra ----
            if (headParts != null && headParts.Length > 0 && body.head != null)
            {
                var cam = Camera.main;
                bool near = cam != null && Vector3.Distance(cam.transform.position, body.head.position) < hideDistance;
                ShadowCastingMode normalMode = modeReference != null ? modeReference.shadowCastingMode : ShadowCastingMode.On;
                ShadowCastingMode want = near ? ShadowCastingMode.ShadowsOnly : normalMode;
                for (int i = 0; i < headParts.Length; i++)
                    if (headParts[i] != null && headParts[i].shadowCastingMode != want) headParts[i].shadowCastingMode = want;
                if (firstPersonHidden != null)
                    for (int i = 0; i < firstPersonHidden.Length; i++)
                        if (firstPersonHidden[i] != null && firstPersonHidden[i].shadowCastingMode != want) firstPersonHidden[i].shadowCastingMode = want;
                headHidden = near;
            }

            // ---- taco do Zé: apoiado no chão ao lado dele enquanto está parado; some quando ele joga (usa o taco da mesa) ----
            if (idleCue != null && idleCueHand != null)
            {
                var ze = ZeController.Instance;
                bool busy = ze != null && ze.Busy;
                Vector3 h = idleCueHand.position;
                bool show = !busy && h.y < 0.98f;
                if (idleCue.gameObject.activeSelf != show) idleCue.gameObject.SetActive(show);
                if (show)
                {
                    idleCue.position = new Vector3(h.x, idleCueHalfLength, h.z);
                    idleCue.rotation = transform.rotation * Quaternion.Euler(0f, 0f, -4f);
                }
            }
        }
    }
}
