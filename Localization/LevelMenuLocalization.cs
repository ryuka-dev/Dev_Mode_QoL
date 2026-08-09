using System;
using System.Collections.Generic;
using PerfectRandom.Sulfur.Core.DevTools;
using PerfectRandom.Sulfur.Core.LevelGeneration;
using PerfectRandom.Sulfur.Core.Utilities;
using TMPro;
using UnityEngine;

namespace DevModeQoL.Localization
{
    /// <summary>
    /// Adds the level's in-game name to every button in the developer level select list.
    ///
    /// The game labels those buttons with the identifier the level is authored under
    /// (<c>Act_01_Caves 2: MakerSet_Caves_B</c>), which is what a developer needs to find a level,
    /// but says nothing about which place the player knows it as. Rather than replace that line the
    /// buttons get a second one with the same name the loading screen and the HUD show, taken from
    /// the game's own <c>Environments/</c> terms and the same roman level numeral.
    /// </summary>
    internal sealed class LevelMenuLocalization : IDisposable
    {
        /// <summary>One level button, remembered so a language switch can relabel it.</summary>
        private sealed class LevelLabel
        {
            internal LevelLabel(TextMeshProUGUI label, string identifierLine, WorldEnvironmentIds environment, int levelNumber)
            {
                Label = label;
                IdentifierLine = identifierLine;
                Environment = environment;
                LevelNumber = levelNumber;
            }

            internal TextMeshProUGUI Label { get; private set; }

            /// <summary>The line the game wrote. Never rebuilt, only ever restored.</summary>
            internal string IdentifierLine { get; private set; }

            internal WorldEnvironmentIds Environment { get; private set; }

            internal int LevelNumber { get; private set; }
        }

        private readonly List<LevelLabel> labels = new List<LevelLabel>();

        private bool subscribed;

        public void Initialize()
        {
            if (subscribed)
            {
                return;
            }

            subscribed = true;
            GameLanguage.Changed += OnLanguageChanged;
            Plugin.ShowLevelNames.SettingChanged += OnSettingChanged;
        }

        /// <summary>
        /// The game just appended one button per level of <paramref name="environment"/> to
        /// <paramref name="panel"/>. Those buttons are the last children of the panel, in level
        /// order, which is what maps each button back to its level number.
        /// </summary>
        public void OnLevelButtonsCreated(ChapterPanel panel, WorldEnvironment environment)
        {
            if (panel == null || environment == null || environment.levels == null)
            {
                return;
            }

            int levelCount = environment.levels.Count;
            Transform parent = panel.transform;
            int firstChild = parent.childCount - levelCount;
            if (levelCount <= 0 || firstChild < 0)
            {
                return;
            }

            GameLanguage.EnsureAttached();

            for (int level = 0; level < levelCount; level++)
            {
                TextMeshProUGUI label = parent.GetChild(firstChild + level).GetComponentInChildren<TextMeshProUGUI>();
                if (label == null)
                {
                    continue;
                }

                // Levels the game could not resolve get a placeholder label instead of an
                // identifier. Matching the identifier the game wrote is what tells the two apart,
                // and it also keeps this out of the way should the game change that format.
                string identifierLine = label.text;
                string expectedPrefix = environment.id + " " + (level + 1) + ":";
                if (identifierLine == null || !identifierLine.StartsWith(expectedPrefix, StringComparison.Ordinal))
                {
                    continue;
                }

                // The second line has to be allowed to leave a rect the game sized for one line.
                label.overflowMode = TextOverflowModes.Overflow;

                labels.Add(new LevelLabel(label, identifierLine, environment.id, level + 1));
            }

            ApplyLabels();
        }

        private void ApplyLabels()
        {
            bool showNames = Plugin.ShowLevelNames.Value;

            for (int i = labels.Count - 1; i >= 0; i--)
            {
                LevelLabel label = labels[i];
                if (label.Label == null)
                {
                    labels.RemoveAt(i);
                    continue;
                }

                string levelName = showNames ? BuildLevelName(label) : null;
                string text = string.IsNullOrEmpty(levelName)
                    ? label.IdentifierLine
                    : label.IdentifierLine + "\n" + levelName;

                label.Label.text = text;
                OverlayFonts.EnsureCanDisplay(label.Label, text);
            }
        }

        /// <summary>The name the player knows the level as, or null when the game has none.</summary>
        private static string BuildLevelName(LevelLabel label)
        {
            string environmentName = TranslationCatalog.Translate("Environments/" + label.Environment);
            if (string.IsNullOrEmpty(environmentName))
            {
                return null;
            }

            return environmentName + " " + label.LevelNumber.ToRoman();
        }

        private void OnLanguageChanged()
        {
            ApplyLabels();
        }

        private void OnSettingChanged(object sender, EventArgs arguments)
        {
            ApplyLabels();
        }

        public void Dispose()
        {
            if (subscribed)
            {
                GameLanguage.Changed -= OnLanguageChanged;
                Plugin.ShowLevelNames.SettingChanged -= OnSettingChanged;
                subscribed = false;
            }

            labels.Clear();
        }
    }
}
