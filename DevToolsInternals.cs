using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using PerfectRandom.Sulfur.Core;
using PerfectRandom.Sulfur.Core.DevTools;
using PerfectRandom.Sulfur.Core.Items;
using PerfectRandom.Sulfur.Core.Movement;
using TMPro;
using UnityEngine;

namespace DevModeQoL
{
    /// <summary>
    /// Single place where this plugin reaches into <see cref="DevToolsManager"/> and
    /// <see cref="SelectorButton"/> state that the game does not expose publicly. Every accessor
    /// degrades to "unknown" instead of throwing, so a changed game build can only cost a fallback,
    /// never a crash.
    /// </summary>
    internal static class DevToolsInternals
    {
        private static FieldInfo cameraControllerField;
        private static FieldInfo levelPanelField;
        private static FieldInfo selectorButtonsField;
        private static FieldInfo selectedTextField;
        private static FieldInfo filterInputFieldField;
        private static FieldInfo itemListsField;
        private static MethodInfo addToItemListMethod;
        private static FieldInfo selectorItemField;
        private static FieldInfo selectorItemNameField;
        private static FieldInfo selectorTextField;
        private static bool resolved;

        /// <summary>The dev camera controller as referenced by the manager itself.</summary>
        internal static ExtendedCameraController GetCameraController(DevToolsManager manager)
        {
            Resolve();

            if (manager == null || cameraControllerField == null)
            {
                return null;
            }

            try
            {
                return cameraControllerField.GetValue(manager) as ExtendedCameraController;
            }
            catch (Exception exception)
            {
                Plugin.Log.LogWarning("Could not read the dev camera controller: " + exception.Message);
                return null;
            }
        }

        /// <summary>
        /// Whether the level select list is currently open. Returns null when the state cannot be
        /// determined; callers must then leave the game's own cancel handling alone.
        /// </summary>
        internal static bool? IsLevelSelectOpen(DevToolsManager manager)
        {
            Resolve();

            if (manager == null || levelPanelField == null)
            {
                return null;
            }

            try
            {
                Transform levelPanel = levelPanelField.GetValue(manager) as Transform;
                if (levelPanel == null)
                {
                    return null;
                }

                return levelPanel.gameObject.activeSelf;
            }
            catch (Exception exception)
            {
                Plugin.Log.LogWarning("Could not read the level select state: " + exception.Message);
                return null;
            }
        }

        /// <summary>
        /// Every spawn menu button the game built, or null when the list cannot be read. The list
        /// instance is the manager's own, so it must be treated as read-only.
        /// </summary>
        internal static List<SelectorButton> GetSelectorButtons(DevToolsManager manager)
        {
            Resolve();

            if (manager == null || selectorButtonsField == null)
            {
                return null;
            }

            try
            {
                return selectorButtonsField.GetValue(manager) as List<SelectorButton>;
            }
            catch (Exception exception)
            {
                Plugin.Log.LogWarning("Could not read the spawn menu buttons: " + exception.Message);
                return null;
            }
        }

        /// <summary>The spawn menu's search box.</summary>
        internal static TMP_InputField GetFilterField(DevToolsManager manager)
        {
            Resolve();

            if (manager == null || filterInputFieldField == null)
            {
                return null;
            }

            try
            {
                return filterInputFieldField.GetValue(manager) as TMP_InputField;
            }
            catch (Exception exception)
            {
                Plugin.Log.LogWarning("Could not read the spawn menu search box: " + exception.Message);
                return null;
            }
        }

        /// <summary>The label above the spawn menu that names the currently selected entry.</summary>
        internal static TextMeshProUGUI GetSelectedLabel(DevToolsManager manager)
        {
            Resolve();

            if (manager == null || selectedTextField == null)
            {
                return null;
            }

            try
            {
                return selectedTextField.GetValue(manager) as TextMeshProUGUI;
            }
            catch (Exception exception)
            {
                Plugin.Log.LogWarning("Could not read the selected entry label: " + exception.Message);
                return null;
            }
        }

        /// <summary>
        /// The items the manager will turn into spawn menu buttons, grouped by the category name
        /// it filed them under. The dictionary instance is the manager's own: entries may be added
        /// through <see cref="AddToItemList"/>, but nothing else about it is ours to change.
        /// </summary>
        internal static Dictionary<string, Dictionary<ItemId, ItemDefinition>> GetItemLists(
            DevToolsManager manager)
        {
            Resolve();

            if (manager == null || itemListsField == null)
            {
                return null;
            }

            try
            {
                return itemListsField.GetValue(manager)
                    as Dictionary<string, Dictionary<ItemId, ItemDefinition>>;
            }
            catch (Exception exception)
            {
                Plugin.Log.LogWarning("Could not read the spawn menu item lists: " + exception.Message);
                return null;
            }
        }

        /// <summary>
        /// Files one item under the category the game itself would give it. The game applies its
        /// own rules here, including the ones that leave an item out on purpose, and ignores an
        /// item it has already filed.
        /// </summary>
        internal static void AddToItemList(DevToolsManager manager, ItemDefinition item)
        {
            Resolve();

            if (manager == null || item == null || addToItemListMethod == null)
            {
                return;
            }

            try
            {
                addToItemListMethod.Invoke(manager, new object[] { item });
            }
            catch (Exception exception)
            {
                // One item the game cannot categorise must not cost the whole spawn menu.
                Plugin.Log.LogWarning(
                    "Could not add '" + item.name + "' to the spawn menu: " + exception.Message);
            }
        }

        /// <summary>
        /// The item a spawn menu button stands for, or null when the button stands for something
        /// else (a unit, an attribute, a mutation) or when the field cannot be read.
        /// </summary>
        internal static ItemDefinition GetSelectorItem(SelectorButton button)
        {
            Resolve();

            if (button == null || selectorItemField == null)
            {
                return null;
            }

            try
            {
                return selectorItemField.GetValue(button) as ItemDefinition;
            }
            catch (Exception exception)
            {
                Plugin.Log.LogWarning("Could not read a spawn menu button's item: " + exception.Message);
                return null;
            }
        }

        /// <summary>The label a spawn menu button draws its name in.</summary>
        internal static TextMeshProUGUI GetSelectorLabel(SelectorButton button)
        {
            Resolve();

            if (button == null || selectorTextField == null)
            {
                return null;
            }

            try
            {
                return selectorTextField.GetValue(button) as TextMeshProUGUI;
            }
            catch (Exception exception)
            {
                Plugin.Log.LogWarning("Could not read a spawn menu button's label: " + exception.Message);
                return null;
            }
        }

        /// <summary>
        /// The name the game's own filter matches a spawn menu button on. Kept in step with the
        /// visible label so the game keeps filtering on what the player can read.
        /// </summary>
        internal static void SetSelectorSearchName(SelectorButton button, string searchName)
        {
            Resolve();

            if (button == null || selectorItemNameField == null || string.IsNullOrEmpty(searchName))
            {
                return;
            }

            try
            {
                selectorItemNameField.SetValue(button, searchName);
            }
            catch (Exception exception)
            {
                Plugin.Log.LogWarning("Could not rename a spawn menu button: " + exception.Message);
            }
        }

        private static void Resolve()
        {
            if (resolved)
            {
                return;
            }

            resolved = true;

            cameraControllerField = AccessTools.Field(typeof(DevToolsManager), "cameraController");
            if (cameraControllerField == null)
            {
                Plugin.Log.LogWarning("DevToolsManager.cameraController not found; using component lookup only.");
            }

            levelPanelField = AccessTools.Field(typeof(DevToolsManager), "levelPanel");
            if (levelPanelField == null)
            {
                Plugin.Log.LogWarning("DevToolsManager.levelPanel not found; Escape will not close the spawn menu.");
            }

            selectorButtonsField = AccessTools.Field(typeof(DevToolsManager), "selectorButtons");
            if (selectorButtonsField == null)
            {
                Plugin.Log.LogWarning("DevToolsManager.selectorButtons not found; spawn menu names stay untranslated.");
            }

            selectedTextField = AccessTools.Field(typeof(DevToolsManager), "selectedText");
            if (selectedTextField == null)
            {
                Plugin.Log.LogWarning("DevToolsManager.selectedText not found; the selected entry stays untranslated.");
            }

            filterInputFieldField = AccessTools.Field(typeof(DevToolsManager), "filterInputField");
            if (filterInputFieldField == null)
            {
                Plugin.Log.LogWarning(
                    "DevToolsManager.filterInputField not found; Backspace will clear the search box.");
            }

            itemListsField = AccessTools.Field(typeof(DevToolsManager), "itemListsByCategory");
            addToItemListMethod = AccessTools.Method(
                typeof(DevToolsManager), "AddToItemList", new[] { typeof(ItemDefinition) });
            if (itemListsField == null || addToItemListMethod == null)
            {
                Plugin.Log.LogWarning(
                    "DevToolsManager item list internals not found; the spawn menu keeps the "
                    + "game's own item list.");
            }

            selectorItemField = AccessTools.Field(typeof(SelectorButton), "item");
            selectorItemNameField = AccessTools.Field(typeof(SelectorButton), "itemName");
            selectorTextField = AccessTools.Field(typeof(SelectorButton), "text");
            if (selectorItemField == null || selectorItemNameField == null || selectorTextField == null)
            {
                Plugin.Log.LogWarning("SelectorButton internals not found; spawn menu names stay untranslated.");
            }
        }
    }
}
