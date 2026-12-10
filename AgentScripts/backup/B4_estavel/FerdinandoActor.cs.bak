using UnityEngine;

namespace Rancho
{
    /// <summary>
    /// Identidade do adversario Ferdinando na cena.
    /// - A DECISAO da IA (escolha de tacada, forca, tempo de pensar) continua em BilliardGame.AITurn/ChooseShot.
    /// - A REPRESENTACAO FISICA (caminhar, postura, IK dos bracos, cabeca, execucao da tacada)
    ///   e feita por RanchoCharacter, no mesmo objeto. Este componente nao escreve em nenhum osso,
    ///   para nao brigar com o RanchoCharacter.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RanchoCharacter))]
    public class FerdinandoActor : MonoBehaviour
    {
        public RanchoCharacter Body { get; private set; }

        /// <summary>Verdadeiro quando e a vez do Ferdinando e a fase de mira esta ativa.</summary>
        public bool IsMyTurn
        {
            get
            {
                var g = BilliardGame.Instance;
                return g != null && g.Current == 1 && g.Phase == BilliardGame.State.Aiming;
            }
        }

        void Awake()
        {
            Body = GetComponent<RanchoCharacter>();
            // Garante o indice do adversario (BilliardGame usa 1 = Ferdinando).
            if (Body != null && Body.playerIndex != 1) Body.playerIndex = 1;
        }
    }
}
