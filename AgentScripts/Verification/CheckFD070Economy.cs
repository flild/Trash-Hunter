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

public static class CheckFD070Economy
{
    private const string Output = "Logs/FD070";
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.FD070.Environment";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    public static object PrepareRoute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Environment.GetCommandLineArgs().Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"))
            throw new InvalidOperationException("An isolated Editor slot is required.");

        SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[] {
            Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
            AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
        }));
        var folder = Path.GetFullPath(Path.Combine(Output, Guid.NewGuid().ToString("N")));
        var snapshot = ReadSlot("AgentScripts/Fixtures/gp070-departure.json");
        var legacy = (JObject)snapshot.DeepClone();
        legacy["format"] = 11;
        legacy["cash"] = 12;
        legacy["debtRemaining"] = 500_000;
        legacy["debtRate"] = 60;
        legacy["debtPayment"] = 60;
        legacy["debtNextDue"] = 9;
        legacy["debtArrears"] = new JArray(new JObject { ["amount"] = 60, ["due"] = 5 });
        WriteSlot(Path.Combine(folder, "old"), legacy);

        snapshot["runId"] = Guid.NewGuid().ToString("N");
        snapshot["utcTicks"] = DateTime.UtcNow.Ticks;
        snapshot["revision"] = 1;
        snapshot["cash"] = 40_000;
        snapshot["supplies"] = new JArray();
        snapshot["debtRemaining"] = 5_000_000;
        snapshot["debtRate"] = 600;
        snapshot["debtPayment"] = 600;
        snapshot["expedition"] = 10;
        snapshot["debtNextDue"] = 14;
        snapshot["debtArrears"] = new JArray(new JObject { ["amount"] = 600, ["due"] = 10 });
        snapshot["quests"] = new JArray(new JObject {
            ["id"] = "trader-turntable", ["step"] = "show-turntable", ["acceptedExpedition"] = 1
        });
        snapshot["home"] = new JArray(
            Stock("radio-b", "radioolly"), Stock("radio-a", "radioolly"),
            Stock("radio-b", "nasvyasi", expedition: 2), Stock("lamp-power-open", "filipych"),
            Stock("lamp-intact", "filipych", dirt: 2), Stock("turntable-rp07", "technoshik"));
        WriteSlot(folder, snapshot);
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, "ru");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        return new { folder };
    }

    public static void Restore()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before restoring Editor settings.");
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
            !folder.StartsWith(Path.GetFullPath(Output) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Expected the isolated FD-070 slot.");

        var slot = Path.Combine(folder, "slot.json");
        await Wait.Until(() => Object.FindObjectsByType<SettlementSession>()
            .Any(session => Field(session, "state") is GameState game && game.AtHome && game.Balance > 0), 12);
        var home = Object.FindObjectsByType<SettlementSession>()
            .Single(session => Field(session, "state") is GameState game && game.AtHome && game.Balance > 0);
        var state = (GameState)Field(home, "state");
        var checks = new List<string>();
        if (phase == "resume")
        {
            var saved = ReadSlot(slot);
            Check(state.Balance == 2950 && saved.Value<long>("cash") == 2950 && saved.Value<int>("format") == ReadSlot("AgentScripts/Fixtures/gp070-departure.json").Value<int>("format"),
                "Cold Play Mode restores the exact balance in the current format.");
            Check(saved.Value<long>("debtRemaining") == 4_999_400 && saved.Value<long>("debtRevenue") == 920 &&
                saved.Value<long>("debtPayment") == 600 && !saved["debtArrears"].Any(),
                "Principal, realized revenue, current installment and cleared arrears survive the reload.");
            Check(saved.Value<int>("homeExpansion") == 2 && saved.Value<bool>("hasBackpack") &&
                saved.Value<bool>("hasAutoWasher") && saved.Value<bool>("hasCart") && saved.Value<bool>("hasResidentialAccess"),
                "Both expansions and all purchases survive the reload.");
            Check(saved.Value<int>("medicalAidPaid") == 600 && saved.Value<int>("food") == 100 &&
                saved.Value<int>("water") == 100 && saved["supplies"].Count() == 2, "Medical aid and purchases survive the reload.");
            Check(state.Home.Count == 3 && state.Quote(Item("radio-b", 2)).Price == 68,
                "Cold quotes use the same catalog scale without reapplying it.");
        }
        else
        {
            Check(state.Balance == 40_000 && state.Home.Count == 6, "The current-format fixture loads.");
            var prior = Path.Combine(folder, "old", "slot.json");
            var oldBytes = File.ReadAllBytes(prior);
            using (var old = (IDisposable)Call(state, "OpenSlot", Path.GetDirectoryName(prior)))
            {
                var rejected = false;
                try { Call(old, "Load"); }
                catch (TargetInvocationException error) when (error.InnerException?.GetType().Name == "UnsupportedFormat") { rejected = true; }
                Check(rejected && oldBytes.SequenceEqual(File.ReadAllBytes(prior)), "Format 11 is rejected and kept byte for byte.");
            }

            Call(home, "ShowDebt", (object)null);
            Check(TextHas("5000000 ₽") && TextHas("600 ₽"), "The Russian debt panel shows principal and installment in current rubles.");
            Call(home, "ShowShop", null, false);
            Check(TextHas("100 ₽") && TextHas("80 ₽") && TextHas("20 ₽"), "The Russian shop shows all current prices.");
            Spend(state, "BuySupply", 100, "supply-crackers");
            Spend(state, "BuySupply", 20, "supply-tea");
            Spend(state, "BuyResidentialAccess", 5000);
            Spend(state, "BuyHomeExpansion", 5000);
            Spend(state, "BuyHomeExpansion", 15000);

            var turntable = Item("turntable-rp07");
            var dirty = Item("lamp-intact");
            var lamp = Item("lamp-power-open");
            var scrap = Item("radio-a");
            var radio = Item("radio-b", 1);
            Check(state.Quote(radio).Price == 120 && state.Quote(Item("radio-b", 2)).Price == 68,
                "Reference and alternate brand quotes use the unchanged brand ratio and current-ruble rounding.");
            Check(state.Quote(dirty).Price == 340 && TreatHomeItemForCheck(state, dirty) &&
                state.Quote(dirty).Price == 420, "Heavy dirt reduces the price by 80 and washing restores it.");
            Check((bool)Call(state, "ExtractPart", scrap) && state.Quote(scrap).Price == 20, "Salvage yields the scaled scrap quote.");
            Check((bool)Call(state, "TravelBetweenSettlements", RunLocation.Trader), "Travel to the trader succeeds.");
            var beforeQuest = state.Balance;
            Check(state.Trade.Present("trader-turntable", "show-turntable", turntable) && state.Balance == beforeQuest,
                "The turntable presentation opens the contact with a zero cash reward.");
            Spend(state.Trade, "BuyBackpack", 450);
            Spend(state, "BuyCart", 1000);
            Spend(state.Trade, "BuyAutoWasher", 10000);
            Check(state.Trade.RepairPrice(lamp) == 200, "The specialist quotes 200 for the power repair.");
            Spend(state.Trade, "Repair", 200, lamp);
            Check(state.Quote(lamp).Price == 360, "The repaired lamp quotes 360.");
            var offers = new[] { radio, dirty, lamp, scrap }.Select(state.Quote).ToArray();
            var beforeSale = state.Balance;
            Check((bool)Call(state.Trade, "SellTogether", new object[] { offers }) &&
                state.Balance == beforeSale + 920 && !state.Trade.Sell(offers[0]), "Grouped sale pays 920 exactly once.");
            Spend(state, "PayDebt", 600, false);
            Check((bool)Call(state, "TravelBetweenSettlements", RunLocation.Home), "Return home succeeds.");

            var snapshot = state.GetType().GetProperty("Snapshot", Members).GetValue(state);
            var aid = Call(snapshot, "Copy");
            Set(aid, "food", 0);
            Set(aid, "water", 0);
            Set(aid, "exhaustedStart", true);
            Set(aid, "exhaustedReturns", 1);
            var partialAid = Call(aid, "Copy");
            Set(partialAid, "cash", 300L);
            CallStatic("Survival", "CompleteExpedition", partialAid);
            Check((long)Field(partialAid, "cash") == 0 && (int)Field(partialAid, "food") == 50,
                "Partial aid costs the available 300 and restores half of each need.");
            CallStatic("Survival", "CompleteExpedition", aid);
            Check((bool)Call(state, "Publish", aid) && state.Balance == 2950, "Full aid charges 600 and saves the final balance.");
            var debtPeriod = Call(snapshot, "Copy");
            Set(debtPeriod, "expedition", 14);
            Set(debtPeriod, "debtRevenue", 1405L);
            CallStatic("Debt", "Depart", debtPeriod);
            Check((long)Field(debtPeriod, "debtPayment") == 703, "The new installment remains 50% of revenue rounded upward.");
        }

        return new { phase, passed = checks.Count, checks, balance = state.Balance };

        HomeItem Item(string id, int expedition = 1) => state.Home.Single(item => item.key == id && item.expedition == expedition);
        bool TextHas(string value) => Object.FindObjectsByType<Text>().Any(text => text.text.Contains(value));
        void Check(bool condition, string description)
        {
            if (!condition) throw new InvalidOperationException($"{description} (balance={state.Balance}, error={state.Error})");
            checks.Add(description);
        }
        void Spend(object target, string method, int price, params object[] args)
        {
            var before = state.Balance;
            Check((bool)Call(target, method, args) && state.Balance == before - price, $"{method} debits exactly {price}.");
        }
    }

    private static JObject Stock(string key, string brand, int expedition = 1, int dirt = 0) =>
        new JObject { ["key"] = key, ["brandId"] = brand, ["expedition"] = expedition, ["dirt"] = dirt };

    private static JObject ReadSlot(string path) =>
        JObject.Parse((string)JObject.Parse(File.ReadAllText(path))["payload"]);

    private static void WriteSlot(string folder, JObject snapshot)
    {
        Directory.CreateDirectory(folder);
        var payload = snapshot.ToString(Formatting.None);
        using var hash = SHA256.Create();
        File.WriteAllText(Path.Combine(folder, "slot.json"), new JObject {
            ["payload"] = payload,
            ["checksum"] = Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(payload)))
        }.ToString(Formatting.None));
    }

    private static object Field(object target, string name) => target.GetType().GetField(name, Members).GetValue(target);
    private static void Set(object target, string name, object value) => target.GetType().GetField(name, Members).SetValue(target, value);
    private static object Call(object target, string method, params object[] args) =>
        target.GetType().GetMethod(method, Members).Invoke(target, args);
    private static object CallStatic(string type, string method, params object[] args) =>
        typeof(GameState).Assembly.GetType($"TrashHunter.{type}").GetMethod(method, Members).Invoke(null, args);

    private static bool TreatHomeItemForCheck(GameState state, HomeItem item) =>
        (bool)Call(state, "TreatHomeItem", item, Enum.Parse(typeof(GameState).Assembly.GetType("TrashHunter.HomeWork"), "Dirty"));
}
