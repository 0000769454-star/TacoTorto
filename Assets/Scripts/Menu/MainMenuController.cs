using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TacoTorto.Core;
using TacoTorto.UI;

namespace TacoTorto.Menu
{
    /// <summary>
    /// Orquestra o menu principal: sequência de abertura, navegação entre telas
    /// e reação do cenário (câmera/logo) a cada troca.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Núcleo")]
        [SerializeField] ScreenManager screens;
        [SerializeField] LogoController logo;
        [SerializeField] MenuCameraRig cameraRig;
        [SerializeField] CanvasGroup introFade;

        [Header("Telas")]
        [SerializeField] UIScreen mainScreen;
        [SerializeField] UIScreen playScreen;
        [SerializeField] UIScreen modesScreen;
        [SerializeField] UIScreen settingsScreen;

        [Header("Botões do menu principal")]
        [SerializeField] Button playButton;
        [SerializeField] Button modesButton;
        [SerializeField] Button settingsButton;
        [SerializeField] Button[] backButtons;

        [Header("Telas extras (Quem somos / História)")]
        [SerializeField] UIScreen aboutScreen;
        [SerializeField] UIScreen historyScreen;
        [SerializeField] Button aboutButton;
        [SerializeField] Button historyButton;


        void Awake()
        {
            playButton.onClick.AddListener(() => screens.Open(playScreen));
            modesButton.onClick.AddListener(() => screens.Open(modesScreen));
            settingsButton.onClick.AddListener(() => { screens.Open(settingsScreen); });
            if (aboutButton != null && aboutScreen != null) aboutButton.onClick.AddListener(() => screens.Open(aboutScreen));
            if (historyButton != null && historyScreen != null) historyButton.onClick.AddListener(() => screens.Open(historyScreen));

            foreach (var b in backButtons) b.onClick.AddListener(screens.Back);
            screens.ScreenChanged += OnScreenChanged;
        }

        void OnDestroy()
        {
            if (screens != null) screens.ScreenChanged -= OnScreenChanged;
        }

        void Start()
        {
            mainScreen.HideInstant();
            StartCoroutine(Opening());
        }

        IEnumerator Opening()
        {
            if (introFade != null)
            {
                introFade.alpha = 1f;
                yield return new WaitForSecondsRealtime(0.25f);
                while (introFade.alpha > 0f)
                {
                    introFade.alpha -= Time.unscaledDeltaTime * 0.9f;
                    yield return null;
                }
                introFade.alpha = 0f;
                introFade.gameObject.SetActive(false);
            }
            yield return new WaitForSecondsRealtime(0.45f);
            // o logo faz a própria entrada; os botões entram assim que as letras assentam
            yield return logo.WaitForIntro();
            AudioManager.Whoosh();
            mainScreen.Show();
            logo.SetHero();
        }

        void OnScreenChanged(UIScreen screen, bool isMain)
        {
            if (isMain) { logo.SetHero(); cameraRig.SetMainPose(); }
            else { logo.SetCompact(); cameraRig.SetSubPose(); }
        }
    }
}
