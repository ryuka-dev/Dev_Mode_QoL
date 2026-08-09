using System;
using PerfectRandom.Sulfur.Core;

namespace DevModeQoL.Localization
{
    /// <summary>
    /// Single owner of this plugin's subscription to the game's language switch.
    ///
    /// <see cref="AsyncAssetLoading.onLanguageChange"/> is the game's own canonical notification:
    /// it fires after the new language is active, and the game's HUD relabels itself from it. The
    /// developer overlay builds its lists once and keeps them, so without this event its labels
    /// would stay in whatever language was active when the lists were first built.
    /// </summary>
    internal static class GameLanguage
    {
        /// <summary>Raised after the game switched language. Subscribers relabel their own UI.</summary>
        internal static event Action Changed;

        private static AsyncAssetLoading attachedTo;

        /// <summary>
        /// Hooks the game event if it is reachable. Safe to call repeatedly; the game object is a
        /// persistent singleton, so in practice this attaches once and stays attached.
        /// </summary>
        internal static void EnsureAttached()
        {
            AsyncAssetLoading loading = StaticInstance<AsyncAssetLoading>.Instance;
            if (loading == null || ReferenceEquals(loading, attachedTo))
            {
                return;
            }

            Detach();

            try
            {
                loading.onLanguageChange = (AsyncAssetLoading.OnLanguageChange)Delegate.Combine(
                    loading.onLanguageChange,
                    new AsyncAssetLoading.OnLanguageChange(OnLanguageChanged));
                attachedTo = loading;
                Plugin.LogVerbose("Listening for language changes.");
            }
            catch (Exception exception)
            {
                Plugin.Log.LogWarning(
                    "Could not listen for language changes: " + exception.Message
                    + " Developer overlay labels will only follow the language chosen before they were built.");
            }
        }

        internal static void Detach()
        {
            if (attachedTo == null)
            {
                attachedTo = null;
                return;
            }

            try
            {
                attachedTo.onLanguageChange = (AsyncAssetLoading.OnLanguageChange)Delegate.Remove(
                    attachedTo.onLanguageChange,
                    new AsyncAssetLoading.OnLanguageChange(OnLanguageChanged));
            }
            catch (Exception exception)
            {
                Plugin.Log.LogWarning("Could not stop listening for language changes: " + exception.Message);
            }

            attachedTo = null;
        }

        private static void OnLanguageChanged()
        {
            Action handler = Changed;
            if (handler == null)
            {
                return;
            }

            try
            {
                handler();
            }
            catch (Exception exception)
            {
                Plugin.Log.LogError("Relabelling the developer overlay after a language change failed: " + exception);
            }
        }
    }
}
