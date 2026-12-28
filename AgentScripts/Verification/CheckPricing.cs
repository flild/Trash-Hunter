using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Edit Mode only. Independent departures, never publish or open a player slot.
public static class CheckPricing
{
    const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    static Type Runtime(string name) => typeof(GameState).Assembly.GetType("TrashHunter." + name, true);
    static object Field(object obj, string name) => obj.GetType().GetField(name, Flags).GetValue(obj);
    static void Set(object obj, string name, object value) => obj.GetType().GetField(name, Flags).SetValue(obj, value);
    static object Call(object obj, string name, params object[] args) =>
        (obj as Type ?? obj.GetType()).GetMethod(name, Flags).Invoke(obj is Type ? null : obj, args);
    static object Entry(object loot, string key) => loot.GetType().GetProperty("Item").GetValue(loot, new object[] { key });
    static GameState Create(object loot) => (GameState)Activator.CreateInstance(typeof(GameState), Flags, null,
        new[] { loot, Call(Runtime("QuestCatalog"), "Load", loot), Call(Runtime("StoryCatalog"), "Load", loot) }, null);

    public static object Purchases()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode only.");
        var loot = Call(Runtime("LootCatalog"), "Load");
        using var state = Create(loot);
        typeof(GameState).GetProperty("IsItemTest", Flags).SetValue(state, true);
        var costs = new Dictionary<string, int>();
        var pose = Activator.CreateInstance(Runtime("PlayerPose"));
        var supplies = (string[])Runtime("Survival").GetField("ShopIds", Flags).GetValue(null);
        foreach (var name in new[] { "Backpack", "Cart", "Workbench", "Washer", "Residential", "Shelf", "Room" }.Concat(supplies))
        {
            bool supply = supplies.Contains(name);
            var priceKey = supply ? name.Substring(7, 1).ToUpperInvariant() + name.Substring(8) : name;
            long price = costs[priceKey] = (int)Runtime("EconomyPrices").GetField(priceKey, Flags).GetRawConstantValue();
            bool Buy() => name switch
            {
                "Backpack" => state.Trade.BuyBackpack(),
                "Cart" => (bool)Call(state, "BuyCart"),
                "Workbench" => (bool)Call(state, "BuyWorkbench", pose),
                "Washer" => (bool)Call(state.Trade, "BuyAutoWasher"),
                "Residential" => (bool)Call(state, "BuyResidentialAccess"),
                "Shelf" or "Room" => (bool)Call(state, "BuyHomeExpansion"),
                _ => (bool)Call(state, "BuySupply", name)
            };
            var run = Activator.CreateInstance(Runtime("RunSnapshot"));
            Set(state, "current", run);
            Set(run, "location", name is "Backpack" or "Cart" or "Washer" ? RunLocation.Trader : RunLocation.Home);
            Set(run, "home", Array.Empty<HomeItem>());
            if (name == "Room") Set(run, "homeExpansion", 1);
            Set(run, "world", Array.CreateInstance(Runtime("WorldItem"), 0));
            Set(run, "hasBag", true);
            Set(run, "cash", price - 1);
            if (Buy() || state.Balance != price - 1) throw new InvalidOperationException("Short payment " + name);
            Set(run, "cash", price);
            if (!Buy() || state.Balance != 0) throw new InvalidOperationException("Exact payment " + name);
            run = Field(state, "current");
            if (supply)
            {
                if (((Array)Field(run, "supplies")).Length != 1) throw new InvalidOperationException(name);
                continue;
            }
            if (name is "Shelf" or "Room")
            {
                if ((int)Field(run, "homeExpansion") != (name == "Shelf" ? 1 : 2))
                    throw new InvalidOperationException(name);
                if (name == "Shelf") continue;
            }
            else if (!(bool)Field(run, name switch {
                "Residential" => "hasResidentialAccess", "Washer" => "hasAutoWasher", _ => "has" + name }))
                throw new InvalidOperationException("Missing upgrade " + name);
            Set(run, "cash", price);
            if (Buy() || state.Balance != price) throw new InvalidOperationException("Duplicate " + name);
            if (name is not ("Cart" or "Backpack")) continue;
            Set(run, "location", RunLocation.Home);
            if (!(bool)Call(state, "SelectCarrier", Enum.Parse(Runtime("Carrier"), name)))
                throw new InvalidOperationException("Selection " + name);
        }
        var quests = Call(Runtime("QuestCatalog"), "Load", loot);
        var receipts = new Dictionary<string, long[]> {
            ["pawnshop-sv17"] = new long[] { 430, 450, 473 },
            ["pawnshop-sv04"] = new long[] { 640, 650, 670, 683 },
            ["pawnshop-sv17-rare"] = new long[] { 830, 870, 900, 945 }
        };
        var checkedOrders = new List<object>();
        foreach (var quest in (System.Collections.IEnumerable)quests.GetType().GetProperty("Definitions").GetValue(quests))
        {
            var id = (string)Field(quest, "id");
            if (!receipts.TryGetValue(id, out var old)) continue;
            var normal = (long)Call(quest, "OrderPrice", false);
            var tea = (long)Call(quest, "OrderPrice", true);
            if (normal % 10 != 0 || tea % 10 != 0 || (bool)Call(quest, "AcceptsReceipt", -1L) ||
                !old.Concat(new[] { normal, tea }).All(amount => (bool)Call(quest, "AcceptsReceipt", amount)))
                throw new InvalidOperationException("Order " + id);
            checkedOrders.Add(new { id, normal, tea });
        }
        if (checkedOrders.Count != receipts.Count) throw new InvalidOperationException("Missing order");
        int Constant(string type, string field) => Convert.ToInt32(Runtime(type).GetField(field, Flags).GetRawConstantValue());
        costs["FirstPayment"] = Constant("Debt", "InitialInstallment");
        costs["Cache"] = Constant("ItemCache", "CashAmount");
        costs["MedicalAid"] = Constant("Survival", "MedicalAidPrice");
        costs["Rare"] = Constant("SaleOffer", "RareSeriesBonus");
        var radio = Activator.CreateInstance(Runtime("RunSnapshot"));
        Set(state, "current", radio);
        Set(radio, "location", RunLocation.RepairShop);
        Set(radio, "contacts", new[] { "repairer" });
        Set(radio, "repairShopUnlocked", true);
        Set(radio, "world", Array.CreateInstance(Runtime("WorldItem"), 0));
        Set(radio, "home", new[] { new HomeItem { key = "radio-b", expedition = 1 } });
        costs["RadioDial"] = state.Trade.RepairPrice(state.Home[0]);
        Set(radio, "cash", (long)costs["RadioDial"]);
        if (!state.Trade.Repair(state.Home[0]) || state.Balance != 0 || state.Trade.RepairPrice(state.Home[0]) != 0)
            throw new InvalidOperationException("Installation");
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/pricing-purchases.json", JsonConvert.SerializeObject(new { costs, checkedOrders }));
        return new { costs, checkedOrders };
    }

    public static object Catalog()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode only.");
        var loot = Call(Runtime("LootCatalog"), "Load");
        using var state = Create(loot);
        typeof(GameState).GetProperty("IsItemTest", Flags).SetValue(state, true);
        var quote = typeof(TradeCounter).GetMethods(Flags).Single(m => m.Name == "Quote" && m.GetParameters().Length == 3);
        var run = Activator.CreateInstance(Runtime("RunSnapshot"));
        Set(state, "current", run);
        Set(run, "location", RunLocation.Appraiser);
        Set(run, "appraiserUnlocked", true);
        Set(run, "world", Array.CreateInstance(Runtime("WorldItem"), 0));
        Set(run, "hasWorkbench", true);
        var rows = new List<object>();
        int installations = 0;
        foreach (var item in JObject.Parse(Resources.Load<TextAsset>("LootCatalog").text)["items"])
        {
            string key = (string)item["id"];
            var entry = Entry(loot, key);
            foreach (var brand in (IEnumerable<string>)Call(entry, "Brands"))
            foreach (var dirt in Enum.GetValues(Runtime("DirtLevel")))
            {
                object boxed = new HomeItem { key = key, expedition = 1 };
                Set(boxed, "brandId", brand);
                Set(boxed, "dirt", dirt);
                int Offer(bool tea, string work)
                {
                    Set(boxed, "teaBonus", tea);
                    Set(boxed, "work", Enum.Parse(Runtime("HomeWork"), work));
                    Set(run, "home", new[] { (HomeItem)boxed });
                    return state.Quote(state.Home[0]).Price;
                }
                int normal = Offer(false, "None");
                var appraisal = (int)Call(state.Trade, "SeriesFee", state.Home[0]);
                int tea = Offer(true, "None");
                int? repaired = (int)Field(entry, "specialistFee") > 0 || (int?)item["benchCheck"] is 2 or 4
                    ? Offer(false, "Repaired") : null;
                int? Pawnshop(bool rare)
                {
                    Set(boxed, "seriesChecked", rare);
                    Set(boxed, "rareSeries", rare);
                    Offer(false, repaired.HasValue ? "Repaired" : "None");
                    var args = new object[] { state.Home[0], RunLocation.Pawnshop, null };
                    var offer = (SaleOffer)quote.Invoke(state.Trade, args);
                    return args[2] == null ? offer.Price : null;
                }
                var pawn = Pawnshop(false);
                int? rare = (string)item["modelId"] == "sv17" ? Pawnshop(true) : null;
                int? scrap = item["salvagePart"] != null ? Offer(false, "Scrapped") : null;
                rows.Add(new { key, brand, dirt = (int)dirt, normal, tea, appraisal, repaired, scrap, pawn, rare });
                if ((int)dirt != 0 || (int?)item["benchCheck"] is not (2 or 4)) continue;
                bool lamp = (int)item["benchCheck"] == 2;
                foreach (var part in lamp ? new[] { (string)item["repairPart"] } : new[] { "dial-a", "dial-b" })
                {
                    Set(state, "current", run);
                    Set(run, "location", RunLocation.Home);
                    Set(boxed, "seriesChecked", false);
                    Set(boxed, "rareSeries", false);
                    Offer(false, "Diagnosed");
                    var component = new HomeItem { key = part, expedition = 2 };
                    Set(run, "home", new[] { (HomeItem)boxed, component });
                    var separate = normal + state.Quote(component).Price;
                    if (!(bool)Call(state, lamp ? "InstallLampMount" : "InstallRadioDial", (HomeItem)boxed, component) ||
                        state.Home.Count != 1 || state.Quote(state.Home[0]).Price != repaired || repaired <= separate)
                        throw new InvalidOperationException($"Bench repair {key} + {part}");
                    installations++;
                    Set(state, "current", run);
                    Set(run, "location", RunLocation.Appraiser);
                }
            }
        }
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/pricing-catalog.json", JsonConvert.SerializeObject(rows));
        return new { variants = rows.Count, installations };
    }

    public static object Repairs()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode only.");
        AssetDatabase.ImportAsset("Assets/TrashHunter/Resources/LootCatalog.json");
        var loot = Call(Runtime("LootCatalog"), "Load");
        using var state = Create(loot);
        typeof(GameState).GetProperty("IsItemTest", Flags).SetValue(state, true);
        var rows = new List<object>();
        foreach (var item in JObject.Parse(Resources.Load<TextAsset>("LootCatalog").text)["items"])
        {
            if ((int?)item["specialistFee"] == null) continue;
            var key = (string)item["id"];
            var entry = Entry(loot, key);
            object boxed = new HomeItem { key = key, expedition = 1 };
            Set(boxed, "brandId", entry.GetType().GetProperty("DefaultBrandId").GetValue(entry));
            foreach (var dirt in Enum.GetValues(Runtime("DirtLevel")))
            {
                var run = Activator.CreateInstance(Runtime("RunSnapshot"));
                Set(state, "current", run);
                Set(run, "world", Array.CreateInstance(Runtime("WorldItem"), 0));
                Set(run, "location", RunLocation.Trader);
                Set(run, "repairShopUnlocked", true);
                Set(run, "contacts", new[] { "repairer" });
                Set(boxed, "dirt", dirt);
                Set(run, "home", new[] { (HomeItem)boxed });
                var before = state.Quote(state.Home[0]).Price;
                var fee = state.Trade.RepairPrice(state.Home[0]);
                Set(run, "location", RunLocation.RepairShop);
                var shop = state.Trade.RepairPrice(state.Home[0]);
                Set(run, "location", RunLocation.Trader);
                if (shop != ((string)item["modelId"] is "toolbox" or "wrench" ? 0 : fee))
                    throw new InvalidOperationException("Workshop quote " + key);
                Set(run, "cash", (long)fee - 1);
                if (state.Trade.Repair(state.Home[0]) || state.Balance != fee - 1)
                    throw new InvalidOperationException("Insufficient funds " + key);
                Set(run, "cash", (long)fee);
                if (!state.Trade.Repair(state.Home[0]) || state.Balance != 0)
                    throw new InvalidOperationException("Exact payment " + key);
                var after = state.Quote(state.Home[0]).Price;
                if (fee != (int)item["specialistFee"] || state.Trade.RepairPrice(state.Home[0]) != 0)
                    throw new InvalidOperationException(key);
                rows.Add(new { key, dirt = dirt.ToString(), before, after, fee });
            }
        }
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/pricing-repairs.json", JsonConvert.SerializeObject(rows));
        return new { quotes = rows.Count };
    }

    static int Pack(BagInventory bag, IEnumerable<(string key, int price, BagFootprint shape)> goods)
    {
        bool Place(string key, BagFootprint shape)
        {
            for (int r = 0; r < 4; r++)
            for (int y = 0; y < bag.Height; y++)
            for (int x = 0; x < bag.Width; x++)
                if (bag.TryPack(key, new BagPlacement(x, y, shape, r))) return true;
            return false;
        }
        return goods.Where(g => Place(g.key, g.shape)).Sum(g => g.price);
    }

    public static object Survey() => Measure(6);
    public static object First() => Measure(1);
    public static object Early() => Enumerable.Range(2, 4).Select(Measure).ToArray();

    static object Measure(int day)
    {
        bool first = day == 1;
        var path = "Assets/TrashHunter/Scenes/" + (first ? "StarterYard" : "ContainerSearch") + ".unity";
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetSceneByPath(path).isLoaded)
            throw new InvalidOperationException($"Run in Edit Mode with {path} closed.");
        var loot = Call(Runtime("LootCatalog"), "Load");
        using var state = Create(loot);
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            var session = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SearchSession>(true)).Single();
            Call(session, "StageSearch");
            var pile = Call(session, "PreparePile", loot);
            var spawn = Activator.CreateInstance(Runtime("PlayerPose"));
            var yard = Enum.Parse(Runtime("SearchYard"), first ? "Starter" : "Service");
            var start = Activator.CreateInstance(Runtime("RunSnapshot"));
            Set(start, "format", Runtime("RunSnapshot").GetField("CurrentFormat").GetRawConstantValue());
            Set(start, "location", RunLocation.Home);
            Set(start, "revision", 1L);
            Set(start, "utcTicks", DateTime.UtcNow.Ticks);
            Set(start, "home", Array.Empty<HomeItem>());
            Set(start, "world", Array.CreateInstance(Runtime("WorldItem"), 0));
            Set(start, "hasIntroduction", true);
            Set(start, "survivalInitialized", true);
            Set(start, "expedition", day - 1);
            Set(start, "hasSold", !first);
            Set(start, "hasBag", !first);
            Set(start, "introFoodFound", !first);
            if (!first)
            {
                Set(start, "food", Call(Runtime("Survival"), "Refill", "supply-crackers"));
                Set(start, "water", Call(Runtime("Survival"), "Refill", "supply-water"));
            }
            var debt = Runtime("Debt");
            int DebtField(string name) => (int)debt.GetField(name, Flags).GetRawConstantValue();
            if (day > DebtField("IncidentReturn")) Set(start, "debtNotice", Enum.Parse(Runtime("DebtNotice"), "Read"));
            var revenue = new List<int[]>();
            var hauls = new List<string>();
            var skipped = new List<int>();
            for (int n = 1; n <= 256; n++)
            {
                Set(start, "runId", new Guid(unchecked(n * 19349663), 0, 0, new byte[8]).ToString("N"));
                Set(state, "current", start);
                var next = Call(state, "PrepareDeparture", day - 1, pile, spawn, yard);
                if (next == null) { skipped.Add(n); continue; }
                if (!(bool)Call(state, "Validate", next)) throw new InvalidOperationException("Invalid departure " + n);
                Set(state, "current", next);
                var goods = new List<(string key, int price, BagFootprint shape)>();
                var ids = new List<string>();
                foreach (var world in (Array)Field(next, "world"))
                {
                    if (!string.IsNullOrEmpty((string)Field(world, "package"))) continue;
                    var key = (string)Field(world, "key");
                    var entry = Entry(loot, key);
                    if ((int)Field(entry, "tier") == 0) continue;
                    object boxed = new HomeItem { key = key, expedition = day };
                    Set(boxed, "brandId", Field(world, "brandId"));
                    Set(boxed, "dirt", Field(world, "dirt"));
                    var item = (HomeItem)boxed;
                    Set(next, "home", new[] { item });
                    if (Call(state, "SaleBlock", item) != null) continue;
                    var tier = (int)Call(entry, "TierFor", Field(world, "brandId"));
                    ids.Add($"{key}:{tier}:{(int)Field(world, "dirt")}");
                    var price = state.Quote(item).Price;
                    var definition = entry.GetType().GetProperty("Definition").GetValue(entry);
                    var shape = (BagFootprint)definition.GetType().GetProperty("PackingFootprint").GetValue(definition);
                    if (price > 0) goods.Add((key, price, shape));
                }
                hauls.Add(string.Join(" ", ids));
                var ordered = goods.OrderByDescending(g => g.price).ThenBy(g => g.key, StringComparer.Ordinal).ToList();
                var bag = Pack(new BagInventory(), ordered);
                var backpack = Math.Max(bag, Pack(new BagInventory(true), ordered));
                var cart = Math.Max(backpack, Pack(new BagInventory(BagInventory.CartColumns, BagInventory.CartRows), ordered));
                revenue.Add(new[] { bag, backpack, cart });
            }
            if (revenue.Count == 0) throw new InvalidOperationException("No valid departures.");
            Directory.CreateDirectory("Logs");
            var survival = Runtime("Survival");
            int Cost(string name) => (int)survival.GetField(name, Flags).GetRawConstantValue();
            int Portion(string method, string id) => (int)Call(survival, method, id);
            var settings = new {
                period = DebtField("InstallmentInterval"), incident = DebtField("IncidentReturn"), due = DebtField("FirstDue"),
                bag = new[] { BagInventory.Columns, BagInventory.Rows },
                backpack = new[] { BagInventory.Columns, BagInventory.BackpackRows },
                cart = new[] { BagInventory.CartColumns, BagInventory.CartRows },
                food = Cost("YardFoodCost"), water = Cost("YardWaterCost"), visit = Cost("ContactCost"),
                crackers = Portion("Refill", "supply-crackers"), can = Portion("Refill", "supply-can"),
                bottle = Portion("Refill", "supply-water")
            };
            File.WriteAllText($"Logs/pricing-{day}.json",
                JsonConvert.SerializeObject(new { settings, skipped, hauls, revenue }));
            return new { day, valid = revenue.Count, skipped };
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }
}
