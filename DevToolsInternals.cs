using System;
using System.Reflection;
using HarmonyLib;
using PerfectRandom.Sulfur.Core.DevTools;
using PerfectRandom.Sulfur.Core.Movement;
using UnityEngine;

namespace DevModeQoL
{
    /// <summary>
    /// Single place where this plugin reaches into <see cref="DevToolsManager"/> state that the game
    /// does not expose publicly. Every accessor degrades to "unknown" instead of throwing, so a
    /// changed game build can only cost a fallback, never a crash.
    /// </summary>
    internal static class DevToolsInternals
    {
        private static FieldInfo cameraControllerField;
        private static FieldInfo levelPanelField;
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
        }
    }
}
