using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Features.Settings
{
    public sealed class SettingsData
    {
        private const string PrefScreenMode = "Settings.Graphics.ScreenMode";
        private const string PrefResolutionWidth = "Settings.Graphics.ResWidth";
        private const string PrefResolutionHeight = "Settings.Graphics.ResHeight";
        private const string PrefVSync = "Settings.Graphics.VSync";
        private const string PrefFpsLimit = "Settings.Graphics.FpsLimit";
        private const string PrefQuality = "Settings.Graphics.Quality";
        private const string PrefBrightness = "Settings.Graphics.Brightness";

        public static readonly FullScreenMode[] SupportedScreenModes =
        {
            FullScreenMode.FullScreenWindow,
            FullScreenMode.ExclusiveFullScreen,
            FullScreenMode.Windowed
        };

        public static readonly int[] SupportedFpsLimits = { -1, 30, 60, 120, 144, 240 };

        public int ScreenModeIndex { get; set; }
        public int ResolutionWidth { get; set; }
        public int ResolutionHeight { get; set; }
        public bool VSyncEnabled { get; set; } = true;
        public int FpsLimitIndex { get; set; }
        public int QualityIndex { get; set; }
        public float Brightness { get; set; } = 0.5f; // 0.5 = neutre (0 EV)

        public static List<Vector2Int> GetAvailableResolutions()
        {
            var result = new List<Vector2Int>();
            var seen = new HashSet<Vector2Int>();

            Resolution[] raw = Screen.resolutions;
            for (int i = 0; i < raw.Length; i++)
            {
                var size = new Vector2Int(raw[i].width, raw[i].height);
                if (seen.Add(size))
                    result.Add(size);
            }

            if (result.Count == 0)
                result.Add(new Vector2Int(Screen.currentResolution.width, Screen.currentResolution.height));

            return result;
        }

        public static string GetScreenModeLabel(FullScreenMode mode)
        {
            return mode switch
            {
                FullScreenMode.ExclusiveFullScreen => "Plein écran",
                FullScreenMode.FullScreenWindow => "Sans bordure",
                FullScreenMode.Windowed => "Fenêtré",
                _ => mode.ToString()
            };
        }

        public static string GetFpsLimitLabel(int fps)
        {
            return fps <= 0 ? "Illimité" : $"{fps} FPS";
        }

        public void Load()
        {
            ScreenModeIndex = Mathf.Clamp(
                PlayerPrefs.GetInt(PrefScreenMode, 0),
                0,
                SupportedScreenModes.Length - 1);

            ResolutionWidth = PlayerPrefs.GetInt(PrefResolutionWidth, Screen.currentResolution.width);
            ResolutionHeight = PlayerPrefs.GetInt(PrefResolutionHeight, Screen.currentResolution.height);
            VSyncEnabled = PlayerPrefs.GetInt(PrefVSync, 1) == 1;

            FpsLimitIndex = Mathf.Clamp(
                PlayerPrefs.GetInt(PrefFpsLimit, 0),
                0,
                SupportedFpsLimits.Length - 1);

            int maxQuality = Mathf.Max(0, QualitySettings.names.Length - 1);
            QualityIndex = Mathf.Clamp(
                PlayerPrefs.GetInt(PrefQuality, QualitySettings.GetQualityLevel()),
                0,
                maxQuality);

            Brightness = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefBrightness, 0.5f));
        }

        public void Save()
        {
            PlayerPrefs.SetInt(PrefScreenMode, ScreenModeIndex);
            PlayerPrefs.SetInt(PrefResolutionWidth, ResolutionWidth);
            PlayerPrefs.SetInt(PrefResolutionHeight, ResolutionHeight);
            PlayerPrefs.SetInt(PrefVSync, VSyncEnabled ? 1 : 0);
            PlayerPrefs.SetInt(PrefFpsLimit, FpsLimitIndex);
            PlayerPrefs.SetInt(PrefQuality, QualityIndex);
            PlayerPrefs.SetFloat(PrefBrightness, Brightness);
            PlayerPrefs.Save();
        }

        public void ResetGraphicsToDefaults()
        {
            ScreenModeIndex = 0; // Sans bordure
            ResolutionWidth = Screen.currentResolution.width;
            ResolutionHeight = Screen.currentResolution.height;
            VSyncEnabled = true;
            FpsLimitIndex = 0; // Illimité
            QualityIndex = Mathf.Max(0, QualitySettings.names.Length - 1);
            Brightness = 0.5f;
        }

        public void ApplyGraphics(Volume brightnessVolume = null)
        {
            FullScreenMode mode = SupportedScreenModes[Mathf.Clamp(ScreenModeIndex, 0, SupportedScreenModes.Length - 1)];
            Screen.SetResolution(ResolutionWidth, ResolutionHeight, mode);

            QualitySettings.vSyncCount = VSyncEnabled ? 1 : 0;
            Application.targetFrameRate = SupportedFpsLimits[Mathf.Clamp(FpsLimitIndex, 0, SupportedFpsLimits.Length - 1)];

            if (QualitySettings.names.Length > 0)
            {
                int targetQuality = Mathf.Clamp(QualityIndex, 0, QualitySettings.names.Length - 1);
                if (QualitySettings.GetQualityLevel() != targetQuality)
                    QualitySettings.SetQualityLevel(targetQuality, applyExpensiveChanges: true);
            }

            ApplyBrightness(brightnessVolume);
        }

        public void ApplyBrightness(Volume brightnessVolume)
        {
            if (brightnessVolume == null || brightnessVolume.profile == null)
                return;

            // .profile crée automatiquement une instance runtime sans modifier l'asset sur disque
            if (brightnessVolume.profile.TryGet(out ColorAdjustments colorAdjustments))
            {
                colorAdjustments.postExposure.overrideState = true;
                // 0 -> -1.5 EV | 0.5 -> 0 EV | 1 -> +1.5 EV
                colorAdjustments.postExposure.value = Mathf.Lerp(-1.5f, 1.5f, Brightness);
            }
        }
    }
}