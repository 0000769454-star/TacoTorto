using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TacoTorto.Core;

namespace TacoTorto.Menu
{
    /// <summary>Tela de configurações: volumes, qualidade gráfica e tela cheia.</summary>
    public class SettingsScreen : MonoBehaviour
    {
        [Header("Volumes")]
        [SerializeField] Slider masterSlider;
        [SerializeField] TMP_Text masterValue;
        [SerializeField] Slider musicSlider;
        [SerializeField] TMP_Text musicValue;
        [SerializeField] Slider sfxSlider;
        [SerializeField] TMP_Text sfxValue;

        [Header("Gráficos")]
        [SerializeField] Button qualityPrev;
        [SerializeField] Button qualityNext;
        [SerializeField] TMP_Text qualityLabel;
        [SerializeField] Button fullscreenButton;
        [SerializeField] TMP_Text fullscreenLabel;

        float lastTick;

        void Start()
        {
            GameSettings.Load();

            masterSlider.SetValueWithoutNotify(GameSettings.Master);
            musicSlider.SetValueWithoutNotify(GameSettings.Music);
            sfxSlider.SetValueWithoutNotify(GameSettings.Sfx);
            RefreshLabels();

            masterSlider.onValueChanged.AddListener(v => { GameSettings.SetMaster(v); RefreshLabels(); Tick(); });
            musicSlider.onValueChanged.AddListener(v => { GameSettings.SetMusic(v); RefreshLabels(); });
            sfxSlider.onValueChanged.AddListener(v => { GameSettings.SetSfx(v); RefreshLabels(); Tick(); });

            qualityPrev.onClick.AddListener(() => ChangeQuality(-1));
            qualityNext.onClick.AddListener(() => ChangeQuality(1));
            fullscreenButton.onClick.AddListener(() => { GameSettings.SetFullscreen(!Screen.fullScreen); RefreshLabels(); });
        }

        void OnDisable() { GameSettings.Save(); }

        void Tick()
        {
            if (Time.unscaledTime - lastTick < 0.09f) return;
            lastTick = Time.unscaledTime;
            AudioManager.Hover();
        }

        void ChangeQuality(int dir)
        {
            int count = QualitySettings.names.Length;
            GameSettings.SetQuality((GameSettings.Quality + dir + count) % count);
            RefreshLabels();
        }

        static string QualityName(int level)
        {
            string n = QualitySettings.names[level];
            switch (n)
            {
                case "Mobile": return "ECONÔMICO";
                case "PC": return "ALTO";
                default: return n.ToUpperInvariant();
            }
        }

        void RefreshLabels()
        {
            masterValue.text = Mathf.RoundToInt(GameSettings.Master * 100f) + "%";
            musicValue.text = Mathf.RoundToInt(GameSettings.Music * 100f) + "%";
            sfxValue.text = Mathf.RoundToInt(GameSettings.Sfx * 100f) + "%";
            qualityLabel.text = QualityName(GameSettings.Quality);
            fullscreenLabel.text = Screen.fullScreen ? "LIGADA" : "DESLIGADA";
        }
    }
}
