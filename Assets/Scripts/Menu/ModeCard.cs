using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TacoTorto.Core;
using TacoTorto.UI;

namespace TacoTorto.Menu
{
    /// <summary>Cartão de uma modalidade na tela "Modos de Jogo".</summary>
    public class ModeCard : MonoBehaviour
    {
        [SerializeField] GameModeDefinition definition;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text description;
        [SerializeField] TMP_Text badge;
        [SerializeField] Image badgeBackground;
        [SerializeField] Button button;

        void Awake()
        {
            if (definition == null) return;
            title.text = definition.displayName.ToUpperInvariant();
            description.text = definition.description;
            bool ready = definition.available && Application.CanStreamedLevelBeLoaded(definition.sceneName);
            badge.text = ready ? "DISPONÍVEL" : "EM BREVE";
            if (badgeBackground != null)
                badgeBackground.color = ready ? new Color(0.16f, 0.33f, 0.25f, 1f) : new Color(0.24f, 0.18f, 0.12f, 1f);
            button.onClick.AddListener(OnClick);
        }

        void OnClick()
        {
            if (!MatchLauncher.Launch(MatchType.Quick, definition))
                Toast.Show(definition.displayName + ": ainda sem mesa pra essa modalidade. Em breve!");
        }
    }
}
