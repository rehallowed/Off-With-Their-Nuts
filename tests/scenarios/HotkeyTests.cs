using BepInEx.Configuration;
using BepInEx.Logging;
using OffWithTheirNuts.Tests.Helpers;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace OffWithTheirNuts.Tests.Scenarios {
    internal static class HotkeyTests {
        internal static void CheckRegistrationAndRecovery() {
            var logger = new ManualLogSource();
            Character selectedTarget = null;
            Player previousPlayer = Player.m_localPlayer;
            var binding = new KeyboardShortcut(
                mainKey: KeyCode.U,
                modifiers: new[] { KeyCode.LeftShift }
            );
            using var hotkey = new SterilizationHotkey(
                restrictionsActive: () => true,
                onTargetSelected: target => selectedTarget = target,
                logger: logger
            );
            try {
                InputAction previousAction = InputAction.LastCreated;
                SystemInfo.graphicsDeviceType = GraphicsDeviceType.Null;
                hotkey.Refresh(binding);
                Expect.Equal(
                    scenario: "A headless server does not register an action",
                    expected: previousAction,
                    actual: InputAction.LastCreated
                );
                Expect.Equal(
                    scenario: "A headless server does not log a registration warning",
                    expected: 0,
                    actual: logger.Warnings.Count
                );

                SystemInfo.graphicsDeviceType = GraphicsDeviceType.Metal;
                InputAction.FailOnEnable = true;
                hotkey.Refresh(binding);
                Expect.True(
                    scenario: "A failed action is disposed and unsubscribed",
                    condition: InputAction.LastCreated.IsDisposed && !InputAction.LastCreated.HasHandler
                );
                Expect.Equal(
                    scenario: "A failed action has no shortcut label",
                    expected: null,
                    actual: hotkey.ShortcutLabel
                );
                Expect.True(
                    scenario: "The warning includes the shortcut and the cause",
                    condition: logger.Warnings.Count == 1 &&
                               logger.Warnings[0].Contains("sterilization shortcut (U)") &&
                               logger.Warnings[0].Contains("Input action could not be enabled")
                );

                InputAction.FailOnEnable = false;
                hotkey.Refresh(new KeyboardShortcut(KeyCode.Unsupported));
                Expect.True(
                    scenario: "A key without a Valheim input path is reported",
                    condition: logger.Warnings.Count == 2 &&
                               logger.Warnings[1].Contains("Valheim has no input path for Unsupported")
                );

                previousAction = InputAction.LastCreated;
                var unsupportedModifier = new KeyboardShortcut(
                    mainKey: KeyCode.U,
                    modifiers: new[] { KeyCode.LeftShift, KeyCode.Unsupported }
                );
                hotkey.Refresh(unsupportedModifier);
                Expect.Equal(
                    scenario: "An unsupported modifier prevents action creation",
                    expected: previousAction,
                    actual: InputAction.LastCreated
                );
                Expect.Equal(
                    scenario: "An unsupported modifier leaves the shortcut label empty",
                    expected: null,
                    actual: hotkey.ShortcutLabel
                );
                Expect.True(
                    scenario: "A modifier without a Valheim input path is reported",
                    condition: logger.Warnings.Count == 3 &&
                               logger.Warnings[2].Contains("Valheim does not support the modifier Unsupported")
                );

                hotkey.Refresh(binding);
                Expect.Equal(
                    scenario: "Registration can be retried after failure",
                    expected: "LeftShift + U",
                    actual: hotkey.ShortcutLabel
                );
                Expect.Equal(
                    scenario: "Successful registration does not log a warning",
                    expected: 3,
                    actual: logger.Warnings.Count
                );

                var target = new Character();
                Player.m_localPlayer = new Player { Hovered = target };
                InputAction.LastCreated.Press();
                Expect.Equal(
                    scenario: "The registered shortcut can select a target",
                    expected: target,
                    actual: selectedTarget
                );
            } finally {
                Player.m_localPlayer = previousPlayer;
                SystemInfo.graphicsDeviceType = GraphicsDeviceType.Null;
                InputAction.FailOnEnable = false;
            }
        }
    }
}
