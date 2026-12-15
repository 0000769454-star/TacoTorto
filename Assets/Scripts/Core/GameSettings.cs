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
        const string KeyQuality = "tt.quality";
        const string KeyFullscreen = "tt.fullscreen";
        const string KeyAimOpacity = "tt.aim.opacity";

        static bool loaded;

        public static float Master { get; private set; } = 0.9f;
        public static float Music { get; private set; } = 0.7f;
        public static float Sfx { get; private set; } = 0.9f;
        /// <summary>Opacidade da linha de mira (0.15 a 1).</summary>
        public static float AimOpacity { get { if (aimOpacity < 0f) aimOpacity = PlayerPrefs.GetFloat(KeyAimOpacity, 0.85f); return aimOpacity; } }
        static float aimOpacity = -1f;
        public static int Quality { get; private set; }
        public static bool Fullscreen { get; private set; }
        /// <summary>O jogo é exclusivamente em primeira pessoa: a terceira pessoa foi removida.</summary>
        public static bool FirstPerson => true;

        /// <summary>Disparado sempre que algum valor muda.</summary>
        public static event Action Changed;

        public static void Load()
        {
            if (loaded) return;
            loaded = true;
            Master = PlayerPrefs.GetFloat(KeyMaster, 0.9f);
            Music = PlayerPrefs.GetFloat(KeyMusic, 0.7f);
            Sfx = PlayerPrefs.GetFloat(KeyFx, 0.9f);
            Quality = Mathf.Clamp(PlayerPrefs.GetInt(KeyQuality, QualitySettings.GetQualityLevel()), 0, QualitySettings.names.Length - 1);
            Fullscreen = PlayerPrefs.GetInt(KeyFullscreen, Screen.fullScreen ? 1 : 0) == 1;
            QualitySettings.SetQualityLevel(Quality, true);
            Changed?.Invoke();
        }

        public static void SetMaster(float v) { Master = Mathf.Clamp01(v); PlayerPrefs.SetFloat(KeyMaster, Master); Changed?.Invoke(); }
        public static void SetMusic(float v) { Music = Mathf.Clamp01(v); PlayerPrefs.SetFloat(KeyMusic, Music); Changed?.Invoke(); }
        public static void SetSfx(float v) { Sfx = Mathf.Clamp01(v); PlayerPrefs.SetFloat(KeyFx, Sfx); Changed?.Invoke(); }

        public static void SetAimOpacity(float v) { aimOpacity = Mathf.Clamp(v, 0.15f, 1f); PlayerPrefs.SetFloat(KeyAimOpacity, aimOpacity); Changed?.Invoke(); }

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
