using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OffWithTheirNuts {
    internal sealed class SterilizationHotkey : IDisposable {
        private readonly Func<bool> restrictionsActive;
        private readonly Action<Character> onTargetSelected;
        private readonly ManualLogSource logger;
        private Func<Player, bool> takeInput;
        private Func<KeyCode, bool, string> keyPath;
        private InputAction shortcutAction;
        private KeyCode[] shortcutModifiers;

        internal string ShortcutLabel { get; private set; }

        internal SterilizationHotkey(
            Func<bool> restrictionsActive,
            Action<Character> onTargetSelected,
            ManualLogSource logger
        ) {
            this.restrictionsActive = restrictionsActive;
            this.onTargetSelected = onTargetSelected;
            this.logger = logger;
        }

        internal void Refresh(KeyboardShortcut binding) {
            if (!restrictionsActive() || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) {
                Dispose();
                return;
            }
            if (shortcutAction != null || binding.MainKey == KeyCode.None) {
                return;
            }

            try {
                RegisterShortcut(binding);
            } catch (Exception error) {
                logger.LogWarning($"Could not register the sterilization shortcut ({binding}). {error}");
            }
        }

        private void RegisterShortcut(KeyboardShortcut binding) {
            takeInput ??= CreateInputDelegate<Func<Player, bool>>(
                declaringType: typeof(Player),
                methodName: "TakeInput",
                parameters: Type.EmptyTypes
            );
            keyPath ??= CreateInputDelegate<Func<KeyCode, bool, string>>(
                declaringType: typeof(ZInput),
                methodName: "KeyCodeToPath",
                parameters: new[] { typeof(KeyCode), typeof(bool) }
            );

            string path = keyPath(
                arg1: binding.MainKey,
                arg2: false
            );
            if (!IsInputPathValid(path)) {
                throw new InvalidOperationException($"Valheim has no input path for {binding.MainKey}.");
            }

            KeyCode[] modifiers = new List<KeyCode>(binding.Modifiers).ToArray();
            foreach (KeyCode modifier in modifiers) {
                string modifierPath = keyPath(
                    arg1: modifier,
                    arg2: false
                );
                if (!ZInput.IsKeyCodeValid(modifier) || !IsInputPathValid(modifierPath)) {
                    throw new InvalidOperationException($"Valheim does not support the modifier {modifier}.");
                }
            }

            string mainKeyLabel = binding.MainKey.ToString();
            string modifierLabel = string.Join(
                separator: " + ",
                values: modifiers
            );
            shortcutAction = new InputAction(
                name: Constants.PluginId,
                type: InputActionType.Button,
                binding: path
            );
            shortcutModifiers = modifiers;
            try {
                shortcutAction.performed += OnShortcutPressed;
                shortcutAction.Enable();
            } catch {
                Dispose();
                throw;
            }

            ShortcutLabel = modifierLabel.Length == 0 ? mainKeyLabel : modifierLabel + " + " + mainKeyLabel;
        }

        private static bool IsInputPathValid(string path) {
            return !string.IsNullOrEmpty(path) && !path.EndsWith(
                value: "/None",
                comparisonType: StringComparison.OrdinalIgnoreCase
            );
        }

        private static T CreateInputDelegate<T>(Type declaringType, string methodName, Type[] parameters)
            where T : Delegate {
            MethodInfo method = AccessTools.DeclaredMethod(
                type: declaringType,
                name: methodName,
                parameters: parameters
            );
            if (method == null) {
                throw new MissingMethodException(
                    className: declaringType.FullName,
                    methodName: methodName
                );
            }

            return (T)Delegate.CreateDelegate(
                type: typeof(T),
                method: method
            );
        }

        public void Dispose() {
            ShortcutLabel = null;
            InputAction action = shortcutAction;
            shortcutAction = null;
            if (action == null) {
                return;
            }

            action.performed -= OnShortcutPressed;
            action.Dispose();
        }

        private void OnShortcutPressed(InputAction.CallbackContext context) {
            Player player = Player.m_localPlayer;
            bool shouldIgnoreInput = !restrictionsActive() || player == null || !Application.isFocused ||
                Cursor.lockState != CursorLockMode.Locked || !takeInput(player);
            if (shouldIgnoreInput) {
                return;
            }

            foreach (KeyCode modifier in shortcutModifiers) {
                bool isModifierPressed = ZInput.GetKey(
                    key: modifier,
                    logWarning: false
                );
                if (!isModifierPressed) {
                    return;
                }
            }

            Character target = player.GetHoverCreature();
            if (target != null) {
                onTargetSelected(target);
            }
        }
    }
}
