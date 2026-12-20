using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEditor;
using Unity.Pipeline.Scripting;
using UnityEngine;
using UnityEngine.InputSystem;

public static class ReadVerificationState
{
    private const string InputRestoreKey = "TrashHunter.ItemRoute.Input";

    private sealed class InputSnapshot
    {
        public Dictionary<int, bool> Devices;
        public int? KeyboardId;
        public int? MouseId;
        public InputSettings.BackgroundBehavior Background;
        public InputSettings.EditorInputBehaviorInPlayMode EditorInput;
    }

    public static object CaptureInput()
    {
        RequireEditMode();
        if (SessionState.GetString(InputRestoreKey, "") != "")
            RestoreInput();

        var snapshot = new InputSnapshot
        {
            Devices = InputSystem.devices.Where(IsKeyboardOrMouse).ToDictionary(d => d.deviceId, d => d.enabled),
            KeyboardId = Keyboard.current?.deviceId,
            MouseId = Mouse.current?.deviceId,
            Background = InputSystem.settings.backgroundBehavior,
            EditorInput = InputSystem.settings.editorInputBehaviorInPlayMode
        };
        SessionState.SetString(InputRestoreKey, JsonConvert.SerializeObject(snapshot));
        return snapshot;
    }

    public static object RestoreInput()
    {
        RequireEditMode();
        var saved = SessionState.GetString(InputRestoreKey, "");
        if (saved == "")
            return new { restored = false };

        var snapshot = JsonConvert.DeserializeObject<InputSnapshot>(saved);
        InputSystem.settings.backgroundBehavior = snapshot.Background;
        InputSystem.settings.editorInputBehaviorInPlayMode = snapshot.EditorInput;
        foreach (var device in InputSystem.devices.Where(IsKeyboardOrMouse).ToArray())
        {
            if (snapshot.Devices.TryGetValue(device.deviceId, out var enabled))
            {
                if (enabled && !device.enabled) InputSystem.EnableDevice(device);
                if (!enabled && device.enabled) InputSystem.DisableDevice(device);
            }
            else if (!device.native)
            {
                InputSystem.RemoveDevice(device);
            }
        }

        foreach (var device in InputSystem.devices.Where(d => d.enabled))
        {
            if (device.deviceId == snapshot.KeyboardId || device.deviceId == snapshot.MouseId)
                device.MakeCurrent();
        }

        var restoredDevices = InputSystem.devices.Where(IsKeyboardOrMouse).ToArray();
        if (restoredDevices.Any(device => snapshot.Devices.TryGetValue(device.deviceId, out var enabled)
                ? device.enabled != enabled : !device.native))
            throw new InvalidOperationException("Verification input devices were not restored.");

        SessionState.EraseString(InputRestoreKey);
        return new { restored = true, devices = restoredDevices
            .Select(d => new { d.deviceId, d.name, d.native, d.enabled }).ToArray() };
    }

    private static bool IsKeyboardOrMouse(InputDevice device) => device is Keyboard or Mouse;

    private static void RequireEditMode()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Input restoration requires Edit Mode.");
    }

    public static object AutoTick()
    {
        var type = AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType("Unity.Pipeline.Editor.Commands.AutoTickCommand"))
            .Single(candidate => candidate != null);
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        return new
        {
            enabled = (bool)type.GetProperty("IsEnabled", flags).GetValue(null),
            intervalMs = (long)type.GetProperty("CurrentIntervalMs", flags).GetValue(null)
        };
    }

    public static async Task<object> Frames()
    {
        if (!Application.isPlaying)
            throw new InvalidOperationException("Frame verification requires Play Mode.");
        var first = Time.frameCount;
        await Wait.Until(() => Time.frameCount > first, timeoutMs: 12000,
            because: "the verification player advances frames");
        return new { frames = Time.frameCount - first };
    }
}
