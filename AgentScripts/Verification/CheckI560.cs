using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TrashHunter;
using UnityEngine;

public static class CheckI560
{
    private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic |
        BindingFlags.Static | BindingFlags.Instance;
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private static readonly Assembly Runtime = typeof(GameState).Assembly;

    public static object Verify(string legacySearch, string legacyStock)
    {
        if (Application.isPlaying)
            throw new InvalidOperationException("Run the I-560 data checks in Edit Mode.");

        var root = Path.GetFullPath("Logs/I-560/" + Guid.NewGuid().ToString("N"));
        var checks = new List<string>();
        void Check(bool passed, string name)
        {
            if (!passed)
                throw new InvalidOperationException(name);
            checks.Add(name);
        }

        var runtimeCatalog = RuntimeType("LootCatalog");
        var original = JObject.Parse(Resources.Load<TextAsset>("LootCatalog").text);
        var catalog = Call(runtimeCatalog, "Load");
        object Entry(string key) => catalog.GetType().GetProperty("Item", Members).GetValue(catalog, new object[] { key });
        int Tier(string key, string brand) => (int)Call(Entry(key), "TierFor", brand);
        int Base(string key, string brand) => (int)Call(Entry(key), "BaseValueFor", brand);

        Check(original["items"].Count() == 31 && original["models"].Count() == 18, "The catalog loads the 31 current keys and 18 models.");
        Check(original["brands"].GroupBy(brand => (int)brand["tier"]).OrderBy(group => group.Key)
            .Select(group => group.Count()).SequenceEqual(new[] { 8, 8, 8, 8 }), "Tiers 2 to 5 have eight brands each.");
        Check(Tier("plug-a", null) == 1 && Tier("home-tag", null) == 0 &&
            Tier("sack-a", null) == 0, "Tier 1 and exclusions have no brand.");
        Check(new[] { "nasvyasi", "radioolly", "grundel" }.Select(brand => Tier("radio-a", brand))
            .SequenceEqual(new[] { 2, 3, 4 }), "The SV-17 model accepts brands in three tiers.");
        Check(new[] { "nasvyasi", "radioolly", "grundel" }.Select(brand => Base("radio-a", brand))
            .SequenceEqual(new[] { 21, 26, 33 }), "SV-17 reference and alternate bases are 21, 26 and 33.");
        Check(ReferenceEquals(Call(Entry("radio-a"), "BrandFor", "nasvyasi"),
            Call(Entry("batch-recorder"), "BrandFor", "nasvyasi")) &&
            Base("batch-recorder", "nasvyasi") == 24, "One brand is shared by SV-17 and the cassette player, with model-specific bases.");
        Check(!(bool)Call(Entry("batch-recorder"), "AcceptsBrand", "jivisi"),
            "The 17-B story key accepts only Nasvyasi.");

        var fixture = (JObject)original.DeepClone();
        fixture["models"].Single(item => (string)item["id"] == "sv17")["alternateBrandIds"].Last.AddAfterSelf("bozz");
        var fixtureCatalog = Call(runtimeCatalog, "Parse", fixture.ToString(Formatting.None));
        var fixtureEntry = fixtureCatalog.GetType().GetProperty("Item", Members).GetValue(fixtureCatalog, new object[] { "radio-a" });
        Check((int)Call(fixtureEntry, "TierFor", "bozz") == 5 && (int)Call(fixtureEntry, "BaseValueFor", "bozz") == 42,
            "An isolated tier 5 variant is resolved through the same rules.");
        Check(RejectedReference("brandId", "gusi") && RejectedReference("modelId", "missing"),
            "An invalid brand-to-model or item-to-model reference prevents catalog loading.");

        var previousFolder = Environment.GetEnvironmentVariable(SaveDir);
        try
        {
            var oldSearch = Copy("legacy-search", legacySearch);
            using (var state = Open(oldSearch, catalog))
            {
                var before = ReadPayload(legacySearch);
                var loaded = Snapshot(state);
                Check((int)loaded["format"] == 8 && loaded["world"].Count() == before["world"].Count() &&
                    loaded["world"].Zip(before["world"], (current, old) => ((JObject)old).Properties()
                        .All(field => JToken.DeepEquals(current[field.Name], field.Value))).All(equal => equal),
                    "The historical search slot keeps its world data during migration.");
                Check((string)loaded["world"].Single(item => (string)item["key"] == "lamp-cracked")["brandId"] == "filipych" &&
                    (string)Call(catalog, "DefaultBrandFor", "lamp-a") == "filipych",
                    "The current and legacy cracked lamp keys share the Filipych reference brand.");
            }

            var earliest = NewRun(0, 1);
            earliest["format"] = 1;
            earliest["home"] = new JArray();
            earliest["world"] = JArray.FromObject(new[] { "crate-a", "lamp-a", "radio-a", "strip-a", "dial-a" }
                .Select(key => new { key, position = new { x = 0, y = 0, z = 0 }, rotation = new { x = 0, y = 0, z = 0, w = 1 } }));
            using (var state = Open(Seed("format-1", earliest), catalog))
            {
                var loaded = Snapshot(state);
                Check((int)loaded["format"] == 8 &&
                    (string)loaded["world"].Single(item => (string)item["key"] == "lamp-a")["brandId"] == "filipych" &&
                    state.Location == RunLocation.Search && (bool)Call(state, "Save"),
                    "A format 1 slot with the original five keys opens and can write format 8.");
            }

            var oldStock = Copy("legacy-stock", legacyStock);
            using (var state = Open(oldStock, catalog))
            {
                var before = ReadPayload(legacyStock);
                var loaded = Snapshot(state);
                Check((int)before["format"] == 7 && (int)loaded["format"] == 8 &&
                    JToken.DeepEquals(WithoutBrands(loaded["home"]), WithoutBrands(before["home"])) &&
                    JToken.DeepEquals(before["story"], loaded["story"]) && state.Balance == (long)before["cash"],
                    "A format 7 stock slot keeps inventory, quest evidence and money.");
                Check(state.Home.Where(item => item.key.StartsWith("radio", StringComparison.Ordinal))
                    .All(item => (string)Field(item, "brandId") == "radioolly"), "Legacy radio stock receives Radioolly.");
            }

            var search = NewRun(0, 3);
            var layouts = original["items"].Where(item => !item.Value<bool>("legacyLayoutOnly") &&
                !item.Value<bool>("optionalLayout") && (item["contents"]?.Count() ?? 0) == 0);
            search["pileGeneratorVersion"] = 1;
            search["world"] = JArray.FromObject(layouts.Select(item =>
            {
                var key = (string)item["id"];
                var brand = key == "radio-b" ? "grundel" : (string)Call(catalog, "DefaultBrandFor", key);
                return new { key, brandId = brand ?? "", position = new { x = 0, y = 0, z = 0 }, rotation = new { x = 0, y = 0, z = 0, w = 1 } };
            }).ToArray());
            search["home"] = JArray.FromObject(new[] { Stock("dial-a", "", 1), Stock("lamp-intact", "filipych", 1, dirt: 2) });
            var variants = Seed("variants", search);
            using (var state = Open(variants, catalog))
            {
                Check((bool)Call(state, "Take", "radio-b") && (bool)Call(state, "Pack", new BagPlacement(0, 0, 1, 1, false)) &&
                    (bool)Call(state, "ReturnHome", 3), "The alternate brand travels from the yard to the bag and home stock.");
                var radio = state.Home.Single(item => item.key == "radio-b");
                var dial = state.Home.Single(item => item.key == "dial-a");
                var lamp = state.Home.Single(item => item.key == "lamp-intact");
                var clean = Enum.ToObject(RuntimeType("HomeWork"), 1);
                Check(state.Quote(radio).Price == 19 && state.Quote(lamp).Price == 34,
                    "Condition and dirt discounts are deducted from the respective bases.");
                Check((bool)Call(state, "InstallRadioDial", radio, dial) &&
                    (bool)Call(state, "TreatHomeItem", lamp, clean), "Repair and washing write the test slot.");
            }
            using (var state = Open(variants, catalog))
            {
                var radio = state.Quote(state.Home.Single(item => item.key == "radio-b"));
                var lamp = state.Quote(state.Home.Single(item => item.key == "lamp-intact"));
                Check(radio.Price == 33 && (string)Field(radio.Item, "brandId") == "grundel" &&
                    lamp.Price == 42 && (string)Field(lamp.Item, "brandId") == "filipych",
                    "Brands survive repair, washing and reopening the slot.");
            }

            var trade = NewRun(2, 4);
            trade["hasSold"] = true;
            trade["quests"] = JArray.FromObject(new[] { new { id = "trader-turntable", step = "", acceptedExpedition = 1 } });
            trade["contacts"] = new JArray("repairer");
            trade["home"] = JArray.FromObject(new[]
            {
                Stock("radio-a", "nasvyasi", 1), Stock("radio-a", "radioolly", 2), Stock("radio-a", "grundel", 3),
                Stock("radio-b", "radioolly", 2), Stock("lamp-cracked", "filipych", 1),
                Stock("lamp-cracked", "filipych", 2, work: 6), Stock("lamp-intact", "filipych", 1, dirt: 1),
                Stock("turntable-rp07", "technoshik", 1), Stock("batch-recorder", "nasvyasi", 1), Stock("home-tag", "", 1)
            });
            var merchant = Seed("trade", trade);
            using (var state = Open(merchant, catalog))
            {
                Check(state.Home.Take(7).Select(item => state.Quote(item).Price)
                    .SequenceEqual(new[] { 21, 26, 33, 12, 18, 42, 38 }), "The trade counter uses the three variants and the chapter's radio and lamp controls.");
                var player = state.Home.Single(item => item.key == "turntable-rp07");
                var recorder = state.Home.Single(item => item.key == "batch-recorder");
                var tag = state.Home.Single(item => item.key == "home-tag");
                Check(state.Quote(player).Price == 30 && state.Trade.RepairPrice(player) == 25 &&
                    state.Trade.Repair(player) && state.Balance == 75 && state.Quote(player).Price == 72,
                    "The turntable repair takes 25 and changes the offer from 30 to 72.");
                Check(state.Quote(recorder).Price == 24 && state.Trade.RepairPrice(recorder) == 20 &&
                    state.Quote(tag).Price == 5 && !state.Sell(state.Quote(recorder)) && !state.Sell(state.Quote(tag)) &&
                    state.Balance == 75, "The two evidence sale restrictions and the recorder's price and tariff are preserved.");
                Check(state.Trade.Repair(recorder) && (bool)Call(state, "ReadStockEvidence", recorder, false) &&
                    (bool)Call(state, "TryStudyStockRecording", recorder, null) && state.Sell(state.Quote(recorder)) &&
                    state.Balance == 79, "Study unlocks the repaired recorder for the same offer.");
            }

            using (var state = CreateState(catalog))
            {
                var recorder = trade["home"].Single(item => (string)item["key"] == "batch-recorder");
                recorder["brandId"] = "jivisi";
                Check(!ValidDraft(), "A format 8 draft cannot replace the fixed story brand.");
                recorder["brandId"] = "nasvyasi";
                ((JObject)trade["home"].First).Remove("brandId");
                Check(!ValidDraft(), "A branded format 8 item requires an explicit brand.");

                bool ValidDraft() => (bool)Call(state, "Validate",
                    JsonUtility.FromJson(trade.ToString(Formatting.None), RuntimeType("RunSnapshot")));
            }
        }
        finally
        {
            Environment.SetEnvironmentVariable(SaveDir, previousFolder);
        }

        return new { passed = checks.Count, checks, root };

        bool RejectedReference(string property, string invalid)
        {
            var edited = (JObject)original.DeepClone();
            edited["items"].Single(item => (string)item["id"] == "radio-a")[property] = invalid;
            try { Call(runtimeCatalog, "Parse", edited.ToString(Formatting.None)); }
            catch (TargetInvocationException error) when (error.InnerException is InvalidOperationException) { return true; }
            return false;
        }

        GameState Open(string folder, object itemCatalog)
        {
            Environment.SetEnvironmentVariable(SaveDir, folder);
            if ((string)Call(typeof(GameState), "ResolveSlotFolder") != folder)
                throw new InvalidOperationException("Editor launch arguments override the isolated slot folder.");
            var state = CreateState(itemCatalog);
            if ((bool)Call(state, "LoadSlot"))
                return state;
            state.Dispose();
            throw new InvalidOperationException(folder + " " + state.Error);
        }

        string Copy(string name, string source)
        {
            var folder = Directory.CreateDirectory(Path.Combine(root, name)).FullName;
            File.Copy(source, Path.Combine(folder, "slot.json"));
            return folder;
        }

        string Seed(string name, JObject run)
        {
            var folder = Directory.CreateDirectory(Path.Combine(root, name)).FullName;
            var payload = run.ToString(Formatting.None);
            using var sha = SHA256.Create();
            var checksum = Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(payload)));
            File.WriteAllText(Path.Combine(folder, "slot.json"), JsonConvert.SerializeObject(new { payload, checksum }));
            return folder;
        }
    }

    private static JObject NewRun(int location, int expedition) => JObject.FromObject(new
    {
        format = 8, runId = Guid.NewGuid().ToString("N"), revision = 1, utcTicks = DateTime.UtcNow.Ticks,
        expedition, location, hasBag = true, cash = 100, world = Array.Empty<object>(),
        quests = Array.Empty<object>(), contacts = Array.Empty<string>(), learnedSkills = Array.Empty<string>()
    });

    private static object Stock(string key, string brandId, int expedition, int work = 0, int dirt = 0) =>
        new { key, brandId, expedition, work, dirt };

    private static JObject ReadPayload(string path) => JObject.Parse((string)JObject.Parse(File.ReadAllText(path))["payload"]);
    private static JObject Snapshot(GameState state) =>
        JObject.Parse(JsonUtility.ToJson(typeof(GameState).GetProperty("Snapshot", Members).GetValue(state)));
    private static JToken WithoutBrands(JToken items)
    {
        var copy = items.DeepClone();
        foreach (JObject item in copy)
            item.Remove("brandId");
        return copy;
    }

    private static GameState CreateState(object catalog) => (GameState)Activator.CreateInstance(typeof(GameState), Members,
        null, new[] { catalog, Call(RuntimeType("QuestCatalog"), "Load", catalog), Call(RuntimeType("StoryCatalog"), "Load", catalog) }, null);
    private static Type RuntimeType(string name) => Runtime.GetType("TrashHunter." + name, throwOnError: true);
    private static object Field(object target, string name) => target.GetType().GetField(name, Members).GetValue(target);
    private static object Call(object target, string name, params object[] args) =>
        (target as Type ?? target.GetType()).GetMethod(name, Members).Invoke(target is Type ? null : target, args);
}
