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
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class CheckSO180
{
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private static Type Runtime(string name) => typeof(GameState).Assembly.GetType("TrashHunter." + name, true);
    private static object Field(object obj, string name) => obj.GetType().GetField(name, Members).GetValue(obj);
    private static object Property(object obj, string name) => obj.GetType().GetProperty(name, Members).GetValue(obj);
    private static object Call(object obj, string name, params object[] args) =>
        (obj as Type ?? obj.GetType()).GetMethod(name, Members).Invoke(obj is Type ? null : obj, args);
    private static JObject Read(string path) => JObject.Parse((string)JObject.Parse(File.ReadAllText(path))["payload"]);
    private static bool Radio(string key) => key is "radio-a" or "radio-b" or "radio-c";
    private static bool Lamp(string key) => key is "lamp-intact" or "lamp-power-open" or "lamp-cracked" or "lamp-a";

    // Independent sixth departures. These samples never enter the Play Mode slot.
    public static object Survey()
    {
        const string path = "Assets/TrashHunter/Scenes/ContainerSearch.unity";
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetSceneByPath(path).isLoaded)
            throw new InvalidOperationException("Run in Edit Mode with ContainerSearch closed.");
        var loot = Call(Runtime("LootCatalog"), "Load");
        using var state = (GameState)Activator.CreateInstance(typeof(GameState), Members, null,
            new[] { loot, Call(Runtime("QuestCatalog"), "Load", loot), Call(Runtime("StoryCatalog"), "Load", loot) }, null);
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            var session = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SearchSession>(true)).Single();
            Call(session, "StageSearch");
            var pile = Call(session, "PreparePile", loot);
            var spawn = Activator.CreateInstance(Runtime("PlayerPose"));
            var yard = Enum.Parse(Runtime("SearchYard"), "Service");
            var data = Read("AgentScripts/Fixtures/gp070-departure.json");
            var skipped = new List<string>();
            int radios = 0, rare = 0, lamps = 0, intact = 0, withRadio = 0, withRare = 0;
            const int count = 256;
            for (var n = 1; n <= count; n++)
            {
                data["runId"] = new Guid(unchecked(n * 19349663), 0, 0, new byte[8]).ToString("N");
                var start = JsonUtility.FromJson(data.ToString(Formatting.None), Runtime("RunSnapshot"));
                typeof(GameState).GetField("current", Members).SetValue(state, start);
                var next = Call(state, "PrepareDeparture", 5, pile, spawn, yard);
                if (next == null) { skipped.Add(n + " " + state.Error); continue; }
                if (!(bool)Call(state, "Validate", next)) throw new InvalidOperationException("Invalid departure " + n);
                var loose = ((Array)Field(next, "world")).Cast<object>().Where(i => string.IsNullOrEmpty((string)Field(i, "package"))).ToArray();
                var found = loose.Where(i => Radio((string)Field(i, "key"))).ToArray();
                radios += found.Length;
                rare += found.Count(i => (bool)Field(i, "rareSeries"));
                if (found.Any()) withRadio++;
                if (found.Any(i => (bool)Field(i, "rareSeries"))) withRare++;
                if (loose.Any(i => Lamp((string)Field(i, "key")))) lamps++;
                if (loose.Any(i => (string)Field(i, "key") == "lamp-intact")) intact++;
            }
            return new { count, skipped, radios, rare, withRadio, withRare, lamps, intact };
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    private static async Task<T> Ready<T>(string scene) where T : Component
    {
        T room = null;
        await Wait.Until(() =>
        {
            room = Object.FindAnyObjectByType<T>();
            return room != null && room.gameObject.scene.name == scene &&
                Field(room, "scenes") is { } coordinator && (bool)Property(coordinator, "HasControl");
        }, timeoutMs: 12000, pollMs: 0, because: scene + " has control");
        return room;
    }

    private static readonly string[] Orders = { "pawnshop-sv17", "pawnshop-sv04", "pawnshop-sv17-rare" };
    private static readonly long[] Prices = { 450, 650, 900 };
    private const string Request = "trader-turntable";
    private const string Record = "turntable-rp07";
    private const string Cam = "vhs-camcorder-a";
    private const string Remote = "tv-remote-a";

    public static Task<object> RunRoute() => Run(false);
    public static Task<object> RunResume() => Run(true);

    private static async Task<object> Run(bool resume)
    {
        var folder = Environment.GetEnvironmentVariable("TRASH_HUNTER_EDITOR_SAVE_DIR");
        if (!Application.isPlaying || folder == null ||
            !folder.StartsWith(Path.GetFullPath("Logs/ItemRoutes/SO180-"), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Expected an isolated SO180 slot.");
        var slot = Path.Combine(folder, "slot.json");
        var runId = new Guid(-1073, 0, 0, new byte[8]).ToString("N");
        var frame = Time.frameCount;
        var start = Time.realtimeSinceStartupAsDouble;
        var checks = new List<string>();
        var ledger = new List<string>();
        var devices = InputSystem.devices.Where(d => d.enabled &&
            d is Keyboard or Mouse).ToArray();
        foreach (var device in devices) InputSystem.DisableDevice(device);
        try
        {
            SettlementSession room = null;
            SearchSession yard = null;
            GameState game;
            if (resume)
            {
                room = await Ready<SettlementSession>("Pawnshop");
                game = (GameState)Field(room, "state");
                Check(Field(room, "mode").ToString() == "Continue", "Cold continuation in pawnshop");
                Call(game, "AcknowledgeResume");
                Call(room, "ShowStock", (object)null);
                Check(game.Expedition == 9 && game.Home.Single().key == "radio-b" && game.Home.Single().expedition == 7 &&
                      (bool)Field(game.Home.Single(), "seriesChecked") && !(bool)Property(game.Home.Single(), "ConfirmedRare"),
                      "Cold load retains only the checked common radio");
                CheckDay(1815, 15, 45, 2490);
                var closed = Table();
                Check(Field(closed, "orderButton") == null, "No further order");
                for (int i = 0; i < Orders.Length; i++)
                    NoRepeat(i, new HomeItem { key = new[] { "radio-a", "lamp-intact", "radio-b" }[i],
                        expedition = new[] { 3, 6, 9 }[i] });
                await Visit(RunLocation.Home);
                var revenue = Saved().Value<long>("debtRevenue");
                await Depart(10);
                var due = Saved();
                Check(due.Value<long>("debtPayment") == Math.Max(600, (revenue + 1) / 2) &&
                      due.Value<long>("debtNextDue") == 14 && due.Value<long>("debtRevenue") == 0 &&
                      due.Value<long>("debtRemaining") == 4999400 && !due["debtArrears"].Any(),
                      "Next payment after departure 10, revenue " + revenue);
                CheckDay(1815, 0, 20, 0);
                Log("rollover");
            }
            else
            {
                yard = await Ready<SearchSession>("StarterYard");
                game = (GameState)Field(yard, "state");
                Check(game.Expedition == 1 && game.Home.Count == 0 && game.Balance == 0 &&
                      game.Bag.TryGetPlacement("radio-b", out _) && Saved().Value<int>("homeWater") == 2 &&
                      Saved()["world"].Count(w => w.Value<bool>("consumed")) == 2, "New game starter bag and supplies");
                Log("starter radio-b");
                await Return();
                await Visit(RunLocation.Trader);
                Sell("radio-b");
                Check(game.Quests.Accept(Request), "Accept RP-07 request");
                await Visit(RunLocation.Home);
                Buy("supply-water", 80);

                CheckDay(40, 35, 90, 0);
                await Depart(2);
                Pack(Cam, "retro-mobile-a", "flashlight-a", "tape-measure-a");
                await Return();
                await TradeAll();

                CheckDay(1000, 5, 55, 0);
                await Depart(3);
                Pack("radio-a", Cam, Remote);
                await Return();
                await TradeAll("radio-a");

                CheckDay(1400, 35, 20, 0);
                await Depart(4);
                Pack(Record);
                await Return();
                await Visit(RunLocation.Trader);
                Check(game.Trade.Present(Request, "show-turntable", Item(Record)) &&
                      game.Quests.HasContact("pawnshop-owner"), "Present RP-07");
                Repair(Record, 250);
                Sell(Record);
                Spend(1000, "cart", () => Act("BuyCart"));
                await Visit(RunLocation.Home);
                Check(Act("SelectCarrier", Enum.Parse(Runtime("Carrier"), "Cart")), "Select purchased cart");
                await Visit(RunLocation.Pawnshop);
                Accept(0);
                await Visit(RunLocation.Home);

                CheckDay(690, 40, 30, 0);
                await Depart(5);
                Pack("flashlight-a", Remote, "handheld-radio-a");
                await Return();
                Check(Saved().Value<int>("debtNotice") == 1 && Act("ReadDebtNotice") &&
                      Saved().Value<int>("debtNextDue") == 10 && Saved().Value<long>("debtPayment") == 600,
                      "Fifth return reveals first payment");
                await TradeAll("radio-a");
                await Visit(RunLocation.Pawnshop);
                Pay(0, "radio-a");
                Accept(1);
                await Visit(RunLocation.Home);

                CheckDay(1450, 45, 35, 940);
                await Depart(6);
                Pack("lamp-intact");
                await Return();
                await Visit(RunLocation.Pawnshop);
                Pay(1, "lamp-intact");
                Accept(2);
                await Visit(RunLocation.Home);

                CheckDay(2020, 15, 50, 1590);
                await Depart(7);
                Pack("radio-b");
                await Return();
                await Appraise(false);
                await Visit(RunLocation.Home);

                CheckDay(1908, 35, 15, 1590);
                await Depart(8);
                Check(!Saved()["world"].Any(w => Radio((string)w["key"])), "No radio on day 8");
                await Return();
                Check(game.Quests.TryGetProgress(Orders[2], out var step) && step == "hand-in", "Empty trip preserves order");

                Buy("supply-water", 80);
                CheckDay(1828, 15, 50, 1590);
                await Depart(9);
                Pack("radio-b");
                await Return();
                Spend(600, "installment", () => Act("PayDebt", false));
                await Visit(RunLocation.RepairShop);
                Repair("radio-b", 100);
                await Visit(RunLocation.Home);
                await Appraise(true);
                await Visit(RunLocation.Home);
                await Visit(RunLocation.Pawnshop);
                Pay(2, "radio-b");
                Check(!Saved()["debtArrears"].Any() && Saved().Value<long>("debtPayment") == 0 &&
                      Saved().Value<long>("debtRemaining") == 4999400, "First installment paid before departure 10");
                CheckDay(1815, 15, 45, 2490);
            }
            return new { phase = resume ? "resume" : "route", folder, frames = Time.frameCount - frame,
                seconds = Math.Round(Time.realtimeSinceStartupAsDouble - start, 2), passed = checks.Count, checks, ledger };

            JObject Saved() => Read(slot);
            void CheckDay(long cash, int food, int water, long revenue)
            {
                var s = Saved();
                Check(s.Value<string>("runId") == runId && s.Value<long>("cash") == cash && game.Balance == cash &&
                      (int)Property(game, "Food") == food && (int)Property(game, "Water") == water &&
                      !s["supplies"].Any() && s.Value<long>("debtRevenue") == revenue && !s["debtArrears"].Any(),
                      $"Day {game.Expedition}: {cash}, {food}/{water}, revenue {revenue}");
            }
            bool Act(string name, params object[] args) => (bool)Call(game, name, args);
            HomeItem Item(string key) => game.Home.Last(x => x.key == key);
            void Log(string action)
            {
                var s = Saved();
                ledger.Add($"{game.Expedition} {action} | {game.Balance} {s["food"]}/{s["water"]} rev={s["debtRevenue"]} due={s["debtPayment"]}@{s["debtNextDue"]}");
            }

            async Task Depart(int day)
            {
                Check(Act("Sleep"), "Sleep before " + day);
                Call(Field(room, "scenes"), "Depart", false);
                yard = await Ready<SearchSession>("ContainerSearch");
                var s = Saved();
                Check(game.Expedition == day && s.Value<int>("pileGeneratorVersion") == 52 &&
                      !s.Value<bool>("exhaustedStart") && !s["debtArrears"].Any(), "Ordinary yard " + day);
                if (day == 2 || day == 3)
                    Check(!s["world"].Any(w => (string)w["key"] == Record), "RP-07 still missing");
                Log("seed=" + s["pileSeed"] + " event=" + s["pileEvent"]);
            }

            void Pack(params string[] keys)
            {
                var items = (SearchItem[])Field(yard, "items");
                foreach (var key in keys)
                {
                    var item = items.Single(i => i.Id == key);
                    var cell = (from y in Enumerable.Range(0, game.Bag.Height)
                                from x in Enumerable.Range(0, game.Bag.Width)
                                let p = item.Placement(x, y, 0)
                                where game.Bag.Check(p) == BagFit.Fits select (BagPlacement?)p).FirstOrDefault();
                    Check(cell.HasValue && item.gameObject.activeInHierarchy && item.GetComponent<BoxCollider>().enabled &&
                          Act("Take", key) && Act("Pack", cell.Value) && game.Bag.TryGetPlacement(key, out _),
                          $"Pack {key} in {game.Bag.Width}x{game.Bag.Height}");
                    Call(yard, "ApplySnapshot");
                }
                Log("packed " + string.Join(",", keys));
            }

            async Task Return()
            {
                var cash = game.Balance;
                var count = game.Home.Count + game.Bag.Count;
                Check((bool)Call(Field(yard, "scenes"), "SaveAndTravel",
                    (Func<bool>)(() => Act("ReturnHome", game.Expedition))), "Return " + game.Expedition);
                room = await Ready<SettlementSession>("Home");
                Check(game.Home.Count == count && game.Balance == cash && Saved().Value<bool>("needsSleep"), "Cargo delivered");
                foreach (var item in game.Home.Where(x => x.expedition == game.Expedition && (bool)Property(x, "IsDirty")).ToArray())
                {
                    Check(Saved().Value<int>("homeWater") == 2 && Act("TreatHomeItem", item, Enum.Parse(Runtime("HomeWork"), "Dirty")),
                        "Wash " + item.key);
                    Log("wash " + item.key);
                }
                Log("returned");
            }

            void Spend(long amount, string label, Func<bool> apply)
            {
                var cash = game.Balance;
                Check(cash >= amount && apply() && game.Balance == cash - amount, label + " from " + cash);
                Log(label + " -" + amount);
            }
            void Buy(string key, int price) => Spend(price, key, () =>
                !Saved()["supplies"].Any() && Act("BuySupply", key) && Act("ResolveSupply", 0, true, false));
            void Repair(string key, int fee) => Spend(fee, "repair " + key, () =>
                game.Trade.RepairPrice(Item(key)) == fee && game.Trade.Repair(Item(key)));
            async Task Visit(RunLocation destination)
            {
                if (game.AtHome)
                {
                    if (Saved().Value<int>("food") <= 10) Buy("supply-crackers", 100);
                    if (Saved().Value<int>("water") <= 10) Buy("supply-water", 80);
                }
                Call(room, "Travel", destination);
                room = await Ready<SettlementSession>(destination.ToString());
                Check(game.Location == destination, "Visit " + destination);
                Log(destination.ToString());
            }

            async Task TradeAll(string keep = null)
            {
                await Visit(RunLocation.Trader);
                foreach (var item in game.Home.ToArray()) if (item.key != keep) Sell(item.key);
                await Visit(RunLocation.Home);
            }
            void Sell(string key)
            {
                var cash = game.Balance;
                var offer = game.Quote(Item(key));
                Check(offer.Price > 0 && game.Sell(offer) && game.Balance == cash + offer.Price, "Sell " + key);
                Log(key + " +" + offer.Price);
            }
            async Task Appraise(bool rare)
            {
                await Visit(RunLocation.Appraiser);
                var item = Item("radio-b");
                var fee = Math.Max(1, (game.Quote(item).Price + 5) / 10);
                Spend(fee, "appraisal", () => Act("CheckSeries", item));
                Check((bool)Property(Item("radio-b"), "ConfirmedRare") == rare && !Act("CheckSeries", item), "Rare " + rare);
            }

            SaleTableView Table()
            {
                Call(room, "BeginSale");
                return (SaleTableView)Property(Field(room, "hud"), "SaleTable");
            }
            void Click(Button button)
            {
                Check(button.isActiveAndEnabled && button.interactable, "Enabled button");
                button.onClick.Invoke();
            }
            void Accept(int i)
            {
                Click((Button)Field(Table(), "orderButton"));
                Check(game.Quests.TryGetProgress(Orders[i], out var step) && step == "hand-in", "Accept " + Orders[i]);
                Log("accepted " + Orders[i]);
                Call(room, "ShowStock", (object)null);
            }
            void Pay(int i, string key)
            {
                var item = Item(key);
                var cash = game.Balance;
                var revenue = Saved().Value<long>("debtRevenue");
                var table = Table();
                Click(((List<Button>)Field(table, "rows"))[game.Home.ToList().IndexOf(item)]);
                Click((Button)Field(table, "orderButton"));
                Check(game.Home.Contains(item) && game.Balance == cash, "Separate confirmation");
                var before = Saved();
                using (new FileStream(Path.Combine(folder, "slot.pending"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
                    Click((Button)Field(table, "orderButton"));
                Check(game.Home.Contains(item) && game.Balance == cash && JToken.DeepEquals(before, Saved()) &&
                      game.Quests.TryGetProgress(Orders[i], out var step) && step == "hand-in" && !string.IsNullOrEmpty(game.Error),
                      "Failed write preserves item, cash and order " + Orders[i]);
                Click((Button)Field(table, "orderButton"));
                Check(game.Balance == cash + Prices[i] && !game.Home.Contains(item) &&
                      Saved().Value<long>("debtRevenue") == revenue + Prices[i], "Pay " + Orders[i]);
                Log(Orders[i] + " +" + Prices[i]);
                NoRepeat(i, item);
            }
            void NoRepeat(int i, HomeItem item)
            {
                var before = Saved();
                Check(game.Quests.TryGetProgress(Orders[i], out var step) && string.IsNullOrEmpty(step) &&
                      before["quests"].Single(q => (string)q["id"] == Orders[i]).Value<long>("orderPayment") == Prices[i] &&
                      !game.Quests.Accept(Orders[i]) && !Act("SubmitOrder", Orders[i], item, Prices[i]) &&
                      JToken.DeepEquals(before, Saved()), "Paid once " + Orders[i]);
            }
        }
        finally
        {
            foreach (var device in devices) InputSystem.EnableDevice(device);
        }

        void Check(bool success, string message)
        {
            if (!success) throw new InvalidOperationException(string.Join("\n", ledger.Append("FAILED: " + message)));
            checks.Add(message);
        }
    }
}
