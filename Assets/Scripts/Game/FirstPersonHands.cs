using UnityEngine;

namespace TacoTorto.Game
{
    /// <summary>
    /// Mãos realistas em primeira pessoa: depois que o RealisticHumanoidRig resolve o braço, desloca o braço do modelo
    /// (só visual) para que cada pulso fique exatamente no ponto-guia calculado pelo ShotStance, mesmo quando o braço
    /// do modelo seria curto demais para alcançá-lo. Não toca em física, taco nem lógica de tacadas.
    /// </summary>
    [DefaultExecutionOrder(110)]
    [DisallowMultipleComponent]
    public class FirstPersonHands : MonoBehaviour
    {
        public StylizedHumanoid driver;
        public Animator modelAnimator;

        void LateUpdate()
        {
            if (driver == null) driver = GetComponent<StylizedHumanoid>();
            if (modelAnimator == null) modelAnimator = GetComponentInChildren<Animator>(true);
            if (driver == null || modelAnimator == null || !modelAnimator.isHuman) return;
            Fix(driver.handL, HumanBodyBones.LeftHand, HumanBodyBones.LeftUpperArm);
            Fix(driver.handR, HumanBodyBones.RightHand, HumanBodyBones.RightUpperArm);
        }

        void Fix(Transform guideHand, HumanBodyBones hand, HumanBodyBones upper)
        {
            var h = modelAnimator.GetBoneTransform(hand);
            var u = modelAnimator.GetBoneTransform(upper);
            if (guideHand == null || h == null || u == null) return;
            u.position += guideHand.position - h.position;
        }
    }
}
