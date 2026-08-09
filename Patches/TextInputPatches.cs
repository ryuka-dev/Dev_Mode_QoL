using System;
using HarmonyLib;
using TMPro;

namespace DevModeQoL.Patches
{
    /// <summary>
    /// Keeps Backspace working as text editing in the developer overlay's search box.
    ///
    /// The patch sits on the text field type every menu in the game uses, so it answers for the
    /// developer overlay's own search box and nothing else, and it gives up and lets the game have
    /// its way the moment anything cannot be determined.
    /// </summary>
    [HarmonyPatch(typeof(TMP_InputField))]
    internal static class TextInputPatches
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(TMP_InputField.OnCancel))]
        private static bool OnCancelPrefix(TMP_InputField __instance)
        {
            if (Plugin.EscapeInput == null)
            {
                return true;
            }

            try
            {
                // Returning false drops the cancel, which leaves the character the field has
                // already deleted deleted.
                return !Plugin.EscapeInput.IsBackspaceEditingText(__instance);
            }
            catch (Exception exception)
            {
                Plugin.Log.LogError("Dev Mode QoL hook 'OnCancel' failed: " + exception);
                return true;
            }
        }
    }
}
