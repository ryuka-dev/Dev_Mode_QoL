using System;
using System.Collections.Generic;
using PerfectRandom.Sulfur.Core.DevTools;
using PerfectRandom.Sulfur.Core.Items;
using TMPro;

namespace DevModeQoL.Localization
{
    /// <summary>
    /// Shows the spawn menu's item buttons under the name the rest of the game uses, and lets the
    /// filter box find an item by its name in any language the game ships.
    ///
    /// The game builds the button list exactly once per session and labels every item button with
    /// <see cref="ItemDefinition.displayName"/>, the untranslated authoring name, even though it
    /// already sorts the list by the translated name. This service relabels those buttons from
    /// <see cref="ItemDefinition.LocalizedDisplayName"/> and rebuilds the labels whenever the player
    /// switches language.
    ///
    /// Only buttons that stand for an item are touched. Unit, attribute and mutation buttons carry
    /// no translated name and keep the game's own label and filtering.
    /// </summary>
    internal sealed class SpawnMenuLocalization : IDisposable
    {
        /// <summary>One item button plus everything the filter box is allowed to match it on.</summary>
        private sealed class ItemEntry
        {
            internal ItemEntry(SelectorButton button, TextMeshProUGUI label, ItemDefinition item, string[] searchableText)
            {
                Button = button;
                Label = label;
                Item = item;
                SearchableText = searchableText;
            }

            internal SelectorButton Button { get; private set; }

            internal TextMeshProUGUI Label { get; private set; }

            internal ItemDefinition Item { get; private set; }

            /// <summary>Lower-cased names in every installed language, plus the asset name.</summary>
            private string[] SearchableText { get; set; }

            internal bool Matches(string lowerCaseFilter)
            {
                for (int i = 0; i < SearchableText.Length; i++)
                {
                    if (SearchableText[i].IndexOf(lowerCaseFilter, StringComparison.Ordinal) >= 0)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        private readonly List<ItemEntry> entries = new List<ItemEntry>();

        private bool subscribed;

        public void Initialize()
        {
            if (subscribed)
            {
                return;
            }

            subscribed = true;
            GameLanguage.Changed += OnLanguageChanged;
            Plugin.LocalizeItemNames.SettingChanged += OnSettingChanged;
        }

        /// <summary>
        /// The game finished building the spawn menu lists. This is the one moment where every
        /// button exists and none of them has been shown yet.
        /// </summary>
        public void OnListsPopulated(DevToolsManager manager)
        {
            entries.Clear();

            List<SelectorButton> buttons = DevToolsInternals.GetSelectorButtons(manager);
            if (buttons == null)
            {
                return;
            }

            for (int i = 0; i < buttons.Count; i++)
            {
                SelectorButton button = buttons[i];
                if (button == null)
                {
                    continue;
                }

                ItemDefinition item = DevToolsInternals.GetSelectorItem(button);
                if (item == null)
                {
                    continue;
                }

                entries.Add(new ItemEntry(
                    button,
                    DevToolsInternals.GetSelectorLabel(button),
                    item,
                    BuildSearchableText(item)));
            }

            GameLanguage.EnsureAttached();
            ApplyNames();

            Plugin.LogVerbose(
                "Indexed " + entries.Count + " spawn menu items across " + TranslationCatalog.LanguageCount
                + " language(s); current language is " + (TranslationCatalog.CurrentLanguage ?? "unknown") + ".");
        }

        /// <summary>
        /// Widens the game's own filter pass. The game has already shown or hidden every button by
        /// its visible name; this re-decides the item buttons so a name typed in any other language
        /// finds them too. Buttons this service does not own keep the game's decision.
        /// </summary>
        public void OnFilterApplied(string filter)
        {
            if (!Plugin.SearchEveryLanguage.Value || string.IsNullOrEmpty(filter))
            {
                // An empty filter is the game restoring the selected category, which is not ours to
                // second-guess.
                return;
            }

            string lowerCaseFilter = filter.ToLowerInvariant();

            for (int i = 0; i < entries.Count; i++)
            {
                ItemEntry entry = entries[i];
                if (entry.Button == null)
                {
                    continue;
                }

                bool visible = entry.Matches(lowerCaseFilter);
                if (visible == entry.Button.gameObject.activeSelf)
                {
                    // The game already reached the same answer; leave the object alone.
                    continue;
                }

                if (visible)
                {
                    entry.Button.Show();
                }
                else
                {
                    entry.Button.Hide();
                }
            }
        }

        /// <summary>The game named the entry the next spawn will use.</summary>
        public void OnItemSelected(DevToolsManager manager, ItemDefinition item)
        {
            if (!Plugin.LocalizeItemNames.Value || item == null)
            {
                return;
            }

            TextMeshProUGUI label = DevToolsInternals.GetSelectedLabel(manager);
            if (label == null)
            {
                return;
            }

            string displayName = item.LocalizedDisplayName;
            if (string.IsNullOrEmpty(displayName))
            {
                return;
            }

            label.text = displayName;
            OverlayFonts.EnsureCanDisplay(label, displayName);
        }

        private void ApplyNames()
        {
            bool localize = Plugin.LocalizeItemNames.Value;

            for (int i = 0; i < entries.Count; i++)
            {
                ItemEntry entry = entries[i];
                if (entry.Button == null || entry.Item == null)
                {
                    continue;
                }

                string displayName = localize ? entry.Item.LocalizedDisplayName : entry.Item.displayName;
                if (string.IsNullOrEmpty(displayName))
                {
                    continue;
                }

                if (entry.Label != null)
                {
                    entry.Label.text = displayName;
                    OverlayFonts.EnsureCanDisplay(entry.Label, displayName);
                }

                DevToolsInternals.SetSelectorSearchName(entry.Button, displayName);
            }
        }

        private static string[] BuildSearchableText(ItemDefinition item)
        {
            HashSet<string> searchable = new HashSet<string>(StringComparer.Ordinal);

            // The asset name is what the game's own term key is built from, and it is the only name
            // that never changes, so it stays searchable in every language.
            Add(searchable, item.name);
            Add(searchable, item.displayName);
            TranslationCatalog.CollectSearchableText("Items/" + item.name, searchable);

            string[] result = new string[searchable.Count];
            searchable.CopyTo(result);
            return result;
        }

        private static void Add(HashSet<string> searchable, string text)
        {
            if (!string.IsNullOrEmpty(text))
            {
                searchable.Add(text.ToLowerInvariant());
            }
        }

        private void OnLanguageChanged()
        {
            ApplyNames();
        }

        private void OnSettingChanged(object sender, EventArgs arguments)
        {
            ApplyNames();
        }

        public void Dispose()
        {
            if (subscribed)
            {
                GameLanguage.Changed -= OnLanguageChanged;
                Plugin.LocalizeItemNames.SettingChanged -= OnSettingChanged;
                subscribed = false;
            }

            entries.Clear();
        }
    }
}
