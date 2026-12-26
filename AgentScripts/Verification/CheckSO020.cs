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

public static class CheckSO020Cash
{
    public static object PrepareRoute() => CheckSO020.Prepare("cash");
    public static Task<object> RunRoute() => CheckSO020.Run("cash");
    public static void Restore() => CheckSO020.Restore();
}

public static class CheckSO020Jewelry
{
    public static object PrepareRoute() => CheckSO020.Prepare("jewelry");
    public static Task<object> RunRoute() => CheckSO020.Run("jewelry");
    public static Task<object> RunResume() => CheckSO020.Run("resume");
    public static void Restore() => CheckSO020.Restore();
}

public static class CheckSO020CashHome
{
    public static object PrepareRoute() => CheckSO020.Prepare("cash-home");
    public static Task<object> RunRoute() => CheckSO020.Run("cash-home");
    public static Task<object> RunResume() => CheckSO020.Run("resume-cash");
    public static void Restore() => CheckSO020.Restore();
}

public static class CheckSO020Skip
{
    public static object PrepareRoute() => CheckSO020.Prepare("skip");
    public static Task<object> RunRoute() => CheckSO020.Run("skip");
    public static void Restore() => CheckSO020.Restore();
}

public static class CheckSO020
{
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.SO020.Environment";
    private const string Tin = "coffee-tin-a";
    private const string Bear = "teddy-bear-a";
    private const string Cash = "cache-cash";
    private const string Jewelry = "cache-jewelry";
    private const string CashRunId = "093a04f8000000000000000000000000";
    private const string JewelryRunId = "983d51fc000000000000000000000000";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static |
        BindingFlags.Public | BindingFlags.NonPublic;

    public static object InspectGeneration()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run the generation probe in Edit Mode.");

        var loot = Call(Runtime("LootCatalog"), "Load");
        var story = Call(Runtime("StoryCatalog"), "Load", loot);
        using var state = (GameState)Activator.CreateInstance(typeof(GameState), Members, null,
            new[] { loot, Call(Runtime("QuestCatalog"), "Load", loot), story }, null);
        var scenePath = "Assets/TrashHunter/Scenes/ContainerSearch.unity";
        if (SceneManager.GetSceneByPath(scenePath).isLoaded)
            throw new InvalidOperationException("Use an Editor without ContainerSearch open for the isolated generator probe.");
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        var cases = new Dictionary<string, string>();
        var sampled = 0;
        var eligible = 0;
        var withCache = 0;
        try
        {
            var session = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<SearchSession>(true)).Single();
            Call(session, "StageSearch");
            var pile = Call(session, "PreparePile", loot);
            var yard = Enum.ToObject(Runtime("SearchYard"), 0);
            var spawn = Activator.CreateInstance(Runtime("PlayerPose"));
            for (var n = 1; n <= 256; n++)
            {
                var runId = new Guid(unchecked(n * 19349663), 0, 0, new byte[8]).ToString("N");
                var snapshot = JsonUtility.FromJson(Fixture(runId).ToString(Formatting.None), Runtime("RunSnapshot"));
                Require((bool)Call(state, "Validate", snapshot), "The current game accepts the starting fixture.");
                Set(state, "current", snapshot);
                var next = Call(state, "PrepareDeparture", 5, pile, spawn, yard);
                Require(next != null, $"Generated departure {n}.");
                Require((bool)Call(state, "Validate", next), $"Valid world snapshot {n}.");
                var world = ((Array)Field(next, "world")).Cast<object>().ToArray();
                var hosts = world.Where(o => (string)Field(o, "key") is Tin or Bear).ToArray();
                var caches = hosts.Where(o => (bool)Field(Field(o, "cache"), "closed")).ToArray();
                Require(caches.Length <= 1 && world.All(o => (string)Field(o, "key") is not (Cash or Jewelry)),
                    $"Unique unreleased find in departure {n}.");
                sampled++;
                if (hosts.Length > 0 && Convert.ToInt32(Field(next, "pileEvent")) == 0) eligible++;
                if (caches.Length == 0) continue;
                withCache++;
                Require(Convert.ToInt32(Field(next, "pileEvent")) == 0, "Caches belong to ordinary outings.");
                var host = caches[0];
                var kind = (string)Field(host, "key") == Tin ? "cash" : "jewelry";
                Require((string)Field(Field(host, "cache"), "contents") == (kind == "cash" ? Cash : Jewelry),
                    "The shell has its approved contents.");
                if (string.IsNullOrEmpty((string)Field(host, "package"))) cases.TryAdd(kind, runId);
            }
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }

        var odds = VerifyOdds();
        Require(cases.ContainsKey("cash") && cases.ContainsKey("jewelry"), "Found naturally generated case for each route.");
        return new { sampled, eligible, withCache, odds, cases };
    }

    private static object VerifyOdds()
    {
        var type = Runtime("WorldItem");
        var run = Activator.CreateInstance(Runtime("RunSnapshot"));
        var version = (int)Runtime("SearchPile").GetField("GeneratorVersion", Members).GetRawConstantValue();
        Set(run, "pileGeneratorVersion", version);
        Set(run, "expedition", 2);
        Set(run, "pileEvent", Enum.ToObject(Runtime("ExpeditionEvent"), 0));
        var tin = Activator.CreateInstance(type);
        var bear = Activator.CreateInstance(type);
        Set(tin, "key", Tin);
        Set(bear, "key", Bear);
        var layout = Array.CreateInstance(type, 2);
        var tins = 0;
        var bears = 0;
        var selectedSeed = 0;
        for (var n = 1; n <= 12000; n++)
        {
            Set(run, "pileSeed", unchecked(n * 1597334677));
            Assign();
            Require(!Closed(0) || !Closed(1), "Maximum one cache with both hosts.");
            if (Closed(0)) tins++;
            if (Closed(1)) bears++;
            if (Closed(0) || Closed(1)) selectedSeed = (int)Field(run, "pileSeed");
        }
        Require(tins + bears is > 1080 and < 1320 && (double)tins / bears is > 1.65 and < 2.4,
            "The sample matches the approved frequency and relative weights.");
        Set(run, "pileSeed", selectedSeed);
        Assign();
        var expectedTin = Closed(0);
        Assign();
        Require(Closed(0) == expectedTin && Closed(1) != expectedTin, "The same seed selects the same host.");
        var only = Array.CreateInstance(type, 1);
        foreach (var host in new[] { tin, bear })
        {
            only.SetValue(host, 0);
            Call(Runtime("ItemCache"), "Assign", run, only);
            Require((bool)Field(Field(only.GetValue(0), "cache"), "closed"), "A lone host can receive a cache.");
        }
        Set(run, "expedition", 1);
        Assign();
        Require(!Closed(0) && !Closed(1), "Day one is excluded even with a winning roll.");
        Set(run, "expedition", 2);
        Set(run, "pileEvent", Enum.ToObject(Runtime("ExpeditionEvent"), 1));
        Assign();
        Require(!Closed(0) && !Closed(1), "Yard events are excluded even with a winning roll.");
        Set(run, "pileEvent", Enum.ToObject(Runtime("ExpeditionEvent"), 0));
        var cacheVersion = (int)Runtime("SearchPile").GetField("CacheVersion", Members).GetRawConstantValue();
        Set(run, "pileGeneratorVersion", cacheVersion);
        Assign();
        Require(Closed(0) == expectedTin && Closed(1) != expectedTin, "The first supported manifest keeps the same cache draw.");
        Set(run, "pileGeneratorVersion", cacheVersion - 1);
        Assign();
        Require(!Closed(0) && !Closed(1), "Manifests before caches are excluded from assignment.");
        return new { samples = 12000, tins, bears };

        void Assign()
        {
            layout.SetValue(tin, 0);
            layout.SetValue(bear, 1);
            Call(Runtime("ItemCache"), "Assign", run, layout);
        }
        bool Closed(int index) => (bool)Field(Field(layout.GetValue(index), "cache"), "closed");
    }

    public static object Prepare(string mode)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Environment.GetCommandLineArgs().Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"))
            throw new InvalidOperationException("Run with an isolated slot in Edit Mode.");
        var fixture = Fixture(mode == "jewelry" ? JewelryRunId : CashRunId);
        SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
        {
            Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
            AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
        }));
        var folder = Path.GetFullPath($"Logs/ItemRoutes/SO020-{mode}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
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

    public static async Task<object> Run(string mode)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        if (!Application.isPlaying || folder == null ||
            !folder.StartsWith(Path.GetFullPath("Logs/ItemRoutes/SO020-"), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Expected an isolated SO-020 slot.");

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
            await Press(Key.Enter);
            var state = State(home);
            if (mode.StartsWith("resume", StringComparison.Ordinal))
            {
                var cash = mode == "resume-cash";
                var host = cash ? Tin : Bear;
                var contents = cash ? Cash : Jewelry;
                Check(state.RecoveryNotice == null && state.Error == null && Contents(Stock(host)) == contents,
                    "Cold resume keeps the generated shell and its contents.");
                var shell = GameObject.Find(host + " home 6").GetComponent<HomeAppliance>();
                await Aim(Player(home), shell.GetComponentInChildren<BoxCollider>(), new Vector3(0f, 0f, -1f));
                await Press(Key.Q);
                Check(ReferenceEquals(Field(home, "inspectedCache"), shell), "Q inspects the placed shell.");
                if (cash)
                {
                    await Rotate();
                    Check(Clue(Field(home, "homeCacheClues")) == "cache.knock", "Turning the tin at home produces the same clue.");
                }
                else
                {
                    await Press(Key.R, .28f);
                    Check(Clue(Field(home, "homeCacheClues")) == "cache.resistance",
                        "R meets resistance under the stuffing.");
                }
                var before = File.ReadAllText(slot);
                using (BlockWrite()) await Press(Key.E, .55f);
                Check(File.ReadAllText(slot) == before && Contents(Stock(host)) == contents &&
                    !Read(slot)["homeCacheFinds"].Any(), "Rejected home save leaves the contents inside.");
                var balance = state.Balance;
                await Press(Key.E, .55f);
                Check(Contents(Stock(host)) == null && Read(slot)["homeCacheFinds"].Count() == 1 &&
                    state.Home.All(item => item.key != contents) && state.Balance == balance,
                    "The content appears physically beside the player pending manual pickup.");
                await Press(Key.E, .55f);
                Check(Read(slot)["homeCacheFinds"].Count() == 1, "A reopened shell cannot produce another find.");
                await Press(Key.Q);
                await Press(Key.F5);
                await Wait.Until(() => home == null, because: "F5 replaced Home");
                home = await Ready<SettlementSession>("Home");
                await Press(Key.Enter);
                var drop = GameObject.Find(contents + " home 6").GetComponentInChildren<BoxCollider>();
                await Aim(Player(home), drop, new Vector3(drop.bounds.center.x, 0f, drop.bounds.center.z + 1.25f));
                state = State(home);
                before = File.ReadAllText(slot);
                using (BlockWrite()) await Press(Key.E);
                Check(File.ReadAllText(slot) == before && drop.gameObject.activeInHierarchy && state.Balance == balance,
                    "Rejected home pickup leaves the find pending after F5.");
                await Press(Key.E);
                Check(!Read(slot)["homeCacheFinds"].Any() &&
                    state.Home.Count(item => item.key == contents) == (cash ? 0 : 1) &&
                    state.Balance == balance + (cash ? 50 : 0), "Manual pickup awards exactly one find after F5.");
                await Sell(home, host, 60, cash ? null : Jewelry, cash ? 0 : 120);
            }
            else
            {
                var isBear = mode == "jewelry";
                var host = isBear ? Bear : Tin;
                var contents = isBear ? Jewelry : Cash;
                Call(Field(home, "scenes"), "Depart", false);
                var yard = await Ready<SearchSession>("ContainerSearch");
                state = State(yard);
                var views = (SearchItem[])Field(yard, "items");
                var shell = views.Single(item => item.Id == host);
                var find = views.Single(item => item.Id == contents);
                Check(state.Expedition == 6 && Read(slot).Value<int>("pileEvent") == 0 &&
                    Contents(World(host)) == contents && World(contents) == null && shell.gameObject.activeSelf &&
                    !find.gameObject.activeSelf, "The actual ordinary departure generates a hidden find in a visible shell.");
                Check((bool)Call(state, "Take", host), "Took the generated shell using the ordinary item transaction.");
                Call(yard, "ApplySnapshot");
                if (mode == "cash")
                {
                    await LockCursor();
                    await Press(Key.Q);
                    var inspecting = (bool)Field(yard, "inspecting");
                    var clue = inspecting ? Clue(Field(yard, "cacheInspection")) : null;
                    Check(inspecting && clue == null, "Inspection waits for movement before revealing a clue. " +
                        $"Mode {Field(yard, "mode")}, cursor {Cursor.lockState}, held {state.HeldItemId}, clue {clue}.");
                    await Rotate();
                    Check(Clue(Field(yard, "cacheInspection")) == "cache.knock" &&
                        Object.FindObjectsByType<AudioSource>()
                            .Any(source => source.clip?.name == "Muffled tin knock"),
                        "Rotating the tin triggers the muffled knock and its caption.");
                    Check(state.Bag.TryPack("SO-020 test carrier", new BagPlacement(0, 0, state.Bag.Width,
                        state.Bag.Height, false)), "The test occupied every carrier cell for the reveal.");
                    var balance = state.Balance;
                    var before = File.ReadAllText(slot);
                    using (BlockWrite()) await Press(Key.E, .55f);
                    Check(File.ReadAllText(slot) == before && !find.gameObject.activeSelf,
                        "Rejected yard save leaves the lid closed and creates no money.");
                    await Press(Key.E, .55f);
                    Check(find.gameObject.activeSelf && World(Cash).Value<string>("cacheSource") == Tin &&
                        World(host)["cache"].Value<bool>("opened") && state.Balance == balance,
                        "Opening releases the money in the yard. The wallet changes at pickup.");
                    await Press(Key.E, .55f);
                    Check(Read(slot)["world"].Count(item => item.Value<string>("key") == Cash) == 1,
                        "The open lid cannot produce more money.");
                    await Press(Key.Q);
                    await Seconds(.26);
                    Pack(state, host);
                    Call(yard, "ApplySnapshot");
                    var collider = find.GetComponent<BoxCollider>();
                    var center = collider.bounds.center;
                    await Aim(Player(yard), collider, new Vector3(center.x, center.y - .04f, center.z - 1.2f));
                    before = File.ReadAllText(slot);
                    using (BlockWrite()) await Press(Key.E);
                    Check(File.ReadAllText(slot) == before && find.gameObject.activeSelf && state.Balance == balance,
                        "Rejected pickup leaves the banknotes in the yard and the wallet unchanged.");
                    await Press(Key.E);
                    Check(state.Balance == balance + 50 && state.HeldItemId == null && World(Cash) == null &&
                        !(bool)Call(state, "Take", Cash), "Manual pickup credits 50 rubles once without using a bag cell.");
                }
                else Pack(state, host);

                Check((bool)Call(Field(yard, "scenes"), "SaveAndTravel",
                    (Func<bool>)(() => (bool)Call(state, "ReturnHome", state.Expedition))),
                    "Returning home transfers the packed shell.");
                home = await Ready<SettlementSession>("Home");
                state = State(home);
                Check(Contents(Stock(host)) == (mode == "cash" ? null : contents) &&
                    state.Home.All(item => item.key != contents), "The stock contains the shell in its actual opened or closed state.");
                if (isBear || mode == "cash-home")
                {
                    Check((bool)Call(state, "PlaceHomeItem", state.Home.Single(item => item.key == host),
                        new Vector3(0f, 0f, -2.4f), 0), "The closed shell is placed for cold resume.");
                }
                else
                    await Sell(home, Tin, 60);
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
        var phase = mode.StartsWith("resume", StringComparison.Ordinal) ? "resume" : "route";
        return new { phase, mode, folder, frames = Time.frameCount - started, passed = checks.Count, checks };

        JToken World(string key) => Read(slot)["world"].SingleOrDefault(item => item.Value<string>("key") == key);
        JToken Stock(string key) => Read(slot)["home"].SingleOrDefault(item => item.Value<string>("key") == key);
        FileStream BlockWrite() => new(Path.Combine(folder, "slot.pending"), FileMode.Create, FileAccess.ReadWrite, FileShare.None);
        void Check(bool success, string message)
        {
            Require(success, string.Join("\n", checks.Append("FAILED: " + message)));
            checks.Add(message);
        }
        void Pack(GameState state, string id) => Check((bool)Call(state, "Pack", new BagPlacement(0, 0, 1, 1, false)) &&
            World(id).Value<bool>("packed"), "The shell fits in the ordinary carrier.");

        async Task Sell(SettlementSession home, string key, int price, string findKey = null, int findPrice = 0)
        {
            Call(home, "Travel", RunLocation.Trader);
            var trader = await Ready<SettlementSession>("Trader");
            var state = State(trader);
            var shell = state.Home.Single(item => item.key == key);
            var offer = state.Quote(shell);
            var counter = Field(trader, "counter");
            if (key == Tin)
            {
                Call(counter, "Show", shell, false);
                var displayed = (GameObject)Field(counter, "displayed");
                var lid = displayed?.transform.Find("CoffeeTinModel/DentedLid");
                Check(lid != null && (lid.localPosition.sqrMagnitude > .001f) == Stock(key)["cache"].Value<bool>("opened"),
                    "The tin keeps its lid position on the counter.");
            }
            var balance = state.Balance;
            Check(offer.Price == price && state.Sell(offer) && Stock(key) == null && state.Balance == balance + price &&
                !state.Sell(offer), $"The trader pays the ordinary {price} rubles for the shell once.");
            if (findKey == null) return;
            var findOffer = state.Quote(state.Home.Single(item => item.key == findKey));
            Call(counter, "Show", findOffer.Item, false);
            var view = (GameObject)Field(counter, "displayed");
            Check(view != null && view.activeInHierarchy, "The brooch appears on the trader's counter.");
            balance = state.Balance;
            Check(findOffer.Price == findPrice && state.Sell(findOffer) && state.Balance == balance + findPrice &&
                !state.Sell(findOffer), "Selling the brooch pays 120 rubles once.");
        }

        async Task Press(Key key, float duration = 0f)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            if (duration > 0f) await Seconds(duration); else await Frames(3);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames(3);
        }
        async Task Rotate()
        {
            InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(64f, 0f));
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
        async Task Aim(SearchPlayer player, Collider collider, Vector3 position)
        {
            await LockCursor();
            var marker = new GameObject("SO-020 test pose");
            var view = (Camera)Property(player, "ViewCamera");
            var offset = view.transform.position - player.transform.position;
            var target = collider.bounds.center;
            marker.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position - offset));
            player.Place(marker.transform);
            Object.Destroy(marker);
            await Frames(3);
            var ray = new Ray(view.transform.position, view.transform.forward);
            var hit = Physics.Raycast(ray, out var first, 2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Check(hit && first.collider == collider,
                $"First raycast hit {first.collider?.name}, expected {collider.name} at {target:F3} from {ray.origin:F3}.");
        }
    }

    private static JObject Fixture(string runId)
    {
        var fixture = Read("AgentScripts/Fixtures/gp070-departure.json");
        fixture["runId"] = runId;
        fixture["food"] = 100;
        fixture["water"] = 100;
        fixture["supplies"] = new JArray();
        return fixture;
    }
    private static string Contents(JToken item) => item?["cache"]?.Value<string>("contents") is { Length: > 0 } id
        ? id : null;
    private static string Clue(object inspection) => (string)Property(inspection, "Clue");
    private static GameState State(Component value) => (GameState)Field(value, "state");
    private static SearchPlayer Player(Component value) => (SearchPlayer)Field(value, "player");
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
    private static Task Seconds(double elapsed)
    {
        var target = Time.realtimeSinceStartupAsDouble + elapsed;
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
