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
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class CheckFD190Tea
{
    private const string Output = "Logs/FD190";
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.FD190.Environment";
    private const string Kettle = "electric-kettle-a";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static object PrepareRoute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Environment.GetCommandLineArgs().Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"))
            throw new InvalidOperationException("Run FD-190 in Edit Mode with an isolated slot.");

        SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
        {
            Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
            AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
        }));

        var catalogType = typeof(GameState).Assembly.GetType("TrashHunter.LootCatalog");
        var catalog = catalogType.GetMethod("Load").Invoke(null, null);
        var folder = Path.GetFullPath(Path.Combine(Output, Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(folder);
        var data = ReadSlot("AgentScripts/Fixtures/gp070-departure.json");
        data["cash"] = 2000;
        data["food"] = 100;
        data["water"] = 100;
        data["hasCart"] = true;
        data["carrier"] = 3;
        data["hasWorkbench"] = true;
        data["homeRoom"] = 2;
        var purchasedTea = Supply("supply-tea");
        purchasedTea["purchase"] = 1;
        data["supplies"] = new JArray(Supply("supply-water"), purchasedTea);
        var kettle = Stock(Kettle);
        kettle["work"] = 6;
        kettle["installed"] = true;
        data["home"] = new JArray(kettle, Stock("flashlight-a"), Stock("radio-b"), Stock("dial-b"));

        var payload = data.ToString(Formatting.None);
        using var hash = SHA256.Create();
        File.WriteAllText(Path.Combine(folder, "slot.json"), new JObject
        {
            ["payload"] = payload,
            ["checksum"] = Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(payload)))
        }.ToString(Formatting.None));
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, "ru");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        return new { folder };

        JObject Stock(string id) => new() { ["expedition"] = 5, ["key"] = id, ["brandId"] = Brand(catalog, id) };
        JObject Supply(string id) => new() { ["expedition"] = 5, ["id"] = id };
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

    public static Task<object> RunRoute() => Run(false);
    public static Task<object> RunResume() => Run(true);

    private static async Task<object> Run(bool resume)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        if (!Application.isPlaying || folder == null ||
            !folder.StartsWith(Path.GetFullPath(Output) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Expected an isolated FD-190 slot.");

        var slot = Path.Combine(folder, "slot.json");
        var coordinatorType = typeof(GameState).Assembly.GetType("TrashHunter.SceneCoordinator");
        MonoBehaviour coordinator = null;
        await Wait.Until(() =>
        {
            coordinator = (MonoBehaviour)Object.FindAnyObjectByType(coordinatorType);
            return coordinator != null && Ready();
        }, 12000);
        var state = (GameState)Get(coordinator, "state");
        if (!(bool)Property(state, "HasRun"))
            throw new InvalidOperationException($"FD-190 slot did not load: {state.Error}");
        var catalog = Get(coordinator, "catalog");
        var checks = new List<string>();

        if (!resume)
        {
            Check(state.AtHome && state.Expedition == 5 && !Pending() && Price("flashlight-a", 5) == 150,
                "A format 13 slot created without tea-bonus fields loads with ordinary prices.");
            Check(UseKettle(false, "appliance.filled") && !Pending(), "Filling the kettle does not activate tea.");
            Check(!UseKettle(false, "appliance.noPower") && !Pending() && Saved()["supplies"].Count() == 1,
                "A brew blocked by the power switch preserves the ingredient and does not activate tea.");
            var roomFlag = Get(Property(state, "Snapshot"), "homeRoom");
            Check((bool)Call(state, "ToggleHomeFixture", roomFlag), "Power is restored.");
            Check(UseKettle(false, "appliance.brewed") && Pending() && Saved()["supplies"].Count() == 0 &&
                Price("flashlight-a", 5) == 150, "Brewing alone activates the next trip and leaves old stock at base price.");
            Check(UseKettle(true, "appliance.emptied") && Pending(), "Pouring away tea does not cancel the activation.");
            BrewAgain();
            await Depart(6);
            Check(Pending(), "The successful departure preserves activation in the search save.");
            PackFixture("flashlight-a", "duct-tape-a", "radio-b", "radio-a", "dial-a");
            await Return();
            Check(!Pending() && Price("flashlight-a", 5) == 150 && Price("flashlight-a", 6) == 158 &&
                Price("duct-tape-a", 6) == 53, "Old and new copies have independent quotes. Each half-ruble rounds up after two brews.");
            Check(Price("radio-b", 6) == 126 && (bool)Call(state, "InstallRadioDial", Item("radio-b", 6), Item("dial-b", 5)) &&
                Price("radio-b", 6) == 273 && Price("radio-b", 5) == 120,
                "Repair uses the recipient's trip and applies tea to the repaired price.");
            var donor = Item("radio-a", 6);
            Check(state.Quote(donor).Price == 273 && (bool)Call(state, "ExtractPart", donor) &&
                state.Quote(donor).Price == 20 && Price("dial-a", 6, "radio-a") == 40 && Price("dial-a", 6) == 42,
                "The shell and extracted part lose the bonus. The separately found part retains it.");

            await Travel(RunLocation.Trader);
            var trader = Object.FindAnyObjectByType<SettlementSession>();
            CheckEnglishPrice(trader);
            Call(trader, "BeginSale");
            var table = Object.FindAnyObjectByType<SaleTableView>();
            UnityEngine.Canvas.ForceUpdateCanvases();
            var old = Row(table, "150 ₽   →");
            var first = Row(table, "Чай +5%\n158 ₽   →");
            var second = Row(table, "Чай +5%\n53 ₽   →");
            Check(Fits(first) && Fits(second), "Russian price and reason fit the sale table rows.");
            old.onClick.Invoke();
            first.onClick.Invoke();
            second.onClick.Invoke();
            Check(Visible("Итого   361 ₽") && ActionText(first).text == "Чай +5%\n←   158 ₽",
                "Mixed table displays the sum of individually rounded offers and retains the reason on the counter.");
            var before = state.Balance;
            ((Button)Get(table, "confirm")).onClick.Invoke();
            Check(state.Balance == before + 361 && (long)Saved()["debtRevenue"] == 361 &&
                Visible("Продано   +361 ₽"), "Confirming the mixed sale credits and reports exactly 361 rubles.");
            Check(Price("radio-b", 6) == 273 && Price("dial-a", 6) == 42, "Unselected boosted stock stays available.");
            await Travel(RunLocation.Home);
            Check((bool)Call(state, "Sleep"), "The next day opens without clearing existing stock bonuses.");
            Check(UseKettle(true, "appliance.emptied"), "The first day's kettle can be emptied for another brew.");
            BrewAgain();
            await Depart(7);
            Check(Pending() && Price("radio-b", 6) == 273, "Separate pending and earned bonuses coexist in the save for a new trip.");
        }
        else
        {
            Check(state.Location == RunLocation.Search && state.Expedition == 7 && Pending() &&
                Price("radio-b", 6) == 273 && Price("dial-a", 6) == 42,
                "Cold resume restores the pending trip, repaired stock and separately found part.");
            var stockCount = state.Home.Count;
            await Return();
            Check(state.Home.Count == stockCount && !Pending() && Price("radio-b", 6) == 273,
                "An empty trip consumes its bonus and leaves previously earned bonuses intact.");
            Check((bool)Call(state, "Sleep"), "An empty trip can be followed by a normal trip after sleep.");
            await Depart(8);
            Check(!Pending(), "Without another brew the next trip has no bonus.");
            PackFixture("flashlight-a");
            await Return();
            Check(Price("flashlight-a", 8) == 150, "The empty trip's bonus does not spill into later loot.");
            await Travel(RunLocation.Trader);
            var trader = Object.FindAnyObjectByType<SettlementSession>();
            var offer = state.Quote(Item("radio-b", 6));
            Set(trader, "offer", offer);
            Call(trader, "ShowSale", (object)null);
            Check(Visible("Чай +5%") && Visible("273 ₽"), "Single sale shows the bonus and the final price after cold resume.");
            var balance = state.Balance;
            Check(state.Sell(offer) && state.Balance == balance + 273 && (long)Saved()["debtRevenue"] == 634 &&
                !state.Sell(offer), "Delayed sale pays the saved bonus once and records the actual revenue.");
        }

        return new { phase = resume ? "resume" : "route", passed = checks.Count, checks, balance = state.Balance };

        JObject Saved() => ReadSlot(slot);
        bool Pending() => (bool?)Saved()["teaBonusPending"] == true;
        bool Ready() => (bool)Property(coordinator, "HasControl");
        bool Visible(string value) => Object.FindObjectsByType<Text>().Any(text => text.text.Contains(value));
        HomeItem Item(string id, int expedition, string source = null) =>
            state.Home.Single(item => item.key == id && item.expedition == expedition &&
                ((string)Get(item, "partSource") ?? "") == (source ?? ""));
        int Price(string id, int expedition, string source = null) => state.Quote(Item(id, expedition, source)).Price;

        void Check(bool condition, string description)
        {
            if (!condition)
                throw new InvalidOperationException($"{description} (trip={state.Expedition}, balance={state.Balance}, error={state.Error})");
            checks.Add(description);
        }

        bool UseKettle(bool discard, string expectedMessage)
        {
            var args = new object[] { Kettle, discard, null };
            var method = typeof(GameState).GetMethod("UseAppliance", Members, null,
                new[] { typeof(string), typeof(bool), typeof(string).MakeByRefType() }, null);
            var used = (bool)method.Invoke(state, args);
            if ((string)args[2] != expectedMessage)
                throw new InvalidOperationException($"Expected kettle result {expectedMessage}, got {args[2]}.");
            return used;
        }

        void BrewAgain()
        {
            Check((bool)Call(state, "BuySupply", "supply-water") && (bool)Call(state, "BuySupply", "supply-tea") &&
                UseKettle(false, "appliance.filled") && UseKettle(false, "appliance.brewed") && Pending(),
                "A new batch can be brewed with purchased water and leaves.");
        }

        void CheckEnglishPrice(SettlementSession trader)
        {
            var original = Get(trader, "strings");
            try
            {
                Environment.SetEnvironmentVariable(Locale, "en");
                Set(trader, "strings", Activator.CreateInstance(original.GetType()));
                Call(trader, "BeginSale");
                Canvas.ForceUpdateCanvases();
                var table = Object.FindAnyObjectByType<SaleTableView>();
                Check(Fits(Row(table, "Tea +5%\n158 ₽   →")), "English price and reason fit the existing sale row.");
            }
            finally
            {
                Call(trader, "CloseTableSale");
                Set(trader, "strings", original);
                Environment.SetEnvironmentVariable(Locale, "ru");
            }
        }

        async Task Depart(int expedition)
        {
            Call(coordinator, "DepartStarter");
            await Wait.Until(() => Ready() && state.Location == RunLocation.Search && state.Expedition == expedition, 12000);
        }

        async Task Return()
        {
            Check((bool)Call(coordinator, "SaveAndTravel", (Func<bool>)(() => (bool)Call(state, "ReturnHome", state.Expedition))),
                "The normal return commits the packed inventory.");
            await Wait.Until(() => Ready() && state.AtHome, 12000);
        }

        async Task Travel(RunLocation location)
        {
            Check((bool)Call(coordinator, "SaveAndTravel", (Func<bool>)(() => (bool)Call(state, "TravelBetweenSettlements", location))),
                $"The scene transition to {location} succeeds.");
            await Wait.Until(() => Ready() && state.Location == location, 12000);
        }

        void PackFixture(params string[] ids)
        {
            var snapshot = Saved();
            var world = new JArray(snapshot["world"].Where(item => ((string)item["key"]).StartsWith("supply-", StringComparison.Ordinal)));
            for (var index = 0; index < ids.Length; index++)
            {
                world.Add(new JObject
                {
                    ["key"] = ids[index], ["brandId"] = Brand(catalog, ids[index]), ["rotation"] = new JObject { ["w"] = 1 },
                    ["packed"] = true, ["column"] = (index % 2) * 14, ["row"] = (index / 2) * 8
                });
            }
            snapshot["world"] = world;
            snapshot["goodsCount"] = ids.Length;
            var data = JsonUtility.FromJson(snapshot.ToString(Formatting.None), Property(state, "Snapshot").GetType());
            Check((bool)Call(state, "Publish", data), "The deterministic haul passes normal slot and packing validation.");
        }
    }

    private static string Brand(object catalog, string id) =>
        (string)Property(catalog.GetType().GetProperty("Item").GetValue(catalog, new object[] { id }), "DefaultBrandId");

    private static JObject ReadSlot(string path) => JObject.Parse((string)JObject.Parse(File.ReadAllText(path))["payload"]);
    private static object Property(object target, string name) => target.GetType().GetProperty(name, Members).GetValue(target);
    private static object Get(object target, string name) => target.GetType().GetField(name, Members).GetValue(target);
    private static void Set(object target, string name, object value) => target.GetType().GetField(name, Members).SetValue(target, value);
    private static object Call(object target, string name, params object[] args) => target.GetType().GetMethod(name, Members).Invoke(target, args);

    private static Button Row(SaleTableView table, string action) =>
        table.GetComponentsInChildren<Button>().Single(row => ActionText(row)?.text == action);

    private static Text ActionText(Button row) => row.transform.Find("Action")?.GetComponent<Text>();

    private static bool Fits(Button row)
    {
        var text = ActionText(row);
        return text.preferredWidth <= text.rectTransform.rect.width && text.preferredHeight <= text.rectTransform.rect.height;
    }
}
