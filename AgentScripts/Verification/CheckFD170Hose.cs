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

public static class CheckFD170Hose
{
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.FD170.Restore";
    private const string RadioMask = "TrashHunter.FD170.RadioMask";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    public static object PrepareRoute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Environment.GetCommandLineArgs().Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"))
            throw new InvalidOperationException("Run the hose check from Edit Mode on an isolated slot.");
        SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
        {
            Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
            AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
        }));

        var folder = Path.GetFullPath($"Logs/ItemRoutes/FD170-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        var wrapper = JObject.Parse(File.ReadAllText("AgentScripts/Fixtures/gp070-departure.json"));
        var data = JObject.Parse((string)wrapper["payload"]);
        data["hasWorkbench"] = false;
        data["homeWater"] = 0;
        data["home"] = new JArray(
            new JObject { ["expedition"] = 1, ["key"] = "lamp-intact", ["brandId"] = "filipych", ["dirt"] = 2 },
            new JObject { ["expedition"] = 2, ["key"] = "handheld-radio-a", ["brandId"] = "nasvyasi", ["dirt"] = 2 },
            new JObject { ["expedition"] = 3, ["key"] = "electric-kettle-a", ["brandId"] = "samsunduk", ["dirt"] = 1 });
        var json = data.ToString(Formatting.None);
        wrapper["payload"] = json;
        using var hash = System.Security.Cryptography.SHA256.Create();
        wrapper["checksum"] = Convert.ToBase64String(hash.ComputeHash(System.Text.Encoding.UTF8.GetBytes(json)));
        File.WriteAllText(Path.Combine(folder, "slot.json"), wrapper.ToString(Formatting.None));
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, "ru");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        return new { folder };
    }

    public static Task<object> RunRoute() => Run("route");
    public static Task<object> RunResume() => Run("resume");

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
        SessionState.EraseString(RadioMask);
    }

    private static async Task<object> Run(string phase)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        if (!Application.isPlaying || folder == null || !folder.StartsWith(Path.GetFullPath("Logs/ItemRoutes/FD170-"), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The isolated FD-170 slot is required.");
        var slot = Path.Combine(folder, "slot.json");
        var checks = new List<string>();
        var started = Time.frameCount;
        int dirtyPrice = 0, cleanPrice = 0;
        var settings = InputSystem.settings;
        var background = settings.backgroundBehavior;
        var editorInput = settings.editorInputBehaviorInPlayMode;
        var originalKeyboard = Keyboard.current;
        var originalMouse = Mouse.current;
        var devices = InputSystem.devices.Where(device => device.enabled && device is Keyboard or Mouse).ToArray();
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        foreach (var device in devices) InputSystem.DisableDevice(device);
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        keyboard.MakeCurrent();
        mouse.MakeCurrent();
        var marker = new GameObject("FD-170 test pose");
        var blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        blocker.name = "FD-170 test blocker";
        blocker.SetActive(false);

        try
        {
            var session = await Wait.Until(() => Object.FindObjectsByType<SettlementSession>()
                .FirstOrDefault(candidate => candidate.gameObject.scene.name == "Home"), candidate => candidate != null,
                because: "Home is loaded from the isolated slot");
            var state = (GameState)Field(session, "state");
            var player = (SearchPlayer)Field(session, "player");
            var water = (HomeWater)Field(session, "homeWater");
            var camera = player.ViewCamera;
            var basin = water.transform.parent.position;
            var fixtures = Object.FindObjectsByType<HomeFixture>();
            string Mode() => Field(session, "mode").ToString();
            bool Holding() => (bool)Property(water, "HoldingHose");
            int SavedWater() => (int?)Payload()["homeWater"] ?? 0;
            int SavedDirt(int index) => (int)Payload()["home"][index]["dirt"];
            bool OwnedBench() => (bool?)Payload()["hasWorkbench"] == true;
            object Wash() => Field(water, "wash");
            object[] Patches() => ((Array)Field(Wash(), "patches")).Cast<object>().ToArray();
            ulong[] Cells() => Patches().Select(patch => (ulong)Field(patch, "cells")).ToArray();
            Transform ItemView() => ((HomeAppliance)Field(water, "rinseView")).transform;
            bool IsSpraying() => Field(water, "jet") is { } jet && ((LineRenderer)Field(jet, "stream")).enabled;

            Check(Mode() == "Continue", "The isolated slot opens at Continue.");
            await KeyPress(Key.Enter);
            Check(Mode() == "HomeWalk" && !OwnedBench(), $"Home opens with no purchased workbench (mode {Mode()}).");
            var ground = player.transform.position.y;
            var eyeHeight = camera.transform.position.y - ground;
            var tap = Fixture(15);
            var dock = Fixture(16);
            var stock = Fixture(9);

            if (phase == "resume")
            {
                Check(!Holding() && !IsSpraying() && SavedWater() == 2, "Cold load restores open water with the hose docked.");
                Check(SavedDirt(0) == 0 && SavedDirt(1) == 2 && SavedDirt(2) == 1, "The slot kept full cleaning and both original dirty levels.");
                Check((HomeAppliance)Field(water, "rinseView") == null, "The sink presentation is rebuilt on demand.");
                await Stage(1);
                var original = JsonConvert.DeserializeObject<ulong[]>(SessionState.GetString(RadioMask, "[]"));
                Check(Cells().SequenceEqual(original), "Cold load restores the original radio mask after a partial rinse.");
                cleanPrice = state.Quote(state.Home[0]).Price;
                Check(cleanPrice > 0, "The clean item's sale quote is available after cold load.");
                return Report();
            }

            await Use(dock);
            Check(!Holding(), "E cannot take the hose before fixing the tap.");
            var balance = state.Balance;
            await Use(tap);
            Check(SavedWater() == 1 && state.Balance == balance && !OwnedBench(), "E tightens the tap with no payment and no workbench.");

            await Stage(2);
            await Use(dock);
            Check(Holding(), "E picks up the hose while the repaired supply is closed.");
            var kettle = Cells();
            await PointAtDirt();
            await MouseButtons(1);
            Check(!IsSpraying() && Cells().SequenceEqual(kettle), "LMB with the tap closed emits no water and leaves the kettle dirty.");
            await MouseButtons(0);
            await Use(tap);
            Check(SavedWater() == 2 && Holding(), "E opens the repaired tap without dropping the hose.");
            await WashOne();
            Check(!Cells().SequenceEqual(kettle) && Cells().Any(mask => mask != 0), "The jet removes a patch locally on the kettle.");

            await Stage(0);
            Check(!Holding(), "Opening the cabinet docks the previously held hose.");
            await Use(dock);
            dirtyPrice = state.Quote(state.Home[0]).Price;
            var lamp = Cells();
            var point = await PointAtDirt(preferred: 2, checkOutlet: true);
            var hud = Field(session, "hud");
            Check(((UnityEngine.UI.Text)Field(hud, "controls")).text.Contains("ПКМ  Поворот"),
                "The Russian hose controls display the localized turn hint.");
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "before.png"));
            await Frames(2);
            blocker.transform.SetPositionAndRotation(Vector3.Lerp(camera.transform.position, point, .70f),
                Quaternion.LookRotation(point - camera.transform.position));
            blocker.transform.localScale = new Vector3(.38f, .32f, .03f);
            blocker.SetActive(true);
            await Frames();
            Check(Physics.Raycast(camera.transform.position, camera.transform.forward, out var first, 2.5f) &&
                first.collider.gameObject == blocker, "The inserted board is the first visible hit.");
            var obstructedSave = File.ReadAllText(slot);
            await MouseButtons(1);
            Check(Cells().SequenceEqual(lamp) && File.ReadAllText(slot) == obstructedSave,
                "Water leaves the item and its price state intact behind the board.");
            await MouseButtons(0);
            blocker.SetActive(false);
            await Frames();
            await MouseButtons(1);
            Check(IsSpraying() && !Cells().SequenceEqual(lamp) && Cells().Any(mask => mask != 0), "The unblocked first hit cleans only a local area.");
            Check(Cells().Zip(lamp, (after, before) => after == before).Any(unchanged => unchanged),
                "Another face keeps its original mask after the hit.");
            var jet = Field(water, "jet");
            Check(((AudioSource)Field(jet, "flow")).isPlaying && ((AudioSource)Field(jet, "impact")).isPlaying &&
                ((ParticleSystem)Field(jet, "splash")).particleCount > 0, "Water flow and contact audio play and splash droplets are present.");
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "jet.png"));
            await Frames(3);
            await MouseButtons(0);
            var partial = Cells();
            Check(!IsSpraying() && !((AudioSource)Field(jet, "flow")).isPlaying && !((AudioSource)Field(jet, "impact")).isPlaying &&
                File.ReadAllText(slot) == obstructedSave && state.Quote(state.Home[0]).Price == dirtyPrice,
                "Release stops water and audio. Partial cleaning leaves the slot and quote unchanged.");
            var wetCaptureAt = Time.time + .32f;
            await Wait.Until(() => Time.time >= wetCaptureAt, because: "the splash clears before the wet material capture");
            var wet = Patches().Select(patch => (Texture2D)Field(patch, "contactMask"))
                .Where(mask => mask != null).SelectMany(mask => mask.GetPixels()).Where(pixel => pixel.r == 0 && pixel.b > 0).ToArray();
            Check(wet.Length > 0 && wet.Any(pixel => Time.time - pixel.g < 4), "The cleaned cells record the temporary wet contact.");
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "wet.png"));
            var dryAt = Time.time + 4.1f;
            await Wait.Until(() => Time.time >= dryAt, because: "the wet material's four-second fade has elapsed");
            Check(Cells().SequenceEqual(partial) && wet.All(pixel => Time.time - pixel.g >= 4), "Drying leaves the partial cleaning in place.");
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "dry.png"));

            var orientation = ItemView().rotation;
            await MouseButtons(2, new Vector2(280, 55));
            await MouseButtons(0);
            Check(Quaternion.Angle(orientation, ItemView().rotation) > 40f && Cells().SequenceEqual(partial),
                "RMB turns the item and its mask without spraying.");
            await Use(tap);
            Check(SavedWater() == 1 && Cells().SequenceEqual(partial), "Closing the tap pauses the wash without changing its mask.");
            await Use(tap);
            await WashOne();
            Check(!Cells().SequenceEqual(partial) && SavedDirt(0) == 2, "The open tap resumes cleaning the same item after turning it.");

            var beforeFinal = File.ReadAllText(slot);
            using (new FileStream(Path.Combine(folder, "slot.pending"), FileMode.Create, FileAccess.ReadWrite, FileShare.None))
            {
                for (var pass = 0; state.Error == null && pass < 65; pass++) await WashOne();
                Check(state.Error != null && File.ReadAllText(slot) == beforeFinal && Cells().Any(mask => mask != 0),
                    "A failed final write restores the last dirty contact and leaves the slot unchanged.");
            }
            var retryAt = Time.time + .7f;
            await Wait.Until(() => Time.time >= retryAt, because: "the save retry interval has elapsed");
            for (var pass = 0; SavedDirt(0) != 0 && pass < 65; pass++) await WashOne();
            cleanPrice = state.Quote(state.Home[0]).Price;
            Check(SavedDirt(0) == 0 && Cells().All(mask => mask == 0) && cleanPrice > dirtyPrice && !OwnedBench(),
                $"Complete washing commits clean and raises the quote from {dirtyPrice} to {cleanPrice}.");
            await Use(dock);
            Check(!Holding() && !IsSpraying(), "E puts the hose back in its holder.");

            await Stage(1);
            await Use(dock);
            var radio = Cells();
            SessionState.SetString(RadioMask, JsonConvert.SerializeObject(radio));
            var beforeRadio = File.ReadAllText(slot);
            await WashOne();
            var radioPartial = Cells();
            Check(!radioPartial.SequenceEqual(radio) && radioPartial.Any(mask => mask != 0) && File.ReadAllText(slot) == beforeRadio,
                "The radio can be partially rinsed with no change to the saved stock.");
            await KeyPress(Key.Escape);
            Check(!Holding() && !IsSpraying() && Cells().SequenceEqual(radioPartial),
                "Pausing returns the hose and keeps the in-scene progress.");
            return Report();

            BoxCollider Fixture(int kind) => fixtures.Single(fixture => Convert.ToInt32(Property(fixture, "Kind")) == kind)
                .GetComponent<BoxCollider>();

            void Aim(Vector3 from, Vector3 at)
            {
                var eye = new Vector3(from.x, ground + eyeHeight, from.z);
                marker.transform.SetPositionAndRotation(new Vector3(eye.x, ground, eye.z), Quaternion.LookRotation(at - eye));
                player.Place(marker.transform);
                Physics.SyncTransforms();
            }

            async Task Use(BoxCollider fixture)
            {
                var target = fixture.bounds.center;
                foreach (var side in new[] { 0f, .28f, -.28f, .55f, -.55f })
                {
                    Aim(target + new Vector3(side, 0, -1.02f), target);
                    await Frames(1);
                    if (Physics.Raycast(camera.transform.position, camera.transform.forward, out var hit, 2.5f) && hit.collider == fixture)
                    {
                        await KeyPress(Key.E);
                        return;
                    }
                }
                Physics.Raycast(camera.transform.position, camera.transform.forward, out var first, 2.5f);
                throw new InvalidOperationException($"Can't aim at {fixture.name} at {target:F3} from {camera.transform.position:F3}. First hit: {first.collider?.name}");
            }

            async Task Stage(int index)
            {
                var item = state.Home[index];
                await Use(stock);
                Check(Mode() == "HomeStock", "E at the cabinet opens Home stock.");
                var selected = (int)Field(session, "selection");
                while (selected != index)
                {
                    await KeyPress(selected < index ? Key.DownArrow : Key.UpArrow);
                    var next = (int)Field(session, "selection");
                    if (next == selected) throw new InvalidOperationException("Stock selection did not move.");
                    selected = next;
                }
                await KeyPress(Key.Enter);
                Check(Mode() == "HomeWalk" && ((HomeItem)Field(water, "rinseItem")).Equals(item) && Cells().Any(mask => mask != 0),
                    $"Enter brings {item.key} to the sink from stock without requiring a bench.");
            }

            async Task<Vector3> PointAtDirt(int preferred = -1, bool checkOutlet = false)
            {
                var patches = Patches();
                if (preferred >= 0)
                    patches = new[] { patches[preferred] };
                for (var turn = 0; turn < 24; turn++)
                {
                    foreach (var side in new[] { 0f, .23f, -.24f })
                    foreach (var patch in patches)
                    {
                        var cells = (ulong)Field(patch, "cells");
                        var surface = (Transform)Property(patch, "Surface");
                        var worldNormal = (Vector3)Property(patch, "WorldNormal");
                        var centers = (Vector3[])Field(patch, "centers");
                        for (var i = 0; i < centers.Length; i++)
                        {
                            if ((cells & (1UL << i)) == 0) continue;
                            var point = surface.TransformPoint(centers[i]);
                            Aim(basin + new Vector3(side, 0, -.92f), point);
                            var args = new object[] { new Ray(camera.transform.position, camera.transform.forward), 2.5f, default(RaycastHit) };
                            var visible = (Transform)Invoke(Wash(), "HitVisible", args);
                            var hit = (RaycastHit)args[2];
                            if (visible == surface && (hit.point - point).sqrMagnitude < .000004f &&
                                Vector3.Dot(hit.normal, worldNormal) > .22f &&
                                (!checkOutlet || CanReachFromNozzle(hit.point, surface)))
                            {
                                await Frames(1);
                                return point;
                            }
                        }
                    }
                    await MouseButtons(2, turn % 3 == 2 ? new Vector2(155, 143) : new Vector2(155, 0));
                    await MouseButtons(0);
                }
                throw new InvalidOperationException($"No visible dirt from the basin approach. Item: {ItemView().position:F3}, camera: {camera.transform.position:F3}, cells: {string.Join(",", Cells())}");
            }

            bool CanReachFromNozzle(Vector3 point, Transform surface)
            {
                var field = water.GetType().GetField("aimPoint", Members);
                var previous = field.GetValue(water);
                try
                {
                    field.SetValue(water, point);
                    Invoke(water, "UpdateHeldPose");
                    var nozzle = (Transform)Field(water, "nozzle");
                    var outlet = nozzle.TransformPoint(0, 0, .084f);
                    var eye = camera.transform.position;
                    var offset = outlet - eye;
                    var throat = new object[] { new Ray(eye, offset.normalized), offset.magnitude, default(RaycastHit) };
                    Invoke(water, "Contact", throat);
                    if (((RaycastHit)throat[2]).collider != null)
                        return false;
                    var args = new object[] { new Ray(outlet, (point - outlet).normalized), 2.5f, default(RaycastHit) };
                    var reached = (Transform)Invoke(water, "Contact", args);
                    return reached == surface && (((RaycastHit)args[2]).point - point).sqrMagnitude <= .000004f;
                }
                finally
                {
                    field.SetValue(water, previous);
                    Invoke(water, "UpdateHeldPose");
                }
            }

            async Task WashOne()
            {
                var cells = Cells();
                for (var turn = 0; turn < 14; turn++)
                {
                    await PointAtDirt();
                    await MouseButtons(1);
                    await MouseButtons(0);
                    if (!Cells().SequenceEqual(cells) || state.Error != null) return;
                    await MouseButtons(2, new Vector2(63, 24));
                    await MouseButtons(0);
                }
                throw new InvalidOperationException($"No jet contact removed dirt. Item: {ItemView().position:F3}, camera: {camera.transform.position:F3}, cells: {string.Join(",", Cells())}");
            }
        }
        finally
        {
            Object.Destroy(marker);
            Object.Destroy(blocker);
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            settings.backgroundBehavior = background;
            settings.editorInputBehaviorInPlayMode = editorInput;
            foreach (var device in devices)
                if (device.added && !device.enabled)
                    InputSystem.EnableDevice(device);
            originalKeyboard?.MakeCurrent();
            originalMouse?.MakeCurrent();
        }

        JObject Payload() => JObject.Parse((string)JObject.Parse(File.ReadAllText(slot))["payload"]);
        object Report() => new { phase, folder, frames = Time.frameCount - started, passed = checks.Count, dirtyPrice, cleanPrice, checks };
        void Check(bool success, string message)
        {
            if (!success) throw new InvalidOperationException(string.Join("\n", checks.Append("FAILED: " + message)));
            checks.Add(message);
        }
        async Task KeyPress(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            await Frames(2);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames(2);
        }
        async Task MouseButtons(ushort buttons, Vector2 delta = default)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = buttons, delta = delta });
            await Frames(3);
        }
    }

    private static object Property(object target, string name) => target.GetType().GetProperty(name, Members).GetValue(target);
    private static object Field(object target, string name) => target.GetType().GetField(name, Members).GetValue(target);
    private static object Invoke(object target, string name, params object[] args) =>
        target.GetType().GetMethod(name, Members).Invoke(target, args);

    private static async Task Frames(int count = 2)
    {
        var frame = Time.frameCount + count;
        await Wait.Until(() => Time.frameCount >= frame, because: "the test frames advance");
    }
}
