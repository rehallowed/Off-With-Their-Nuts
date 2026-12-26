using System;
using System.Collections.Generic;
using UnityEngine;

namespace BepInEx.Configuration {
    internal readonly struct KeyboardShortcut {
        internal KeyboardShortcut(KeyCode mainKey, params KeyCode[] modifiers) {
            MainKey = mainKey;
            Modifiers = modifiers;
        }

        internal KeyCode MainKey { get; }
        internal IEnumerable<KeyCode> Modifiers { get; }

        public override string ToString() => MainKey.ToString();
    }
}

namespace BepInEx.Logging {
    internal sealed class ManualLogSource {
        internal List<string> Warnings { get; } = new List<string>();

        internal void LogWarning(string message) {
            Warnings.Add(message);
        }
    }
}

namespace UnityEngine {
    internal enum KeyCode {
        None,
        U,
        LeftShift,
        Unsupported
    }

    internal enum CursorLockMode {
        Locked
    }

    internal static class Cursor {
        internal static CursorLockMode lockState => CursorLockMode.Locked;
    }

    internal static class Application {
        internal static bool isFocused => true;
    }

    internal static class SystemInfo {
        internal static Rendering.GraphicsDeviceType graphicsDeviceType { get; set; }
    }
}

namespace UnityEngine.Rendering {
    internal enum GraphicsDeviceType {
        Null,
        Metal
    }
}

namespace UnityEngine.InputSystem {
    internal enum InputActionType {
        Button
    }

    internal sealed class InputAction : IDisposable {
        internal readonly struct CallbackContext {
        }

        internal InputAction(string name, InputActionType type, string binding) {
            LastCreated = this;
        }

        internal static InputAction LastCreated { get; private set; }
        internal static bool FailOnEnable { get; set; }
        internal bool IsDisposed { get; private set; }
        internal bool HasHandler => performed != null;
        internal event Action<CallbackContext> performed;

        internal void Enable() {
            if (FailOnEnable) {
                throw new InvalidOperationException("Input action could not be enabled.");
            }
        }

        internal void Press() => performed?.Invoke(default);

        public void Dispose() {
            IsDisposed = true;
        }
    }
}

internal static class ZInput {
    internal static bool GetKey(KeyCode key, bool logWarning) => true;

    internal static bool IsKeyCodeValid(KeyCode key) => key != KeyCode.None;

    private static string KeyCodeToPath(KeyCode key, bool logWarning) {
        return key switch {
            KeyCode.U => "<Keyboard>/u",
            KeyCode.LeftShift => "<Keyboard>/leftShift",
            _ => "<Keyboard>/None"
        };
    }
}
