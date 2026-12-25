using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TrashHunter;
using Unity.Pipeline.Scripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

public static class CheckYardContainerService
{
    public static object PrepareRoute() => CheckYardContainer.Prepare("ContainerSearch");
    public static Task<object> RunRoute() => CheckYardContainer.Run("ContainerSearch");
    public static void Restore() => CheckYardContainer.Restore();
}

public static class CheckYardContainerWorkshop
{
    public static object PrepareRoute() => CheckYardContainer.Prepare("SecondYard");
    public static Task<object> RunRoute() => CheckYardContainer.Run("SecondYard");
    public static void Restore() => CheckYardContainer.Restore();
}

public static class CheckYardContainerResidential
{
    public static object PrepareRoute() => CheckYardContainer.Prepare("ResidentialYard");
    public static Task<object> RunRoute() => CheckYardContainer.Run("ResidentialYard");
    public static void Restore() => CheckYardContainer.Restore();
}

public static class CheckYardContainer
{
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.YardContainerRoute";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static object Prepare(string scene)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Environment.GetCommandLineArgs().Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"))
            throw new InvalidOperationException("Prepare an isolated fixture in Edit Mode.");

        var fixture = scene switch
        {
            "ResidentialYard" => "gp070-departure",
            "SecondYard" => "gp010-SecondYard",
            _ => "gp010-ContainerSearch"
        };
        var envelope = JObject.Parse(File.ReadAllText("AgentScripts/Fixtures/" + fixture + ".json"));
        if (scene == "ResidentialYard")
        {
            var payload = JObject.Parse((string)envelope["payload"]);
            payload["hasResidentialAccess"] = true;
            var json = payload.ToString(Formatting.None);
            using var sha = SHA256.Create();
            envelope["payload"] = json;
            envelope["checksum"] = Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(json)));
        }
        var folder = Path.GetFullPath("Logs/ItemRoutes/YardContainer-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "slot.json"), envelope.ToString(Formatting.None));
        SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
        {
            Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
            AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
        }));
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, "ru");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        return new { folder };
    }

    public static void Restore()
    {
        var saved = SessionState.GetString(RestoreKey, "");
        if (saved == "")
            return;
        var previous = JsonConvert.DeserializeObject<string[]>(saved);
        Environment.SetEnvironmentVariable(SaveDir, previous[0]);
        Environment.SetEnvironmentVariable(Locale, previous[1]);
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous[2])
            ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous[2]);
        SessionState.EraseString(RestoreKey);
    }

    public static async Task<object> Run(string scene)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        if (!Application.isPlaying || folder == null ||
            !folder.StartsWith(Path.GetFullPath("Logs/ItemRoutes/YardContainer-"), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Expected an isolated container route.");

        var settings = InputSystem.settings;
        var background = settings.backgroundBehavior;
        var editorInput = settings.editorInputBehaviorInPlayMode;
        var physical = InputSystem.devices.Where(device => device.enabled && device is (Keyboard or Mouse)).ToArray();
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        foreach (var device in physical)
            InputSystem.DisableDevice(device);
        var keys = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        GameObject marker = null;
        var checks = new List<string>();
        var started = Time.frameCount;
        try
        {
            if (scene == "ResidentialYard")
            {
                SettlementSession home = null;
                await Wait.Until(() => (home = Object.FindAnyObjectByType<SettlementSession>()) != null && HasControl(home));
                await Tap(Key.Enter);
                var coordinator = Field(home, "scenes");
                coordinator.GetType().GetMethod("DepartResidential", Members).Invoke(coordinator, null);
            }
            SearchSession session = null;
            await Wait.Until(() =>
            {
                session = Object.FindAnyObjectByType<SearchSession>();
                return session != null && HasControl(session);
            });
            Check(session.gameObject.scene.name == scene, "Loaded " + scene + " from " + session.gameObject.scene.name + ".");
            var state = (GameState)Field(session, "state");
            var player = (SearchPlayer)Field(session, "player");
            var view = player.ViewCamera.transform;
            var shell = GameObject.Find("Search container shell");
            Check(shell != null && shell.GetComponentsInChildren<MeshRenderer>().Single().enabled,
                "The replacement shell is enabled.");
            if (Field(session, "mode").ToString() == "Continue")
                await Tap(Key.Enter);
            Check(Field(session, "mode").ToString() == "Search", "The yard is playable.");
            if (Cursor.lockState != CursorLockMode.Locked)
                await MouseButtons(1);

            marker = new GameObject("Container view position");
            var side = scene == "SecondYard" ? -1 : 1;
            marker.transform.SetPositionAndRotation(new Vector3(side * 3.55f, 0, -3.04f), Quaternion.Euler(0, -side * 40, 0));
            player.Place(marker.transform);
            await Frames();
            await AimAt(new Vector3(.3f, .8f, 1.94f));
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, scene + ".png"));
            await Frames(5);

            var outside = (Transform)Field(session, "outside");
            var inside = (Transform)Field(session, "inside");
            player.Place(outside);
            await Frames();
            await Tap(Key.E);
            Check(player.transform.position.z > .50f, "E enters the skip." +
                $" Marker {outside.position:F2}, player {player.transform.position:F2}, camera {view.position:F2}." +
                $" E down {keys.eKey.isPressed}, frames {Time.frameCount}, first hit {CameraHit()}.");
            var targets = ((SearchItem[])Field(session, "items")).Where(item => item.gameObject.activeInHierarchy &&
                item.Id is not ("sack-a" or "parcel-a" or "crate-a" or "cabinet-a" or "home-tag" or "batch-recorder"));
            var sample = (from item in targets
                          let collider = item.GetComponent<Collider>()
                          where collider != null && collider.enabled
                          from height in new[] { .1f, 0f, -.1f }
                          let point = collider.bounds.center + Vector3.up * height
                          where Physics.Raycast(view.position, point - view.position, out var hit, 2.45f,
                              Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider == collider
                          orderby Vector3.Distance(view.position, point)
                          select (item, collider, point)).FirstOrDefault();
            Check(sample.item != null, $"A loose item is reachable from {player.transform.position:F2} (camera {view.position:F2}).");
            await AimAt(sample.point);
            Physics.Raycast(view.position, view.forward, out var first, 2.45f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Check(first.collider == sample.collider, $"Aimed at {sample.item.Id}, first hit {first.collider?.name}.");
            await Tap(Key.E);
            Check(state.HeldItemId == sample.item.Id, "E takes " + sample.item.Id);
            await AimAt(view.position + new Vector3(0, .8f, 1));
            await Tap(Key.E);
            Check(state.HeldItemId == null, "Released the test item.");
            if (scene == "ContainerSearch")
            {
                marker.transform.SetPositionAndRotation(new Vector3(1.19f, .22f, 1.65f), Quaternion.Euler(0, 68, 0));
                player.Place(marker.transform);
                await Frames();
                await AimAt(new Vector3(2.17f, 1.10f, 2.26f));
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "ContainerSearch-Interior.png"));
                await Frames(5);
            }
            player.Place(inside);
            await Frames();
            await AimAt(view.position + new Vector3(0, 1f, 1));
            await Tap(Key.E);
            Check(player.transform.position.z < 0, "E exits the skip." +
                $" Marker {inside.position:F2}, player {player.transform.position:F2}, camera {view.position:F2}." +
                $" E down {keys.eKey.isPressed}, frames {Time.frameCount}, first hit {CameraHit()}.");
            return new { phase = "route", scene, checks, folder, passed = checks.Count, frames = Time.frameCount - started };

            async Task AimAt(Vector3 point)
            {
                var want = Quaternion.LookRotation(point - view.position).eulerAngles;
                var have = view.eulerAngles;
                mouse.MakeCurrent();
                InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(
                    Mathf.DeltaAngle(have.y, want.y), -Mathf.DeltaAngle(have.x, want.x)) / .11f);
                await Frames();
            }

            string CameraHit() => Physics.Raycast(view.position, view.forward, out var hit, 2.45f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.collider.name : "none";

            async Task Tap(Key key)
            {
                keys.MakeCurrent();
                InputSystem.QueueStateEvent(keys, new KeyboardState(key));
                await Frames();
                InputSystem.QueueStateEvent(keys, new KeyboardState());
                await Frames();
            }

            async Task MouseButtons(ushort buttons)
            {
                mouse.MakeCurrent();
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = buttons });
                await Frames();
                InputSystem.QueueStateEvent(mouse, new MouseState());
                await Frames();
            }
        }
        finally
        {
            InputSystem.RemoveDevice(keys);
            InputSystem.RemoveDevice(mouse);
            foreach (var device in physical)
                InputSystem.EnableDevice(device);
            settings.backgroundBehavior = background;
            settings.editorInputBehaviorInPlayMode = editorInput;
            Object.Destroy(marker);
        }

        void Check(bool success, string message)
        {
            if (!success) throw new InvalidOperationException(string.Join("\n", checks.Append("FAILED: " + message)));
            checks.Add(message);
        }
    }

    private static object Field(object target, string name) => target.GetType().GetField(name, Members).GetValue(target);

    private static bool HasControl(Component session) =>
        Field(session, "state") != null && Field(session, "scenes") is object scenes &&
        (bool)scenes.GetType().GetProperty("HasControl", Members).GetValue(scenes);

    private static async Task Frames(int count = 3)
    {
        var until = Time.frameCount + count;
        await Wait.Until(() => Time.frameCount >= until);
    }
}
