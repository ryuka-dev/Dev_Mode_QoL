using System;
using PerfectRandom.Sulfur.Core;
using PerfectRandom.Sulfur.Core.DevTools;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace DevModeQoL
{
    /// <summary>
    /// Lets Escape leave the developer overlay, which vanilla only closes with F3.
    ///
    /// The overlay has two input situations. In free camera mode the game disables both the OnFoot
    /// and the UI action maps, so Escape is unused and this plugin owns it through its own action.
    /// With the spawn menu open the UI map is active and Escape already reaches the game as
    /// <see cref="DevToolsManager.SpecialCancel"/>, so that event is used instead of a second key
    /// reader. Escape then peels off one layer at a time: level select, spawn menu, overlay.
    ///
    /// That game event is also reached from Backspace, which the game binds to the same UI cancel.
    /// Backspace never peels off a layer here - that is Escape's job - and in the spawn menu's
    /// search box it is stopped from reaching the field as a cancel at all, so it deletes one
    /// character instead of throwing away everything typed so far. Escape does reach a focused
    /// field, which uses it to stop editing before Escape starts peeling off menu layers.
    /// </summary>
    internal sealed class DevToolsEscapeInput : IDisposable
    {
        private InputAction closeAction;

        /// <summary>Mirrors DevToolsManager.optionsShown, tracked from the game's own calls.</summary>
        private bool spawnMenuOpen;

        /// <summary>Frame of the last cancel the game routed to us, used to not act on it twice.</summary>
        private int lastCancelFrame = -1;

        public void Initialize()
        {
            if (closeAction != null)
            {
                return;
            }

            // Kept enabled for the plugin's lifetime: every close path checks the overlay state
            // anyway, and never touching the enabled flag from inside an input callback keeps the
            // action out of the game's own map enable/disable sequence.
            closeAction = new InputAction("DevModeQoL/CloseDevTools", InputActionType.Button, "<Keyboard>/escape");
            closeAction.performed += OnClosePerformed;
            closeAction.Enable();
        }

        /// <summary>Free camera state changed; the spawn menu is closed in both cases.</summary>
        public void OnFreeCameraStateChanged()
        {
            spawnMenuOpen = false;
        }

        /// <summary>The game opened the spawn menu, which only happens while the overlay is up.</summary>
        public void OnSpawnMenuOpened(DevToolsManager manager)
        {
            spawnMenuOpen = manager != null && manager.shouldShow;
        }

        /// <summary>The game closed the spawn menu.</summary>
        public void OnSpawnMenuClosed()
        {
            spawnMenuOpen = false;
        }

        /// <summary>
        /// The game's dev tools cancel, reached from Escape while the spawn menu is open. Vanilla
        /// closes the level select list here and ignores everything else; the spawn menu itself is
        /// the next layer out.
        /// </summary>
        public void OnCancel(DevToolsManager manager, bool byGamepad)
        {
            if (byGamepad || manager == null || !manager.shouldShow)
            {
                return;
            }

            lastCancelFrame = Time.frameCount;

            if (!Plugin.CloseWithEscape.Value)
            {
                return;
            }

            // Backspace only reaches this event because the game binds it to the same UI cancel as
            // Escape. Peeling off a menu layer is Escape's job; Backspace is only ever text
            // editing. The game's own handling still runs, so Backspace keeps closing the level
            // select list exactly as it did before this plugin.
            if (IsBackspaceCancel())
            {
                return;
            }

            // Escape while a text field has focus belongs to the field, which uses it to stop
            // editing. Only once the field has let go does Escape peel off a menu layer.
            if (IsTypingInTextField())
            {
                return;
            }

            // Unknown or open: the level select list is the innermost layer and the game closes it.
            if (DevToolsInternals.IsLevelSelectOpen(manager) != false)
            {
                return;
            }

            Plugin.LogVerbose("Escape closed the dev tools spawn menu.");
            manager.HideOptions();
        }

        /// <summary>
        /// Whether a cancel aimed at <paramref name="field"/> is really just Backspace editing text
        /// and must not be treated as a cancel at all.
        ///
        /// A text field reads a cancel as "stop editing and put back the text you started with".
        /// That is what Escape should do, but the game binds Backspace to the same UI cancel, so in
        /// the spawn menu's search box one Backspace threw away everything typed so far instead of
        /// deleting one character. The field deletes that character on its own; all that is needed
        /// is for the cancel not to undo it.
        ///
        /// Only the developer overlay's own search box is answered for, so every other text field
        /// in the game keeps the behaviour it has.
        /// </summary>
        public bool IsBackspaceEditingText(TMP_InputField field)
        {
            if (field == null)
            {
                return false;
            }

            if (!IsBackspaceCancel())
            {
                return false;
            }

            DevToolsManager manager = StaticInstance<DevToolsManager>.Instance;
            if (manager == null || !manager.shouldShow)
            {
                return false;
            }

            return ReferenceEquals(DevToolsInternals.GetFilterField(manager), field);
        }

        /// <summary>
        /// Whether the cancel being handled came from Backspace rather than from Escape. Returns
        /// false whenever that cannot be told apart - no keyboard, a gamepad button, or Escape held
        /// down as well - so an uncertain cancel keeps the behaviour it already had.
        /// </summary>
        private static bool IsBackspaceCancel()
        {
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && keyboard.backspaceKey.isPressed && !keyboard.escapeKey.isPressed;
        }

        /// <summary>
        /// Whether keyboard input currently belongs to a text field, such as the spawn menu's
        /// filter box. The event system owns that answer: a focused input field is the selected
        /// object for as long as it takes input.
        /// </summary>
        private static bool IsTypingInTextField()
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                return false;
            }

            GameObject selected = eventSystem.currentSelectedGameObject;
            if (selected == null)
            {
                return false;
            }

            TMP_InputField field = selected.GetComponent<TMP_InputField>();
            return field != null && field.isFocused;
        }

        private void OnClosePerformed(InputAction.CallbackContext context)
        {
            if (!Plugin.CloseWithEscape.Value)
            {
                return;
            }

            DevToolsManager manager = StaticInstance<DevToolsManager>.Instance;
            if (manager == null || !manager.shouldShow)
            {
                return;
            }

            // With the spawn menu open the same Escape press is already handled as a cancel. The
            // frame check covers the case where that cancel ran first and cleared the menu flag.
            if (spawnMenuOpen || lastCancelFrame == Time.frameCount)
            {
                return;
            }

            Plugin.LogVerbose("Escape closed the developer overlay.");
            manager.Toggle(byGamepad: false);
        }

        public void Dispose()
        {
            if (closeAction == null)
            {
                return;
            }

            closeAction.performed -= OnClosePerformed;
            if (closeAction.enabled)
            {
                closeAction.Disable();
            }

            closeAction.Dispose();
            closeAction = null;
        }
    }
}
