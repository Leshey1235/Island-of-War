using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IslandOfWar.UI
{
    /// <summary>Общая логика окон Settings / Statistics / Rules для меню и игрового экрана.</summary>
    public static class IOWCommon
    {
        public const string KeyMusic = "iow_music";
        public const string KeyEffects = "iow_effects";
        public const string KeyFullscreen = "iow_fullscreen";
        public const string KeyResolution = "iow_resolution";

        public static readonly string[] Resolutions =
            { "1920×1080", "1600×900", "1440×900", "1280×720", "1024×768" };

        // подпишитесь из вашего AudioManager
        public static event Action<float> MusicVolumeChanged;
        public static event Action<float> EffectsVolumeChanged;
        public static float MusicVolume { get { return PlayerPrefs.GetInt(KeyMusic, 70) / 100f; } }
        public static float EffectsVolume { get { return PlayerPrefs.GetInt(KeyEffects, 85) / 100f; } }

        // ------------------------------------------------------------ settings
        public static void BindSettings(Slider music, TMP_Text musicValue, Slider effects, TMP_Text effectsValue,
            Toggle fullscreen, TMP_Dropdown resolution)
        {
            int m = PlayerPrefs.GetInt(KeyMusic, 70);
            int e = PlayerPrefs.GetInt(KeyEffects, 85);
            music.SetValueWithoutNotify(m);
            effects.SetValueWithoutNotify(e);
            musicValue.text = m + "%";
            effectsValue.text = e + "%";
            fullscreen.SetIsOnWithoutNotify(PlayerPrefs.GetInt(KeyFullscreen, Screen.fullScreen ? 1 : 0) == 1);
            int res = Mathf.Clamp(PlayerPrefs.GetInt(KeyResolution, 0), 0, resolution.options.Count - 1);
            resolution.SetValueWithoutNotify(res);
            resolution.RefreshShownValue();

            music.onValueChanged.AddListener(v =>
            {
                musicValue.text = Mathf.RoundToInt(v) + "%";
                PlayerPrefs.SetInt(KeyMusic, Mathf.RoundToInt(v));
                if (MusicVolumeChanged != null) MusicVolumeChanged(v / 100f);
            });
            effects.onValueChanged.AddListener(v =>
            {
                effectsValue.text = Mathf.RoundToInt(v) + "%";
                PlayerPrefs.SetInt(KeyEffects, Mathf.RoundToInt(v));
                if (EffectsVolumeChanged != null) EffectsVolumeChanged(v / 100f);
            });
            fullscreen.onValueChanged.AddListener(v =>
            {
                PlayerPrefs.SetInt(KeyFullscreen, v ? 1 : 0);
                Screen.fullScreenMode = v ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            });
            resolution.onValueChanged.AddListener(i =>
            {
                PlayerPrefs.SetInt(KeyResolution, i);
                ApplyResolution(resolution.options[i].text);
            });
        }

        static void ApplyResolution(string text)
        {
            string[] parts = text.Split('×', 'x', 'X');
            int w, h;
            if (parts.Length == 2 && int.TryParse(parts[0].Trim(), out w) && int.TryParse(parts[1].Trim(), out h))
                Screen.SetResolution(w, h, Screen.fullScreenMode);
        }

        // ------------------------------------------------------------ statistics
        public static void FillStats(TMP_Text hoursT, TMP_Text winsT, TMP_Text lossesT, TMP_Text percentT,
            RectTransform matchesList)
        {
            var inv = CultureInfo.InvariantCulture;
            PlayerData d = SaveManager.Instance != null ? SaveManager.Instance.PlayerData : null;

            float hours = d != null ? d.HoursPlayed : 0f;
            int wins = d != null ? d.Wins : 0;
            int losses = d != null ? d.Losses : 0;

            hoursT.text = IOWUIKit.StatText(hours.ToString("0.0", inv), "hrs", IOWUIKit.cGold);
            winsT.text = IOWUIKit.StatText(wins.ToString(), "W", IOWUIKit.cGreen);
            lossesT.text = IOWUIKit.StatText(losses.ToString(), "L", IOWUIKit.cRed);

            int total = wins + losses;
            percentT.text = total > 0
                ? IOWUIKit.StatText((wins * 100f / total).ToString("0.0", inv), "%", IOWUIKit.cGold)
                : "—";

            var matches = new List<MatchInfo>();
            if (d != null && d.Matches != null)
            {
                for (int i = 0; i < d.Matches.Count && i < 5; i++)
                {
                    var m = d.Matches[i];
                    matches.Add(new MatchInfo(m.Map, m.Win, m.Minutes + "m", m.Date));
                }
            }
            IOWUIKit.FillMatches(matchesList, matches);
        }

        // ------------------------------------------------------------ rules pdf
        static string RulesPath { get { return Path.Combine(Application.streamingAssetsPath, "Rules.pdf"); } }
        public static bool RulesPdfExists() { return File.Exists(RulesPath); }

        public static void OpenRulesPdf()
        {
            if (!File.Exists(RulesPath))
            {
                Debug.LogError("Файл не найден: " + RulesPath);
                return;
            }
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = RulesPath,
                UseShellExecute = true
            });
        }
    }
}
