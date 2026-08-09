using System;
using HarmonyLib;
using PerfectRandom.Sulfur.Core.DevTools;
using PerfectRandom.Sulfur.Core.Items;

namespace DevModeQoL.Patches
{
    /// <summary>
    /// Forwards the dev tools lifecycle events to the feature services. The patches stay thin on
    /// purpose: they translate a game event into a service call and never carry state themselves.
    /// Every hook swallows its own failures so a plugin problem can never break the dev overlay.
    /// </summary>
    [HarmonyPatch(typeof(DevToolsManager))]
    internal static class DevToolsManagerPatches
    {
        [HarmonyPostfix]
        [HarmonyPatch(nameof(DevToolsManager.TurnOn))]
        private static void TurnOnPostfix(DevToolsManager __instance)
        {
            // TurnOn returns without doing anything outside developer mode.
            if (__instance == null || !__instance.shouldShow)
            {
                return;
            }

            Run("TurnOn", () =>
            {
                Plugin.EscapeInput.OnFreeCameraStateChanged();
                Plugin.Orientation.OnFreeCameraEnabled(__instance);
            });
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(DevToolsManager.TurnOff))]
        private static void TurnOffPostfix(DevToolsManager __instance)
        {
            if (__instance == null || __instance.shouldShow)
            {
                return;
            }

            Run("TurnOff", () =>
            {
                Plugin.EscapeInput.OnFreeCameraStateChanged();
                Plugin.Orientation.OnFreeCameraDisabled(__instance);
            });
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(DevToolsManager.TeleportPlayer))]
        private static void TeleportPlayerPostfix()
        {
            Run("TeleportPlayer", () => Plugin.Orientation.OnTeleportRequested());
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(DevToolsManager.ShowOptions))]
        private static void ShowOptionsPostfix(DevToolsManager __instance)
        {
            Run("ShowOptions", () => Plugin.EscapeInput.OnSpawnMenuOpened(__instance));
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(DevToolsManager.HideOptions))]
        private static void HideOptionsPostfix()
        {
            Run("HideOptions", () => Plugin.EscapeInput.OnSpawnMenuClosed());
        }

        [HarmonyPostfix]
        [HarmonyPatch("AfterListsPopulated")]
        private static void AfterListsPopulatedPostfix(DevToolsManager __instance)
        {
            // The one moment where every spawn menu button exists and none has been shown yet.
            Run("AfterListsPopulated", () => Plugin.SpawnMenu.OnListsPopulated(__instance));
        }

        [HarmonyPostfix]
        [HarmonyPatch("SetFilter")]
        private static void SetFilterPostfix(string value)
        {
            // Runs after the game filtered on the visible names, and only widens that result.
            Run("SetFilter", () => Plugin.SpawnMenu.OnFilterApplied(value));
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(DevToolsManager.SetSelectedItem))]
        private static void SetSelectedItemPostfix(DevToolsManager __instance, ItemDefinition item)
        {
            Run("SetSelectedItem", () => Plugin.SpawnMenu.OnItemSelected(__instance, item));
        }

        [HarmonyPrefix]
        [HarmonyPatch(nameof(DevToolsManager.SpecialCancel))]
        private static void SpecialCancelPrefix(DevToolsManager __instance, bool byGamepad)
        {
            // Runs before the game's own handling so the level select state is still the one the
            // player cancelled on.
            Run("SpecialCancel", () => Plugin.EscapeInput.OnCancel(__instance, byGamepad));
        }

        private static void Run(string hook, Action action)
        {
            if (Plugin.Orientation == null || Plugin.EscapeInput == null
                || Plugin.SpawnMenu == null || Plugin.LevelMenu == null)
            {
                return;
            }

            try
            {
                action();
            }
            catch (Exception exception)
            {
                Plugin.Log.LogError("Dev Mode QoL hook '" + hook + "' failed: " + exception);
            }
        }
    }
}
