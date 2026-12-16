using System;
using UnityEngine;

namespace TacoTorto.Core
{
    /// <summary>
    /// Configurações persistentes do jogador (volumes, qualidade gráfica, tela cheia).
    /// Estático e sem dependência de cena: qualquer sistema futuro pode ler daqui.
    /// </summary>
    public static class GameSettings
    {
        const string KeyMaster = "tt.volume.master";
        const string KeyMusic = "tt.volume.music";
        const string KeyFx = "tt.volume.sfx";
        const string KeyAnimals = "tt.volume.animals";
        const string KeyFirstPerson = "tt.camera.firstperson";
        const string KeyQuality = "tt.quality";
        const string KeyFullscreen = "tt.fullscreen";

        static bool loaded;

        public static float Master { get; private set; } = 0.9f;
        public static float Music { get; private set; } = 0.7f;
        public static float Sfx { get; private set; } = 0.9f;
        /// <summary>Volume das vozes dos animais (vaca, galinha...), independente dos outros efeitos.</summary>
        public static float Animals { get; private set; } = 0.8f;
        /// <summary>Camera de exploracao em 1a pessoa (false = 3a pessoa).</summary>
        public static bool FirstPerson { get; private set; }
        public static int Quality { get; private set; }
        public static bool Fullscreen { get; private set; }

        /// <summary>Disparado sempre que algum valor muda.</summary>
        public static event Action Changed;

        public static void Load()
        {
            if (loaded) return;
            loaded = true;
            Master = PlayerPrefs.GetFloat(KeyMaster, 0.9f);
            Music = PlayerPrefs.GetFloat(KeyMusic, 0.7f);
            Sfx = PlayerPrefs.GetFloat(KeyFx, 0.9f);
            Animals = PlayerPrefs.GetFloat(KeyAnimals, 0.8f);
            FirstPerson = PlayerPrefs.GetInt(KeyFirstPerson, 0) == 1;
            Quality = Mathf.Clamp(PlayerPrefs.GetInt(KeyQuality, QualitySettings.GetQualityLevel()), 0, QualitySettings.names.Length - 1);
            Fullscreen = PlayerPrefs.GetInt(KeyFullscreen, Screen.fullScreen ? 1 : 0) == 1;
            QualitySettings.SetQualityLevel(Quality, true);
            Changed?.Invoke();
        }

        public static void SetMaster(float v) { Master = Mathf.Clamp01(v); PlayerPrefs.SetFloat(KeyMaster, Master); Changed?.Invoke(); }
        public static void SetMusic(float v) { Music = Mathf.Clamp01(v); PlayerPrefs.SetFloat(KeyMusic, Music); Changed?.Invoke(); }
        public static void SetSfx(float v) { Sfx = Mathf.Clamp01(v); PlayerPrefs.SetFloat(KeyFx, Sfx); Changed?.Invoke(); }
        public static void SetAnimals(float v) { Animals = Mathf.Clamp01(v); PlayerPrefs.SetFloat(KeyAnimals, Animals); Changed?.Invoke(); }
        public static void SetFirstPerson(bool on) { FirstPerson = on; PlayerPrefs.SetInt(KeyFirstPerson, on ? 1 : 0); Changed?.Invoke(); }

        public static void SetQuality(int level)
        {
            Quality = Mathf.Clamp(level, 0, QualitySettings.names.Length - 1);
            QualitySettings.SetQualityLevel(Quality, true);
            PlayerPrefs.SetInt(KeyQuality, Quality);
            Changed?.Invoke();
        }

        public static void SetFullscreen(bool on)
        {
            Fullscreen = on;
            Screen.fullScreen = on;
            PlayerPrefs.SetInt(KeyFullscreen, on ? 1 : 0);
            Changed?.Invoke();
        }

        public static void Save() => PlayerPrefs.Save();
    }
}
