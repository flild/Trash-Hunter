using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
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

public static class CheckFD160Grime
{
    public static object PrepareRoute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Environment.GetCommandLineArgs().Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"))
            throw new InvalidOperationException("Prepare the isolated FD-160 slot in Edit Mode.");
        if (SessionState.GetString(RestoreKey, "") == "")
            SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
            {
                Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
                AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
            }));
        var folder = Path.GetFullPath($"Logs/ItemRoutes/FD160-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        File.Copy("AgentScripts/Fixtures/gp070-departure.json", Path.Combine(folder, "slot.json"));
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, "ru");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        var slot = Path.Combine(Environment.GetEnvironmentVariable("TRASH_HUNTER_EDITOR_SAVE_DIR"), "slot.json");
        var wrapper = JObject.Parse(File.ReadAllText(slot));
        var data = JObject.Parse((string)wrapper["payload"]);
        data["hasWorkbench"] = true;
        data["homeWater"] = 2;
        data["home"] = new JArray(
            Stock(1, "lamp-intact", "filipych", 2), Stock(2, "lamp-intact", "filipych", 1),
            Stock(3, "handheld-radio-a", "nasvyasi", 2), Stock(4, "electric-kettle-a", "samsunduk", 1));
        var json = data.ToString(Formatting.None);
        using var hash = System.Security.Cryptography.SHA256.Create();
        wrapper["payload"] = json;
        wrapper["checksum"] = Convert.ToBase64String(hash.ComputeHash(System.Text.Encoding.UTF8.GetBytes(json)));
        File.WriteAllText(slot, wrapper.ToString(Formatting.None));
        return new { folder };

        JObject Stock(int expedition, string key, string brand, int dirt) => new()
        {
            ["expedition"] = expedition, ["key"] = key, ["brandId"] = brand, ["dirt"] = dirt
        };
    }

    public static Task<object> RunRoute() => Run("route");
    public static Task<object> RunResume() => Run("resume");
    public static void PreviewRadio() => Preview(2);
    public static void PreviewKettle() => Preview(3);

    private static void Preview(int index)
    {
        RequireFixture();
        var shelter = Object.FindAnyObjectByType<SettlementSession>();
        var state = (GameState)Field(shelter, "state");
        var bench = (Workbench)Field(shelter, "workbench");
        Invoke(bench, "EndInspection");
        shelter.GetType().GetField("benchItem", Members).SetValue(shelter, state.Home[index]);
        Invoke(shelter, "ShowBench", new object[] { null });
        Frame(bench, (Camera)Field(shelter, "viewCamera"));
    }
    public static void Restore()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before restoring settings.");
        var saved = SessionState.GetString(RestoreKey, "");
        if (saved == "") return;
        var previous = JsonConvert.DeserializeObject<string[]>(saved);
        Environment.SetEnvironmentVariable(SaveDir, previous[0]);
        Environment.SetEnvironmentVariable(Locale, previous[1]);
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous[2])
            ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous[2]);
        SessionState.EraseString(RestoreKey);
        SessionState.EraseString(MaskBeforeKey);
    }

    public static async Task<object> Measure()
    {
        RequireFixture();

        const BindingFlags members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        const int layer = 29;
        var bench = Object.FindAnyObjectByType<Workbench>();
        Invoke(bench, "EndInspection");
        var lamp = (GameObject)typeof(Workbench).GetField("intactLamp", members).GetValue(bench);
        var radio = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TrashHunter/Content/Models/Items/HandheldRadio/Prefabs/HandheldRadio.prefab");
        var kettle = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/TrashHunter/Content/Models/Items/ElectricKettle/Prefabs/ElectricKettle.prefab");
        var root = new GameObject("FD-160 rendering measurement");
        root.transform.position = new Vector3(90, 0, 0);
        var target = new RenderTexture(960, 540, 24);
        var source = Camera.main;
        var camera = new GameObject("FD-160 measurement camera").AddComponent<Camera>();
        camera.transform.SetParent(root.transform, false);
        camera.CopyFrom(source);
        camera.cullingMask = 1 << layer;
        camera.targetTexture = target;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.26f, .27f, .25f);
        camera.fieldOfView = 42f;
        var shader = Shader.Find("TrashHunter/ItemGrime");
        var assembly = typeof(Workbench).Assembly;
        var grime = assembly.GetType("TrashHunter.LootVisualState").GetMethod("Show", members);
        var dirt = Enum.ToObject(assembly.GetType("TrashHunter.DirtLevel"), 2);
        var originals = new[] { lamp, radio, kettle };
        var keys = new[] { "lamp-intact", "handheld-radio-a", "electric-kettle-a" };
        try
        {
            Spawn(0, new Vector3(0, 0, 0), Quaternion.identity);
            Aim(new Vector3(0, .47f, -.7f), new Vector3(0, .10f, 0));
            var near = await Compare();
            for (var index = 1; index < 15; index++)
                Spawn(index % 3, new Vector3((index % 5 - 2) * .28f, .02f * (index % 3), (index / 5 + 1) * .25f),
                    Quaternion.Euler(8 * (index % 3), 34 * index, 10 * (index % 2)));
            Aim(new Vector3(-.2f, 1.75f, -1.5f), new Vector3(0, .03f, .39f));
            var pile = await Compare();
            return new { resolution = "960x540", pileModels = 15, near, pile };
        }
        finally
        {
            camera.enabled = false;
            camera.targetTexture = null;
            target.Release();
            Object.Destroy(target);
            Object.Destroy(root);
        }

        void Spawn(int type, Vector3 position, Quaternion rotation)
        {
            var model = Object.Instantiate(originals[type], root.transform, false);
            model.transform.SetLocalPositionAndRotation(position, rotation);
            model.SetActive(true);
            grime.Invoke(null, new object[] { model, keys[type], dirt, false });
            foreach (var child in model.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = layer;
        }

        void Aim(Vector3 from, Vector3 at) => camera.transform.SetLocalPositionAndRotation(from, Quaternion.LookRotation(at - from));

        async Task<object> Compare()
        {
            var overlays = root.GetComponentsInChildren<MeshRenderer>().Where(renderer => renderer.sharedMaterial.shader == shader).ToArray();
            var without = await Sample(false);
            var withGrime = await Sample(true);
            return new { overlays = overlays.Length, without, withGrime };

            async Task<object> Sample(bool visible)
            {
                foreach (var overlay in overlays)
                    overlay.enabled = visible;
                await NextFrames(12);
                var draws = new int[24];
                var frames = new double[draws.Length];
                var gpu = new List<double>();
                var timing = new FrameTiming[1];
                for (var index = 0; index < draws.Length; index++)
                {
                    FrameTimingManager.CaptureFrameTimings();
                    await NextFrames(1);
                    draws[index] = UnityStats.drawCalls;
                    frames[index] = Time.unscaledDeltaTime * 1000;
                    if (FrameTimingManager.GetLatestTimings(1, timing) == 1 && timing[0].gpuFrameTime > 0)
                        gpu.Add(timing[0].gpuFrameTime);
                }
                return new { drawCalls = draws.OrderBy(value => value).ElementAt(draws.Length / 2),
                    frameMs = Median(frames), gpuMs = gpu.Count == 0 ? (double?)null : Median(gpu) };
            }
        }

        double Median(IEnumerable<double> values) => Math.Round(values.OrderBy(value => value).ElementAt(values.Count() / 2), 3);

        async Task NextFrames(int count)
        {
            var targetFrame = Time.frameCount + count;
            await Wait.Until(() => Time.frameCount >= targetFrame, because: "the benchmark camera rendered more frames");
        }
    }

    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.FD160.Environment";
    private const string MaskBeforeKey = "TrashHunter.FD160.OriginalGrime";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    private static async Task<object> Run(string phase)
    {
        var folder = RequireFixture();
        var slot = Path.Combine(folder, "slot.json");
        var checks = new List<string>();
        var started = Time.frameCount;
        var settings = InputSystem.settings;
        var originalInput = settings.editorInputBehaviorInPlayMode;
        var background = settings.backgroundBehavior;
        var oldKeyboard = Keyboard.current;
        var oldMouse = Mouse.current;
        var isolated = InputSystem.devices.Where(device => device.enabled && device is Keyboard or Mouse).ToArray();
        Keyboard keyboard = null;
        Mouse mouse = null;
        try
        {
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            foreach (var device in isolated) InputSystem.DisableDevice(device);
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            keyboard.MakeCurrent();
            mouse.MakeCurrent();
            var shelter = await Wait.Until(() => Object.FindObjectsByType<SettlementSession>()
                .FirstOrDefault(session => session.gameObject.scene.name == "Home"), session => session != null,
                because: "Home is loaded from the isolated save");
            var game = (GameState)Field(shelter, "state");
            string Mode() => Field(shelter, "mode").ToString();
            bool Owned() => (bool?)Read(slot)["hasWorkbench"] == true;
            int Water() => (int?)Read(slot)["homeWater"] ?? 0;
            SearchPlayer Hero() => (SearchPlayer)Field(shelter, "player");

            async Task OpenWorkbenchItem(int index)
            {
                shelter.GetType().GetField("selection", Members).SetValue(shelter, index);
                shelter.GetType().GetMethod("EndFreeWalk", Members).Invoke(shelter, null);
                shelter.GetType().GetMethod("OpenBench", Members).Invoke(shelter, null);
                await Frames();
                Check(Mode() == "Bench", $"The workbench displays {game.Home[index].key}.");
            }

            Check(Mode() == "Continue", "The isolated autosave can be continued.");
            await Tap(Key.Enter);
            Check(Owned() && Water() == 2 && game.Home.Count == 4, "Home restores the bench, water and four test items.");
            var bench = (Workbench)Field(shelter, "workbench");
            var camera = Hero().ViewCamera;
            var shader = Shader.Find("TrashHunter/ItemGrime");
            Check(shader != null && shader.isSupported && !ShaderUtil.ShaderHasError(shader), "The grime shader is supported and imports without errors.");
            int SavedDirt(int index) => (int)Read(slot)["home"][index]["dirt"];
            GameObject Model() => (GameObject)Field(bench, "displayed");
            MeshRenderer[] Overlays() => Model().GetComponentsInChildren<MeshRenderer>()
                .Where(renderer => renderer.sharedMaterial.shader == shader).ToArray();
            object Wash() => Field(bench, "lampWash");
            ulong[] Cells(object wash) => ((Array)Field(wash, "patches")).Cast<object>()
                .Select(patch => (ulong)Field(patch, "cells")).ToArray();

            async Task Contact(object wash, bool input, bool allowSaveFailure = false, int preferredPatch = -1)
            {
                var surfaceProbe = Field(wash, "surfaces");
                var before = Cells(wash);
                var patches = ((Array)Field(wash, "patches")).Cast<object>().ToArray();
                if (preferredPatch >= 0)
                    patches = new[] { patches[preferredPatch] };
                for (var turn = 0; turn < 24; turn++)
                {
                    foreach (var patch in patches)
                    {
                        var surface = (Transform)patch.GetType().GetProperty("Surface", Members).GetValue(patch);
                        var centers = (Vector3[])Field(patch, "centers");
                        var cells = (ulong)Field(patch, "cells");
                        for (var i = 0; i < centers.Length; i++)
                        {
                            if ((cells & (1UL << i)) == 0)
                                continue;
                            var point = camera.WorldToScreenPoint(surface.TransformPoint(centers[i]));
                            if (point.z <= 0 || !camera.pixelRect.Contains(point) ||
                                Invoke(surfaceProbe, "Hit", camera.ScreenPointToRay(point), camera.farClipPlane, Vector3.zero) as Transform != surface)
                                continue;
                            if (input)
                            {
                                InputSystem.QueueStateEvent(mouse, new MouseState { position = point, buttons = 1 });
                                await Frames();
                                InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
                                await Frames();
                            }
                            else
                                Invoke(wash, "Stroke", camera, (Vector2)point, true);
                            if (!Cells(wash).SequenceEqual(before) || allowSaveFailure && game.Error != null)
                                return;
                        }
                    }
                    Invoke(bench, "RotateLamp", 43f);
                    await Frames(1);
                }
                throw new InvalidOperationException($"No washable contact on {Model().name}, camera {camera.transform.position:F3}.");
            }

            await OpenWorkbenchItem(1);
            if (phase == "resume")
            {
                Check(SavedDirt(1) == 0 && Wash() == null && Overlays().Length == 0, "Cold continuation restores the completely washed lamp.");
                await Tap(Key.Escape);
                await OpenWorkbenchItem(0);
                var original = JsonConvert.DeserializeObject<ulong[]>(SessionState.GetString(MaskBeforeKey, "[]"));
                Check(SavedDirt(0) == 2 && Overlays().Length == 4 && Cells(Wash()).SequenceEqual(original),
                    "Cold continuation restores every patch on the partially washed lamp.");
                Frame(bench, camera);
                return Report();
            }

            Check(Overlays().Length == 2, "Light dirt covers two lamp surfaces.");
            var unwashedSave = File.ReadAllText(slot);
            using (new FileStream(Path.Combine(folder, "slot.pending"), FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                for (var pass = 0; game.Error == null && pass < 64; pass++)
                    await Contact(Wash(), input: true, allowSaveFailure: true);
            Check(game.Error != null && File.ReadAllText(slot) == unwashedSave && Cells(Wash()).Any(mask => mask != 0),
                "A failed final write restores a dirty contact and leaves the original autosave intact.");
            for (var pass = 0; Wash() != null && pass < 64; pass++)
                await Contact(Wash(), input: true);
            Check(SavedDirt(1) == 0 && Wash() == null && Overlays().Length == 0,
                "Real pointer input washes the complete lamp and records clean in the autosave.");

            foreach (var index in new[] {2, 3})
            {
                await Tap(Key.Escape);
                await OpenWorkbenchItem(index);
                var overlays = Overlays();
                Check(overlays.Length == (index == 2 ? 3 : 2), $"{game.Home[index].key} has the expected dirt coverage.");
                Check(Model().GetComponentsInChildren<MeshRenderer>().Any(renderer => renderer.name.EndsWith("_Ink")) &&
                    overlays.All(renderer => !renderer.transform.parent.name.Contains("Wear")),
                    "The brand ink and permanent wear are outside the washable overlay.");
                var grime = Model().GetComponent("ItemGrime");
                var type = typeof(Workbench).Assembly.GetType("TrashHunter.LampWash");
                using var preview = (IDisposable)Activator.CreateInstance(type, Members, null, new object[] { Model(), grime }, null);
                var dry = Cells(preview);
                await Contact(preview, input: false);
                var after = Cells(preview);
                Check(!dry.SequenceEqual(after) && after.Any(mask => mask != 0), "A visible contact clears locally on the test shape.");
                Invoke(bench, "RotateLamp", 110f);
                await Frames();
                Check(after.SequenceEqual(Cells(preview)) && overlays.All(renderer => renderer.transform.localPosition == Vector3.zero),
                    "The local mask stays attached as the model turns.");
            }

            await Tap(Key.Escape);
            await OpenWorkbenchItem(0);
            var before = File.ReadAllText(slot);
            var initial = Cells(Wash());
            SessionState.SetString(MaskBeforeKey, JsonConvert.SerializeObject(initial));
            Check(Overlays().Length == 4, "Heavy grime adds top and rear coverage on the lamp.");
            var top = ((Array)Field(Wash(), "patches")).GetValue(2);
            var centerIndex = Enumerable.Range(0, 35).First(index => (initial[2] & (1UL << index)) != 0);
            var surface = (Transform)top.GetType().GetProperty("Surface", Members).GetValue(top);
            var center = surface.TransformPoint(((Vector3[])Field(top, "centers"))[centerIndex]);
            var normal = (Vector3)top.GetType().GetProperty("WorldNormal", Members).GetValue(top);
            Check((ulong)Invoke(top, "Wipe", center, -normal) == 0 && initial.SequenceEqual(Cells(Wash())),
                "A contact on the opposite face leaves the local mask intact.");
            await Contact(Wash(), input: true, preferredPatch: 2);
            Check(!initial.SequenceEqual(Cells(Wash())) && File.ReadAllText(slot) == before && SavedDirt(0) == 2,
                "Partial lamp cleaning changes the active mask and leaves the autosave untouched.");
            var wetMask = (Texture2D)Field(top, "contactMask");
            Check(wetMask.GetPixels().Any(pixel => pixel.r == 0 && pixel.b > 0 && Time.time - pixel.g < 4),
                "The cleaned area records a wet contact for the four-second shader fade.");
            Check(!ShaderUtil.ShaderHasError(shader), "The rendered URP variant reports no shader errors.");
            Frame(bench, camera);
            return Report();
        }
        finally
        {
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            if (mouse != null) InputSystem.RemoveDevice(mouse);
            settings.backgroundBehavior = background;
            settings.editorInputBehaviorInPlayMode = originalInput;
            foreach (var device in isolated)
                if (device.added && !device.enabled)
                    InputSystem.EnableDevice(device);
            oldMouse?.MakeCurrent();
            oldKeyboard?.MakeCurrent();
        }

        object Report() => new { phase, folder, frames = Time.frameCount - started, passed = checks.Count, checks };
        void Check(bool success, string message)
        {
            if (!success) throw new InvalidOperationException(string.Join("\n", checks.Append("FAILED: " + message)));
            checks.Add(message);
        }

        async Task Tap(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            await Frames();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames();
        }
    }

    private static object Field(object target, string name) => target.GetType().GetField(name, Members).GetValue(target);
    private static object Invoke(object target, string name, params object[] args) =>
        target.GetType().GetMethod(name, Members).Invoke(target, args);
    private static JObject Read(string slot) => JObject.Parse((string)JObject.Parse(File.ReadAllText(slot))["payload"]);

    private static void Frame(Workbench bench, Camera camera)
    {
        Invoke(bench, "BeginInspection", camera);
        for (var step = 0; step < 3; step++)
            Invoke(bench, "MoveInspection", Vector2.zero, false, 1f);
    }

    private static string RequireFixture()
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        if (!Application.isPlaying || folder == null || !folder.StartsWith(Path.GetFullPath("Logs/ItemRoutes/FD160-"), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Run with the isolated FD-160 slot.");
        return folder;
    }

    private static async Task Frames(int count = 3)
    {
        var frame = Time.frameCount + count;
        await Wait.Until(() => Time.frameCount >= frame, because: "the test frames advance");
    }
}
