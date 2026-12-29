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

public static class CheckGP050Cargo
{
    private static readonly string[] Ids = { "fridge-a", "oven-a", "washer-a", "generator-a", "vintage-crt-a" };
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.GP050Cargo.Environment";

    // Generate real pile manifests, then exercise the same autoslot transactions as the search session.
    public static object PrepareRoute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || Environment.GetCommandLineArgs().Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"))
            throw new InvalidOperationException("Prepare in Edit Mode with an isolated slot.");
        SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
        {
            Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
            AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
        }));
        var folder = Path.GetFullPath($"Logs/ItemRoutes/GP050Cargo-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        var loot = Call(Runtime("LootCatalog"), "Load");
        var story = Call(Runtime("StoryCatalog"), "Load", loot);
        var rules = Call(Runtime("PileRules"), "Load", story, loot);
        var quests = Call(Runtime("QuestCatalog"), "Load", loot);
        GameState NewState() => (GameState)Activator.CreateInstance(typeof(GameState), Members, null, new[] { loot, quests, story }, null);
        var template = Read("AgentScripts/Fixtures/gp010-ContainerSearch.json");
        template["format"] = (int)Runtime("RunSnapshot").GetField("CurrentFormat").GetRawConstantValue();
        template["story"] = 7; template["hasSold"] = true; template["secondYard"] = true;
        template["pileGeneratorVersion"] = 43; template["pileEvent"] = 1;
        template["hasCart"] = true; template["carrier"] = 3;
        template["cart"] = new JObject { ["position"] = new JObject { ["x"] = 1.8f, ["y"] = 0, ["z"] = -5.52f }, ["yaw"] = 160, ["placed"] = true };
        var snapshot = JsonUtility.FromJson(template.ToString(Formatting.None), Runtime("RunSnapshot"));
        var manifests = new Dictionary<string, string>();
        var scene = SceneManager.GetSceneByName("SecondYard");
        var loaded = scene.isLoaded;
        if (!loaded) scene = EditorSceneManager.OpenScene("Assets/TrashHunter/Scenes/SecondYard.unity", OpenSceneMode.Additive);
        try
        {
            var search = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<SearchSession>(true)).Single();
            foreach (var item in (SearchItem[])Get(search, "items")) Call(item, "CacheLayout");
            Set(search, "searchPrepared", false);
            Set(search, "pile", null);
            var pile = Call(search, "PreparePile", loot);
            for (var seed = 1; seed <= 1000 && manifests.Count < Ids.Length; seed++)
            {
                Set(snapshot, "pileSeed", unchecked(seed * 1597334677));
                var world = (Array)Call(pile, "Generate", snapshot, rules, null, "batch-recorder", -1);
                Set(snapshot, "world", world);
                foreach (var id in world.Cast<object>().Select(item => (string)Get(item, "key")))
                    if (Ids.Contains(id) && !manifests.ContainsKey(id))
                        manifests.Add(id, JsonUtility.ToJson(snapshot));
            }
        }
        finally { if (!loaded) EditorSceneManager.CloseScene(scene, true); }
        if (manifests.Count != Ids.Length) throw new InvalidOperationException("Current generator did not provide all five appliances.");

        var stock = new JArray();
        var transactions = new List<object>();
        JObject result = null;
        for (var index = 0; index < Ids.Length; index++)
        {
            var id = Ids[index];
            var data = JObject.Parse(manifests[id]);
            data["expedition"] = index + 3;
            data["runId"] = Guid.NewGuid().ToString("N");
            data["revision"] = 1;
            data["utcTicks"] = DateTime.UtcNow.Ticks;
            var caseFolder = Path.Combine(folder, id);
            Directory.CreateDirectory(caseFolder);
            var slot = Path.Combine(caseFolder, "slot.json");
            Write(slot, data);
            Environment.SetEnvironmentVariable(SaveDir, caseFolder);
            BagPlacement placement;
            using (var state = NewState())
            {
                Require((bool)Call(state, "LoadSlot") && state.Bag.Width == BagInventory.CartColumns && state.Bag.Height == BagInventory.CartRows, $"{id} loads the cart slot");
                var entry = loot.GetType().GetProperty("Item", Members).GetValue(loot, new object[] { id });
                var footprint = (BagFootprint)Property(Property(entry, "Definition"), "PackingFootprint");
                placement = Enumerable.Range(0, 4).Select(turn => new BagPlacement(0, 0, footprint, turn))
                    .First(candidate => state.Bag.Check(candidate) == BagFit.Fits);
                Require(new BagInventory().Check(placement) == BagFit.Outside && new BagInventory(true).Check(placement) == BagFit.Outside, $"{id} needs the cart");
                Require((bool)Call(state, "Take", id) && (bool)Call(state, "Pack", placement) && state.Bag.Count == 1, $"{id} packs into the cart");
            }
            using (var state = NewState())
            {
                Require((bool)Call(state, "LoadSlot") && state.Bag.TryGetPlacement(id, out var restored) && restored.Width == placement.Width && restored.Height == placement.Height,
                    $"{id} survives cold loading");
                Require((bool)Call(state, "ReturnHome", state.Expedition) && state.Home.Count == 1 && state.Home[0].key == id, $"{id} returns home exactly once");
                var quote = state.Quote(state.Home[0]);
                Require(quote.Price > 0, $"{id} has a catalog sale offer");
                result = Read(slot);
                stock.Add(result["home"][0].DeepClone());
                transactions.Add(new { id, seed = data.Value<int>("pileSeed"), width = placement.Width, height = placement.Height, price = quote.Price });
            }
        }
        result["home"] = stock;
        result["runId"] = Guid.NewGuid().ToString("N");
        result["revision"] = 1;
        result["utcTicks"] = DateTime.UtcNow.Ticks;
        Write(Path.Combine(folder, "slot.json"), result);
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, "ru");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        return new { folder, transactions, dataChecks = Ids.Length * 6 };
    }

    public static async Task<object> RunRoute()
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        if (!Application.isPlaying || folder == null || !folder.StartsWith(Path.GetFullPath("Logs/ItemRoutes/GP050Cargo-"), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Expected an isolated cargo route.");
        var settings = InputSystem.settings;
        var background = settings.backgroundBehavior;
        var input = settings.editorInputBehaviorInPlayMode;
        var oldKeyboard = Keyboard.current; var oldMouse = Mouse.current;
        var isolated = InputSystem.devices.Where(d => d.enabled && d is (Keyboard or Mouse)).ToArray();
        Keyboard keyboard = null; Mouse mouse = null;
        var checks = new List<string>();
        var started = Time.frameCount;
        try
        {
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            foreach (var device in isolated) InputSystem.DisableDevice(device);
            keyboard = InputSystem.AddDevice<Keyboard>(); mouse = InputSystem.AddDevice<Mouse>();
            keyboard.MakeCurrent(); mouse.MakeCurrent();
            var home = await Settlement("Home");
            var state = (GameState)Get(home, "state");
            await Tap(Key.Enter);
            Check(state.Home.Select(item => item.key).SequenceEqual(Ids) && state.Error == null, "All five transported appliances are present in home stock.");
            var quotes = state.Home.ToDictionary(item => item.key, item => state.Quote(item).Price);
            foreach (var id in Ids)
            {
                await Tap(Key.B);
                CheckModel(Get(home, "workbench"), "stockModels", id);
                await Tap(Key.Escape);
                await Tap(Key.DownArrow);
            }
            await Tap(Key.T);
            await Tap(Key.Enter);
            var trader = await Settlement("Trader");
            var cash = state.Balance;
            foreach (var id in Ids)
            {
                Call(trader, "UpdateTraderTarget", Get(trader, "traderCounterTop"), true);
                await Tap(Key.Enter);
                CheckModel(Get(trader, "counter"), "models", id);
                var offer = (SaleOffer)Get(trader, "offer");
                Check(offer.Item.key == id && offer.Price == quotes[id] && offer.Price > 0, $"{id} gets its catalog sale price on the counter.");
                await Tap(Key.Enter);
                cash += quotes[id];
                Check(state.Balance == cash && state.Home.All(item => item.key != id), $"Sale of {id} credits exactly one payment.");
            }
            Check(!Read(Path.Combine(folder, "slot.json"))["home"].Any(), "All five sales are persisted.");
            return new { phase = "route", folder, frames = Time.frameCount - started, passed = checks.Count, checks };

            void CheckModel(object display, string field, string id)
            {
                var model = ((Array)Get(display, field)).Cast<object>().Single(entry => (string)Get(entry, "key") == id);
                var expected = (GameObject)Get(model, "view");
                Check((GameObject)Get(display, "displayed") == expected && expected.activeInHierarchy && expected.GetComponentsInChildren<Renderer>().Length > 0,
                    $"{id} shows the correct model at {display.GetType().Name}.");
                var camera = Object.FindAnyObjectByType<SearchPlayer>().ViewCamera;
                var mesh = expected.GetComponentsInChildren<MeshRenderer>().Where(renderer => renderer.enabled).ToArray();
                var bounds = mesh[0].bounds;
                foreach (var renderer in mesh.Skip(1)) bounds.Encapsulate(renderer.bounds);
                var projected = Enumerable.Range(0, 8).Select(i => camera.WorldToViewportPoint(new Vector3(
                    (i & 1) == 0 ? bounds.min.x : bounds.max.x, (i & 2) == 0 ? bounds.min.y : bounds.max.y,
                    (i & 4) == 0 ? bounds.min.z : bounds.max.z))).ToArray();
                Check(projected.All(point => point.z > 0 && point.x >= -.02f && point.x <= 1.02f && point.y >= -.02f && point.y <= 1.02f) &&
                    expected.GetComponentsInChildren<Collider>().All(collider => !collider.enabled),
                    $"{id} is framed with disabled preview colliders at {display.GetType().Name}: viewport {string.Join(",", projected.Select(p => p.ToString("F2")))}.");
            }
        }
        finally
        {
            if (mouse?.added == true) InputSystem.RemoveDevice(mouse);
            if (keyboard?.added == true) InputSystem.RemoveDevice(keyboard);
            foreach (var device in isolated) if (device.added) InputSystem.EnableDevice(device);
            if (oldKeyboard?.added == true) oldKeyboard.MakeCurrent();
            if (oldMouse?.added == true) oldMouse.MakeCurrent();
            settings.backgroundBehavior = background; settings.editorInputBehaviorInPlayMode = input;
        }

        void Check(bool success, string message) { Require(success, message); checks.Add(message); }
        async Task Tap(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key)); await Frames();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); await Frames();
        }
    }

    public static void Restore()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode before restoring settings.");
        var saved = SessionState.GetString(RestoreKey, "");
        if (saved == "") return;
        var previous = JsonConvert.DeserializeObject<string[]>(saved);
        Environment.SetEnvironmentVariable(SaveDir, previous[0]); Environment.SetEnvironmentVariable(Locale, previous[1]);
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous[2]) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous[2]);
        SessionState.EraseString(RestoreKey);
    }

    private static async Task<SettlementSession> Settlement(string scene)
    {
        SettlementSession session = null;
        await Wait.Until(() => (session = Object.FindObjectsByType<SettlementSession>().FirstOrDefault(s => s.gameObject.scene.name == scene)) != null &&
            Get(session, "state") != null && (bool)Property(Get(session, "scenes"), "HasControl"));
        return session;
    }
    private static async Task Frames() { var target = Time.frameCount + 3; await Wait.Until(() => Time.frameCount >= target); }
    private static Type Runtime(string name) => typeof(GameState).Assembly.GetType("TrashHunter." + name, true);
    private static object Call(object target, string name, params object[] args)
    {
        try { return (target as Type ?? target.GetType()).GetMethod(name, Members).Invoke(target is Type ? null : target, args); }
        catch (TargetInvocationException exception) when (exception.InnerException != null) { throw exception.InnerException; }
    }
    private static object Get(object target, string name) => target.GetType().GetField(name, Members).GetValue(target);
    private static object Property(object target, string name) => target.GetType().GetProperty(name, Members).GetValue(target);
    private static void Set(object target, string name, object value) => target.GetType().GetField(name, Members).SetValue(target, value);
    private static void Require(bool success, string message) { if (!success) throw new InvalidOperationException(message); }
    private static JObject Read(string path) => JObject.Parse((string)JObject.Parse(File.ReadAllText(path))["payload"]);
    private static void Write(string path, JObject data)
    {
        var payload = data.ToString(Formatting.None);
        using var sha = SHA256.Create();
        File.WriteAllText(path, new JObject { ["payload"] = payload, ["checksum"] = Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) }.ToString(Formatting.None));
    }
}
