using UnityEngine;

namespace TacoTorto.Core
{
    /// <summary>
    /// Descreve uma modalidade de sinuca exibida na tela "Modos de Jogo".
    /// Novas modalidades = novos assets deste tipo; a interface não precisa mudar.
    /// </summary>
    [CreateAssetMenu(menuName = "Taco Torto/Game Mode", fileName = "GameMode")]
    public class GameModeDefinition : ScriptableObject
    {
        public string id = "mode";
        public string displayName = "Modalidade";
        [TextArea] public string description = "";
        [Tooltip("Quando falso, o cartão aparece como 'Em breve'.")]
        public bool available = false;
        [Tooltip("Nome da cena de jogo (precisa estar nos Build Settings) quando disponível.")]
        public string sceneName = "";
    }
}
