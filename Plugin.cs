using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using DevModeQoL.Patches;
using HarmonyLib;

namespace DevModeQoL
{
    /// <summary>
    /// Entry point. Owns configuration, the Harmony lifecycle and the two feature services.
    /// </summary>
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "ryuka.sulfur.dev_mode_qol";
        public const string PluginName = "Dev Mode QoL";
        public const string PluginVersion = "1.0.0";

        internal static ManualLogSource Log { get; private set; }

        /// <summary>Carries the view direction across the free-camera transition.</summary>
        internal static FreeCameraOrientation Orientation { get; private set; }

        /// <summary>Adds Escape as a way out of the dev overlay.</summary>
        internal static DevToolsEscapeInput EscapeInput { get; private set; }

        internal static ConfigEntry<bool> InheritOrientationOnEnter;
        internal static ConfigEntry<bool> InheritOrientationOnExit;
        internal static ConfigEntry<bool> CloseWithEscape;
        internal static ConfigEntry<bool> VerboseLogging;

        private Harmony harmony;

        private void Awake()
        {
            Log = Logger;

            BindConfig();

            Orientation = new FreeCameraOrientation();
            EscapeInput = new DevToolsEscapeInput();
            EscapeInput.Initialize();

            harmony = new Harmony(PluginGuid);
            harmony.PatchAll(typeof(DevToolsManagerPatches));

            Log.LogInfo(PluginName + " v" + PluginVersion + " loaded.");
        }

        private void OnDestroy()
        {
            if (harmony != null)
            {
                harmony.UnpatchSelf();
                harmony = null;
            }

            if (EscapeInput != null)
            {
                EscapeInput.Dispose();
                EscapeInput = null;
            }

            Orientation = null;
        }

        private void BindConfig()
        {
            InheritOrientationOnEnter = Config.Bind(
                "1 - Free Camera",
                "InheritOrientationOnEnter",
                true,
                "Entering the developer free camera (F3) keeps the direction the player was looking at.");

            InheritOrientationOnExit = Config.Bind(
                "1 - Free Camera",
                "InheritOrientationOnExit",
                true,
                "Leaving the developer free camera hands the camera direction back to the player, "
                + "but only when the player was teleported (T) during that free camera session. "
                + "Without a teleport the player returns to the original spot and keeps the original view direction.");

            CloseWithEscape = Config.Bind(
                "2 - Menu",
                "CloseWithEscape",
                true,
                "Escape closes the developer overlay. While the spawn menu is open Escape closes that menu first, "
                + "and while the level select list is open the game's own cancel handling closes the list first.");

            VerboseLogging = Config.Bind(
                "3 - Diagnostics",
                "VerboseLogging",
                false,
                "Log every camera hand-over and overlay close. Diagnostics only - does not change behaviour.");
        }

        internal static void LogVerbose(string message)
        {
            if (VerboseLogging != null && VerboseLogging.Value && Log != null)
            {
                Log.LogInfo(message);
            }
        }
    }
}
