using UnityEngine;

namespace TacoTorto.Game
{
    /// <summary>
    /// Em primeira pessoa a câmera fica na altura dos olhos, dentro da cabeça do modelo realista.
    /// Enquanto a câmera estiver perto da cabeça, o osso da cabeça é reduzido a quase zero (some cabeça,
    /// cabelo, olhos e dentes). Nas câmeras externas (elevada, cutscene) a cabeça volta ao normal.
    /// Roda depois do RealisticHumanoidRig (ordem 100), que posiciona os ossos no LateUpdate.
    /// </summary>
    [DefaultExecutionOrder(200)]
    [DisallowMultipleComponent]
    public class FirstPersonHeadHider : MonoBehaviour
    {
        public Animator modelAnimator;
        [Tooltip("Distância da câmera até a cabeça abaixo da qual a cabeça é escondida.")]
        public float hideDistance = 0.85f;

        Transform head;
        Vector3 headScale = Vector3.one;
        bool hidden;

        void Start() { Resolve(); }

        void Resolve()
        {
            if (modelAnimator == null) modelAnimator = GetComponentInChildren<Animator>(true);
            if (modelAnimator != null && modelAnimator.avatar != null && modelAnimator.avatar.isHuman)
            {
                head = modelAnimator.GetBoneTransform(HumanBodyBones.Head);
                if (head != null) headScale = head.localScale;
            }
        }

        void LateUpdate()
        {
            if (head == null) { Resolve(); if (head == null) return; }
            var cam = Camera.main;
            if (cam == null) return;

            bool near = Vector3.Distance(cam.transform.position, head.position) < hideDistance;
            if (near)
            {
                // reaplica todo quadro: o rig pode ter mexido nos ossos
                head.localScale = headScale * 0.001f;
                hidden = true;
            }
            else if (hidden)
            {
                head.localScale = headScale;
                hidden = false;
            }
        }

        void OnDisable()
        {
            if (head != null && hidden) head.localScale = headScale;
            hidden = false;
        }
    }
}
