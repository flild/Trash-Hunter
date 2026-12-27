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
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class CheckSO060
{
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.SO060.Environment";
    private const string Tape = "tape-measure-a";
    private const string Counter = "hand-counter-a";
    private static readonly string[] Finds = { Tape, Counter };
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    public static object PrepareRoute()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode && !Environment.GetCommandLineArgs()
            .Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"), "An isolated Edit Mode slot is required.");
        var (runId, sampled) = FindOrdinaryPile();
        var registered = InspectRegistration();
        SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
        {
            Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
            AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
        }));
        var folder = Path.GetFullPath($"Logs/ItemRoutes/SO060-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        var payload = Fixture(runId).ToString(Formatting.None);
        using var hash = SHA256.Create();
        File.WriteAllText(Path.Combine(folder, "slot.json"), new JObject
        {
            ["payload"] = payload,
            ["checksum"] = Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(payload)))
        }.ToString(Formatting.None));
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, "ru");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        return new { folder, runId, sampled, registered };
    }

    public static void Restore()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Stop Play Mode before restoring settings.");
        var saved = SessionState.GetString(RestoreKey, "");
        if (saved.Length == 0) return;
        var previous = JsonConvert.DeserializeObject<string[]>(saved);
        Environment.SetEnvironmentVariable(SaveDir, previous[0]);
        Environment.SetEnvironmentVariable(Locale, previous[1]);
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous[2])
            ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous[2]);
        SessionState.EraseString(RestoreKey);
    }

    public static Task<object> RunRoute() => Run(false);
    public static Task<object> RunResume() => Run(true);

    private static string[] InspectRegistration()
    {
        var checkedScenes = new[] { "SecondYard", "ResidentialYard", "ItemTest" };
        var loot = Call(Runtime("LootCatalog"), "Load");
        foreach (var name in checkedScenes)
        {
            var path = $"Assets/TrashHunter/Scenes/{name}.unity";
            Require(!SceneManager.GetSceneByPath(path).isLoaded, $"Close {name} before the isolated registration probe.");
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var session = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SearchSession>(true)).Single();
                Call(session, "StageSearch");
                if (name != "ItemTest") Call(session, "PreparePile", loot);
                var items = (SearchItem[])Field(session, "items");
                foreach (var id in Finds)
                    Require(items.Count(item => item.Id == id && item.GetComponent<MechanicalFind>() != null) == 1,
                        $"{name} registers one model for {id}.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
        return checkedScenes;
    }

    private static (string Id, int Samples) FindOrdinaryPile()
    {
        var loot = Call(Runtime("LootCatalog"), "Load");
        var story = Call(Runtime("StoryCatalog"), "Load", loot);
        var rules = Call(Runtime("PileRules"), "Load", story, loot);
        using var state = (GameState)Activator.CreateInstance(typeof(GameState), Members, null,
            new[] { loot, Call(Runtime("QuestCatalog"), "Load", loot), story }, null);
        var scenePath = "Assets/TrashHunter/Scenes/ContainerSearch.unity";
        Require(!SceneManager.GetSceneByPath(scenePath).isLoaded, "Use an Editor without ContainerSearch open for the generator probe.");
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        try
        {
            var session = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SearchSession>(true)).Single();
            Call(session, "StageSearch");
            var pile = Call(session, "PreparePile", loot);
            var spawn = Activator.CreateInstance(Runtime("PlayerPose"));
            var yard = Enum.Parse(Runtime("SearchYard"), "Service");
            for (var n = 1; n <= 512; n++)
            {
                var runId = new Guid(unchecked(n * 19349663), 0, 0, new byte[8]).ToString("N");
                var snapshot = JsonUtility.FromJson(Fixture(runId).ToString(Formatting.None), Runtime("RunSnapshot"));
                Set(state, "current", snapshot);
                var next = Call(state, "PrepareDeparture", 5, pile, spawn, yard);
                Require(next != null && (bool)Call(state, "Validate", next), $"Generated departure {n} is valid.");
                if (Convert.ToInt32(Field(next, "pileEvent")) != 0) continue;
                var world = ((Array)Field(next, "world")).Cast<object>();
                var loose = world.Where(item => string.IsNullOrEmpty((string)Field(item, "package")))
                    .Select(item => (string)Field(item, "key")).ToHashSet();
                if (!Finds.All(loose.Contains)) continue;
                var previous = Call(next, "Copy");
                Set(previous, "pileGeneratorVersion", 50);
                var oldWorld = ((Array)Call(pile, "Generate", previous, rules, null, null, -1)).Cast<object>();
                Require(!oldWorld.Any(item => Finds.Contains((string)Field(item, "key"))),
                    "Version 50 does not roll either new item.");
                return (runId, n);
            }
            throw new InvalidOperationException("No ordinary outing with both loose finds in the sample.");
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static async Task<object> Run(bool resume)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        Require(Application.isPlaying && folder != null && folder.StartsWith(Path.GetFullPath("Logs/ItemRoutes/SO060-"),
            StringComparison.OrdinalIgnoreCase), "Expected the isolated SO-060 slot.");
        var slot = Path.Combine(folder, "slot.json");
        var started = Time.frameCount;
        var checks = new List<string>();
        var settings = InputSystem.settings;
        var background = settings.backgroundBehavior;
        var editorInput = settings.editorInputBehaviorInPlayMode;
        var hardware = InputSystem.devices.Where(device => device.enabled && device is (Keyboard or Mouse)).ToArray();
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        foreach (var device in hardware) InputSystem.DisableDevice(device);
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        keyboard.MakeCurrent();
        mouse.MakeCurrent();
        try
        {
            var home = await Ready<SettlementSession>("Home");
            await Press(Key.Enter);
            var state = (GameState)Field(home, "state");
            if (!resume)
            {
                Call(Field(home, "scenes"), "Depart", false);
                var yard = await Ready<SearchSession>("ContainerSearch");
                state = (GameState)Field(yard, "state");
                Check(state.Expedition == 6 && Read(slot).Value<int>("pileGeneratorVersion") == 51 &&
                    Read(slot).Value<int>("pileEvent") == 0, "Day six generates an ordinary version 51 search.");
                var views = (SearchItem[])Field(yard, "items");
                for (var i = 0; i < Finds.Length; i++)
                {
                    var id = Finds[i];
                    var item = views.Single(view => view.Id == id);
                    var collider = item.GetComponent<BoxCollider>();
                    var placement = item.Placement(i * 2, 0, 0);
                    Check(item.gameObject.activeInHierarchy && collider.enabled && collider.size.x <= .10f &&
                        collider.size.z <= .10f && placement.Width == 2 && placement.Height == 2,
                        id + " is present as a compact 2 by 2 find.");
                    Check((bool)Call(state, "Take", id), "Took " + id + " through the normal item transaction.");
                    Call(yard, "ApplySnapshot");
                    await LockCursor();
                    await Press(Key.Q);
                    var player = (SearchPlayer)Field(yard, "player");
                    var camera = (Camera)Property(player, "ViewCamera");
                    var first = (RaycastHit)Call(yard, "AimHit");
                    Check((bool)Field(yard, "inspecting"), $"Q opens yard inspection for {id}. Player {player.transform.position:F3}, " +
                        $"camera {camera.transform.position:F3}, cursor {Cursor.lockState}, keyboard {Keyboard.current?.deviceId}/{keyboard.deviceId}, " +
                        $"held {state.HeldItemId}, target {collider.bounds}, first hit {first.collider?.name}.");
                    var model = item.GetComponent<MechanicalFind>();
                    if (id == Tape)
                        await InspectTape(model);
                    else
                    {
                        var before = File.ReadAllText(slot);
                        using (BlockWrite()) await Press(Key.E, .57f);
                        Check(File.ReadAllText(slot) == before && Tally(model) == 0, "Rejected yard write leaves the counter at zero.");
                        await Press(Key.E, .78f);
                        await Pause(.2f);
                        Check(Tally(model) == 1 && Item("world", id).Value<int>("tally") == 1 && DrumTurned(model),
                            "A long press advances exactly one digit and writes it to the yard slot.");
                    }
                    await Press(Key.Q);
                    await Pause(.23f);
                    Check((bool)Call(state, "Pack", placement) && state.Bag.TryGetPlacement(id, out _), "Packed " + id + ".");
                    Call(yard, "ApplySnapshot");
                }
                Check((bool)Call(Field(yard, "scenes"), "SaveAndTravel",
                    (Func<bool>)(() => (bool)Call(state, "ReturnHome", state.Expedition))), "Returned with both packed finds.");
                home = await Ready<SettlementSession>("Home");
                state = (GameState)Field(home, "state");
                Check(Item("home", Counter).Value<int>("tally") == 1 && Item("home", Tape) != null,
                    "Transport preserves the counter reading and both finds.");
                var counter = Stock(Counter);
                var tape = Stock(Tape);
                Check((bool)Call(state, "PlaceHomeItem", counter, new Vector3(0f, 0f, -2.4f), 0) &&
                    (bool)Call(state, "PlaceHomeItem", tape, new Vector3(.35f, 0f, -2.4f), 0), "Placed both finds at home.");
                Call(home, "ApplyHomeAppliances");
                await InspectHome(home, Tape, .35f);
                var placedTape = HomeModel(Tape).GetComponent<MechanicalFind>();
                await InspectTape(placedTape);
                await Press(Key.E, .55f);
                await Pause(.37f);
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "tape-inspection.png"));
                await Frames(3);
                await Press(Key.Q);
                Check(!(bool)Property(placedTape, "Extended"), "Closing inspection retracts the tape.");
            }
            else
            {
                Check(state.RecoveryNotice == null && state.Error == null && Item("home", Counter).Value<int>("tally") == 1,
                    "A separate Play session restores the recorded count.");
                await InspectHome(home, Counter, 0f);
                var model = HomeModel(Counter).GetComponent<MechanicalFind>();
                Check(Tally(model) == 1 && DrumTurned(model), "The placed counter shows its restored drum position.");
                var before = File.ReadAllText(slot);
                using (BlockWrite()) await Press(Key.E, .57f);
                Check(Tally(model) == 1 && File.ReadAllText(slot) == before, "Rejected home write leaves the displayed and stored count at one.");
                await Press(Key.E, .68f);
                await Pause(.2f);
                Check(Tally(model) == 2 && Item("home", Counter).Value<int>("tally") == 2,
                    "Home inspection advances the same restored counter once.");
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "counter-inspection.png"));
                await Frames(3);
                await Press(Key.Q);
                Call(home, "EndFreeWalk");
                Call(home, "ShowStock", new object[] { null });
                Set(home, "selection", Array.FindIndex(state.Home.ToArray(), item => item.key == Counter));
                Call(home, "OpenBench");
                await Press(Key.Q);
                var bench = (MechanicalFind)Property(Field(home, "workbench"), "DisplayedMechanical");
                Check(Field(home, "mode").ToString() == "BenchInspect" && Tally(bench) == 2,
                    "Q inspects the same counter on the workbench with its current reading.");
                await Press(Key.E, .59f);
                Check(Tally(bench) == 3 && Item("home", Counter).Value<int>("tally") == 3 &&
                    Tally(HomeModel(Counter).GetComponent<MechanicalFind>()) == 3, "Bench use updates the stock and placed counter together.");
                await Press(Key.Q);
                await Press(Key.Escape);
                Set(home, "selection", Array.FindIndex(state.Home.ToArray(), item => item.key == Tape));
                Call(home, "OpenBench");
                await Press(Key.Q);
                var benchTape = (MechanicalFind)Property(Field(home, "workbench"), "DisplayedMechanical");
                Check(Field(home, "mode").ToString() == "BenchInspect" && (bool)Property(benchTape, "IsTape"),
                    "Q inspects the tape measure on the workbench.");
                await InspectTape(benchTape);
                await Press(Key.Q);
                await Press(Key.Escape);
                Call(home, "Travel", RunLocation.Trader);
                var trader = await Ready<SettlementSession>("Trader");
                state = (GameState)Field(trader, "state");
                foreach (var id in Finds)
                {
                    var stored = Stock(id);
                    var stand = Field(trader, "counter");
                    Call(stand, "Show", stored, false);
                    var view = (GameObject)Field(stand, "displayed");
                    Check(view.activeInHierarchy && (id == Tape || Tally(view.GetComponent<MechanicalFind>()) == 3),
                        id + " appears on the sale counter with the expected state.");
                    var offer = state.Quote(stored);
                    var cash = state.Balance;
                    Check(offer.Price > 0 && state.Sell(offer) && state.Balance == cash + offer.Price &&
                        Item("home", id) == null && !state.Sell(offer), id + " sells once for " + offer.Price + " rubles.");
                }
            }
        }
        finally
        {
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
            foreach (var device in hardware) InputSystem.EnableDevice(device);
            settings.backgroundBehavior = background;
            settings.editorInputBehaviorInPlayMode = editorInput;
        }
        return new { phase = resume ? "resume" : "route", folder, frames = Time.frameCount - started, passed = checks.Count, checks };

        HomeItem Stock(string id) => ((GameState)Field(Object.FindAnyObjectByType<SettlementSession>(), "state")).Home.Single(item => item.key == id);
        JToken Item(string section, string id) => Read(slot)[section].SingleOrDefault(item => item.Value<string>("key") == id);
        FileStream BlockWrite() => new(Path.Combine(folder, "slot.pending"), FileMode.Create, FileAccess.ReadWrite, FileShare.None);
        void Check(bool success, string message)
        {
            Require(success, string.Join("\n", checks.Append("FAILED: " + message)));
            checks.Add(message);
        }

        async Task InspectTape(MechanicalFind model)
        {
            await Press(Key.E, .58f);
            await Pause(.35f);
            Check((bool)Property(model, "Extended") && Mathf.Abs((float)Field(model, "extension") - .30f) < .001f,
                "Holding E extends the marked blade to 30 cm.");
            var endMark = ((Transform)Field(model, "graduations")).Find("30 cm");
            Check(endMark.gameObject.activeInHierarchy, "The 30 cm graduation is visible.");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
            await Wait.Until(() => Object.FindObjectsByType<AudioSource>().Any(source =>
                source.clip?.name == "Mechanical ratchet click" && source.clip.samples > 0),
                timeoutMs: 2000, pollMs: 0, because: "retraction emits the short mechanical click");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames(3);
            Check(!(bool)Property(model, "Extended") && (float)Field(model, "extension") == 0f &&
                !endMark.gameObject.activeSelf, "The next hold retracts the blade with a click and hides its graduations.");
        }

        async Task Press(Key key, float duration = 0f)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            if (duration > 0f) await Pause(duration); else await Frames(3);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames(3);
        }

        async Task LockCursor()
        {
            if (Cursor.lockState == CursorLockMode.Locked) return;
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
            await Frames(3);
            InputSystem.QueueStateEvent(mouse, new MouseState());
            await Frames(3);
        }

        async Task InspectHome(SettlementSession home, string id, float x)
        {
            await LockCursor();
            var player = (SearchPlayer)Field(home, "player");
            var view = (Camera)Property(player, "ViewCamera");
            var model = HomeModel(id);
            var collider = model.GetComponent<BoxCollider>();
            var marker = new GameObject("SO-060 test pose");
            var position = new Vector3(x, 0f, -1.05f);
            marker.transform.SetPositionAndRotation(position,
                Quaternion.LookRotation(collider.bounds.center - position - (view.transform.position - player.transform.position)));
            player.Place(marker.transform);
            Object.Destroy(marker);
            await Frames(3);
            var ray = new Ray(view.transform.position, view.transform.forward);
            var hit = Physics.Raycast(ray, out var first, 2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Check(hit && first.collider == collider,
                $"Home aim at {id}: first hit {first.collider?.name}, target {collider.bounds.center:F3}, camera {ray.origin:F3}.");
            await Press(Key.Q);
            Check(Field(home, "inspectedCache") is HomeAppliance appliance && ReferenceEquals(Property(appliance, "Model"), model),
                "Q opens placed home inspection for " + id + ".");
        }
    }

    private static GameObject HomeModel(string key) => (GameObject)Property(
        GameObject.Find(key + " home 6").GetComponent<HomeAppliance>(), "Model");
    private static int Tally(MechanicalFind model) => (int)Field(model, "tally");
    private static bool DrumTurned(MechanicalFind model) => Quaternion.Angle(
        ((Transform[])Field(model, "drums"))[^1].localRotation, Quaternion.identity) > 30f;

    private static JObject Fixture(string runId)
    {
        var fixture = Read("AgentScripts/Fixtures/gp070-departure.json");
        fixture["runId"] = runId;
        fixture["food"] = 100;
        fixture["water"] = 100;
        fixture["hasWorkbench"] = true;
        fixture["supplies"] = new JArray();
        return fixture;
    }

    private static Type Runtime(string name) => typeof(GameState).Assembly.GetType("TrashHunter." + name, true);
    private static object Property(object value, string name) => value.GetType().GetProperty(name, Members).GetValue(value);
    private static object Field(object value, string name) => value.GetType().GetField(name, Members).GetValue(value);
    private static void Set(object value, string name, object data) => value.GetType().GetField(name, Members).SetValue(value, data);
    private static object Call(object value, string name, params object[] args) =>
        (value as Type ?? value.GetType()).GetMethod(name, Members).Invoke(value is Type ? null : value, args);
    private static JObject Read(string path) => JObject.Parse((string)JObject.Parse(File.ReadAllText(path))["payload"]);
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
    private static Task Frames(int count)
    {
        var target = Time.frameCount + count;
        return Wait.Until(() => Time.frameCount >= target);
    }
    private static Task Pause(double duration)
    {
        var target = Time.realtimeSinceStartupAsDouble + duration;
        return Wait.Until(() => Time.realtimeSinceStartupAsDouble >= target);
    }
    private static async Task<T> Ready<T>(string scene) where T : Component
    {
        T value = null;
        await Wait.Until(() =>
        {
            value = Object.FindAnyObjectByType<T>();
            return value != null && value.gameObject.scene.name == scene &&
                Field(value, "scenes") is object coordinator && (bool)Property(coordinator, "HasControl");
        }, because: scene + " has control");
        return value;
    }
}
