using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using DevModeQoL.Localization;
using DevModeQoL.Patches;
using HarmonyLib;

namespace DevModeQoL
{
    /// <summary>
    /// Entry point. Owns configuration, the Harmony lifecycle and the feature services.
    /// </summary>
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "ryuka.sulfur.dev_mode_qol";
        public const string PluginName = "Dev Mode QoL";
        public const string PluginVersion = "1.2.0";

        internal static ManualLogSource Log { get; private set; }

        /// <summary>Carries the view direction across the free-camera transition.</summary>
        internal static FreeCameraOrientation Orientation { get; private set; }

        /// <summary>Adds Escape as a way out of the dev overlay.</summary>
        internal static DevToolsEscapeInput EscapeInput { get; private set; }

        /// <summary>Translates the spawn menu's item names and widens its search.</summary>
        internal static SpawnMenuLocalization SpawnMenu { get; private set; }

        /// <summary>Completes the list of items the spawn menu offers.</summary>
        internal static SpawnMenuCatalog SpawnCatalog { get; private set; }

        /// <summary>Adds the in-game level name to the level select list.</summary>
        internal static LevelMenuLocalization LevelMenu { get; private set; }

        internal static ConfigEntry<bool> InheritOrientationOnEnter;
        internal static ConfigEntry<bool> InheritOrientationOnExit;
        internal static ConfigEntry<bool> CloseWithEscape;
        internal static ConfigEntry<bool> ShowEveryItem;
        internal static ConfigEntry<bool> LocalizeItemNames;
        internal static ConfigEntry<bool> SearchEveryLanguage;
        internal static ConfigEntry<bool> PinyinSearch;
        internal static ConfigEntry<bool> ShowLevelNames;
        internal static ConfigEntry<bool> VerboseLogging;

        private Harmony harmony;

        private void Awake()
        {
            Log = Logger;

            BindConfig();

            Orientation = new FreeCameraOrientation();

            EscapeInput = new DevToolsEscapeInput();
            EscapeInput.Initialize();

            SpawnMenu = new SpawnMenuLocalization();
            SpawnMenu.Initialize();

            SpawnCatalog = new SpawnMenuCatalog();

            LevelMenu = new LevelMenuLocalization();
            LevelMenu.Initialize();

            harmony = new Harmony(PluginGuid);
            harmony.PatchAll(typeof(DevToolsManagerPatches));
            harmony.PatchAll(typeof(TextInputPatches));
            PatchLevelButtons();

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

            if (SpawnMenu != null)
            {
                SpawnMenu.Dispose();
                SpawnMenu = null;
            }

            if (SpawnCatalog != null)
            {
                SpawnCatalog.Dispose();
                SpawnCatalog = null;
            }

            if (LevelMenu != null)
            {
                LevelMenu.Dispose();
                LevelMenu = null;
            }

            GameLanguage.Detach();
            Orientation = null;
        }

        /// <summary>
        /// The level button hook has no stable name to patch by, so it is looked up and patched by
        /// hand. A build without a match loses the level names and keeps everything else.
        /// </summary>
        private void PatchLevelButtons()
        {
            MethodInfo target = ChapterPanelPatches.FindLevelButtonBuilder();
            if (target == null)
            {
                Log.LogWarning(
                    "The level list builder was not found in this game build; "
                    + "level buttons keep the game's identifier line only.");
                return;
            }

            harmony.Patch(
                target,
                postfix: new HarmonyMethod(
                    typeof(ChapterPanelPatches),
                    nameof(ChapterPanelPatches.LevelButtonsCreatedPostfix)));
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
                + "and while the level select list is open the game's own cancel handling closes the list first. "
                + "While the search box has focus Escape leaves the search box first. Backspace never closes "
                + "anything; the game binds it to the same cancel, but it stays plain text editing.");

            ShowEveryItem = Config.Bind(
                "2 - Menu",
                "ShowEveryItem",
                true,
                "The spawn menu lists every item in the game's item registry. Vanilla builds the list "
                + "from the items tagged for it and then drops the ones whose data still says they are "
                + "not part of the early access build, which hides items that have long since shipped "
                + "(Dinner Jacket among them). Items the game leaves out on purpose, such as weapons "
                + "flagged as not usable by the player, stay out. Turn this off for the vanilla list. "
                + "The menu is built once per game session, so a change applies from the next session.");

            LocalizeItemNames = Config.Bind(
                "2 - Menu",
                "LocalizeItemNames",
                true,
                "Spawn menu item buttons show the item name in the language the game is set to, "
                + "the same name the inventory shows. Turn this off to see the authoring names instead.");

            SearchEveryLanguage = Config.Bind(
                "2 - Menu",
                "SearchEveryLanguage",
                true,
                "The spawn menu search finds an item by its name in any language the game has loaded, "
                + "as well as by its internal asset name. Turn this off to search the visible names only.");

            PinyinSearch = Config.Bind(
                "2 - Menu",
                "PinyinSearch",
                true,
                "The spawn menu search also matches Chinese names by how they are pronounced, typed "
                + "the way a Chinese keyboard is typed: full syllables (shouqiang), initials (sq), "
                + "the two mixed (shouq), and characters with several readings match on any of them. "
                + "Only applies to a query typed in latin letters.");

            ShowLevelNames = Config.Bind(
                "2 - Menu",
                "ShowLevelNames",
                true,
                "Level select buttons get a second line with the level name the player sees in game, "
                + "in the language the game is set to. The first line keeps the level identifier.");

            VerboseLogging = Config.Bind(
                "3 - Diagnostics",
                "VerboseLogging",
                false,
                "Log every camera hand-over, overlay close and localization pass. "
                + "Diagnostics only - does not change behaviour.");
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
