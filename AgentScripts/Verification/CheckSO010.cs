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

public static class CheckSO010
{
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.SO010.Environment";
    private const string Fridge = "fridge-a";
    private const string Find = "plug-a";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static object PrepareRoute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Environment.GetCommandLineArgs().Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"))
            throw new InvalidOperationException("Run with an isolated slot in Edit Mode.");

        SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
        {
            Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
            AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
        }));
        var folder = Path.GetFullPath($"Logs/ItemRoutes/SO010-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        var fixture = Read("AgentScripts/Fixtures/gp070-departure.json");
        fixture["expedition"] = 2;
        fixture["runId"] = "00000027000000000000000000000007";
        fixture["food"] = 100;
        fixture["water"] = 100;
        fixture["supplies"] = new JArray();
        fixture["story"] = 7;
        fixture["hasCart"] = true;
        fixture["carrier"] = 3;
        fixture["home"] = new JArray(new JObject
        {
            ["key"] = Fridge, ["expedition"] = 1, ["brandId"] = "samsunduk",
            ["cache"] = new JObject { ["closed"] = true, ["contents"] = Find }
        });
        var payload = fixture.ToString(Formatting.None);
        using var hash = SHA256.Create();
        File.WriteAllText(Path.Combine(folder, "slot.json"), new JObject
        {
            ["payload"] = payload,
            ["checksum"] = Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(payload)))
        }.ToString(Formatting.None));
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, "ru");
        EditorSceneManager.playModeStartScene =
            AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        return new { folder };
    }

    public static void Restore()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before restoring settings.");
        var saved = SessionState.GetString(RestoreKey, "");
        if (saved.Length == 0) return;
        var previous = JsonConvert.DeserializeObject<string[]>(saved);
        Environment.SetEnvironmentVariable(SaveDir, previous[0]);
        Environment.SetEnvironmentVariable(Locale, previous[1]);
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous[2])
            ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous[2]);
        SessionState.EraseString(RestoreKey);
    }

    public static Task<object> RunRoute() => Run("route");
    public static Task<object> RunResume() => Run("resume");

    private static async Task<object> Run(string phase)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        if (!Application.isPlaying || folder == null ||
            !folder.StartsWith(Path.GetFullPath("Logs/ItemRoutes/SO010-"), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Expected an isolated SO-010 slot.");

        var slot = Path.Combine(folder, "slot.json");
        var checks = new List<string>();
        var started = Time.frameCount;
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
            await KeyPress(Key.Enter);
            if (phase == "route")
            {
                Call(Field(home, "scenes"), "Depart", true);
                var yard = await Ready<SearchSession>("SecondYard");
                var state = State(yard);
                var player = (SearchPlayer)Field(yard, "player");
                var views = (SearchItem[])Field(yard, "items");
                var find = views.Single(item => item.Id == Find);
                var initial = Call(Property(state, "Snapshot"), "Copy");
                var layout = (Array)Field(initial, "world");
                var index = Array.FindIndex(layout.Cast<object>().ToArray(), item => (string)Field(item, "key") == Fridge);
                if (index < 0)
                {
                    index = Array.FindIndex(layout.Cast<object>().ToArray(), item => (string)Field(item, "key") == "toaster-a");
                    var fixtureFridge = layout.GetValue(index);
                    Set(fixtureFridge, "key", Fridge);
                    Set(fixtureFridge, "brandId", "samsunduk");
                    Set(fixtureFridge, "dirt", Enum.ToObject(Field(fixtureFridge, "dirt").GetType(), 0));
                    Set(fixtureFridge, "rotation", Quaternion.identity);
                    Set(fixtureFridge, "position", player.transform.position + player.transform.forward * 1.8f + Vector3.up * .86f);
                    layout.SetValue(fixtureFridge, index);
                }
                Check(World(Find) == null && !find.gameObject.activeSelf,
                    "The test content is absent from ordinary loot.");

                SetupCache(Find);
                await LockCursor();
                await KeyPress(Key.Q);
                Check((bool)Field(yard, "inspecting"), "Q inspects the held fridge in the workshop.");
                Check(state.Bag.TryPack("SO-010 placement blocker",
                    new BagPlacement(0, 0, state.Bag.Width, state.Bag.Height, false)),
                    "The test occupied every carrier cell for the reveal.");
                var before = File.ReadAllText(slot);
                using (BlockWrite())
                    await KeyPress(Key.E, hold: true);
                Check(File.ReadAllText(slot) == before && state.Error != null && !find.gameObject.activeSelf,
                    "Rejected yard save retains the closed cache and creates no physical find.");
                await KeyPress(Key.E, hold: true);
                Check(World(Find)?["cacheSource"]?.Value<string>() == Fridge && !World(Find).Value<bool>("packed") &&
                    find.gameObject.activeSelf && !CacheClosed(World(Fridge)),
                    "The freezer releases a physical find with a full carrier.");
                await KeyPress(Key.E, hold: true);
                Check(Read(slot)["world"].Count(item => item.Value<string>("key") == Find) == 1,
                    "Repeated door action cannot release a second yard find.");

                await KeyPress(Key.Q);
                await Seconds(.25);
                SetupCache(null);
                await KeyPress(Key.Q);
                await KeyPress(Key.E, hold: true);
                Check(!CacheClosed(World(Fridge)) && World(Find) == null,
                    "The empty fridge cache opens without producing a find.");
                await KeyPress(Key.Q);
                await Seconds(.25);

                SetupCache(Find);
                Check((bool)Call(state, "Pack", new BagPlacement(0, 0, 1, 1, true)) &&
                    World(Fridge).Value<bool>("packed") && CacheClosed(World(Fridge)),
                    "The closed fridge fits sideways on the cart and keeps its contents.");
                Call(yard, "ApplySnapshot");
                var packages = Read(slot)["world"].Where(item => !string.IsNullOrEmpty(item.Value<string>("package")))
                    .GroupBy(item => item.Value<string>("package")).ToArray();
                Check(packages.Any(group => group.Key == "sack-a") && packages.Any(group => group.Key == "parcel-a"),
                    "The same generated layout contains a full sack and carton.");
                foreach (var package in packages)
                {
                    var poses = package.ToDictionary(item => item.Value<string>("key"), item => new Vector3(0, 1, 0));
                    Check(!(bool)Call(state, "Take", package.Key) && (bool)Call(state, "OpenPackage", package.Key, poses) &&
                        poses.Keys.All(key => string.IsNullOrEmpty(World(key).Value<string>("package"))) &&
                        !(bool)Call(state, "OpenPackage", package.Key, poses),
                        $"Full {package.Key} is unpacked in the yard and releases each item once.");
                }
                Check((bool)Call(Field(yard, "scenes"), "SaveAndTravel",
                    (Func<bool>)(() => (bool)Call(state, "ReturnHome", state.Expedition))),
                    "Returned home through the normal exit transaction.");
                home = await Ready<SettlementSession>("Home");
                var carried = Stock(3);
                Check(CacheClosed(carried) && carried["cache"].Value<string>("contents") == Find &&
                    State(home).Home.All(item => item.key != Find), "The save carries only the closed fridge and its nested contents.");
                var shell = State(home).Home.Single(item => item.key == Fridge && item.expedition == 3);
                Check((bool)Call(State(home), "PlaceHomeItem", shell, new Vector3(0, 0, -2.4f), 0),
                    "The transported fridge can be placed at home.");

                void SetupCache(string contents)
                {
                    var next = Call(initial, "Copy");
                    var items = (Array)Field(next, "world");
                    var shell = items.GetValue(index);
                    var cache = Field(shell, "cache");
                    Set(cache, "closed", true);
                    Set(cache, "contents", contents);
                    Set(shell, "cache", cache);
                    items.SetValue(shell, index);
                    Check((bool)Call(state, "Publish", next) && (bool)Call(state, "Take", Fridge),
                        $"Loaded a separate {(contents == null ? "empty" : "filled")} SO-010 test state.");
                    Call(yard, "ApplySnapshot");
                }
            }
            else
            {
                var state = State(home);
                Check(state.Error == null && state.RecoveryNotice == null && CacheClosed(Stock(3)) &&
                    Stock(3)["cache"].Value<string>("contents") == Find,
                    "A fresh Play session loads the transported fridge with the same contents.");
                var hero = (SearchPlayer)Field(home, "player");
                var fridge = GameObject.Find(Fridge + " home 3").GetComponent<HomeAppliance>();
                await AimAt(hero, fridge.GetComponentInChildren<BoxCollider>(), new Vector3(0, 0, -1));
                await KeyPress(Key.Q);
                Check(ReferenceEquals(Field(home, "inspectedCache"), fridge), "Q inspects the placed fridge.");
                var before = File.ReadAllText(slot);
                using (BlockWrite())
                    await KeyPress(Key.E);
                Check(File.ReadAllText(slot) == before && state.Error != null &&
                    !Read(slot)["homeCacheFinds"].Any(), "Rejected home save leaves the closed cache and creates no drop.");
                await KeyPress(Key.E);
                Check(!CacheClosed(Stock(3)) && Read(slot)["homeCacheFinds"].Count() == 1 &&
                    state.Home.All(item => item.key != Find), "The find is placed in the room and awaits manual pickup.");
                await KeyPress(Key.E);
                Check(Read(slot)["homeCacheFinds"].Count() == 1, "Opening again produces no duplicate at home.");
                await KeyPress(Key.Q);
                await KeyPress(Key.F5);
                await Wait.Until(() => home == null, because: "F5 unloads the old Home scene");
                home = await Ready<SettlementSession>("Home");
                await KeyPress(Key.Enter);
                var drop = GameObject.Find(Find + " home 3");
                Check(drop != null && !CacheClosed(Stock(3)), "Reload restores the drop and the opened cache.");
                var from = new Vector3(0, 0, -1);
                await AimAt((SearchPlayer)Field(home, "player"), drop.GetComponentInChildren<BoxCollider>(), from);
                await KeyPress(Key.E);
                state = State(home);
                Check(!Read(slot)["homeCacheFinds"].Any() &&
                    state.Home.Count(item => item.key == Find && item.expedition == 3) == 1,
                    "Manual pickup moves the one find into home stock.");

                Call(home, "Travel", RunLocation.Trader);
                var trader = await Ready<SettlementSession>("Trader");
                state = State(trader);
                var closed = state.Home.Single(item => item.key == Fridge && item.expedition == 1);
                var opened = state.Home.Single(item => item.key == Fridge && item.expedition == 3);
                var offer = state.Quote(closed);
                var cash = state.Balance;
                Check(CacheClosed(Stock(1)) && offer.Price > 0 && offer.Price == state.Quote(opened).Price &&
                    state.Sell(offer) && state.Balance == cash + offer.Price && Stock(1) == null &&
                    !state.Home.Any(item => item.key == Find && item.expedition == 1) && !state.Sell(offer),
                    "The trader pays the ordinary fridge price once and keeps the closed contents.");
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
        return new { phase, folder, frames = Time.frameCount - started, passed = checks.Count, checks };

        JToken World(string key) => Read(slot)["world"].SingleOrDefault(item => item.Value<string>("key") == key);
        JToken Stock(int day) => Read(slot)["home"].SingleOrDefault(item =>
            item.Value<string>("key") == Fridge && item.Value<int>("expedition") == day);
        FileStream BlockWrite() => new(Path.Combine(folder, "slot.pending"), FileMode.Create, FileAccess.ReadWrite, FileShare.None);
        void Check(bool success, string message)
        {
            if (!success) throw new InvalidOperationException(string.Join("\n", checks.Append("FAILED: " + message)));
            checks.Add(message);
        }
        async Task KeyPress(Key key, bool hold = false)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            if (hold) await Seconds(.6); else await Frames(3);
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
        async Task AimAt(SearchPlayer player, Collider collider, Vector3 position)
        {
            await LockCursor();
            var marker = new GameObject("SO-010 test pose");
            player.Place(marker.transform);
            var view = (Camera)Property(player, "ViewCamera");
            var height = view.transform.position.y;
            var target = collider.bounds.center;
            var look = Quaternion.LookRotation(target - position - Vector3.up * height);
            marker.transform.SetPositionAndRotation(position, look);
            player.Place(marker.transform);
            Object.Destroy(marker);
            await Frames(3);
            var ray = new Ray(view.transform.position, view.transform.forward);
            var hit = Physics.Raycast(ray, out var first, 2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Check(hit && first.collider == collider,
                $"Expected first hit {collider.name} at {target:F2}. Found {first.collider?.name} from {ray.origin:F2} looking {ray.direction:F2}.");
        }
    }

    private static bool CacheClosed(JToken item) => item?["cache"]?.Value<bool>("closed") == true;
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

    private static Task Frames(int count)
    {
        var target = Time.frameCount + count;
        return Wait.Until(() => Time.frameCount >= target);
    }
    private static Task Seconds(double elapsed)
    {
        var target = Time.realtimeSinceStartupAsDouble + elapsed;
        return Wait.Until(() => Time.realtimeSinceStartupAsDouble >= target);
    }

    private static GameState State(Component value) => (GameState)Field(value, "state");
    private static object Property(object value, string name) => value.GetType().GetProperty(name, Members).GetValue(value);
    private static object Field(object value, string name) => value.GetType().GetField(name, Members).GetValue(value);
    private static void Set(object value, string name, object data) => value.GetType().GetField(name, Members).SetValue(value, data);
    private static object Call(object value, string name, params object[] args) =>
        value.GetType().GetMethod(name, Members).Invoke(value, args);
    private static JObject Read(string path) => JObject.Parse((string)JObject.Parse(File.ReadAllText(path))["payload"]);
}
