using System;
using System.Collections.Generic;
using I2.Loc;

namespace DevModeQoL.Localization
{
    /// <summary>
    /// The only place in this plugin that talks to the localization library the game ships with.
    /// Everything above this class works with plain strings, so a different localization backend
    /// would only cost a rewrite of this file.
    ///
    /// Every accessor degrades to "no translation" instead of throwing: a missing term or a changed
    /// library can only cost an untranslated label, never a broken developer overlay.
    /// </summary>
    internal static class TranslationCatalog
    {
        private static bool warned;

        /// <summary>The language the game is currently displaying, or null when unknown.</summary>
        internal static string CurrentLanguage
        {
            get
            {
                try
                {
                    return LocalizationManager.CurrentLanguage;
                }
                catch (Exception exception)
                {
                    WarnOnce("Could not read the current language: " + exception.Message);
                    return null;
                }
            }
        }

        /// <summary>How many languages the loaded sources carry. Diagnostics only.</summary>
        internal static int LanguageCount
        {
            get
            {
                try
                {
                    List<string> languages = LocalizationManager.GetAllLanguages();
                    return languages == null ? 0 : languages.Count;
                }
                catch (Exception exception)
                {
                    WarnOnce("Could not count the installed languages: " + exception.Message);
                    return 0;
                }
            }
        }

        /// <summary>
        /// The term in the language the game is currently displaying, or null when the term is
        /// unknown. The library falls back to another language when the current one has no text,
        /// which is what the game's own labels do as well.
        /// </summary>
        internal static string Translate(string term)
        {
            if (string.IsNullOrEmpty(term))
            {
                return null;
            }

            try
            {
                string translation;
                if (LocalizationManager.TryGetTranslation(term, out translation) && !string.IsNullOrEmpty(translation))
                {
                    return translation;
                }
            }
            catch (Exception exception)
            {
                WarnOnce("Could not translate '" + term + "': " + exception.Message);
            }

            return null;
        }

        /// <summary>
        /// Adds the term's text in every installed language, lower-cased, to <paramref name="into"/>.
        /// This is what lets the spawn menu search accept a name in any language the game ships.
        ///
        /// Languages the game has unloaded to save memory carry no text and are skipped, so the
        /// result is "every language currently in memory", not a guaranteed complete set.
        /// </summary>
        internal static void CollectSearchableText(string term, ICollection<string> into)
        {
            if (string.IsNullOrEmpty(term) || into == null)
            {
                return;
            }

            try
            {
                List<LanguageSourceData> sources = LocalizationManager.Sources;
                if (sources == null)
                {
                    return;
                }

                for (int sourceIndex = 0; sourceIndex < sources.Count; sourceIndex++)
                {
                    LanguageSourceData source = sources[sourceIndex];
                    if (source == null)
                    {
                        continue;
                    }

                    TermData termData = source.GetTermData(term);
                    if (termData == null || termData.Languages == null)
                    {
                        continue;
                    }

                    for (int language = 0; language < termData.Languages.Length; language++)
                    {
                        string text = termData.GetTranslation(language);
                        if (!string.IsNullOrEmpty(text))
                        {
                            into.Add(text.ToLowerInvariant());
                        }
                    }
                }
            }
            catch (Exception exception)
            {
                WarnOnce("Could not read every language for '" + term + "': " + exception.Message);
            }
        }

        private static void WarnOnce(string message)
        {
            if (warned)
            {
                return;
            }

            warned = true;
            Plugin.Log.LogWarning(message + " Developer overlay labels stay untranslated.");
        }
    }
}
