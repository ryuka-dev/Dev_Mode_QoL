using System;
using PerfectRandom.Sulfur.Core;
using TMPro;

namespace DevModeQoL.Localization
{
    /// <summary>
    /// Gives a developer overlay label a font that can actually draw the text written into it.
    ///
    /// The game localizes fonts the same way it localizes text: <see cref="FontLocalizer"/> hands
    /// every label it owns the font asset the current language resolves to, cached in
    /// <see cref="AsyncAssetLoading.fontCache"/>. The developer overlay predates localization and
    /// carries no <see cref="FontLocalizer"/>, so its labels keep the latin font baked into the
    /// prefab. Numbers and latin names draw; a translated name has no glyphs at all and comes out
    /// blank.
    ///
    /// A label is only re-fonted when its own font cannot draw the text, so an English game keeps
    /// the overlay's original look untouched.
    /// </summary>
    internal static class OverlayFonts
    {
        private const FontStyle PreferredStyle = FontStyle.RoundRegular;

        private static bool warned;

        private static bool reported;

        /// <summary>
        /// Makes sure <paramref name="label"/> can draw <paramref name="text"/>, swapping in the
        /// current language's font when it cannot. Does nothing when the label already copes.
        /// </summary>
        internal static void EnsureCanDisplay(TextMeshProUGUI label, string text)
        {
            if (label == null || string.IsNullOrEmpty(text))
            {
                return;
            }

            try
            {
                if (CanDisplay(label.font, text))
                {
                    return;
                }

                TMP_FontAsset replacement = FindFontFor(text);
                if (replacement == null)
                {
                    WarnOnce("The game exposes no font for the current language.");
                    return;
                }

                if (replacement == label.font)
                {
                    // The language font cannot draw the text either; nothing better is available.
                    return;
                }

                if (!reported)
                {
                    reported = true;
                    Plugin.LogVerbose(
                        "Developer overlay labels switched to the current language's font '"
                        + replacement.name + "'.");
                }

                label.font = replacement;
            }
            catch (Exception exception)
            {
                WarnOnce("Could not give a developer overlay label a font for its language: " + exception.Message);
            }
        }

        private static bool CanDisplay(TMP_FontAsset font, string text)
        {
            if (font == null)
            {
                return false;
            }

            uint[] missing;
            return font.HasCharacters(text, out missing, searchFallbacks: true, tryAddCharacter: false);
        }

        /// <summary>
        /// The current language's font, preferring one that covers the whole string. Falls back to
        /// the regular style, which is the one the game's own body text uses: a font that draws the
        /// translated part is worth more here than one that draws every character.
        /// </summary>
        private static TMP_FontAsset FindFontFor(string text)
        {
            TMP_FontAsset[] cache = GetFontCache();
            if (cache == null)
            {
                return null;
            }

            for (int i = 0; i < cache.Length; i++)
            {
                if (CanDisplay(cache[i], text))
                {
                    return cache[i];
                }
            }

            int preferred = (int)PreferredStyle;
            return preferred < cache.Length ? cache[preferred] : null;
        }

        private static TMP_FontAsset[] GetFontCache()
        {
            AsyncAssetLoading loading = StaticInstance<AsyncAssetLoading>.Instance;
            if (loading == null)
            {
                return null;
            }

            TMP_FontAsset[] cache = loading.fontCache;
            if (cache == null || cache.Length == 0)
            {
                return null;
            }

            // The game fills the cache from the first FontLocalizer that wakes up, and refills it on
            // every language change. Filling it here covers the case where the overlay is the first
            // thing that needs it; the call is the game's own and is safe to repeat.
            if (cache[(int)PreferredStyle] == null)
            {
                FontLocalizer.LoadFontCache();
                cache = loading.fontCache;
            }

            return cache;
        }

        private static void WarnOnce(string message)
        {
            if (warned)
            {
                return;
            }

            warned = true;
            Plugin.Log.LogWarning(message + " Translated names may draw blank.");
        }
    }
}
