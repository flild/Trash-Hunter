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

public static class CheckFD200Starter
{
    public static object PrepareRoute() => CheckFD200Opening.Prepare();
    public static Task<object> RunRoute() => CheckFD200Opening.Run("route", starterSeed: -64);
    public static Task<object> RunResume() => CheckFD200Opening.Run("resume", starterSeed: -64);
    public static void Restore() => CheckFD200Opening.Restore();
}

public static class CheckFD200Alternate
{
    public static object PrepareRoute() => CheckFD200Opening.Prepare();
    public static Task<object> RunRoute() => CheckFD200Opening.Run("route", starterSeed: -32);
    public static void Restore() => CheckFD200Opening.Restore();
}

public static class CheckFD210Starter
{
    public static object PrepareRoute() => CheckFD200Opening.Prepare();
    public static Task<object> RunRoute() => CheckFD200Opening.Run("route", starterSeed: -64, verifyLight: true);
    public static Task<object> RunResume() => CheckFD200Opening.Run("resume", starterSeed: -64, verifyLight: true);
    public static void Restore() => CheckFD200Opening.Restore();
}

public static class CheckFD200Opening
{
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.PileRoute.Environment";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static object Prepare()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Environment.GetCommandLineArgs().Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"))
            throw new InvalidOperationException("Prepare an isolated fixture in Edit Mode.");

        if (SessionState.GetString(RestoreKey, "") == "")
            SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
            {
                Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
                AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
            }));

        var folder = Path.GetFullPath($"Logs/ItemRoutes/FD200-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, "ru");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        return new { folder };
    }

    public static void Restore()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before restoring settings.");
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


    public static async Task<object> Run(string phase, int starterSeed, bool verifyLight = false)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        if (!Application.isPlaying || folder == null ||
            !folder.StartsWith(Path.GetFullPath("Logs/ItemRoutes/FD200-"), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Expected an isolated FD-200 slot.");

        var slot = Path.Combine(folder, "slot.json");
        var checks = new List<string>();
        var started = Time.frameCount;
        var settings = InputSystem.settings;
        var background = settings.backgroundBehavior;
        var editorInput = settings.editorInputBehaviorInPlayMode;
        var physical = InputSystem.devices.Where(device => device.enabled && device is (Keyboard or Mouse)).ToArray();
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        foreach (var device in physical) InputSystem.DisableDevice(device);
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        try
        {
            keyboard.MakeCurrent();
            mouse.MakeCurrent();
            var resuming = phase == "resume";
            if (!resuming)
            {
                var home = await WaitSettlement("Home");
                if (verifyLight)
                {
                    var homeView = ((SearchPlayer)Field(home, "player")).ViewCamera.transform;
                    if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
                    await Tap(Key.F);
                    var homeBeam = homeView.Find("Player Flashlight")?.GetComponent<Light>();
                    Check(homeBeam != null && homeBeam.enabled, "F works at home before any departure or purchase.");
                }
                var game = (GameState)Field(home, "state");
                var current = Field(game, "current");
                var seeded = current.GetType().GetMethod("Copy", Members).Invoke(current, null);
                seeded.GetType().GetField("runId").SetValue(seeded,
                    new Guid(starterSeed - 1009, 0, 0, new byte[8]).ToString("N"));
                Check((bool)typeof(GameState).GetMethod("Publish", Members).Invoke(game, new[] { seeded }),
                    "Fresh slot uses the selected reproducible seed.");
                await OpenYard(home, "Starter");
            }

            var starter = await SearchReady();
            var openingRun = (GameState)Field(starter, "state");
            var hero = (SearchPlayer)Field(starter, "player");
            var bag = (Collider)Field(starter, "compactStarterBag");
            var floor = (BoxCollider)Field(starter, "compactStarterFloor");
            var shell = floor.GetComponentsInChildren<MeshRenderer>().Single(renderer => renderer.name == "Shell").bounds;
            Check(starter.gameObject.scene.name == "StarterYard" && openingRun.Expedition == 1 &&
                Read(slot).Value<int>("pileSeed") == starterSeed && shell.size.x is > .48f and < .55f &&
                shell.size.y is > .98f and < 1.02f && (bool)Field(starter, "compactStarter"),
                $"The first trip loads the open bin ({shell.size:F3} m) for seed {starterSeed}.");

            if (resuming)
            {
                var openingSave = Read(slot);
                Check(Field(starter, "mode").ToString() == "Continue" && !bag.gameObject.activeSelf &&
                    openingRun.Bag.TryGetPlacement("radio-b", out _) && openingSave["world"].Count(row => row.Value<bool>("consumed")) == 2,
                    "Cold continuation retains the new bin, packed radio and both consumed supplies.");
                await Tap(Key.Enter);
                if (verifyLight)
                {
                    var view = hero.ViewCamera.transform;
                    Check(view.Find("Player Flashlight") == null && hero.ViewCamera.clearFlags == CameraClearFlags.Skybox,
                        "Cold continuation opens the yard under the overcast sky with the flashlight off.");
                    await Tap(Key.F);
                    Check(view.Find("Player Flashlight")?.GetComponent<Light>().enabled == true,
                        "Built-in light is available after continuing the slot.");
                }
                hero.Place((Transform)Field(starter, "exit"));
                await Frames();
                await Tap(Key.E);
                await Tap(Key.Enter);
                var home = await WaitSettlement("Home");
                Check(openingRun.Home.Any(item => item.key == "radio-b") && openingRun.Balance == 0 && !Read(slot).Value<bool>("hasSold"),
                    "The radio reaches shelter with no sale or balance change.");
                await FocusHome((SearchPlayer)Field(home, "player"), "Thin Mattress", new Vector3(-1.9f, 0, -3.35f));
                await Tap(Key.E);
                Check(!Read(slot).Value<bool>("needsSleep"), "Sleeping opens the second departure.");
                await OpenYard(home, "Service");
                var large = await SearchReady();
                var largeSave = Read(slot);
                Check(large.gameObject.scene.name == "ContainerSearch" && openingRun.Expedition == 2 &&
                    largeSave.Value<bool>("hasParcel") && !largeSave.Value<bool>("hasSold") && largeSave.Value<int>("pileEvent") == 0 &&
                    largeSave.Value<int>("goodsCount") == 12, "The second trip generates the full unsold large-yard load without a random event.");
                if (verifyLight)
                {
                    var largeHero = (SearchPlayer)Field(large, "player");
                    Check(largeHero.ViewCamera.clearFlags == CameraClearFlags.Skybox &&
                        RenderSettings.skybox?.name == "Yard Overcast", "The large yard after sleep uses the same overcast sky.");
                }
                var keys = largeSave["world"].Select(row => row.Value<string>("key")).ToHashSet();
                var maskCells = ((SearchItem[])Field(large, "items"))
                    .Where(item => keys.Contains(item.Id) && item.Id is not ("crate-a" or "sack-a" or "parcel-a" or "cabinet-a") &&
                        !item.Id.StartsWith("supply-", StringComparison.Ordinal))
                    .Sum(item =>
                    {
                        var footprint = item.Placement(0, 0, 0);
                        return Enumerable.Range(0, footprint.Width).Sum(x =>
                            Enumerable.Range(0, footprint.Height).Count(y => footprint.Contains(x, y)));
                    });
                Check(maskCells > 12 * 8, $"Loot needs {maskCells} occupied cells and the waist bag holds 96.");
                var rules = LoadEventRules(openingRun);
                var seeds = Enumerable.Range(0, 128);
                Check(Enumerable.Range(1, 4).All(trip => seeds.All(seed => RollEvent(rules, seed, trip, 0) == 0)) &&
                    seeds.Any(seed => RollEvent(rules, seed, 5, 0) != 0) &&
                    seeds.All(seed => RollEvent(rules, seed, 5, 3) == 0),
                    "Event samples confirm the fifth-trip threshold and the starter yard exemption.");
                return Report();
            }

            if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
            var all = (SearchItem[])Field(starter, "items");
            var radio = all.Single(item => item.Id == "radio-b");
            var crackers = all.Single(item => item.Id == "supply-crackers");
            var water = all.Single(item => item.Id == "supply-water");
            var initial = Read(slot);
            Check(initial.Value<int>("goodsCount") == 4 && !initial.Value<bool>("exhaustedStart") &&
                new[] { radio, crackers, water }.All(item => item.gameObject.activeSelf &&
                    initial["world"].Single(row => row.Value<string>("key") == item.Id).Value<int>("foodRisk") == 0),
                "The ordinary departure generates the broken radio and both safe supplies.");
            var stand = new GameObject("FD-200 ground position");
            try
            {
                stand.transform.position = floor.bounds.center + Vector3.back * 1.05f;
                stand.transform.position = new Vector3(stand.transform.position.x, 0, stand.transform.position.z);
                hero.Place(stand.transform);
                await Frames();
                await AimAt(hero, shell.center + Vector3.up * .32f);
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "fd200-starter-bin.png"));
                await Frames();
                if (verifyLight)
                {
                    Check(hero.ViewCamera.clearFlags == CameraClearFlags.Skybox && RenderSettings.skybox?.name == "Yard Overcast" &&
                        hero.ViewCamera.transform.Find("Player Flashlight") == null,
                        "First arrival loads the gray sky and starts with the beam off.");
                    await Tap(Key.F);
                    Check(hero.ViewCamera.transform.Find("Player Flashlight")?.GetComponent<Light>().enabled == true &&
                        !openingRun.HasBag && openingRun.HeldItemId == null, "F lights the first bin before the player takes a bag or a find.");
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, "fd210-starter-light-on.png"));
                    await Frames();
                }
                await FocusFromGround(bag);
                await Tap(Key.E);
                Check(openingRun.HasBag && !bag.gameObject.activeSelf, "E equips the waist bag from ground level.");
                foreach (var portion in new[] { crackers, water })
                {
                    await FocusFromGround(portion.GetComponent<Collider>());
                    await Tap(Key.U);
                    Check(!portion.gameObject.activeSelf, $"Collected and consumed {portion.Id} from ground level.");
                }
                await FocusFromGround(radio.GetComponent<Collider>());
                await Tap(Key.E);
                Check(openingRun.HeldItemId == radio.Id, "E takes the radio from the open bin.");
                await Tap(Key.Tab);
                var grid = (RectTransform)Object.FindAnyObjectByType<SearchHud>().Bag.transform.Find("BagPanel/BagGrid");
                Canvas.ForceUpdateCanvases();
                await Click(1, RectTransformUtility.WorldToScreenPoint(null,
                    grid.TransformPoint(new Vector3(BagView.CellSize * .5f, -BagView.CellSize * .5f))));
                Check(openingRun.Bag.TryGetPlacement(radio.Id, out _), "The radio fits the waist bag and is saved.");
                await Tap(Key.Tab);
            }
            finally
            {
                Object.Destroy(stand);
            }
            return Report();

            async Task FocusFromGround(Collider target)
            {
                foreach (var approach in new[] { Vector3.back * .66f, new Vector3(-.40f, 0, -.54f),
                    new Vector3(.40f, 0, -.54f), Vector3.left * .59f, Vector3.right * .59f, Vector3.forward * .66f })
                {
                    var center = floor.bounds.center;
                    stand.transform.position = new Vector3(center.x, 0, center.z) + approach;
                    hero.Place(stand.transform);
                    await Frames();
                    if (!FindAim(hero.ViewCamera.transform.position, target).HasValue) continue;
                    await FocusCollider(hero, target, 3f);
                    Check(Mathf.Abs(hero.transform.position.y) < .08f,
                        $"{target.name} is reachable from the ground at {hero.transform.position:F2}.");
                    return;
                }
                Check(false, "No approach on the ground reaches " + target.name + DescribeAimFailure(hero, target));
            }

            async Task OpenYard(SettlementSession home, string yard)
            {
                var player = (SearchPlayer)Field(home, "player");
                await FocusHome(player, "Door", new Vector3(2.4f, 0, 3f));
                await Tap(Key.E);
                Check(Field(home, "mode").ToString() == "Routes", "The home door opens the route menu.");
                while ((int)Field(home, "menuSelection") > 0) await Tap(Key.UpArrow);
                await Tap(Key.Enter);
                Check(Field(home, "departureYard").ToString() == yard && Field(home, "mode").ToString() == "Departure",
                    $"The trip confirmation offers {yard}.");
                await Tap(Key.Enter);
            }
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            foreach (var device in physical) InputSystem.EnableDevice(device);
            settings.backgroundBehavior = background;
            settings.editorInputBehaviorInPlayMode = editorInput;
        }

        object Report() => new { phase, folder, frames = Time.frameCount - started, passed = checks.Count, checks };

        void Check(bool success, string message)
        {
            if (!success) throw new InvalidOperationException(string.Join("\n", checks.Append("FAILED: " + message)));
            checks.Add(message);
        }

        Task Tap(Key key) => MoveKeys(key, 3);

        async Task MoveKeys(Key key, int frames)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            await Frames(frames);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames();
        }

        async Task Click(ushort buttons, Vector2 position = default)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = buttons, position = position });
            await Frames();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
            await Frames();
        }

        async Task FocusHome(SearchPlayer hero, string name, Vector3? from = null)
        {
            if (from != null)
            {
                var marker = new GameObject("FD-200 test stand");
                marker.transform.position = from.Value;
                hero.Place(marker.transform);
                Object.Destroy(marker);
                await Frames();
            }
            await FocusCollider(hero, GameObject.Find(name).GetComponent<Collider>());
        }

        async Task FocusCollider(SearchPlayer hero, Collider shape, float reach = 2.5f)
        {
            var view = hero.ViewCamera.transform;
            var target = FindAim(view.position, shape);
            Check(target.HasValue, "Reachable " + shape.name + (target.HasValue ? "" : DescribeAimFailure(hero, shape)));
            var hitTarget = false;
            for (int attempt = 0; attempt < 3 && !hitTarget; attempt++)
            {
                await AimAt(hero, target.Value);
                hitTarget = Physics.Raycast(view.position, view.forward, out var hit, reach) && hit.collider == shape;
            }
            Check(hitTarget, "Closest hit " + shape.name + (hitTarget ? "" : DescribeAimFailure(hero, shape)));
        }

        async Task AimAt(SearchPlayer player, Vector3 world)
        {
            var view = player.ViewCamera.transform;
            mouse.MakeCurrent();
            var angles = Quaternion.LookRotation(world - view.position).eulerAngles;
            var current = view.eulerAngles;
            InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(
                Mathf.DeltaAngle(current.y, angles.y), -Mathf.DeltaAngle(current.x, angles.x)) / .11f);
            await Frames();
        }
    }

    private static JObject Read(string path) => JObject.Parse((string)JObject.Parse(File.ReadAllText(path))["payload"]);

    private static async Task<SettlementSession> WaitSettlement(string name)
    {
        SettlementSession session = null;
        await Wait.Until(() => (session = Object.FindAnyObjectByType<SettlementSession>()) != null &&
            session.gameObject.scene.name == name && HasControl(session));
        return session;
    }

    private static object LoadEventRules(GameState state)
    {
        var type = typeof(GameState).Assembly.GetType("TrashHunter.PileRules", true);
        return type.GetMethod("Load", Members | BindingFlags.Static).Invoke(null,
            new[] { state.GetType().GetProperty("Story", Members).GetValue(state), Field(state,"catalog") });
    }

    private static int RollEvent(object rules, int seed, int expedition, int yard)
    {
        var yardType = typeof(GameState).Assembly.GetType("TrashHunter.SearchYard", true);
        return Convert.ToInt32(rules.GetType().GetMethod("RollEvent", Members).Invoke(rules,
            new[] { (object)seed, expedition, Enum.ToObject(yardType,yard) }));
    }

    private static object Field(object target, string name) => target.GetType().GetField(name, Members).GetValue(target);

    private static Vector3? FindAim(Vector3 origin, Collider collider)
    {
        var box = collider as BoxCollider;
        var bounds = collider.bounds;
        return (from x in new[] { 0f, -.34f, .34f }
                from y in new[] { .31f, 0f, -.31f }
                from z in new[] { 0f, -.34f, .34f }
                let sample = new Vector3(x, y, z)
                let point = box != null
                    ? box.transform.TransformPoint(box.center + Vector3.Scale(box.size, sample))
                    : bounds.center + Vector3.Scale(bounds.size, sample)
                where Physics.Raycast(origin, point - origin, out var hit, 3f, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) && hit.collider == collider
                select (Vector3?)point).FirstOrDefault();
    }

    private static string DescribeAimFailure(SearchPlayer player, Collider shape)
    {
        var camera = player.ViewCamera.transform;
        var bounds = shape.bounds;
        var offset = bounds.center - camera.position;
        var blocker = "none";
        if (Physics.Raycast(camera.position, offset.normalized, out var hit, offset.magnitude + .1f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            blocker = $"{hit.collider.name} (tag={hit.collider.tag}, layer={LayerMask.LayerToName(hit.collider.gameObject.layer)}, distance={hit.distance:F3} m)";
        }

        return $"\nDiagnostics: player={player.transform.position:F3}, camera={camera.position:F3}, " +
               $"forward={camera.forward:F3}, target={bounds.center:F3}, boundsSize={bounds.size:F3}, " +
               $"distance={offset.magnitude:F3} m, angle={Vector3.Angle(camera.forward, offset):F1}°, " +
               $"collider={shape.name} (enabled={shape.enabled}, trigger={shape.isTrigger}, " +
               $"layer={LayerMask.LayerToName(shape.gameObject.layer)}), firstBlocker={blocker}";
    }

    private static async Task<SearchSession> SearchReady()
    {
        SearchSession session = null;
        await Wait.Until(() =>
        {
            session = Object.FindAnyObjectByType<SearchSession>();
            return session != null && Field(session, "state") != null && HasControl(session);
        }, because: "the yard has control");
        return session;
    }
    private static bool HasControl(Component session) => Field(session, "scenes") is object coordinator &&
        (bool)coordinator.GetType().GetProperty("HasControl", Members).GetValue(coordinator);

    private static async Task Frames(int count = 3)
    {
        var until = Time.frameCount + count;
        await Wait.Until(() => Time.frameCount >= until);
    }
}
