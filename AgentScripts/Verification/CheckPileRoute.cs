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
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class CheckItemTest
{
    public static object PrepareRoute()
    {
        var fixture = CheckPileRoute.Prepare("ContainerSearch");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/ItemTest.unity")
            ?? throw new InvalidOperationException("Missing ItemTest scene.");
        return fixture;
    }

    public static Task<object> RunRoute() => CheckPileRoute.Run("route", itemTest: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", itemTest: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckFD040
{
    public static object PrepareRoute() => CheckItemTest.PrepareRoute();
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", itemTest: true, fdInspection: true);
    public static void Restore() => CheckItemTest.Restore();
}

public static class CheckFD020
{
    public static object PrepareRoute() => CheckItemTest.PrepareRoute();
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", itemTest: true, fdUse: true);
    public static void Restore() => CheckItemTest.Restore();
}

public static class CheckFD020Save
{
    public static object PrepareRoute()
    {
        var fixture = CheckPileRoute.Prepare("SecondYard");
        var path = Path.Combine(Environment.GetEnvironmentVariable("TRASH_HUNTER_EDITOR_SAVE_DIR"), "slot.json");
        var envelope = JObject.Parse(File.ReadAllText(path));
        var payload = JObject.Parse((string)envelope["payload"]);
        // Build a valid current profile from the fixture's existing support and sack rows.
        var retained = new HashSet<string> { "cabinet-a", "crate-a", "sack-a", "plug-a", "motor-b", "radio-a", "tin-a" };
        var world = new JArray(payload["world"].Where(row => retained.Contains((string)row["key"])).Select(row => row.DeepClone()));
        foreach (var row in world.Where(row => (string)row["package"] == "sack-a"))
            row["originalPackage"] = "sack-a";
        payload["world"] = world;
        payload["pileGeneratorVersion"] = (int)typeof(SearchItem).Assembly.GetType("TrashHunter.SearchPile").GetField("GeneratorVersion").GetRawConstantValue();
        payload["pileStage"] = "fd020-test";
        payload["goodsCount"] = 6;
        payload["hasParcel"] = false;
        payload["survivalInitialized"] = true;
        payload["food"] = 50;
        payload["water"] = 50;
        payload["supplies"] = new JArray();
        void Add(string id, string brand, float x)
        {
            world.Add(new JObject
            {
                ["key"] = id, ["brandId"] = brand,
                ["position"] = new JObject { ["x"] = x, ["y"] = .5f, ["z"] = -2f },
                ["rotation"] = new JObject { ["x"] = 0f, ["y"] = 0f, ["z"] = 0f, ["w"] = 1f },
                ["package"] = ""
            });
        }
        Add("desk-lamp-a", "lampochkin", 1f);
        Add("retro-mobile-a", "nasvyasi", 2f);
        Add("supply-water", "", 3f);
        Add("supply-crackers", "", 4f);
        var json = payload.ToString(Formatting.None);
        using var hash = System.Security.Cryptography.SHA256.Create();
        envelope["payload"] = json;
        envelope["checksum"] = Convert.ToBase64String(hash.ComputeHash(System.Text.Encoding.UTF8.GetBytes(json)));
        File.WriteAllText(path, envelope.ToString(Formatting.None));
        return fixture;
    }

    public static Task<object> RunRoute() => CheckPileRoute.Run("route", fdUseSave: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", fdUseSave: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckGP140ItemTest
{
    public static object PrepareRoute() => CheckItemTest.PrepareRoute();
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", itemTest: true, powerLampOnly: true);
    public static void Restore() => CheckItemTest.Restore();
}

public static class CheckGP010Yard
{
    public static object PrepareRoute() => CheckPileRoute.Prepare("ContainerSearch");
    public static Task<object> RunRoute() => CheckPileRoute.Run("route");
    public static Task<object> RunResume() => CheckPileRoute.Run("resume");
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckGP010Workshop
{
    public static object PrepareRoute() => CheckPileRoute.Prepare("SecondYard");
    public static Task<object> RunRoute() => CheckPileRoute.Run("route");
    public static Task<object> RunResume() => CheckPileRoute.Run("resume");
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckGP010Training
{
    public static object PrepareRoute() => CheckPileRoute.Prepare(null);
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckGP060Intro
{
    public static object PrepareRoute() => CheckPileRoute.Prepare(null);
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckGP070Survival
{
    public static object PrepareRoute() => CheckPileRoute.Prepare(null);
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", survival: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", survival: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckGP070Yards
{
    public static object PrepareRoute() => CheckPileRoute.Prepare("GP070Departure");
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", survival: true, yardProbe: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckGP080Health
{
    public static object PrepareRoute() => CheckPileRoute.Prepare(null);
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", survival: true, health: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", survival: true, health: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckGP080HealthEnglish
{
    public static object PrepareRoute() => CheckPileRoute.Prepare("GP070Departure", "en");
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", healthEnglish: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckGP090Shop
{
    public static object PrepareRoute() => CheckPileRoute.Prepare(null);
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", survival: true, shop: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", survival: true, shop: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckFD080Evening
{
    public static object PrepareRoute() => CheckPileRoute.Prepare(null);
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", survival: true, fdDay: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", survival: true, fdDay: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckFD080Morning
{
    public static object PrepareRoute() => CheckPileRoute.Prepare(null);
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", survival: true, fdDay: true, fdMorning: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", survival: true, fdDay: true, fdMorning: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckFD090Travel
{
    public static object PrepareRoute() => CheckPileRoute.Prepare(null);
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", survival: true, fdTravel: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", survival: true, fdTravel: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckFD100Notice
{
    public static object PrepareRoute() => CheckPileRoute.Prepare(null);
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", fdDebtNotice: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", fdDebtNotice: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckFD100NoticeEnglish
{
    public static object PrepareRoute() => CheckPileRoute.Prepare(null, "en");
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", fdDebtNotice: true, debtEnglish: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckGP100Debt
{
    public static object PrepareRoute() => CheckPileRoute.Prepare(null);
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", debt: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", debt: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckGP100DebtCalls
{
    public static object PrepareRoute() => CheckPileRoute.Prepare(null);
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", debt: true, debtCalls: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", debt: true, debtCalls: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckGP100DebtEnglish
{
    public static object PrepareRoute() => CheckPileRoute.Prepare(null, "en");
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", debt: true, debtEnglish: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckGP120Appliances
{
    public static object PrepareRoute() => Prepare(false);
    internal static object Prepare(bool english, bool kiosk = false)
    {
        var fixture = CheckPileRoute.Prepare("GP070Departure", english ? "en" : "ru");
        var path = Path.Combine(Environment.GetEnvironmentVariable("TRASH_HUNTER_EDITOR_SAVE_DIR"), "slot.json");
        var envelope = JObject.Parse(File.ReadAllText(path));
        var payload = JObject.Parse((string)envelope["payload"]);
        JObject Item(string key, int expedition, string brand, bool repaired = false) => new JObject
        {
            ["key"] = key, ["expedition"] = expedition, ["brandId"] = brand, ["work"] = repaired ? 6 : 0
        };
        payload["home"] = new JArray(
            Item("electric-kettle-a", 2, "samsunduk"), Item("electric-kettle-a", 3, "samsunduk", true),
            Item("ceramic-mug-a", 3, ""), Item("desk-lamp-a", 3, "lampochkin"),
            Item("desk-fan-a", 3, "shurup"), Item("desk-fan-a", 4, "shurup", true),
            Item("alarm-clock-a", 3, "budil"), Item("alarm-clock-a", 4, "budil", true));
        payload["supplies"] = new JArray();
        payload["water"] = 0;
        payload["cash"] = 500;
        if (kiosk)
        {
            var items = (JArray)payload["home"];
            foreach (var index in new[] { 1, 2, 3 }) items[index]["installed"] = true;
            items.Add(Item("spray-paint-blue", 3, ""));
            payload["cash"] = 50;
        }
        if (english)
        {
            var items = (JArray)payload["home"];
            foreach (var index in new[] { 1, 2, 3, 5, 7 }) items[index]["installed"] = true;
            items[2]["use"] = 2;
            items[3]["use"] = 3;
            items[5]["use"] = 5;
            items[7]["use"] = 3;
            items.Add(Item("spray-paint-blue", 3, ""));
            payload["homePaint"] = new JArray(new JObject
            {
                ["point"] = new JObject { ["x"] = -3.22f, ["y"] = .945f, ["z"] = -1.04f },
                ["normal"] = new JObject { ["x"] = 0, ["y"] = 1, ["z"] = 0 },
                ["radius"] = .05f, ["color"] = 1
            });
        }
        var json = payload.ToString(Formatting.None);
        using var hash = System.Security.Cryptography.SHA256.Create();
        envelope["payload"] = json;
        envelope["checksum"] = Convert.ToBase64String(hash.ComputeHash(System.Text.Encoding.UTF8.GetBytes(json)));
        File.WriteAllText(path, envelope.ToString(Formatting.None));
        return fixture;
    }
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", appliances: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", appliances: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckGP120AppliancesEnglish
{
    public static object PrepareRoute() => CheckGP120Appliances.Prepare(true);
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", appliances: true, appliancesEnglish: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", appliances: true, appliancesEnglish: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckGP130Placement
{
    public static object PrepareRoute()
    {
        var fixture = CheckGP120Appliances.Prepare(false);
        var path = Path.Combine(Environment.GetEnvironmentVariable("TRASH_HUNTER_EDITOR_SAVE_DIR"), "slot.json");
        var envelope = JObject.Parse(File.ReadAllText(path));
        var payload = JObject.Parse((string)envelope["payload"]);
        payload["cash"] = 21000;
        payload["water"] = 40;
        payload["home"][3]["installed"] = true;
        payload["home"][3]["use"] = 3;
        payload["home"][2]["installed"] = true;
        payload["home"][2]["use"] = 2;
        ((JArray)payload["home"]).Add(new JObject { ["key"] = "cabinet-a", ["expedition"] = 3 });
        ((JArray)payload["home"]).Add(new JObject { ["key"] = "crate-a", ["expedition"] = 3 });
        var json = payload.ToString(Formatting.None);
        using var hash = System.Security.Cryptography.SHA256.Create();
        envelope["payload"] = json;
        envelope["checksum"] = Convert.ToBase64String(hash.ComputeHash(System.Text.Encoding.UTF8.GetBytes(json)));
        File.WriteAllText(path, envelope.ToString(Formatting.None));
        return fixture;
    }
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", placement: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", placement: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckLY160
{
    public static object PrepareRoute() => CheckFD120Home.Prepare("ru", televisions: true);
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", fdHome: true, homeTv: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", fdHome: true, homeTv: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckLY220
{
    public static object PrepareRoute() => Prepare("ru");
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", fdHome: true, workshopPaper: "shift-sheet");
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", fdHome: true, workshopPaper: "shift-sheet");
    public static void Restore() => CheckPileRoute.Restore();

    internal static object Prepare(string locale, int facts = 31)
    {
        var fixture = CheckPileRoute.Prepare("GP070Departure", locale);
        var path = Path.Combine(Environment.GetEnvironmentVariable("TRASH_HUNTER_EDITOR_SAVE_DIR"), "slot.json");
        var envelope = JObject.Parse(File.ReadAllText(path));
        var run = JObject.Parse((string)envelope["payload"]);
        run["story"] = facts;
        run["home"] = new JArray();
        run["supplies"] = new JArray();
        run["food"] = run["water"] = 100;
        run["cash"] = 3000;
        var json = run.ToString(Formatting.None);
        using var checksum = System.Security.Cryptography.SHA256.Create();
        envelope["payload"] = json;
        envelope["checksum"] = Convert.ToBase64String(checksum.ComputeHash(System.Text.Encoding.UTF8.GetBytes(json)));
        File.WriteAllText(path, envelope.ToString(Formatting.None));
        return fixture;
    }
}

public static class CheckLY230
{
    public static object PrepareRoute() => CheckLY220.Prepare("ru", 63);
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", fdHome: true, workshopPaper: "childhood-photo");
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", fdHome: true, workshopPaper: "childhood-photo");
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckLY230English
{
    public static object PrepareRoute() => CheckLY220.Prepare("en", 63);
    public static Task<object> RunRoute() => CheckLY230.RunRoute();
    public static Task<object> RunResume() => CheckLY230.RunResume();
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckLY220English
{
    public static object PrepareRoute() => CheckLY220.Prepare("en");
    public static Task<object> RunRoute() => CheckLY220.RunRoute();
    public static Task<object> RunResume() => CheckLY220.RunResume();
    public static void Restore() => CheckLY220.Restore();
}

public static class CheckLY210
{
    public static object PrepareRoute() => CheckFD120Home.Prepare("ru", televisions: true, recorders: true, window: true);
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", fdHome: true, homeTv: true, window: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", fdHome: true, homeTv: true, window: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckLY190
{
    public static object PrepareRoute() => CheckFD120Home.Prepare("ru", televisions: true, recorders: true, tapes: true, yardTape: true);
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", fdHome: true, homeTv: true, homeTape: true, yardTape: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", fdHome: true, homeTv: true, homeTape: true, yardTape: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckLY180
{
    public static object PrepareRoute() => CheckFD120Home.Prepare("ru", televisions: true, recorders: true, tapes: true);
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", fdHome: true, homeTv: true, homeTape: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", fdHome: true, homeTv: true, homeTape: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckLY180English
{
    public static object PrepareRoute() => CheckFD120Home.Prepare("en", televisions: true, recorders: true, tapes: true);
    public static Task<object> RunRoute() => CheckLY180.RunRoute();
    public static Task<object> RunResume() => CheckLY180.RunResume();
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckLY170
{
    public static object PrepareRoute() => CheckFD120Home.Prepare("ru", televisions: true, recorders: true);
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", fdHome: true, homeTv: true, videoPairs: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", fdHome: true, homeTv: true, videoPairs: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckLY170English
{
    public static object PrepareRoute() => CheckFD120Home.Prepare("en", televisions: true, recorders: true);
    public static Task<object> RunRoute() => CheckLY170.RunRoute();
    public static Task<object> RunResume() => CheckLY170.RunResume();
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckFD120Home
{
    public static object PrepareRoute() => Prepare("ru");
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", fdHome: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", fdHome: true);
    public static void Restore() => CheckPileRoute.Restore();

    internal static object Prepare(string locale, bool televisions = false, bool recorders = false, bool tapes = false, bool yardTape = false, bool window = false)
    {
        var fixture = CheckGP130Placement.PrepareRoute();
        Environment.SetEnvironmentVariable("TRASH_HUNTER_LOCALE", locale);
        var slot = Path.Combine(Environment.GetEnvironmentVariable("TRASH_HUNTER_EDITOR_SAVE_DIR"), "slot.json");
        var envelope = JObject.Parse(File.ReadAllText(slot));
        var run = JObject.Parse((string)envelope["payload"]);
        run["expedition"] = 4;
        run["debtNotice"] = 0;
        run["cash"] = 32000;
        run["hasBackpack"] = true;
        run["carrier"] = 1;
        run["hasAutoWasher"] = true;
        run["hasWorkbench"] = true;
        run["hasResidentialAccess"] = false;
        run["supplies"] = new JArray();
        run["home"].Last.AddAfterSelf(new JObject { ["key"] = "spray-paint-blue", ["expedition"] = 4 });
        if (televisions)
            run["home"] = new JArray(new[] { 2, 3 }.Select(day => new JObject
            {
                ["key"] = "vintage-crt-a", ["brandId"] = "nasvyasi", ["expedition"] = day
            }));
        if (recorders)
        {
            // Exact distance tie at the limit. The earlier, broken VCR comes last in stock.
            var stock = (JArray)run["home"];
            stock.Add(new JObject { ["key"] = "vcr-a", ["brandId"] = "jivisi", ["expedition"] = 4, ["work"] = 6 });
            stock.Add(new JObject { ["key"] = "vcr-a", ["brandId"] = "jivisi", ["expedition"] = 1 });
            if (tapes)
            {
                run["expedition"] = yardTape ? 5 : 6;
                if (yardTape) run["runId"] = new Guid(33, 0, 0, new byte[8]).ToString("N");
                stock.Add(new JObject { ["key"] = "vhs-tape-a", ["expedition"] = 5 });
                if (!yardTape) stock.Add(new JObject { ["key"] = "vhs-tape-a", ["expedition"] = 6 });
            }
            foreach (var (index, x) in new[] { (0, 0f), (2, 1.5f), (3, -1.5f) })
            {
                stock[index]["placed"] = stock[index]["installed"] = true;
                stock[index]["homePosition"] = new JObject { ["x"] = x, ["y"] = 0, ["z"] = -2.35f };
            }
        }
        if (window)
        {
            run["expedition"] = 5;
            run["hasSold"] = run["stoneIdolSeen"] = run["needsSleep"] = run["windowShadowPending"] = true;
            run["food"] = run["water"] = 200;
            var flags = BindingFlags.Static | BindingFlags.NonPublic;
            var seed = typeof(GameState).GetMethod("SeedForExpedition", flags);
            var roll = typeof(GameState).GetMethod("RollWindowShadow", flags);
            bool Hit(string id, int day) => (bool)roll.Invoke(null, new[] { seed.Invoke(null, new object[] { id, day }), true });
            run["runId"] = Enumerable.Range(1, 10000).Select(i => new Guid(i, 0, 0, new byte[8]).ToString("N"))
                .First(id => !Hit(id, 6) && Hit(id, 7));
        }
        var story = JObject.Parse(File.ReadAllText("Assets/TrashHunter/Resources/ChapterStory.json"));
        var lead = story["facts"].Single(fact => (string)fact["id"] == "workshop-lead");
        run["story"] = (long)run["story"] | (long)lead["saveBit"];
        var json = run.ToString(Formatting.None);
        using var checksum = System.Security.Cryptography.SHA256.Create();
        envelope["payload"] = json;
        envelope["checksum"] = Convert.ToBase64String(checksum.ComputeHash(System.Text.Encoding.UTF8.GetBytes(json)));
        File.WriteAllText(slot, envelope.ToString(Formatting.None));
        return fixture;
    }
}

public static class CheckFD120HomeEnglish
{
    public static object PrepareRoute() => CheckFD120Home.Prepare("en");
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", fdHome: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckFD130Kiosk
{
    public static object PrepareRoute() => CheckGP120Appliances.Prepare(false, kiosk: true);
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", fdKiosk: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", fdKiosk: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckFD120Start
{
    public static object PrepareRoute() => CheckPileRoute.Prepare(null);
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", fdHome: true, fdHomeStart: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckFD140Workbench
{
    public static object PrepareRoute() => CheckPileRoute.Prepare(null);
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", fdWorkbench: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", fdWorkbench: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckFD140WorkbenchEnglish
{
    public static object PrepareRoute() => CheckPileRoute.Prepare(null, "en");
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", fdWorkbench: true, english: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckFD150Water
{
    public static object PrepareRoute() => CheckPileRoute.Prepare(null);
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", fdWorkbench: true, fdWater: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", fdWorkbench: true, fdWater: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckGP110Home
{
    public static object PrepareRoute() => Prepare("ru");
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", homeRoom: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", homeRoom: true);
    public static void Restore() => CheckPileRoute.Restore();

    internal static object Prepare(string locale)
    {
        var fixture = CheckPileRoute.Prepare("GP070Departure", locale);
        var slot = Path.Combine(Environment.GetEnvironmentVariable("TRASH_HUNTER_EDITOR_SAVE_DIR"), "slot.json");
        var data = JObject.Parse(File.ReadAllText(slot));
        var payload = JObject.Parse((string)data["payload"]);
        payload.Remove("homeRoom");
        payload["hasAutoWasher"] = true;
        payload["home"] = new JArray(
            new JObject { ["key"] = "spray-paint-blue", ["expedition"] = 3 },
            new JObject { ["key"] = "lamp-intact", ["expedition"] = 3, ["brandId"] = "filipych" });
        payload["homePaint"] = new JArray(new JObject
        {
            ["point"] = new JObject { ["x"] = -3.9f, ["y"] = 1.5f, ["z"] = 2f },
            ["normal"] = new JObject { ["x"] = 1f, ["y"] = 0f, ["z"] = 0f },
            ["radius"] = .1f, ["color"] = 1
        });
        var json = payload.ToString(Formatting.None);
        using var hash = System.Security.Cryptography.SHA256.Create();
        data["payload"] = json;
        data["checksum"] = Convert.ToBase64String(hash.ComputeHash(System.Text.Encoding.UTF8.GetBytes(json)));
        File.WriteAllText(slot, data.ToString(Formatting.None));
        const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        var assembly = typeof(GameState).Assembly;
        var catalog = assembly.GetType("TrashHunter.LootCatalog", true).GetMethod("Load", all).Invoke(null, null);
        object Load(string name) => assembly.GetType("TrashHunter." + name, true).GetMethod("Load", all).Invoke(null, new object[] { catalog });
        using var validator = (GameState)Activator.CreateInstance(typeof(GameState), all, null,
            new object[] { catalog, Load("QuestCatalog"), Load("StoryCatalog") }, null);
        var snapshot = JsonUtility.FromJson(json, assembly.GetType("TrashHunter.RunSnapshot", true));
        if (!(bool)typeof(GameState).GetMethod("Validate", all).Invoke(validator, new[] { snapshot }))
            throw new InvalidDataException("GP-110 legacy home fixture was rejected.");
        return fixture;
    }
}

public static class CheckGP110HomeEnglish
{
    public static object PrepareRoute() => CheckGP110Home.Prepare("en");
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", homeRoom: true, homeRoomEnglish: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckGP110Paint
{
    public static object PrepareRoute() => CheckGP110Home.PrepareRoute();
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", homeRoom: true, homePaintOnly: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckGP090ShopEnglish
{
    public static object PrepareRoute() => CheckPileRoute.Prepare("GP070Departure", "en");
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", shopEnglish: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckGP020Workshop
{
    public static object PrepareRoute() => CheckPileRoute.Prepare("SecondYard");
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", physical: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", physical: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckFD010
{
    public static object PrepareRoute() => CheckPileRoute.Prepare("SecondYard");
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", fdInteraction: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", fdInteraction: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckGP020English
{
    public static object PrepareRoute() => CheckPileRoute.Prepare("SecondYard", "en");
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", english: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckGP030Residential
{
    public static object PrepareRoute() => CheckPileRoute.Prepare("ContainerSearch");
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", residential: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", residential: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckGP030Workshop
{
    public static object PrepareRoute() => CheckPileRoute.Prepare("SecondYard");
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", legacyWorkshop: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckGP040Move
{
    public static object PrepareRoute() => CheckPileRoute.Prepare("ContainerSearch");
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", eventKind: 1);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", eventKind: 1);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckGP040Workshop
{
    public static object PrepareRoute() => CheckPileRoute.Prepare("ContainerSearch");
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", eventKind: 2);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", eventKind: 2);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckGP040PickedOver
{
    public static object PrepareRoute() => CheckPileRoute.Prepare("ContainerSearch");
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", eventKind: 3);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", eventKind: 3);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckGP040Lead
{
    public static object PrepareRoute() => CheckPileRoute.Prepare("ContainerSearch");
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", eventKind: 1, leadOnly: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", eventKind: 1, leadOnly: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckITM410
{
    public static object PrepareRoute() => CheckPileRoute.Prepare("SecondYard");
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", shoeBox: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", shoeBox: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckITM420
{
    public static object PrepareRoute() => CheckPileRoute.Prepare("SecondYard");
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", fuseBox: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", fuseBox: true);
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckITM430
{
    public static object PrepareRoute() => CheckPileRoute.Prepare("SecondYard");
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", cameraPan: true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", cameraPan: true);
    public static void Restore() => CheckPileRoute.Restore();
}

internal static class CheckPileRoute
{
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.PileRoute.Environment";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static object Prepare(string scene, string locale = "ru")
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

        var folder = Path.GetFullPath($"Logs/ItemRoutes/GP010-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        if (scene != null)
            File.Copy(scene == "GP070Departure" ? "AgentScripts/Fixtures/gp070-departure.json" : $"AgentScripts/Fixtures/gp010-{scene}.json", Path.Combine(folder, "slot.json"));
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, locale);
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        return new { folder, scene };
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

    public static async Task<object> Run(string phase, bool training = false, bool physical = false, bool english = false,
        bool shoeBox = false, bool fuseBox = false, bool cameraPan = false, bool itemTest = false,
        bool fdHome = false, bool fdHomeStart = false, bool fdKiosk = false, bool fdWorkbench = false, bool fdWater = false, bool homeTv = false, bool videoPairs = false, bool homeTape = false, bool yardTape = false, bool window = false, string workshopPaper = null,
        bool residential = false, bool legacyWorkshop = false, int eventKind = 0, bool leadOnly = false, bool survival = false, bool yardProbe = false, bool health = false, bool healthEnglish = false, bool shop = false, bool shopEnglish = false, bool debt = false, bool debtEnglish = false, bool homeRoom = false, bool homeRoomEnglish = false, bool homePaintOnly = false, bool appliances = false, bool appliancesEnglish = false, bool placement = false, bool powerLampOnly = false, bool fdInteraction = false, bool fdUse = false, bool fdUseSave = false, bool fdInspection = false, bool fdDay = false, bool fdMorning = false, bool fdTravel = false, bool fdDebtNotice = false, bool debtCalls = false)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        if (!Application.isPlaying || folder == null || !folder.StartsWith(Path.GetFullPath("Logs/ItemRoutes/GP010-"), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Expected isolated GP010 run.");

        var slot = Path.Combine(folder, "slot.json");
        var checks = new List<string>();
        var settings = InputSystem.settings;
        var background = settings.backgroundBehavior;
        var input = settings.editorInputBehaviorInPlayMode;
        var oldKeyboard = Keyboard.current;
        var oldMouse = Mouse.current;
        var isolatedDevices = Array.Empty<InputDevice>();
        Keyboard keyboard = null;
        Mouse mouse = null;
        var started = 0;
        var comfortKeys = window ? new[] { "TrashHunter.HallucinationImage", "TrashHunter.HallucinationSound" }
            : new[] { "TrashHunter.Sway", "TrashHunter.ExhaustionDim" };
        var savedComfort = debt || window ? comfortKeys.Select(key => (PlayerPrefs.HasKey(key), PlayerPrefs.GetInt(key, 1))).ToArray() : null;

        try
        {
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            isolatedDevices = InputSystem.devices.Where(device => device.enabled && device is (Keyboard or Mouse)).ToArray();
            foreach (var device in isolatedDevices)
                InputSystem.DisableDevice(device);
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            keyboard.MakeCurrent();
            mouse.MakeCurrent();
            started = Time.frameCount;
            Check(isolatedDevices.All(device => !device.enabled) && keyboard.enabled && mouse.enabled,
                $"Virtual input is enabled and {isolatedDevices.Length} existing keyboard/mouse devices are muted in Input System.");

            if (fdWorkbench)
            {
                var shelter = await WaitSettlement("Home");
                var game = (GameState)Field(shelter, "state");
                var benchStand = new Vector3(.3f, 0, 2.7f);
                var doorStand = new Vector3(2.4f, 0, 3f);
                var kioskStand = new Vector3(2.55f, 0, 6.46f);
                var sinkStand = new Vector3(-1.53f, 0, 2.85f);
                var noticeName = "Workbench notice";
                string Mode() => Field(shelter, "mode").ToString();
                SearchPlayer Hero() => (SearchPlayer)Field(shelter, "player");
                bool Owned() => (bool?)Read(slot)["hasWorkbench"] == true;
                int Water() => (int?)Read(slot)["homeWater"] ?? 0;
                bool HoseDocked()
                {
                    var nozzle = GameObject.Find("Hose nozzle").transform;
                    var dock = GameObject.Find("Hose dock pose").transform;
                    return Vector3.Distance(nozzle.position, dock.position) < .001f;
                }
                HomeItem BenchStock(string key, string brand = "", int dirt = 0) => JsonUtility.FromJson<HomeItem>(
                    new JObject { ["expedition"] = 1, ["key"] = key, ["brandId"] = brand, ["dirt"] = dirt }.ToString(Formatting.None));

                async Task Use(string target, Vector3 from, string expected)
                {
                    await FocusHome(Hero(), target, from);
                    await Tap(Key.E);
                    Check(Mode() == expected, $"E at {target} opens {expected}, got {Mode()}.");
                }

                async Task Depart(bool trader)
                {
                    await Use("Door", doorStand, "Routes");
                    if (trader)
                    {
                        var count = ((System.Collections.IList)Field(shelter, "routes")).Count;
                        for (int i = 1; i < count; i++) await Tap(Key.DownArrow);
                    }
                    await Tap(Key.Enter);
                    Check(Mode() == "Departure", "The physical door opens the confirmation.");
                    await Tap(Key.Enter);
                }

                async Task SelectCabinetStock(int index)
                {
                    await Use("Storage Cabinet", new Vector3(-2.95f, 0, 2.25f), "HomeStock");
                    while ((int)Field(shelter, "selection") < index) await Tap(Key.DownArrow);
                    while ((int)Field(shelter, "selection") > index) await Tap(Key.UpArrow);
                }

                async Task OpenWorkbenchItem(int index)
                {
                    await SelectCabinetStock(index);
                    await Tap(Key.Escape);
                    await Use("Bench", benchStand, "Workstation");
                    await Tap(Key.DownArrow);
                    await Tap(Key.Enter);
                    Check(Mode() == "Bench", $"The workbench displays {game.Home[index].key} selected in the cabinet.");
                }

                void CheckInstalled()
                {
                    Check(Owned() && GameObject.Find(noticeName) == null && GameObject.Find("HomeWorkbench") != null &&
                        GameObject.Find("Workbench Light") != null && !GameObject.Find("Bench").GetComponent<Collider>().isTrigger,
                        "The announcement is gone and the model, collider and workbench lamp are enabled.");
                }

                if (phase == "resume")
                {
                    Check(Mode() == "Continue", "Cold start offers slot continuation.");
                    await Tap(Key.Enter);
                    CheckInstalled();
                    Check(game.Balance == 0 && (bool)Read(slot)["hasSold"] && game.Home.Any(item => item.key == "radio-b"),
                        "Cold continuation restores the debit, the first sale and the stocked test radio.");
                    if (fdWater)
                    {
                        Check(Water() == 2 && HoseDocked(), "Cold continuation restores open water with the hose in its dock.");
                        await FocusHome(Hero(), "Water tap", sinkStand);
                        Check(VisibleText("Перекрыть воду") &&
                            Quaternion.Angle(GameObject.Find("Valve pivot").transform.localRotation, Quaternion.Euler(0, 90, 0)) < 1f,
                            "The resumed tap prompt and the open valve match the saved state.");
                        await Tap(Key.E);
                        Check(Water() == 1 && VisibleText("Открыть воду"), "The restored valve can be shut off.");
                    }
                    await Use("Bench", benchStand, "Workstation");
                    await Tap(Key.Enter);
                    Check(Mode() == "Toolbox", "Cold continuation restores toolbox access.");
                    return Report();
                }

                Check(game.Expedition == 0 && game.Balance == 0 && !Owned(), "New slot begins before the first trip without money or a bench.");
                if (fdWater)
                {
                    Check(Water() == 0 && HoseDocked(), "A new run starts with a loose fitting and the hose docked.");
                    await FocusHome(Hero(), "Hose dock", sinkStand);
                    Check(VisibleText("Сначала подтяните соединение крана"), "The hose points the player to the broken fitting.");
                    await Tap(Key.E);
                    Check(HoseDocked(), "The hose stays docked while the fitting is loose.");
                    await FocusHome(Hero(), "Water tap");
                    Check(VisibleText("Соединение крана ослабло"), "The tap shows the fault and the repair action.");
                    using (new FileStream(Path.Combine(folder, "slot.pending"), FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                        await Tap(Key.E);
                    Check(Water() == 0 && VisibleText("Соединение крана ослабло"),
                        "A failed write leaves the fitting loose and the repair available.");
                    await Tap(Key.E);
                    Check(Water() == 1 && VisibleText("Соединение подтянуто") && game.Balance == 0 && !Owned(),
                        "E repairs the fitting with no funds or workbench and leaves the valve closed.");
                    await Tap(Key.E);
                    Check(Water() == 2 && VisibleText("Перекрыть воду"), "E opens the repaired valve.");
                    await Tap(Key.E);
                    Check(Water() == 1 && VisibleText("Открыть воду"), "E shuts off the water again.");
                    await Tap(Key.E);
                    await FocusHome(Hero(), "Hose dock");
                    Check(VisibleText("Взять шланг"), "The repaired hose is available at the dock.");
                    await Tap(Key.E);
                    var nozzle = GameObject.Find("Hose nozzle").transform;
                    var hand = Hero().ViewCamera.transform.InverseTransformPoint(nozzle.position);
                    Check(!HoseDocked() && Vector3.Distance(hand, new Vector3(.23f, -.19f, .52f)) < .01f &&
                        VisibleText("Вернуть шланг"), "E takes the nozzle into view and the dock offers to take it back.");
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, "fd150-held.png"));
                    await Frames();
                    await Tap(Key.E);
                    Check(HoseDocked(), "E returns the nozzle to the dock.");
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, "fd150-dock.png"));
                    await Frames();
                    await Tap(Key.E);
                    await FocusHome(Hero(), "Workbench notice paper", benchStand);
                    await Tap(Key.E);
                    Check(HoseDocked() && Mode() == "WorkbenchOffer", "Leaving the wash area returns the hose and the workbench notice works normally.");
                    await Tap(Key.Escape);
                }
                var footprint = GameObject.Find("Bench").GetComponent<BoxCollider>();
                Check(GameObject.Find("HomeWorkbench") == null && footprint.isTrigger &&
                    GameObject.Find("Workbench Light") == null, "The bay has no model, solid collider or bench light.");
                await FocusHome(Hero(), "Workbench notice paper", benchStand);
                var notice = GameObject.Find(noticeName).GetComponent<TextMesh>();
                var name = english ? "Workbench" : "Верстак";
                var prompt = english ? "Read workbench notice" : "Объявление о верстаке";
                Check(notice.text == $"{name}\n300 ₽" && VisibleText(prompt),
                    "The world notice and its prompt show the workbench and the approved price.");
                var paper = notice.transform.GetChild(0).GetComponent<Renderer>();
                var lettering = notice.GetComponent<Renderer>();
                Check(lettering.bounds.size.x <= paper.bounds.size.x && lettering.bounds.size.y <= paper.bounds.size.y,
                    "The localized lettering fits inside the paper.");
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "fd140-before.png"));
                await Frames();
                await Tap(Key.E);
                var original = File.ReadAllText(slot);
                var insufficient = english ? "Not enough cash" : "Не хватает денег";
                Check(Mode() == "WorkbenchOffer" && VisibleText("300 ₽") && VisibleText(insufficient),
                    "The offer shows the price and the insufficient funds message.");
                await Tap(Key.Enter);
                Check(File.ReadAllText(slot) == original && !Owned(), "Confirming with no funds changes neither cash nor ownership.");
                await Tap(Key.Escape);
                Check(Mode() == "HomeWalk", "Escape returns to the bay.");
                if (english) return Report();

                var start = Field(game, "current");
                var seeded = start.GetType().GetMethod("Copy", Members).Invoke(start, null);
                start.GetType().GetField("runId").SetValue(seeded,
                    new Guid(unchecked((int)0xf5ea5578), 0, 0, new byte[8]).ToString("N"));
                Check((bool)game.GetType().GetMethod("Publish", Members).Invoke(game, new[] { seeded }),
                    "A reproducible starter layout is selected through the ordinary generator seed.");
                await Depart(trader: false);
                var yard = await SearchReady();
                var explorer = (SearchPlayer)Field(yard, "player");
                var reach = (float)Field(yard, "itemReach");
                Check(yard.gameObject.scene.name == "StarterYard" && game.Expedition == 1, "Fresh run reaches the small dumpster.");
                var outside = (Transform)Field(yard, "outside");
                explorer.Place(outside);
                await Frames();
                await FocusCollider(explorer, (Collider)Field(yard, "starterBag"), reach);
                await Tap(Key.E);
                Check(game.HasBag, "The starter bag can be equipped.");
                explorer.Place(outside);
                await Frames();
                await Tap(Key.E);
                var finds = (SearchItem[])Field(yard, "items");
                var meal = finds.Single(item => item.gameObject.activeSelf && item.Id is "supply-crackers" or "supply-can");
                foreach (var portion in new[] { meal, finds.Single(item => item.Id == "supply-water") })
                {
                    await FocusCollider(explorer, portion.GetComponent<Collider>(), reach);
                    await Tap(Key.U);
                }
                var replenished = Read(slot);
                Check((int)replenished["food"] > 0 && (int)replenished["water"] > 0,
                    "Starter food and water make the first trader visit possible.");
                var radio = finds.Single(item => item.Id == "radio-b");
                await FocusCollider(explorer, radio.GetComponent<Collider>(), reach);
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
                await Frames();
                Check(game.HeldItemId == radio.Id, "The radio can be picked up.");
                await Tap(Key.Q);
                Check(VisibleText("Ручки настройки нет"), "The missing radio dial is visible during handheld inspection without a workbench.");
                await Tap(Key.Tab);
                InputSystem.QueueStateEvent(mouse, new MouseState());
                await Frames();
                var grid = (RectTransform)Object.FindAnyObjectByType<SearchHud>().Bag.transform.Find("BagPanel/BagGrid");
                Canvas.ForceUpdateCanvases();
                var pointer = RectTransformUtility.WorldToScreenPoint(null,
                    grid.TransformPoint(new Vector3(BagView.CellSize * .5f, -BagView.CellSize * .5f)));
                await Click(1, pointer);
                Check(game.Bag.TryGetPlacement(radio.Id, out _), "The radio is packed through the bag UI.");
                await Tap(Key.Tab);
                explorer.Place((Transform)Field(yard, "exit"));
                await Frames();
                await Tap(Key.E);
                await Tap(Key.Enter);
                shelter = await WaitSettlement("Home");
                Check(game.Home.Any(item => item.key == radio.Id) && !Owned(), "The unworked radio comes home before purchase.");

                await Depart(trader: true);
                var trader = await WaitSettlement("Trader");
                await UseTrader("Counter Top");
                await Tap(Key.Enter);
                var offer = (SaleOffer)Field(trader, "offer");
                Check(offer.Item.key == "radio-b" && offer.Price > 0, "The trader quotes a positive price for the unworked radio.");
                await Tap(Key.Enter);
                Check(game.Balance == offer.Price && (bool)Read(slot)["hasSold"] && !Owned(),
                    $"First sale pays {offer.Price} rubles before the workbench purchase.");
                Check(Water() == (fdWater ? 2 : 0), "The first sale leaves the water supply state unchanged.");
                await UseTrader("Door");
                shelter = await WaitSettlement("Home");
                footprint = GameObject.Find("Bench").GetComponent<BoxCollider>();

                var counter = GameObject.Find("Grocery kiosk").transform.Find("Kiosk counter").name;
                await Use(counter, kioskStand, "Shop");
                for (int i = 0; i < 2; i++) await Tap(Key.DownArrow);
                var portions = Read(slot)["supplies"].Count();
                await Tap(Key.Enter);
                Check(game.Balance == offer.Price - 80 && Read(slot)["supplies"].Count() == portions + 1 && !Owned(),
                    "A bottle of water is purchased with sale proceeds while the workbench remains locked.");
                await Tap(Key.Escape);

                // Use a controlled balance and stock to check the exact price threshold after the live sale.
                var current = Field(game, "current");
                var threshold = current.GetType().GetMethod("Copy", Members).Invoke(current, null);
                current.GetType().GetField("cash").SetValue(threshold, 300);
                var stock = new[]
                {
                    offer.Item,
                    BenchStock("dial-a"),
                    BenchStock("lamp-power-open", "filipych"),
                    BenchStock("radio-a", "radioolly"),
                    BenchStock("crate-a")
                };
                if (fdWater) stock = stock.Append(BenchStock("wrench-a", "shurup", dirt: 1)).ToArray();
                current.GetType().GetField("home").SetValue(threshold, stock);
                Check((bool)game.GetType().GetMethod("Publish", Members).Invoke(game, new[] { threshold }),
                    $"The isolated fixture sets exactly 300 rubles and workbench stock after the observed sale and supply purchase. {game.Error}");
                await SelectCabinetStock(4);
                await Tap(Key.I);
                Check(Mode() == "HomePlace", "The crate can be carried for placement without a bench.");
                var stand = new GameObject("FD-140 placement stand");
                stand.transform.position = new Vector3(.3f, 0, 2.1f);
                Hero().Place(stand.transform);
                Object.Destroy(stand);
                await Frames();
                var layout = Object.FindAnyObjectByType<HomePlacement>();
                await AimAt(Hero(), new Vector3(.3f, .01f, 3.8f));
                Check(!(bool)Field(layout, "canPlace") && ((HomeAppliance)Field(layout, "preview")).gameObject.activeSelf,
                    "The placement indicator rejects the reserved bench footprint even while it has no solid collider.");
                await AimAt(Hero(), new Vector3(.3f, .01f, 2.8f));
                Check((bool)Field(layout, "canPlace"), "The floor in front of the reserved footprint still accepts placement.");
                await Tap(Key.Escape);
                await Tap(Key.Escape);
                await FocusHome(Hero(), "Workbench notice paper", new Vector3(.3f, 0, 3.65f));
                var playerBounds = Hero().GetComponent<CharacterController>();
                Check(footprint.bounds.Intersects(playerBounds.bounds), "The player can stand inside the empty bench footprint.");
                await Tap(Key.E);
                var revision = (long)Read(slot)["revision"];
                await Tap(Key.Enter);
                CheckInstalled();
                var purchased = Read(slot);
                Check(Mode() == "HomeWalk" && game.Balance == 0 && (long)purchased["revision"] == revision + 1,
                    "A single purchase at the threshold records ownership and the 300 ruble debit together.");
                Check(!footprint.bounds.Intersects(playerBounds.bounds) &&
                    Mathf.Abs((float)purchased["player"]["position"]["z"] - Hero().transform.position.z) < .02f,
                    "Installing around the player steps them clear and saves the safe position.");
                await FocusHome(Hero(), "Bench", benchStand);
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "fd140-after.png"));
                await Frames();
                await Use("Bench", benchStand, "Workstation");
                await Tap(Key.Enter);
                var parts = (List<HomeItem>)Field(shelter, "partCandidates");
                Check(Mode() == "Toolbox" && parts.Any(part => part.key == "dial-a"),
                    "The purchased workbench opens the toolbox and lists the recorded dial.");
                await Tap(Key.Escape);
                await OpenWorkbenchItem(0);
                await Tap(Key.Q);
                Check(Mode() == "BenchInspect", "The purchased workbench opens stand inspection.");
                await Tap(Key.Escape);
                await Tap(Key.R);
                Check(Mode() == "BenchParts" && parts.Any(part => part.key == "dial-a"),
                    "The broken radio can start a repair with its compatible replacement part.");
                await Tap(Key.Escape);
                await Tap(Key.Escape);
                await OpenWorkbenchItem(2);
                await Tap(Key.D);
                Check(Mode() == "BenchDiagnosis", "The purchased workbench opens lamp diagnostics.");
                await Tap(Key.Escape);
                await Tap(Key.Escape);
                await OpenWorkbenchItem(3);
                await Tap(Key.E);
                Check(Mode() == "BenchExtract", "The purchased workbench opens disassembly of a donor radio.");
                await Tap(Key.Escape);
                await Tap(Key.Escape);
                Check(Mode() == "HomeWalk" && game.Balance == 0, "Reusing the bench does not charge again.");
                if (fdWater)
                {
                    int WrenchDirt() => (int)Read(slot)["home"].Single(item => (string)item["key"] == "wrench-a")["dirt"];
                    await Use("Water tap", sinkStand, "HomeWalk");
                    await OpenWorkbenchItem(5);
                    Check(Water() == 1 && VisibleText("Мойка через шкаф с находками"),
                        "The bench directs the dirty wrench to the sink.");
                    await Tap(Key.W);
                    Check(WrenchDirt() == 1, "Washing with the valve closed leaves dirt intact.");
                    await Tap(Key.Escape);
                    await Use("Water tap", sinkStand, "HomeWalk");
                    await OpenWorkbenchItem(5);
                    await Tap(Key.W);
                    Check(Water() == 2 && WrenchDirt() == 1, "Opening the valve does not restore the bench shortcut.");
                    await Tap(Key.Escape);
                }
                return Report();
            }

            if (fdKiosk)
            {
                var shelter = await WaitSettlement("Home");
                var game = (GameState)Field(shelter, "state");
                var hero = (SearchPlayer)Field(shelter, "player");
                var door = GameObject.Find("Cupboard Hinge").transform;
                var drawer = GameObject.Find("Drawer Slide").transform;
                var doorFixture = door.GetComponent<HomeFixture>();
                var drawerFixture = drawer.GetComponent<HomeFixture>();
                var closedRotation = (Quaternion)Field(doorFixture, "closedRotation");
                var closedDrawer = (Vector3)Field(drawerFixture, "closedPosition");
                var openingAngle = Mathf.Abs((float)Field(doorFixture, "swing"));
                var travel = ((Vector3)Field(drawerFixture, "travel")).magnitude;
                var threshold = new Vector3(2.55f, 0, 4.25f);
                var forecourt = new Vector3(2.55f, 0, 6.46f);
                var cupboard = new Vector3(-1.72f, 0, -1.03f);
                var stations = Object.FindObjectsByType<HomeAppliance>().ToDictionary(station => (string)Field(station, "key"));
                string Mode() => Field(shelter, "mode").ToString();
                JObject Saved() => Read(slot);
                int Flags() => (int)Saved()["homeRoom"];
                int Portions() => Saved()["supplies"].Count();
                int UseState(string key) => (int?)Saved()["home"].Single(item => (string)item["key"] == key && (bool?)item["installed"] == true)["use"] ?? 0;
                float Swing() => Quaternion.Angle(closedRotation, door.localRotation);
                float DrawerTravel() => Vector3.Distance(drawer.localPosition, closedDrawer);

                async Task WalkTo(Vector3 point)
                {
                    for (int attempt = 0; attempt < 110; attempt++)
                    {
                        var remaining = Vector3.ProjectOnPlane(point - hero.transform.position, Vector3.up);
                        if (remaining.magnitude < .20f) break;
                        await AimAt(hero, hero.ViewCamera.transform.position + remaining);
                        await MoveKeys(Key.W, remaining.magnitude < .5f ? 3 : 8);
                    }
                    Check(Vector3.Distance(hero.transform.position, point) < .24f,
                        $"Walk reached {point:F2}, player={hero.transform.position:F2}, camera={hero.ViewCamera.transform.position:F2}, W={keyboard.wKey.isPressed}.");
                }

                async Task Use(string target, Vector3? from = null)
                {
                    await FocusHome(hero, target, from);
                    await Tap(Key.E);
                }

                async Task UseAppliance(string key)
                {
                    var model = (GameObject)Field(stations[key], "model");
                    await FocusCollider(hero, model.GetComponent<Collider>());
                    await Tap(Key.E);
                }

                if (phase == "resume")
                {
                    Check(Flags() == 12 && Mathf.Abs(Swing() - openingAngle) < .02f && Mathf.Abs(DrawerTravel() - travel) < .001f,
                        $"Cold load restores open furniture immediately: swing={Swing():F1}, drawer={drawer.localPosition:F3}.");
                    var paint = Object.FindObjectsByType<MeshFilter>().Where(mesh => mesh.name == "Spray paint").ToArray();
                    Check(paint.Any(mesh => mesh.transform.IsChildOf(door)) && paint.Any(mesh => mesh.transform.IsChildOf(drawer)),
                        "Cold load restores paint on both moving parts in their open poses.");
                    Check(game.Balance == 0 && (int)Saved()["water"] == 50 && Portions() == 0 && UseState("desk-lamp-a") == 3,
                        "Purchase, tea consumption and lamp state survive cold load.");
                    return Report();
                }
                await Tap(Key.Enter);
                Check(Mode() == "HomeWalk", "Continue enters the physical Home.");

                await WalkTo(threshold);
                await WalkTo(forecourt);
                await FocusHome(hero, "Kiosk counter");
                Check(VisibleText("Купить продукты"), "Looking at the kiosk shows the E purchase prompt.");
                var before = File.ReadAllText(slot);
                var shopPose = hero.transform.position;
                await Tap(Key.E);
                Check(Mode() == "Shop" && VisibleText("Сухари") && VisibleText("Консервы") &&
                    VisibleText("Бутылка воды") && VisibleText("Заварка"), "Kiosk offers all four existing products.");
                var panel = Object.FindAnyObjectByType<SearchHud>().Expedition;
                Canvas.ForceUpdateCanvases();
                foreach (var name in new[] { "heading", "body", "actions", "feedback" })
                {
                    var text = (UnityEngine.UI.Text)Field(panel, name);
                    Check(text.preferredHeight <= text.rectTransform.rect.height + 1, "Shop text fits: " + name);
                }
                await Tap(Key.Escape);
                Check(Mode() == "HomeWalk" && Vector3.Distance(hero.transform.position, shopPose) < .05f &&
                    File.ReadAllText(slot) == before, "Leaving the shop returns to the counter without spending or saving.");
                await Tap(Key.E);
                await Tap(Key.DownArrow);
                await Tap(Key.DownArrow);
                using (new FileStream(Path.Combine(folder, "slot.pending"), FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                    await Tap(Key.Enter);
                Check(File.ReadAllText(slot) == before && game.Balance == 50 && Portions() == 0,
                    "Failed save leaves cash and stock intact.");
                await Tap(Key.Enter);
                Check(game.Balance == 10 && Portions() == 1 && (string)Saved()["supplies"][0]["id"] == "supply-water",
                    "Water costs 40 and adds one bottle.");
                before = File.ReadAllText(slot);
                await Tap(Key.UpArrow);
                await Tap(Key.Enter);
                Check(File.ReadAllText(slot) == before && VisibleText("Недостаточно денег"), "Insufficient funds leaves the save intact.");
                await Tap(Key.DownArrow);
                await Tap(Key.DownArrow);
                await Tap(Key.Enter);
                Check(game.Balance == 0 && Portions() == 2 && Saved()["supplies"].Any(item => (string)item["id"] == "supply-tea"),
                    "Tea costs 10 and fills the second stock space.");
                before = File.ReadAllText(slot);
                await Tap(Key.Enter);
                Check(File.ReadAllText(slot) == before && VisibleText("Запас полон"), "Full stock refuses a purchase without a write.");
                await Tap(Key.Escape);

                await WalkTo(threshold);
                await WalkTo(new Vector3(2.55f, 0, 2.6f));
                await WalkTo(new Vector3(0, 0, .05f));
                await WalkTo(new Vector3(-1.72f, 0, .05f));
                await Use("Supply Crate");
                Check(Mode() == "Supplies" && VisibleText("Заварка"), "The crate opens home supplies.");
                await Tap(Key.P);
                Check(Mode() == "Supplies", "The crate cannot open the kiosk menu.");
                await Tap(Key.Escape);
                await UseAppliance("electric-kettle-a");
                Check(UseState("electric-kettle-a") == 1 && Portions() == 1, "Kettle fills from purchased water.");
                await UseAppliance("electric-kettle-a");
                Check(UseState("electric-kettle-a") == 2 && Portions() == 0, "Kettle brews using purchased tea.");
                await UseAppliance("ceramic-mug-a");
                Check(UseState("ceramic-mug-a") == 2, "Mug receives the tea.");
                await UseAppliance("ceramic-mug-a");
                Check((int)Saved()["water"] == 50 && UseState("ceramic-mug-a") == 0, "Drinking restores 50 water once.");
                await WalkTo(new Vector3(0, 0, .05f));
                await WalkTo(new Vector3(2.05f, 0, -2f));
                await UseAppliance("desk-lamp-a");
                Check(UseState("desk-lamp-a") == 3, "The lamp remains usable from the room.");

                await Use("Storage Cabinet", new Vector3(-2.95f, 0, 2.25f));
                var spray = Array.FindIndex(game.Home.ToArray(), item => item.key == "spray-paint-blue");
                while ((int)Field(shelter, "selection") < spray) await Tap(Key.DownArrow);
                await Tap(Key.R);
                Check(Mode() == "Paint", "Spray paint is equipped from storage.");
                await FocusHome(hero, "Cupboard Door", cupboard);
                await Click(1);
                await FocusHome(hero, "Drawer Front");
                await Click(1);
                await Tap(Key.R);
                await Tap(Key.Escape);
                Check(Saved()["homePaint"].Any(mark => (int?)mark["fixture"] == 3) &&
                    Saved()["homePaint"].Any(mark => (int?)mark["fixture"] == 4), "Paint uses both moving parts' local coordinates.");

                await FocusHome(hero, "Cupboard Door", cupboard);
                await Tap(Key.E);
                Check(Flags() == 4 && Swing() > 0f && Swing() < openingAngle, $"Door has an intermediate angle: {Swing():F2}.");
                await AimAt(hero, GameObject.Find("Cupboard Door").GetComponent<Collider>().bounds.center);
                await Tap(Key.E);
                Check(Flags() == 0, "Repeated E reverses the moving door.");
                await Wait.Until(() => Swing() < .01f, because: "door reaches closed endpoint");
                await Use("Cupboard Door");
                await Wait.Until(() => Mathf.Abs(Swing() - openingAngle) < .02f, because: "door reaches open endpoint");
                Check(Flags() == 4, "Door ends at its authored hinge angle.");

                await Use("Drawer Front");
                Check(Flags() == 12 && DrawerTravel() > 0f && DrawerTravel() < travel,
                    $"Drawer has an intermediate travel: {DrawerTravel():F3}.");
                await Tap(Key.E);
                Check(Flags() == 4, "Repeated E reverses the moving drawer.");
                await Wait.Until(() => DrawerTravel() < .001f, because: "drawer reaches closed endpoint");
                await Use("Drawer Front");
                await Wait.Until(() => Mathf.Abs(DrawerTravel() - travel) < .001f, because: "drawer reaches open endpoint");
                Check(Flags() == 12 && Object.FindObjectsByType<MeshFilter>().Any(mesh => mesh.name == "Spray paint" && mesh.transform.IsChildOf(door)) &&
                    Object.FindObjectsByType<MeshFilter>().Any(mesh => mesh.name == "Spray paint" && mesh.transform.IsChildOf(drawer)),
                    "Both painted parts remain attached through their complete motion.");
                await WalkTo(new Vector3(0, 0, -.4f));
                await WalkTo(new Vector3(2.55f, 0, 2.6f));
                await WalkTo(threshold);
                await WalkTo(new Vector3(2.55f, 0, 5.85f));
                await AimAt(hero, new Vector3(2.55f, 1.55f, 8.15f));
                await Tap(Key.E);
                Check(Mode() == "Shop", "Aiming at the vendor opens the same shop.");
                await Tap(Key.Escape);
                Check(Mode() == "HomeWalk", "Leaving the vendor restores walking.");
                return Report();
            }

            if (fdHome)
            {
                var shelter = await WaitSettlement("Home");
                var game = (GameState)Field(shelter, "state");
                SearchPlayer Hero() => (SearchPlayer)Field(shelter, "player");
                string Mode() => Field(shelter, "mode").ToString();
                bool DepartingFor(string location, string yard = null)
                {
                    if (Mode() != "Departure") return false;
                    var route = Field(shelter, "departure");
                    return Field(route, "Location").ToString() == location &&
                        (yard == null || Field(route, "Yard").ToString() == yard);
                }
                var englishHome = Environment.GetEnvironmentVariable(Locale) == "en";
                string Copy(string russian, string englishText) => englishHome ? englishText : russian;
                bool LetterVisible() => GameObject.Find("Bank Letter") != null;
                bool DebtShown() => VisibleText(Copy("Письмо из банка", "Letter from the bank"));
                bool Walking() => Mode() == "HomeWalk" && Cursor.lockState == CursorLockMode.Locked &&
                    !Object.FindAnyObjectByType<SearchHud>().Expedition.gameObject.activeSelf;

                async Task StepTo(Vector3 point)
                {
                    for (int attempt = 0; attempt < 110; attempt++)
                    {
                        var remaining = Vector3.ProjectOnPlane(point - Hero().transform.position, Vector3.up);
                        if (remaining.magnitude < .36f) break;
                        await AimAt(Hero(), Hero().ViewCamera.transform.position + remaining);
                        await MoveKeys(Key.W, 8);
                    }
                    Check(Vector3.ProjectOnPlane(point - Hero().transform.position, Vector3.up).magnitude < .40f,
                        $"W reaches {point:F2}, player={Hero().transform.position:F2}");
                }

                Task Focus(string name, Vector3? from = null) => FocusHome(Hero(), name, from);

                async Task Use(string name, Vector3 from, string expected)
                {
                    await Focus(name, from);
                    await Tap(Key.E);
                    Check(Mode() == expected, $"{name}: E opens {expected}, got {Mode()}.");
                }

                async Task RouteIndex(int index)
                {
                    while ((int)Field(shelter, "menuSelection") < index) await Tap(Key.DownArrow);
                    while ((int)Field(shelter, "menuSelection") > index) await Tap(Key.UpArrow);
                }

                async Task StockIndex(string key)
                {
                    var index = Array.FindIndex(game.Home.ToArray(), item => item.key == key);
                    Check(index >= 0, "Stored " + key);
                    while ((int)Field(shelter, "selection") < index) await Tap(Key.DownArrow);
                    while ((int)Field(shelter, "selection") > index) await Tap(Key.UpArrow);
                }

                void FitPanel()
                {
                    Canvas.ForceUpdateCanvases();
                    var view = Object.FindAnyObjectByType<SearchHud>().Expedition;
                    foreach (var name in new[] { "heading", "body", "actions", "feedback" })
                    {
                        var text = (UnityEngine.UI.Text)Field(view, name);
                        Check(text.preferredHeight <= text.rectTransform.rect.height + 1,
                            $"Text fits {Mode()}.{name}: {text.preferredHeight:F1}/{text.rectTransform.rect.height:F1}");
                    }
                }

                var entry = Hero().transform.position;
                var doorStand = new Vector3(2.4f, 0, 3f);
                var stockStand = new Vector3(-2.95f, 0, 2.25f);
                var deskStand = new Vector3(2f, 0, -2f);
                var benchStand = new Vector3(.3f, 0, 2.1f);
                var bedStand = new Vector3(-1.9f, 0, -3.35f);

                if (!fdHomeStart)
                {
                    Check(Mode() == "Continue", "Cold start offers slot continuation.");
                    if (window) foreach (var key in comfortKeys) PlayerPrefs.SetInt(key, 1);
                    if (window && phase == "route")
                    {
                        Check(Read(slot).Value<bool>("windowShadowPending"), "Continue waits with the event pending.");
                        using (new FileStream(Path.Combine(folder, "slot.pending"), FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                            await Tap(Key.Enter);
                        Check(game.Error != null && Read(slot).Value<bool>("windowShadowPending") &&
                            Field(shelter, "windowShadow") == null, "Failed consumption cannot show the shadow.");
                    }
                    else await Tap(Key.Enter);
                }
                Check(Walking(), $"Home opens with the first-person camera and locked cursor. Mode={Mode()}, " +
                    $"lock={Cursor.lockState}, keyboard={Keyboard.current?.deviceId}, " +
                    $"mouse={Mouse.current?.deviceId}, gameFocus={Application.isFocused}, " +
                    $"camera={Hero().ViewCamera.transform.position:F2}.");
                if (workshopPaper != null)
                {
                    var id = workshopPaper;
                    var photo = id == "childhood-photo";
                    var unread = photo ? 63 : 31;
                    var studied = photo ? 127 : 63;
                    var next = photo ? "batch-recorder" : "childhood-photo";
                    var plantText = Copy("Мой почерк!", "My handwriting!");
                    var friendText = Copy("лучшим другом детства", "best friend");
                    var detail = photo ? friendText : plantText;
                    var shot = photo ? "ly230" : "ly220";
                    var story = typeof(GameState).GetProperty("Story", Members).GetValue(game);
                    var current = Field(game, "current");
                    string Spawn(int facts, bool workshop = true)
                    {
                        var sample = Read(slot);
                        sample["story"] = facts;
                        sample["secondYard"] = workshop;
                        var snapshot = JsonUtility.FromJson(sample.ToString(Formatting.None), current.GetType());
                        return (string)story.GetType().GetMethod("ExpeditionEvidence", Members).Invoke(story, new[] { snapshot });
                    }
                    int Facts() => Read(slot).Value<int>("story");
                    async Task Journal(bool read)
                    {
                        await Use("Shelter Journal", deskStand, "Journal");
                        var labels = Object.FindAnyObjectByType<SearchHud>().GetComponentsInChildren<UnityEngine.UI.Text>();
                        var body = labels.Single(label => label.text.Contains(Copy("Рейс 17-Б.", "Run 17-Б."))).text;
                        var goal = photo && read
                            ? Copy("Найдите старый сортировочный пункт.", "Find the old sorting station.")
                            : photo || read
                                ? Copy("Ещё раз проверьте вещи из партии 17-Б во дворе мастерских.", "Check the workshop yard again for items from batch 17-Б.")
                                : Copy("Проверьте первую отметку рейса 17-Б во дворе мастерских.", "Check the first stop on run 17-Б in the workshop yard.");
                        int Count(string part) => body.Split(new[] { part }, StringSplitOptions.None).Length - 1;
                        Check(labels.Any(label => label.text == goal) && Count(plantText) == (photo || read ? 1 : 0) &&
                            Count(friendText) == (photo && read ? 1 : 0), "Journal goal and unique facts match the current step.");
                        if (photo && read)
                            Check(body.IndexOf(plantText, StringComparison.Ordinal) < body.IndexOf(friendText, StringComparison.Ordinal) &&
                                body.Contains(Copy("вместе открыли", "together")), "Friendship and shared business follow the plant.");
                        await Tap(Key.Escape);
                    }
                    async Task<SearchSession> Visit(bool read = false)
                    {
                        if (Read(slot).Value<bool>("needsSleep"))
                        {
                            await Focus("Thin Mattress", bedStand);
                            await Tap(Key.E);
                        }
                        await Use("Door", doorStand, "Routes");
                        await RouteIndex(2);
                        await Tap(Key.Enter);
                        Check(DepartingFor("Search", "Workshop"), "Workshop selected.");
                        await Tap(Key.Enter);
                        var yard = await SearchReady();
                        await Frames(15);
                        var keys = Read(slot)["world"].Select(row => (string)row["key"]).ToArray();
                        Check(keys.Count(k => k is "shift-sheet" or "childhood-photo" or "batch-recorder") == 1 && keys.Contains(read ? next : id),
                            "One story slot, expected evidence for this step.");
                        return yard;
                    }
                    async Task Leave(SearchSession yard)
                    {
                        ((SearchPlayer)Field(yard, "player")).Place((Transform)Field(yard, "exit"));
                        await Frames();
                        await Tap(Key.E);
                        await Tap(Key.Enter);
                        shelter = await WaitSettlement("Home");
                        await Frames();
                    }
                    if (phase == "resume")
                    {
                        Check(Facts() == studied && game.Home.Count == 0, "Fact survives sale and cold start.");
                        await Journal(true);
                        await Visit(true);
                        return Report();
                    }

                    Check(Facts() == unread && Spawn(15) == "batch-recorder" && Spawn(31) == "shift-sheet" && Spawn(63) == "childhood-photo" &&
                        Spawn(127) == "batch-recorder" && Spawn(unread, false) == null,
                        "Workshop sequence is recorder, sheet, photo, recorder.");
                    await Journal(false);
                    var firstVisit = await Visit();
                    if (photo && englishHome)
                    {
                        var observer = (SearchPlayer)Field(firstVisit, "player");
                        var hero = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(
                            "Assets/TrashHunter/Content/Models/Childhood/HeroAdult.fbx"));
                        try
                        {
                            var skin = hero.GetComponentInChildren<SkinnedMeshRenderer>();
                            // The FBX faces local -Z. Its vertex data is Editor-only.
                            var forward = Quaternion.AngleAxis(32f, Vector3.up) * observer.transform.forward;
                            var spot = observer.transform.position + forward * 2.7f;
                            Check(Physics.Raycast(spot + Vector3.up, Vector3.down, out var floor, 3f),
                                "Ground beside the pallets.");
                            hero.transform.SetPositionAndRotation(floor.point, Quaternion.LookRotation(forward));
                            await AimAt(observer, floor.point + Vector3.up * .94f);
                            await Frames(8);
                            Check(skin.isVisible && skin.bones.Length > 0 && skin.sharedMaterial.mainTexture,
                                "Temporary adult model visible with palette and skeleton.");
                            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "ly230-hero.png"));
                            await Frames();
                        }
                        finally { Object.Destroy(hero); }
                    }
                    await Leave(firstVisit);
                    Check(Facts() == unread && game.Home.Count == 0, "Skipping leaves fact unknown.");
                    var visit = await Visit();
                    var visitor = (SearchPlayer)Field(visit, "player");
                    var paper = Object.FindObjectsByType<SearchItem>().Single(i => i.Id == id);
                    visitor.Place((Transform)Field(visit, "inside"));
                    await Frames();
                    await FocusCollider(visitor, paper.GetComponent<BoxCollider>(), 3f);
                    await Tap(Key.E);
                    Check(game.HeldItemId == id && Facts() == unread, "Pickup alone does not read the evidence.");
                    if (englishHome)
                    {
                        await Tap(Key.Q);
                        await Frames(18);
                        Check(Facts() == studied && VisibleText(detail), "Read at the bin.");
                        ScreenCapture.CaptureScreenshot(Path.Combine(folder, shot + "-yard.png"));
                        await Frames();
                    }
                    await Tap(Key.Tab);
                    var grid = (RectTransform)Object.FindAnyObjectByType<SearchHud>().Bag.transform.Find("BagPanel/BagGrid");
                    Canvas.ForceUpdateCanvases();
                    await Click(1, RectTransformUtility.WorldToScreenPoint(null, grid.TransformPoint(
                        new Vector3(BagView.CellSize * .5f, -BagView.CellSize * .5f))));
                    Check(game.Bag.TryGetPlacement(id, out _), "Fits waist bag.");
                    await Tap(Key.Tab);
                    await Leave(visit);
                    var paperAtHome = game.Home.Single(i => i.key == id);
                    Check(Spawn(unread) != id, "No duplicate while stored.");
                    await Use("Door", doorStand, "Routes");
                    await RouteIndex(4);
                    await Tap(Key.Enter);
                    Check(DepartingFor("Trader"), "Trader selected.");
                    await Tap(Key.Enter);
                    await WaitSettlement("Trader");
                    await UseTrader("Counter Top");
                    if (!englishHome)
                    {
                        var block = (string)typeof(GameState).GetMethod("SaleBlock", Members).Invoke(game, new object[] { paperAtHome });
                        Check(block == (photo ? "story.salePhotoBlocked" : "story.saleSheetBlocked"), "Explains the sale restriction.");
                        Check(!game.Sell(game.Quote(paperAtHome)) && Facts() == unread, "Unread evidence cannot be sold.");
                        using (new FileStream(Path.Combine(folder, "slot.pending"), FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                            await Tap(Key.Q);
                        Check(Facts() == unread && game.Error != null, "Failed inspection write leaves fact unknown.");
                        await Tap(Key.Escape);
                        await UseTrader("Counter Top");
                    }
                    await Tap(Key.Q);
                    await Frames(12);
                    Check(Facts() == studied && VisibleText(detail), "Inspection records one fact.");
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, shot + "-counter.png"));
                    await Frames();
                    await Tap(Key.Escape);
                    await UseTrader("Counter Top");
                    await Tap(Key.Q);
                    Check(VisibleText(detail), "Repeat inspection shows the same evidence.");
                    await Tap(Key.Escape);
                    var before = game.Balance;
                    Check(game.Sell(game.Quote(paperAtHome)) && game.Balance == before + (photo ? 50 : 90) && Facts() == studied, "Sold once after repeat inspection.");
                    await UseTrader("Door");
                    shelter = await WaitSettlement("Home");
                    await Frames();
                    await Journal(true);
                    return Report();
                }
                if (homeTv)
                {
                    JObject Saved(int day) => Read(slot)["home"].OfType<JObject>().Single(row => (int)row["expedition"] == day);
                    VintageCRTDisplay Tv(int day) => GameObject.Find("vintage-crt-a home " + day)
                        .GetComponentInChildren<VintageCRTDisplay>();
                    bool Card(int day)
                    {
                        var tv = Tv(day);
                        var glass = ((Renderer)Field(tv, "screen")).sharedMaterial;
                        return glass.HasProperty("_TestCard") && glass.GetFloat("_TestCard") == 1 &&
                            glass.shader.isSupported && !tv.IsPlaying && tv.GetComponent<UnityEngine.Video.VideoPlayer>() == null;
                    }
                    bool Dark(int day) => ((Renderer)Field(Tv(day), "screen")).sharedMaterial == (Material)Field(Tv(day), "screenMaterial");
                    async Task Stock(int index)
                    {
                        await Use("Storage Cabinet", stockStand, "HomeStock");
                        var delta = index - (int)Field(shelter, "selection");
                        for (int step = 0; step < Math.Abs(delta); step++)
                            await Tap(delta < 0 ? Key.UpArrow : Key.DownArrow);
                        Check((int)Field(shelter, "selection") == index, "Selected " + game.Home[index].key);
                    }
                    async Task StandAt(float x)
                    {
                        var stand = new GameObject("LY-160 viewing stand");
                        stand.transform.position = new Vector3(x, 0, -1.05f);
                        Hero().Place(stand.transform);
                        Object.Destroy(stand);
                        await Frames();
                    }
                    async Task Place(int index, float x)
                    {
                        await Stock(index);
                        await Tap(Key.I);
                        await StandAt(x);
                        await AimAt(Hero(), new Vector3(x, .01f, -2.35f));
                        Check(Mode() == "HomePlace" && (bool)Field(Object.FindAnyObjectByType<HomePlacement>(), "canPlace"),
                            $"{game.Home[index].key} fits on floor at x={x}, player={Hero().transform.position:F2}");
                        await Click(1);
                        Check(Mode() == "HomeStock" && (bool)Saved(game.Home[index].expedition)["placed"], "Placed from stock");
                        await Tap(Key.Escape);
                    }
                    async Task Look(int day)
                    {
                        var target = Tv(day).GetComponent<BoxCollider>();
                        await StandAt(target.bounds.center.x);
                        await FocusCollider(Hero(), target);
                    }
                    async Task Power()
                    {
                        await Focus("Power Switch", new Vector3(-1.9f, 0, -.35f));
                        await Tap(Key.E);
                    }
                    if (window)
                    {
                        Renderer Pane() => GameObject.Find("Frosted panes").GetComponent<Renderer>();
                        Light Spill() => GameObject.Find("Cool window fill").GetComponent<Light>();
                        bool Active() => Field(shelter, "windowShadow") != null && Pane().HasPropertyBlock();
                        bool Pending() => Read(slot).Value<bool>("windowShadowPending");
                        float full = Spill().intensity;
                        bool Restored() => !Active() && !Pane().HasPropertyBlock() && Mathf.Approximately(Spill().intensity, full);
                        void Wall(int level)
                        {
                            var panes = Object.FindObjectsByType<Renderer>().Where(r => r.name == "Frosted panes").ToArray();
                            Check(panes.Length == 1 && Mathf.Abs(Pane().transform.position.z + 4.87f + 5f * level) < .01f &&
                                Spill().transform.parent == Pane().transform.parent, $"Single window and light at level {level}.");
                        }
                        async Task Reload()
                        {
                            var previous = shelter;
                            await Tap(Key.F5);
                            shelter = await WaitSettlement("Home");
                            Check(shelter != previous, "F5 activated a new settlement session.");
                            await Frames();
                        }
                        async Task Return(int day)
                        {
                            await Focus("Thin Mattress", bedStand);
                            await Tap(Key.E);
                            await Use("Door", doorStand, "Routes");
                            await RouteIndex(0);
                            await Tap(Key.Enter);
                            Check(DepartingFor("Search", "Service"), "Service yard selected.");
                            await Tap(Key.Enter);
                            var visit = await SearchReady();
                            ((SearchPlayer)Field(visit, "player")).Place((Transform)Field(visit, "exit"));
                            await Frames();
                            await Tap(Key.E);
                            Check(Field(visit, "mode").ToString() == "Return", "Confirm return.");
                            await Tap(Key.Enter);
                            shelter = await WaitSettlement("Home");
                            await Frames();
                            Check(Walking() && game.Expedition == day && Read(slot).Value<bool>("needsSleep"), $"Home after trip {day}.");
                        }
                        async Task PendingVisit(bool call = false)
                        {
                            var draft = Read(slot);
                            draft["windowShadowPending"] = true;
                            if (call)
                            {
                                draft["expedition"] = 14;
                                draft["debtNotice"] = 2;
                                draft["debtCollectors"] = true;
                                draft["debtCall"] = 1;
                            }
                            var next = JsonUtility.FromJson(draft.ToString(Formatting.None), Field(game, "current").GetType());
                            // Commit and transition together. An incoming call intercepts F5 in the current scene.
                            var coordinator = Field(shelter, "scenes");
                            Func<bool> publish = () => (bool)typeof(GameState).GetMethod("Publish", Members).Invoke(game, new[] { next });
                            var previous = shelter;
                            Check((bool)coordinator.GetType().GetMethod("SaveAndTravel", Members).Invoke(coordinator, new object[] { publish }),
                                "Pending fixture committed with transition. " + game.Error);
                            shelter = await WaitSettlement("Home");
                            await Frames();
                            Check(shelter != previous, "Fixture loaded in a new room.");
                        }
                        Wall(0);
                        if (phase == "route")
                        {
                            var roll = typeof(GameState).GetMethod("RollWindowShadow", Members | BindingFlags.Static);
                            bool Hit(int seed, bool seen) => (bool)roll.Invoke(null, new object[] { seed, seen });
                            var seeds = Enumerable.Range(0, 10000).ToArray();
                            int hits = seeds.Count(s => Hit(s, true));
                            Check(hits is > 450 and < 550 && seeds.All(s => !Hit(s, false)), $"Shadow after observation: {hits}/10000, before: 0.");
                            await Reload();
                            Check(Walking() && Active() && !Pending(), "Pending visit starts only after successful write.");
                            await Stock(1);
                            Check(Restored() && !Pending(), "Cabinet interrupts the shadow without blocking stock.");
                            await Tap(Key.Escape);
                            await Return(6);
                            Check(Restored() && !Pending(), "Ordinary visit.");
                            await Return(7);
                            Check(Active() && !Pending(), "Rare visit, already consumed on disk.");
                            var before = Read(Path.Combine(folder, "slot.backup.json"));
                            Check(before.Value<bool>("windowShadowPending"), "Return saved the pending event before the first frame.");
                            var start = Time.time - (float)Field(Field(shelter, "windowShadow"), "time");
                            await StandAt(1.52f);
                            await AimAt(Hero(), Pane().bounds.center);
                            var properties = new MaterialPropertyBlock();
                            float Offset()
                            {
                                Pane().GetPropertyBlock(properties);
                                return properties.GetVector("_BaseMap_ST").z;
                            }
                            await Wait.Until(() => Time.time - start >= 1.4f);
                            float approach = Offset();
                            await Wait.Until(() => Time.time - start >= 2.6f);
                            float stopped = Offset();
                            Check(Active() && Walking() && Spill().intensity < full * .2f, "Darkest point during free walk.");
                            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "ly210-shadow.png"));
                            await Wait.Until(() => Time.time - start >= 3.3f);
                            Check(approach > stopped + .2f && Mathf.Approximately(stopped, Offset()), "Shadow crosses and holds still.");
                            await Wait.Until(() => Time.time - start >= 4.5f);
                            Check(Offset() > stopped + .2f, "Shadow reverses direction.");
                            var position = Hero().transform.position;
                            await MoveKeys(Key.W, 10);
                            Check(Active() && Vector3.Distance(position, Hero().transform.position) > .02f, "Walk during retreat.");
                            await Wait.Until(() => !Active());
                            float elapsed = Time.time - start;
                            Check(Restored() && elapsed is >= 5.5f and < 6f, $"Light and glass restored after {elapsed:F2}s.");
                            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "ly210-clear.png"));
                            await Frames(5);
                            await Reload();
                            var after = Read(slot);
                            Check(Restored() && !Pending() && new[] { "cash", "expedition", "needsSleep", "food", "water",
                                "exhaustedReturns", "poisonSeconds", "vomitSeconds", "hallucinationSeconds", "boostSeconds",
                                "medicalAidPaid", "story", "home", "homeRoom" }.All(k => JToken.DeepEquals(before[k], after[k])),
                                "F5 keeps day, money, health, facts and stock, no repeat.");
                            await Look(2);
                            await Tap(Key.E);
                            Check(Card(2), "CRT still works.");
                            await Tap(Key.E);
                            Check(Dark(2), "CRT turns off.");
                            return Report();
                        }
                        Check(Restored() && !Pending(), "Cold resume does not repeat the event.");
                        foreach (var key in new[] { Key.V, Key.A })
                        {
                            await Tap(Key.Escape);
                            await Tap(key);
                            await Tap(Key.Escape);
                            await PendingVisit();
                            Check(Restored() && !Pending(), $"Disabled {key} skips both glass and light.");
                            await Tap(Key.Escape);
                            await Tap(key);
                            await Tap(Key.Escape);
                            Check(Restored(), $"Restoring {key} cannot replay.");
                        }
                        for (int level = 1; level <= 2; level++)
                        {
                            await Use(level == 1 ? "Front Wall" : "End Wall", new Vector3(0, 0, -3.6f - (level - 1) * 5), "HomeExpansion");
                            await Tap(Key.Enter);
                            Wall(level);
                            await PendingVisit(level == 2);
                            Wall(level);
                            if (level == 2)
                            {
                                Check(Mode() == "DebtCall" && Pending() && Restored(), "Incoming call has priority.");
                                await Tap(Key.Enter);
                                Check(Mode() == "DebtCall" && Pending() && Restored(), "Wait through the line.");
                                await Tap(Key.Enter);
                            }
                            await Frames();
                            Check(Walking() && Active() && !Pending(), $"Shadow on extended wall {level}.");
                            await Reload();
                            Check(Restored() && !Pending(), "F5 during the episode ends it for good.");
                        }
                        return Report();
                    }
                    if (homeTape)
                    {
                        var deck = game.Home[2];
                        var tape = new HomeItem { key = "vhs-tape-a", expedition = 6 };
                        int Loaded() => (int?)Saved(4)["tapeExpedition"] ?? 0;
                        int Position() => (int?)Saved(4)["tapeFrame"] ?? 0;
                        bool Unique() => game.Home.Count(item => item.key == tape.key) == 2 &&
                            game.Home.Count(item => item.Equals(tape)) == 1;
                        UnityEngine.Video.VideoPlayer Video() => Tv(2).GetComponent<UnityEngine.Video.VideoPlayer>();
                        async Task Deck(int day = 4)
                        {
                            var shape = GameObject.Find("vcr-a home " + day).GetComponentInChildren<BoxCollider>();
                            await StandAt(shape.bounds.center.x);
                            await FocusCollider(Hero(), shape);
                            var label = (UnityEngine.UI.Text)Field(Object.FindAnyObjectByType<SearchHud>(), "prompt");
                            Check(label.isActiveAndEnabled && label.preferredWidth <= label.rectTransform.rect.width + 1,
                                $"Deck {day}: {label.text} ({label.preferredWidth}/{label.rectTransform.rect.width})");
                        }
                        async Task Play(int after, string film = "Birthday")
                        {
                            await Deck();
                            Check(VisibleText(Copy("E  Пуск", "E  Play")), "Linked and ready before play");
                            await Tap(Key.E);
                            await Wait.Until(() => Video() != null && Video().isPlaying && Video().frame >= after,
                                timeoutMs: 12000, because: "VHS advances past frame " + after);
                            var video = Video();
                            Check(video.clip.name == film && video.clip.frameCount == 144 &&
                                video.clip.audioTrackCount == 0 && !video.isLooping &&
                                video.targetTexture == ((Renderer)Field(Tv(2), "screen")).sharedMaterial.mainTexture,
                                $"{film} on glass, frame {video.frame}, no audio");
                        }
                        async Task Insert(int trip = 6)
                        {
                            await Deck();
                            await Tap(Key.E);
                            Check(Mode() == "TapeChoice" && VisibleText(Copy($"вылазка {trip}", $"trip {trip}")), "Two stock tapes by trip");
                            FitPanel();
                            await Tap(Key.DownArrow);
                            await Tap(Key.Enter);
                            Check(Walking() && Loaded() == trip && game.Home.Count(item => item.key == tape.key && item.expedition == trip) == 1, "Second tape loaded exactly once");
                        }
                        async Task Trader()
                        {
                            await Use("Door", doorStand, "Routes");
                            await RouteIndex(4);
                            await Tap(Key.Enter);
                            Check(DepartingFor("Trader"), "Trader selected");
                            await Tap(Key.Enter);
                            shelter = await WaitSettlement("Trader");
                        }

                        if (yardTape)
                        {
                            const string id = "vhs-tape-a";
                            bool NextBirthday() => Read(slot).Value<bool>("nextTapeBirthday");
                            async Task Collect(int trip, int recording)
                            {
                                await Use("Door", doorStand, "Routes");
                                await RouteIndex(0);
                                await Tap(Key.Enter);
                                Check(DepartingFor("Search", "Service"), "First yard");
                                await Tap(Key.Enter);
                                var visit = await SearchReady();
                                JObject WorldTape() => Read(slot)["world"].OfType<JObject>().Single(row => (string)row["key"] == id);
                                Check(game.Expedition == trip && WorldTape().Value<int>("recording") == recording,
                                    $"Trip {trip} generated recording {recording}");
                                bool InvokeGame(string method, object arg) =>
                                    (bool)game.GetType().GetMethod(method, Members).Invoke(game, new[] { arg });
                                Check(InvokeGame("Take", id) && InvokeGame("Pack", new BagPlacement(0, 0, 4, 3, false)) &&
                                    WorldTape().Value<bool>("packed") && WorldTape().Value<int>("recording") == recording,
                                    "Same recording packed in backpack");
                                using (new FileStream(Path.Combine(folder, "slot.pending"), FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                                    Check(!InvokeGame("ReturnHome", trip) && NextBirthday() == (recording == 2) &&
                                        game.Home.All(item => item.expedition != trip), "Failed return leaves sequence and stock intact");
                                ((SearchPlayer)Field(visit, "player")).Place((Transform)Field(visit, "exit"));
                                await Frames();
                                await Tap(Key.E);
                                Check(Field(visit, "mode").ToString() == "Return", "Confirm return");
                                await Tap(Key.Enter);
                                shelter = await WaitSettlement("Home");
                                Check(Saved(trip).Value<int>("recording") == recording && NextBirthday() == (recording == 1) &&
                                    Read(slot).Value<bool>("needsSleep"), "Delivery advances sequence once");
                                await Focus("Thin Mattress", bedStand);
                                await Tap(Key.E);
                                Check(!Read(slot).Value<bool>("needsSleep") && Saved(trip).Value<int>("recording") == recording &&
                                    NextBirthday() == (recording == 1), "Next day keeps tape and sequence");
                            }

                            if (phase == "route")
                            {
                                await Stock(3);
                                await Tap(Key.X);
                                await Tap(Key.Escape);
                                await Look(2);
                                await Tap(Key.E);
                                await Deck();
                                await Tap(Key.E);
                                await Tap(Key.Enter);
                                Check(Loaded() == 5 && !NextBirthday(), "Pre-LY190 tape in old stock");
                                await Play(10);
                                await Tap(Key.X);
                                await Collect(6, 1);
                                await Insert();
                                await Play(86, "RainYard");
                                await Look(2);
                                await Tap(Key.Q);
                                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "ly190-tv.png"));
                                await Frames(4);
                                await Tap(Key.Q);
                                await Deck();
                                await Tap(Key.E);
                                Check(Loaded() == 6 && Position() >= 86 && NextBirthday(), $"Yard paused at {Position()}");
                                return Report();
                            }

                            var resumeAt = Position();
                            Check(Card(2) && Loaded() == 6 && resumeAt >= 86 && NextBirthday() &&
                                Saved(6).Value<int>("recording") == 1, "Reload kept recording, deck and sequence");
                            await Play(0, "RainYard");
                            Check(Video().frame >= resumeAt - 1, $"Resumed at {Video().frame} from {resumeAt}");
                            await Wait.Until(() => !Tv(2).IsPlaying, timeoutMs: 18000, because: "Yard tape ends");
                            Check(Position() == 0 && Loaded() == 6, "Yard rewinds");
                            await Play(1, "RainYard");
                            Check(Video().frame < 20, "Same recording from start");
                            await Tap(Key.X);
                            await Trader();
                            Check(game.Sell(game.Quote(tape)) && !game.Home.Contains(tape) && NextBirthday(),
                                "Selling the first new tape keeps the sequence");
                            await UseTrader("Door");
                            shelter = await WaitSettlement("Home");
                            await Collect(7, 2);
                            await Insert(7);
                            await Play(10);
                            await Tap(Key.X);
                            Check(!NextBirthday() && Loaded() == 0, "Next delivery will be the yard again");
                            return Report();
                        }

                        if (phase == "resume")
                        {
                            var savedFrame = Position();
                            Check(Unique() && Loaded() == 6 && savedFrame > 0 && Card(2), "Reload keeps the tape paused");
                            await Play(0);
                            Check(Video().frame >= savedFrame - 1, $"Resumed near {savedFrame}, got {Video().frame}");
                            await Wait.Until(() => !Tv(2).IsPlaying, timeoutMs: 20000, because: "End of tape");
                            Check(Position() == 0 && Loaded() == 6 && Unique(), "End rewinds without ejecting");
                            await Play(1);
                            Check(Video().frame < 20, "Replay from start");
                            await Tap(Key.X);
                            Check(Loaded() == 0 && !Tv(2).IsPlaying && Unique(), "X ejects during playback");
                            await Insert();
                            await Stock(2);
                            await Tap(Key.X);
                            Check(!((bool)Saved(4)["placed"]) && Loaded() == 0 && Unique(), "Removing deck releases tape");
                            await Tap(Key.Escape);
                            await Place(2, 1);
                            await Insert();
                            await Trader();
                            var cashBefore = game.Balance;
                            Check(!game.Sell(game.Quote(tape)) && game.Balance == cashBefore && Unique(), "Cannot sell inserted VHS");
                            Check(game.Sell(game.Quote(game.Home[0])) && Loaded() == 6 && Unique(), "Selling TV keeps tape loaded");
                            var sale = game.Quote(deck);
                            using (new FileStream(Path.Combine(folder, "slot.pending"), FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                                Check(!game.Sell(sale) && Loaded() == 6 && Unique(), "Failed sale keeps tape in deck");
                            Check(game.Sell(sale) && !game.Home.Contains(deck) && Unique(), "Deck sold, original tape remains");
                            Check(game.Sell(game.Quote(tape)) && !game.Home.Contains(tape) &&
                                game.Home.Count(item => item.key == tape.key) == 1, "Only released copy sold");
                            return Report();
                        }

                        await Deck(1);
                        await Tap(Key.E);
                        Check(Walking(), "Broken flap blocks insertion");
                        await Stock(3);
                        await Tap(Key.X);
                        await Tap(Key.Escape);
                        await Look(2);
                        await Tap(Key.E);
                        await Deck();
                        await Tap(Key.E);
                        Check(Mode() == "TapeChoice", "Choose tape at repaired deck");
                        await Tap(Key.Escape);
                        Check(Loaded() == 0 && Unique(), "Cancel leaves deck empty");
                        await Tap(Key.E);
                        using (new FileStream(Path.Combine(folder, "slot.pending"), FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                            await Tap(Key.Enter);
                        Check(Mode() == "TapeChoice" && Loaded() == 0 && Unique(), "Failed insertion has no side effects");
                        await Tap(Key.Escape);
                        await Insert();
                        await Stock(5);
                        await Tap(Key.I);
                        Check(Mode() == "HomeStock" && !((bool)Saved(6)["placed"]), "Inserted tape cannot be placed");
                        await Tap(Key.Escape);
                        await Play(15);
                        await Tap(Key.E);
                        var paused = Video().frame;
                        await Frames(6);
                        Check(!Video().isPlaying && Video().frame == paused && Math.Abs(Position() - paused) <= 2,
                            $"Paused at {paused}, saved {Position()}");
                        await Play((int)paused + 3);
                        await Look(2);
                        await Tap(Key.Q);
                        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "ly180-tv.png"));
                        await Frames();
                        await Tap(Key.Q);
                        Check(Video().isPlaying, "Walking and inspecting do not stop playback");
                        await Tap(Key.E);
                        Check(Dark(2) && Position() > paused, "Switch off saves progress");
                        await Tap(Key.E);
                        Check(!Tv(2).IsPlaying, "Switch on waits for E at deck");
                        await Play(Position() + 2);
                        await Power();
                        var lostPower = Position();
                        Check(Dark(2) && lostPower > paused, "Outlets off pause the tape");
                        await Power();
                        Check(!Tv(2).IsPlaying && Position() == lostPower, "No automatic restart after power loss");
                        await Play(lostPower + 1);
                        await Place(0, -.75f);
                        Check(Loaded() == 6 && !Tv(2).IsPlaying && Position() > lostPower, "Moving TV breaks pair and pauses");
                        await Stock(0);
                        await Tap(Key.X);
                        await Tap(Key.Escape);
                        Check(Loaded() == 6 && Unique(), "Removing TV retains the loaded tape");
                        await Place(0, .25f);
                        await Look(2);
                        await Tap(Key.E);
                        await Play(Position() + 1);
                        await Trader();
                        var departureFrame = Position();
                        await UseTrader("Door");
                        shelter = await WaitSettlement("Home");
                        Check(departureFrame > 0 && Card(2) && Loaded() == 6, "Travel pauses and preserves progress");
                        await Play(departureFrame + 2);
                        await Tap(Key.E);
                        Check(Position() > departureFrame && Unique(), "Slot ready for independent resume");
                        return Report();
                    }
                    if (videoPairs)
                    {
                        async Task Remove(int index)
                        {
                            await Stock(index);
                            await Tap(Key.X);
                            Check((bool?)Saved(game.Home[index].expedition)["placed"] != true, "Removed " + game.Home[index].key);
                            await Tap(Key.Escape);
                        }

                        async Task VerifyLink(int day, int? other, string status = null)
                        {
                            var item = game.Home.Single(row => row.expedition == day);
                            var view = GameObject.Find(item.key + " home " + day).GetComponent<HomeAppliance>();
                            var shape = view.GetComponentInChildren<BoxCollider>();
                            await StandAt(shape.bounds.center.x);
                            await FocusCollider(Hero(), shape);
                            var hud = Object.FindAnyObjectByType<SearchHud>();
                            var hint = (UnityEngine.UI.Text)Field(hud, "nearbyAction");
                            var prompt = (UnityEngine.UI.Text)Field(hud, "prompt");
                            var partner = (HomeItem?)Field(view, "videoPartner");
                            var expected = other.HasValue ? Copy($"(вылазка {other})", $"(trip {other})") : Copy("1,5 м", "1.5 m");
                            Check(partner?.expedition == other && hint.isActiveAndEnabled && hint.text.Contains(expected) &&
                                (status == null || hint.text.Contains(status) || prompt.text.Contains(status)),
                                $"Day {day} expects {expected} {status}, sees {prompt.text} / {hint.text}");
                            foreach (var label in new[] { hint, prompt })
                                Check(label.preferredWidth <= label.rectTransform.rect.width + 1 &&
                                    label.preferredHeight <= label.rectTransform.rect.height + 1,
                                    $"Fits {label.name}: {label.preferredWidth}/{label.rectTransform.rect.width}");
                        }

                        var ready = Copy("Готов к работе", "Ready");
                        var fault = Copy("Сломана заслонка", "Broken tape slot flap");
                        var repair = Copy("нужен мастер", "needs repair");
                        if (phase == "resume")
                        {
                            await VerifyLink(2, 4, ready);
                            await VerifyLink(4, 2, ready);
                            await VerifyLink(3, 1, fault);
                            await VerifyLink(1, 3, repair);
                            Check(Card(2) && Dark(3), "Cold start retains independent TV switches");
                            await Remove(0);
                            await VerifyLink(4, null);
                            await VerifyLink(3, 1, fault);
                            await Remove(3);
                            await VerifyLink(3, null);
                            return Report();
                        }

                        await VerifyLink(2, 1, fault);
                        await Tap(Key.E);
                        Check(Card(2), "Broken VCR leaves the test card available");
                        await VerifyLink(1, 2, repair);
                        await VerifyLink(4, null);
                        await Remove(3);
                        await VerifyLink(2, 4, ready);
                        await VerifyLink(4, 2, ready);
                        await Power();
                        await VerifyLink(4, 2, Copy("Нет питания розеток", "Outlets have no power"));
                        Check(Dark(2), "Power cut leaves the connection intact");
                        await Power();
                        await Place(0, -.25f);
                        await VerifyLink(2, null);
                        await VerifyLink(4, null);
                        await Place(2, .75f);
                        await VerifyLink(4, 2, ready);
                        await Place(3, -.8f);
                        await VerifyLink(2, 1, fault);
                        await VerifyLink(4, null);
                        await Place(1, -1.45f);
                        await VerifyLink(1, 2, repair);
                        await VerifyLink(3, null);
                        await Place(0, 0);
                        await VerifyLink(3, 1, fault);
                        await VerifyLink(2, 4, ready);
                        await Tap(Key.Q);
                        await Tap(Key.Q);
                        await VerifyLink(4, 2, ready);
                        await VerifyLink(2, 4, ready);
                        await Tap(Key.E);
                        await VerifyLink(4, 2, Copy("Телевизор выключен", "TV is off"));
                        await Look(2);
                        await Tap(Key.E);
                        Check(Card(2) && Dark(3), "Only the repaired pair is ready, no film started");
                        return Report();
                    }
                    if (phase == "resume")
                    {
                        Check(Card(2) && Dark(3) && Mathf.Abs((float)Saved(2)["homePosition"]["x"] + 1) < .1f,
                            "Cold start restores relocated TV, test card and independent dark set");
                        await Look(2);
                        await Tap(Key.E);
                        Check(Dark(2) && (int)Saved(2)["use"] == 0, "Restored set switches off");
                        await Tap(Key.E);
                        await Stock(0);
                        await Tap(Key.X);
                        Check((bool?)Saved(2)["placed"] != true && (int)Saved(2)["use"] == 0, "Removing a lit TV resets its switch");
                        await Tap(Key.Escape);
                        await Place(0, 0);
                        Check(Dark(2) && Dark(3), "Reinstalled set starts dark");
                        return Report();
                    }
                    await Place(0, 0);
                    await Place(1, 1);
                    await Look(2);
                    Check(Dark(2) && Dark(3) && VisibleText("Включить телевизор") && VisibleText("осмотреть"),
                        "Existing stock starts dark with E and Q available");
                    using (new FileStream(Path.Combine(folder, "slot.pending"), FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                        await Tap(Key.E);
                    Check(Dark(2) && (int)Saved(2)["use"] == 0, "Rejected write leaves switch and screen unchanged");
                    await Tap(Key.E);
                    Check(Card(2) && Dark(3) && (int)Saved(2)["use"] == 3 && VisibleText("Выключить телевизор"),
                        "E lights only the aimed glass without starting a film");
                    var model = Tv(2).transform;
                    var rest = (model.position, model.rotation, model.localScale);
                    await Tap(Key.Q);
                    Check(Card(2) && VisibleText("Закончить осмотр") && !VisibleText("Включено") &&
                        model.position != rest.position, "Q inspects the lit set without feedback behind its title");
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, "ly160-inspection.png"));
                    await Frames();
                    var front = model.rotation;
                    InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(30, 0));
                    await Frames();
                    Check(Quaternion.Angle(front, model.rotation) > 5, "Mouse rotates the inspected TV");
                    await Tap(Key.E);
                    Check(Dark(2), "Switch off during inspection");
                    await Tap(Key.E);
                    await Tap(Key.Q);
                    Check(Card(2) && model.position == rest.position && model.rotation == rest.rotation && model.localScale == rest.localScale,
                        "Q restores transform with switch on");
                    await Power();
                    await Look(2);
                    Check(Dark(2) && VisibleText("Нет питания розеток"), "Breaker cuts power");
                    await Tap(Key.E);
                    Check(Dark(2) && (int)Saved(2)["use"] == 3, "No power preserves the switch");
                    await Power();
                    Check(Card(2) && Dark(3), "Power restores only the switched-on set");
                    await Place(0, -1);
                    await Look(2);
                    Check(Card(2) && Dark(3) && (int)Saved(2)["use"] == 3, "Moving the TV preserves its state");
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, "ly160-floor.png"));
                    await Frames();
                    return Report();
                }
                if (phase == "resume")
                {
                    var save = Read(slot);
                    var position = save["player"]["position"];
                    var savedPosition = new Vector3((float)position["x"], (float)position["y"], (float)position["z"]);
                    Check(Vector3.Distance(Hero().transform.position, savedPosition) < .05f &&
                        Mathf.Abs(Mathf.DeltaAngle(Hero().transform.eulerAngles.y, (float)save["player"]["yaw"])) < .1f &&
                        Mathf.Abs(Mathf.DeltaAngle(Hero().ViewCamera.transform.eulerAngles.x, (float)save["player"]["pitch"])) < .1f,
                        "Cold Home restores position, yaw and pitch.");
                    Check(LetterVisible() && (int)save["debtNotice"] == 2 && !(bool)save["needsSleep"],
                        "Letter and next day survive cold start.");
                    Check((int)save["homeExpansion"] == 2 && GameObject.Find("Home section 2") != null &&
                        save["home"].Any(item => (string)item["key"] == "crate-a" && (bool?)item["placed"] == true) &&
                        Object.FindObjectsByType<HomeAppliance>().Any(a => a.name.StartsWith("crate-a home", StringComparison.Ordinal)),
                        "Both sections and the actual placed crate survive cold start.");
                    return Report();
                }

                Check(Vector3.Distance(entry, doorStand) < .35f, "New or legacy slots begin at the entrance.");
                Check(!LetterVisible() && !DebtShown(), "No bank letter before the incident.");
                await AimAt(Hero(), Hero().ViewCamera.transform.position + Vector3.back * 5);
                await MoveKeys(Key.W, 10);
                Check(Vector3.Distance(entry, Hero().transform.position) > .12f, "Mouse look and W work immediately.");
                foreach (var old in new[] { Key.Tab, Key.B, Key.U, Key.P, Key.T, Key.G, Key.V, Key.N, Key.O, Key.J, Key.L, Key.M, Key.Y, Key.I, Key.X, Key.C, Key.R, Key.E })
                    await Tap(old);
                Check(Walking(), "Home panels cannot be opened by shortcuts or by E into empty space.");

                if (fdHomeStart)
                {
                    var position = Hero().transform.position;
                    await Tap(Key.Escape);
                    Check(Mode() == "Pause" && Cursor.lockState == CursorLockMode.None, "Escape opens the existing pause menu.");
                    await Tap(Key.Escape);
                    Check(Walking() && Vector3.Distance(position, Hero().transform.position) < .05f, "Pause returns to the same viewpoint.");
                    await Use("Door", doorStand, "Routes");
                    FitPanel();
                    Check(((System.Collections.IList)Field(shelter, "routes")).Count == 1, "Only the starter container is offered at the beginning.");
                    await Tap(Key.Enter);
                    Check(Mode() == "Departure", "Starter yard has the normal trip confirmation.");
                    await Tap(Key.Enter);
                    var starter = await SearchReady();
                    Check(starter.gameObject.scene.name == "StarterYard" && game.Expedition == 1,
                        "The physical door leads to the first expedition.");
                    return Report();
                }

                await Use("Door", doorStand, "Routes");
                FitPanel();
                Check(((System.Collections.IList)Field(shelter, "routes")).Count == 5, "Door lists all four yards and the trader.");
                await RouteIndex(1);
                await Tap(Key.Enter);
                Check(DepartingFor("Search", "Starter"), "Return to the starter yard remains available.");
                await Tap(Key.Escape);
                await RouteIndex(2);
                await Tap(Key.Enter);
                Check(DepartingFor("Search", "Workshop"), "Workshop yard routes through the door.");
                await Tap(Key.Escape);
                await RouteIndex(3);
                await Tap(Key.Enter);
                Check(Mode() == "ResidentialAccess", "Locked residential yard opens the access purchase.");
                var beforeAccess = game.Balance;
                await Tap(Key.Enter);
                Check(Mode() == "Routes" && (bool)Read(slot)["hasResidentialAccess"] && game.Balance == beforeAccess - 600,
                    "Access purchase charges 600 and returns to routes.");
                await Tap(Key.Enter);
                Check(DepartingFor("Search", "Residential"), "Purchased residential yard can be selected.");
                await Tap(Key.Escape);
                await Tap(Key.Escape);
                Check(Walking() && Vector3.Distance(Hero().transform.position, doorStand) < .10f,
                    "Closing the door panel returns control at the door.");

                await Use("Storage Cabinet", stockStand, "HomeStock");
                FitPanel();
                await Tap(Key.C);
                Check((int)Read(slot)["carrier"] == 2, "Carrier changes from the storage cabinet.");
                await StockIndex("spray-paint-blue");
                await Tap(Key.R);
                Check(Mode() == "Paint", "Stored spray can can still be equipped.");
                var eye = Hero().ViewCamera.transform.position;
                await AimAt(Hero(), eye + new Vector3(.65f, -1.60f, 0));
                Check(Physics.Raycast(eye, Hero().ViewCamera.transform.forward, out var paintHit, 3f) &&
                    paintHit.collider.name == "Floor", "Aiming the stored can reaches the floor.");
                await Click(1);
                await Tap(Key.R);
                Check(Mode() == "HomeStock" && Read(slot)["homePaint"].Any(mark => (int)mark["color"] == 2),
                    "Spray saves the new mark and returns to the cabinet's item list.");
                await StockIndex("desk-lamp-a");
                await Tap(Key.X);
                Check(Read(slot)["home"].Any(item => (string)item["key"] == "desk-lamp-a" && (bool?)item["installed"] != true),
                    "Removing an installed item keeps it in stock.");
                await StockIndex("crate-a");
                await Tap(Key.I);
                Check(Mode() == "HomePlace", "Crate placement starts from storage.");
                var placementStand = new GameObject("FD-120 placement stand");
                placementStand.transform.position = new Vector3(0, 0, -1.05f);
                Hero().Place(placementStand.transform);
                Object.Destroy(placementStand);
                await Frames();
                await AimAt(Hero(), new Vector3(0, .01f, -2.35f));
                var roomLayout = Object.FindAnyObjectByType<HomePlacement>();
                Check((bool)Field(roomLayout, "canPlace"), $"Free floor is a placement target at {Hero().transform.position:F2}.");
                await Click(1);
                Check(Mode() == "HomeStock" && Read(slot)["home"].Any(item => (string)item["key"] == "crate-a" && (bool?)item["placed"] == true),
                    "Placement writes the crate and returns to storage.");
                await Tap(Key.Escape);

                await Use("Supply Crate", new Vector3(-1.95f, 0, .05f), "Supplies");
                FitPanel();
                await Tap(Key.P);
                Check(Mode() == "Supplies", "The supply crate remains a stock interaction.");
                await Tap(Key.Escape);

                await Use("Bench", benchStand, "Workstation");
                await Tap(Key.Enter);
                Check(Mode() == "Toolbox", "Work area opens the toolbox.");
                await Tap(Key.Escape);
                await Use("Bench", benchStand, "Workstation");
                await Tap(Key.DownArrow);
                await Tap(Key.Enter);
                Check(Mode() == "Bench", "Work area opens the existing bench.");
                await Tap(Key.Escape);
                Check(Walking() && Vector3.Distance(Hero().transform.position, benchStand) < .10f,
                    "Bench camera closes back to the player's own view.");
                await Use("Bench", benchStand, "Workstation");
                await Tap(Key.DownArrow);
                await Tap(Key.DownArrow);
                await Tap(Key.Enter);
                Check(Mode() == "Washer", "Purchased auto washer remains accessible.");
                await Tap(Key.Escape);
                await Use("Shelter Journal", deskStand, "Journal");
                await Tap(Key.Escape);
                Check(Walking(), "Journal closes to the world.");

                await Use("Front Wall", new Vector3(0, 0, -3.6f), "HomeExpansion");
                await Tap(Key.Enter);
                Check(Walking() && (int)Read(slot)["homeExpansion"] == 1, "First wall purchase opens section one.");
                await StepTo(new Vector3(0, 0, -8.7f));
                await Focus("End Wall");
                await Tap(Key.E);
                Check(Mode() == "HomeExpansion", "Next barrier is interactive in the purchased room.");
                await Tap(Key.Enter);
                Check(Walking() && (int)Read(slot)["homeExpansion"] == 2, "Second purchase opens section two.");
                await StepTo(new Vector3(0, 0, -11.2f));

                await Use("Door", doorStand, "Routes");
                await RouteIndex(4);
                await Tap(Key.Enter);
                Check(DepartingFor("Trader"), "Door reaches the trader.");
                await Tap(Key.Enter);
                shelter = await WaitSettlement("Trader");
                await UseTrader("Door");
                shelter = await WaitSettlement("Home");
                Check(Walking() && Vector3.Distance(Hero().transform.position, entry) < .20f, "Trader return restores control at the entrance.");

                await Use("Door", doorStand, "Routes");
                await Tap(Key.Enter);
                Check(DepartingFor("Search", "Service"), "Service yard is the first route after the introduction.");
                await Tap(Key.Enter);
                var search = await SearchReady();
                Check(game.Expedition == 5 && search.gameObject.scene.name == "ContainerSearch", "Door departs to the fifth expedition.");
                ((SearchPlayer)Field(search, "player")).Place((Transform)Field(search, "exit"));
                await Frames();
                await Tap(Key.E);
                Check(Field(search, "mode").ToString() == "Return", "Yard exit opens the return confirmation.");
                await Tap(Key.Enter);
                shelter = await WaitSettlement("Home");
                Check(Walking() && LetterVisible() && (int)Read(slot)["debtNotice"] == 1, "Fifth return gives control with a new physical letter.");
                await Use("Door", doorStand, "Routes");
                await Tap(Key.Enter);
                Check(Mode() == "Routes" && VisibleText(Copy("Сначала прочитайте письмо", "Read the letter on the desk first")), "Departure waits for the letter.");
                await Tap(Key.Escape);
                await Use("Bank Letter", deskStand, "DebtNotice");
                if (!englishHome)
                {
                    await Tap(Key.Escape);
                    await Focus("Bank Letter");
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, "fd120-letter-target.png"));
                    await Frames(3);
                    await Tap(Key.E);
                }
                FitPanel();
                await Tap(Key.Escape);
                Check(Walking() && (int)Read(slot)["debtNotice"] == 1, "Closing the unread letter does not acknowledge it.");
                await Use("Bank Letter", deskStand, "DebtNotice");
                await Tap(Key.Enter);
                Check(Mode() == "Debt" && (int)Read(slot)["debtNotice"] == 2, "Reading the letter opens payment.");
                await Tap(Key.Enter);
                Check(Mode() == "DebtPayment", "Installment requires confirmation.");
                var cash = game.Balance;
                await Tap(Key.Enter);
                Check(Mode() == "Debt" && game.Balance == cash - 600, "Payment charges one installment.");
                await Tap(Key.Escape);
                await Use("Door", doorStand, "Routes");
                await Tap(Key.Enter);
                Check(Mode() == "Routes" && (bool)Read(slot)["needsSleep"] &&
                    VisibleText(Copy("нужно поспать", "Sleep before")), "A yard still requires sleep after the return.");
                await Tap(Key.Escape);
                await Focus("Thin Mattress", bedStand);
                await Tap(Key.E);
                Check(Walking() && !(bool)Read(slot)["needsSleep"], "Bed opens the following day while keeping control.");
                var awake = File.ReadAllText(slot);
                await Tap(Key.E);
                Check(File.ReadAllText(slot) == awake, "Second E cannot advance another day.");

                await Focus("Bank Letter", deskStand);
                await Tap(Key.F5);
                shelter = await WaitSettlement("Home");
                Check(Walking() && Vector3.Distance(Hero().transform.position, deskStand) < .10f &&
                    (int)Read(slot)["homeExpansion"] == 2 && LetterVisible(), "F5 restores the saved viewpoint and room.");
                return Report();
            }

            if (placement)
            {
                var shelter = await WaitSettlement("Home");
                var game = (GameState)Field(shelter, "state");
                var hero = (SearchPlayer)Field(shelter, "player");
                var layout = Object.FindAnyObjectByType<HomePlacement>();
                JObject Item(string key) => Read(slot)["home"].OfType<JObject>().Single(item => (string)item["key"] == key);
                bool InMode(string mode) => Field(shelter, "mode").ToString() == mode;
                bool Fits() => (bool)Field(layout, "canPlace");
                async Task Select(int index)
                {
                    while ((int)Field(shelter, "selection") < index) await Tap(Key.DownArrow);
                    while ((int)Field(shelter, "selection") > index) await Tap(Key.UpArrow);
                }
                async Task AimPlacement(Vector3 from, Vector3 target)
                {
                    var marker = new GameObject("Placement test pose");
                    marker.transform.SetPositionAndRotation(from, Quaternion.identity);
                    hero.Place(marker.transform);
                    Object.Destroy(marker);
                    await Frames(3);
                    await AimAt(hero, target);
                    await Frames(3);
                }
                await Tap(Key.Enter);
                Check(InMode("Home") && game.Home.Count == (phase == "resume" ? 9 : 10) && layout != null, "Legacy save with two active appliances and furniture loaded");
                const string lamp = "desk-lamp-a", mug = "ceramic-mug-a", crate = "crate-a", cabinet = "cabinet-a";
                if (phase == "resume")
                {
                    Check((int)Read(slot)["homeExpansion"] == 2 && game.Balance > 1000, "Both purchased sections and sale proceeds restored");
                    Check((bool)Item(lamp)["placed"] && (int)Item(lamp)["use"] == 3, "Lamp location and mode restored");
                    Check((bool)Item(mug)["placed"] && (int)Item(mug)["use"] == 2, "Tea in relocated mug restored");
                    Check((bool)Item(crate)["placed"], "Crate remains in room");
                    Check(game.Home.Count(item => item.key == "alarm-clock-a") == 1, "Sold exhibited clock stays sold");
                    Check(GameObject.Find("Home section 1") != null && GameObject.Find("Home section 2") != null, "Both rooms active after reload");
                    return Report();
                }
                await Tap(Key.O); Check(InMode("HomeExpansion"), "Expansion opens with O");
                await Tap(Key.Enter); Check(game.Balance == 16000 && (int)Read(slot)["homeExpansion"] == 1, "First purchase costs 5000");
                await Tap(Key.O); await Tap(Key.Enter); Check(game.Balance == 1000 && (int)Read(slot)["homeExpansion"] == 2, "Second purchase costs 15000");
                await Tap(Key.O); Check(InMode("Home"), "No third purchase");
                await Tap(Key.Tab);
                await AimPlacement(new Vector3(0,0,-3.5f), new Vector3(0,hero.ViewCamera.transform.position.y,-14f));
                for (int attempt = 0; attempt < 160 && hero.transform.position.z > -11f; attempt++)
                {
                    var camera = hero.ViewCamera.transform.position;
                    await AimAt(hero, new Vector3(0,camera.y,-14f));
                    await MoveKeys(Key.W,8);
                }
                Check(hero.transform.position.z <= -11f && Mathf.Abs(hero.transform.position.y) < .20f,
                    $"Player walks through both opened sections on the floor, position {hero.transform.position:F2}");
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "gp130-expanded-room.png"));
                await Frames(3); await Tap(Key.Tab);
                await Select(3); await Tap(Key.I); Check(InMode("HomePlace"), "I enters placement for existing lamp");
                await AimPlacement(new Vector3(0,0,-1), new Vector3(0,0,-2.4f));
                Check(Fits(), "Lamp fits on empty floor");
                await Tap(Key.R);
                var beforePlacement = File.ReadAllText(slot);
                using (new FileStream(Path.Combine(folder,"slot.pending"), FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                    await Click(1);
                Check(InMode("HomePlace") && File.ReadAllText(slot) == beforePlacement, "Rejected placement write preserves old installed instance and position");
                await Click(1);
                Check(InMode("Home") && (bool)Item(lamp)["placed"] && (int)Item(lamp)["homeQuarterTurns"] == 1 && (int)Item(lamp)["use"] == 3,
                    "Click commits rotation and preserves running lamp");
                await Select(2); await Tap(Key.I);
                await AimPlacement(new Vector3(0,0,-1), new Vector3(0,0,-2.4f));
                Check(!Fits(), "Occupied floor refuses second item");
                await Click(1); Check(InMode("HomePlace"), "Invalid click stays in placement");
                await AimPlacement(new Vector3(0,0,-1), new Vector3(1,0,-2.4f));
                Check(Fits(), "Mug fits at another floor point");
                await Click(1); Check((bool)Item(mug)["placed"] && (int)Item(mug)["use"] == 2, "Tea survives moving mug");
                await Select(8); await Tap(Key.I);
                await AimPlacement(new Vector3(2,0,1.25f), new Vector3(3.30f,.58f,1.25f));
                Check(!Fits(), "Cabinet does not fit on shelving");
                await Tap(Key.Escape); Check(InMode("Home") && (bool?)Item(cabinet)["placed"] != true, "Cancel preserves cabinet in stock");
                await Select(9); await Tap(Key.I);
                await AimPlacement(new Vector3(0,0,-8), new Vector3(0,0,-9.5f));
                Check(Fits(), "Crate fits in purchased section");
                await Click(1); Check((bool)Item(crate)["placed"], "Crate placement saved");
                await Tap(Key.I); await Tap(Key.Escape);
                Check((bool)Item(crate)["placed"], "Cancelled reposition preserves previous position");
                var lampView = GameObject.Find(lamp + " home 3");
                Check(lampView.GetComponentInChildren<Light>(true).enabled, "Relocated working lamp emits light");
                await Tap(Key.Tab);
                await AimPlacement(new Vector3(0,0,-1), lampView.GetComponentInChildren<BoxCollider>().bounds.center);
                await Tap(Key.E);
                Check((int)Item(lamp)["use"] == 0 && !lampView.GetComponentInChildren<Light>(true).enabled, "E switches relocated lamp off");
                await Tap(Key.E);
                Check((int)Item(lamp)["use"] == 3 && lampView.GetComponentInChildren<Light>(true).enabled, "E switches relocated lamp back on");
                await Tap(Key.Tab);
                await Select(7); await Tap(Key.I);
                await AimPlacement(new Vector3(2,0,1.25f), new Vector3(3.30f,1.0075f,1.25f));
                Check(Fits(), "Clock fits on an empty shelf");
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "gp130-shelf-preview.png"));
                await Frames(3);
                await Click(1);
                var clockView = GameObject.Find("alarm-clock-a home 4");
                Check(clockView != null, "Clock exhibited on shelf");
                await Select(6); await Tap(Key.I);
                await AimPlacement(new Vector3(2,0,1.25f), new Vector3(3.30f,1.0075f,1.25f));
                Check(!Fits(), "Occupied shelf position rejects another clock");
                await Tap(Key.Escape);
                await Select(7); await Tap(Key.X);
                Check(!Read(slot)["home"].OfType<JObject>().Any(item => (string)item["key"] == "alarm-clock-a" && (bool?)item["placed"] == true), "Removing clock keeps both instances in inventory");
                await Tap(Key.I); await AimPlacement(new Vector3(2,0,1.25f), new Vector3(3.30f,1.0075f,1.25f));
                Check(Fits(), "Freed shelf accepts replacement"); await Click(1);
                await Tap(Key.T); Check(InMode("Departure"), "Trader departure is available"); await Tap(Key.Enter);
                shelter = await WaitSettlement("Trader");
                await UseTrader("Counter Top");
                await Select(7); await Tap(Key.Enter);
                var offer = (SaleOffer)Field(shelter, "offer");
                Check(offer.Item.key == "alarm-clock-a" && offer.Price > 0, "Exhibited clock has normal sale offer");
                await Tap(Key.Enter);
                Check(game.Balance == 1000 + offer.Price && game.Home.Count == 9, "Sale removes exhibited instance and credits exact amount");
                await UseTrader("Door"); shelter = await WaitSettlement("Home");
                Check(GameObject.Find("alarm-clock-a home 4") == null && (bool)Item(lamp)["placed"] && (bool)Item(mug)["placed"] && (bool)Item(crate)["placed"], "Returning home removes sold model and preserves other placements");
                return Report();
            }

            if (appliances)
            {
                var shelter = await WaitSettlement("Home");
                var game = (GameState)Field(shelter, "state");
                var hero = (SearchPlayer)Field(shelter, "player");
                var stations = Object.FindObjectsByType<HomeAppliance>().ToDictionary(station => (string)Field(station, "key"));
                var power = GameObject.Find("Power Switch").GetComponent<Collider>();
                const string kettle = "electric-kettle-a", mug = "ceramic-mug-a", lamp = "desk-lamp-a", fan = "desk-fan-a", clock = "alarm-clock-a";
                JObject Installed(string key) => Read(slot)["home"].OfType<JObject>().SingleOrDefault(item => (string)item["key"] == key && (bool?)item["installed"] == true);
                int UseState(string key) => (int?)Installed(key)?["use"] ?? 0;
                int Stock() => (int)game.GetType().GetProperty("SupplyCount", Members).GetValue(game);
                int Water() => (int)game.GetType().GetProperty("Water", Members).GetValue(game);
                GameObject Model(string key) => (GameObject)Field(stations[key], "model");
                Collider ApplianceCollider(string key) => Model(key).GetComponent<Collider>();
                bool InMode(string mode) => Field(shelter, "mode").ToString() == mode;
                async Task WalkTo(Vector3 point)
                {
                    for (int attempt = 0; attempt < 110; attempt++)
                    {
                        var remaining = Vector3.ProjectOnPlane(point - hero.transform.position, Vector3.up);
                        if (remaining.magnitude < .36f) break;
                        await AimAt(hero, hero.ViewCamera.transform.position + remaining);
                        await MoveKeys(Key.W, 8);
                    }
                    Check(Vector3.ProjectOnPlane(point-hero.transform.position, Vector3.up).magnitude < .40f,
                        $"Walk reached {point:F2}, player={hero.transform.position:F2}");
                }
                async Task AimAppliance(Collider target)
                {
                    var aim = FindAim(hero.ViewCamera.transform.position, target);
                    Check(aim.HasValue, "Target visible: " + target.name + DescribeAimFailure(hero, target));
                    await AimAt(hero, aim.Value);
                    Check(Physics.Raycast(hero.ViewCamera.transform.position, hero.ViewCamera.transform.forward, out var hit, 2.5f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider == target,
                        "Crosshair hits " + target.name + DescribeAimFailure(hero, target));
                }
                async Task Use(Collider target, Key key = Key.E) { await AimAppliance(target); await Tap(key); }
                async Task Kitchen() { await Tap(Key.Tab); await WalkTo(new Vector3(0,0,-.35f)); await WalkTo(new Vector3(-1.9f,0,-.35f)); }
                async Task Desk() { await WalkTo(new Vector3(0,0,-.35f)); await WalkTo(new Vector3(2.1f,0,-2f)); }
                async Task Select(int index)
                {
                    while ((int)Field(shelter, "selection") < index) await Tap(Key.DownArrow);
                    while ((int)Field(shelter, "selection") > index) await Tap(Key.UpArrow);
                    // Prepare a legacy workstation state for the GP-120 device regression.
                    // GP-130 exercises the current I → aim → click placement entry point.
                    Check((bool)typeof(GameState).GetMethod("ToggleAppliancePlacement", Members).Invoke(game, new object[] { game.Home[index] }),
                        "Legacy workstation fixture updated");
                    typeof(SettlementSession).GetMethod("ShowStock", Members).Invoke(shelter, new object[] { null });
                    await Frames(3);
                }
                async Task Buy(bool tea)
                {
                    await Tap(Key.P);
                    for (var i = 0; i < (tea ? 3 : 2); i++) await Tap(Key.DownArrow);
                    await Tap(Key.Enter);
                    await Tap(Key.Escape);
                }
                await Tap(Key.Enter);
                Check(InMode("Home") && game.Home.Count == (appliancesEnglish ? 9 : 8) && stations.Count == 5, "Legacy format-10 fixture and all stations loaded");
                if (appliancesEnglish)
                {
                    void FitPanel()
                    {
                        Canvas.ForceUpdateCanvases();
                        var hud = Object.FindAnyObjectByType<SearchHud>();
                        foreach (var name in new[] { "heading", "subtitle", "body", "actions", "feedback" })
                        {
                            var text = (UnityEngine.UI.Text)Field(hud.Expedition, name);
                            Check(text.preferredHeight <= text.rectTransform.rect.height + 1, "English panel fits " + name);
                        }
                    }
                    int PaintVertices() => Object.FindObjectsByType<MeshFilter>().Where(m => m.name == "Spray paint").Sum(m => m.sharedMesh.vertexCount);
                    Check(PaintVertices() == 25 && Stock() == 1, "Saved countertop mark restores behind placed kettle");
                    if (phase == "route")
                    {
                        Check(VisibleText("Place item"), "English placement control");
                        FitPanel();
                        await Tap(Key.P);
                        Check(VisibleText("Tea leaves"), "English shop includes brewing ingredient");
                        FitPanel(); await Tap(Key.Escape);
                        await Tap(Key.U);
                        Check(VisibleText("brewed tea"), "English supplies shows prepared portion");
                        FitPanel(); await Tap(Key.Escape);
                        await Select(2);
                        Check(Installed(mug) == null && !Model(mug).activeSelf && Stock() == 1, "Moving a filled mug to storage preserves its portion");
                        await Select(2);
                        Check(UseState(mug) == 2 && Model(mug).activeSelf, "Selected mug and contents return to workstation");
                        var block = game.GetType().GetMethod("SaleBlock", Members).Invoke(game, new object[] { game.Home[2] });
                        Check((string)block == "appliance.emptyBeforeSale", "Filled vessel blocks sale");
                        for (var i = 2; i < 8; i++) await Tap(Key.DownArrow);
                        await Tap(Key.R);
                        Check(InMode("Paint"), "Existing spray equip path works with appliances installed");
                        await WalkTo(new Vector3(0,0,-.35f)); await WalkTo(new Vector3(-1.9f,0,-.35f));
                        await AimAppliance(ApplianceCollider(kettle)); await Click(1); await Tap(Key.R);
                        Check(Read(slot)["homePaint"].Count() == 1 && PaintVertices() == 25, "Spray on movable appliance creates no unattached paint mark");
                        await Kitchen(); await AimAppliance(ApplianceCollider(mug));
                        Check(VisibleText("Drink tea"), "English mug action appears under crosshair");
                        return Report();
                    }
                    await Tap(Key.Tab); await WalkTo(new Vector3(0,0,-.35f)); await Desk();
                    await Use(ApplianceCollider(lamp)); Check(!Model(lamp).GetComponentInChildren<Light>().enabled, "Lamp can be turned off");
                    await Use(ApplianceCollider(lamp)); Check(Model(lamp).GetComponentInChildren<Light>().enabled, "Lamp can be started again");
                    await Use(ApplianceCollider(fan)); Check(UseState(fan) == 0, "High fan speed cycles to off");
                    await Use(ApplianceCollider(fan)); Check(UseState(fan) == 4, "Fan restarts at low speed");
                    await Use(ApplianceCollider(clock)); Check(UseState(clock) == 0, "Clock can be stopped");
                    await Use(ApplianceCollider(clock)); Check(UseState(clock) == 3 && VisibleText("Stop clock"), "Clock restarts with English time prompt");
                    var feedback = (UnityEngine.UI.Text)Field(Object.FindAnyObjectByType<SearchHud>(), "feedback");
                    Check(((Color32)feedback.color).Equals(new Color32(255, 246, 222, 255)), "Successful action uses neutral HUD feedback");
                    return Report();
                }
                if (phase == "resume")
                {
                    Check(UseState(mug) == 2 && Stock() == 1 && Water() == 0, "Cold resume retains exactly one portion in mug");
                    Check(UseState(lamp) == 3 && UseState(fan) == 5 && UseState(clock) == 3, "Powered appliance settings and clock persisted");
                    Check(!Model(lamp).GetComponentInChildren<Light>().enabled && ((GameObject)Field(stations[mug], "liquid")).activeSelf,
                        "Power off and tea surface restored in world");
                    await Kitchen();
                    await Use(power);
                    Check(Model(lamp).GetComponentInChildren<Light>().enabled, "Restored power activates saved lamp setting");
                    await Use(ApplianceCollider(mug));
                    Check(Water() == 50 && Stock() == 0 && UseState(mug) == 0, "Tea consumed once after cold resume");
                    var before = File.ReadAllText(slot);
                    await Use(ApplianceCollider(mug));
                    Check(File.ReadAllText(slot) == before && Water() == 50, "Empty mug cannot duplicate hydration");
                    await Tap(Key.Tab);
                    await Buy(false); await Buy(true);
                    Check(Stock() == 2 && game.Balance == 300, "Second batch costs exactly 100 rubles");
                    await Kitchen(); await Use(ApplianceCollider(kettle)); await Use(ApplianceCollider(kettle));
                    await Use(ApplianceCollider(mug));
                    Check(UseState(mug) == 2 && Stock() == 1 && Water() == 50, "Second batch transfers without hydration or duplication");
                    await Use(ApplianceCollider(mug), Key.X);
                    Check(UseState(mug) == 0 && Stock() == 0 && Water() == 50, "Discard clears the portion without hydration");
                    return Report();
                }
                await Select(0);
                Check((int)Installed(kettle)["expedition"] == 2, "Selected broken kettle placed");
                await Kitchen();
                var unchanged = File.ReadAllText(slot);
                await Use(ApplianceCollider(kettle));
                Check(File.ReadAllText(slot) == unchanged && UseState(kettle) == 0, "Broken kettle cannot operate");
                await Tap(Key.Tab);
                await Select(1);
                Check((int)Installed(kettle)["expedition"] == 3 && game.Home.Count == 8, "Repaired instance replaces broken one without deleting it");
                await Kitchen();
                unchanged = File.ReadAllText(slot);
                await Use(ApplianceCollider(kettle));
                Check(File.ReadAllText(slot) == unchanged, "Empty stock cannot fill kettle");
                await Tap(Key.Tab); await Buy(false);
                Check(Stock() == 1 && game.Balance == 420, "Water bought through shop");
                await Kitchen(); await Use(ApplianceCollider(kettle));
                Check(UseState(kettle) == 1 && Stock() == 1 && Water() == 0, "Bottle becomes one portion in kettle");
                unchanged = File.ReadAllText(slot);
                await Use(ApplianceCollider(kettle));
                Check(File.ReadAllText(slot) == unchanged, "No tea leaves means no brew");
                await Tap(Key.Tab); await Buy(true);
                Check(Stock() == 2 && game.Balance == 400, "Tea leaves bought through shop and count towards stock");
                await Tap(Key.U);
                unchanged = File.ReadAllText(slot);
                await Tap(Key.Enter);
                Check(File.ReadAllText(slot) == unchanged, "Tea leaf portion cannot be eaten directly");
                await Tap(Key.Escape);
                await Kitchen(); await Use(power);
                unchanged = File.ReadAllText(slot);
                await Use(ApplianceCollider(kettle));
                Check(File.ReadAllText(slot) == unchanged && UseState(kettle) == 1 && Stock() == 2, "Power off blocks brew without consuming tea");
                await Use(power); await AimAppliance(ApplianceCollider(kettle));
                unchanged = File.ReadAllText(slot);
                using (new FileStream(Path.Combine(folder,"slot.pending"),FileMode.Create,FileAccess.ReadWrite,FileShare.None)) await Tap(Key.E);
                Check(File.ReadAllText(slot) == unchanged && UseState(kettle) == 1 && Stock() == 2, "Failed autosave leaves ingredients and kettle unchanged");
                await Tap(Key.E);
                Check(UseState(kettle) == 2 && Stock() == 1 && Water() == 0, "Brew consumes tea leaves exactly once");
                unchanged = File.ReadAllText(slot); await Tap(Key.E);
                Check(File.ReadAllText(slot) == unchanged, "Cannot pour without installed mug");
                await Tap(Key.Tab); await Select(2); await Select(3); await Select(4); await Select(6);
                await Kitchen(); await Use(ApplianceCollider(mug));
                Check(UseState(mug) == 2 && UseState(kettle) == 0 && Stock() == 1 && ((GameObject)Field(stations[mug], "liquid")).activeSelf,
                    "Tea moved into selected mug and visible surface appears");
                await Desk(); await Use(ApplianceCollider(lamp));
                Check(UseState(lamp) == 3 && Model(lamp).GetComponentInChildren<Light>().enabled, "Working lamp turns on light");
                unchanged = File.ReadAllText(slot); await Use(ApplianceCollider(fan)); await Use(ApplianceCollider(clock));
                Check(File.ReadAllText(slot) == unchanged && UseState(fan) == 0 && UseState(clock) == 0, "Broken fan and clock refuse operation");
                await Tap(Key.Tab); await Select(5); await Select(7);
                await Tap(Key.Tab); await WalkTo(new Vector3(0,0,-.35f)); await Desk();
                await Use(ApplianceCollider(fan));
                var blades = (Transform)Field(stations[fan], "blades");
                var rotation = blades.rotation; await Frames(12);
                Check(UseState(fan) == 4 && Quaternion.Angle(rotation, blades.rotation) > .1f, "Repaired fan turns at low speed");
                await Use(ApplianceCollider(fan));
                Check(UseState(fan) == 5, "Second speed selected");
                await Use(ApplianceCollider(clock));
                Check(UseState(clock) == 3 && ((GameObject)Field(stations[clock], "hourHand")).activeSelf &&
                    ((GameObject)Field(stations[clock], "minuteHand")).activeSelf, "Repaired alarm clock displays moving hands");
                await WalkTo(new Vector3(0,0,-.35f)); await WalkTo(new Vector3(-1.9f,0,-.35f)); await Use(power);
                rotation = blades.rotation; await Frames(12);
                Check(!Model(lamp).GetComponentInChildren<Light>().enabled && Quaternion.Angle(rotation, blades.rotation) < .1f,
                    "Disabled outlets stop light and fan without losing settings");
                Check(UseState(clock) == 3 && UseState(mug) == 2 && Water() == 0 && Stock() == 1, "Clock and brewed tea unaffected by power cut");
                await AimAppliance(ApplianceCollider(mug));
                return Report();
            }

            if (homeRoom)
            {
                var shelter = await WaitSettlement("Home");
                var game = (GameState)Field(shelter, "state");
                var hero = (SearchPlayer)Field(shelter, "player");
                var hud = Object.FindAnyObjectByType<SearchHud>();
                var fixtures = Object.FindObjectsByType<HomeFixture>();
                var parts = fixtures.ToDictionary(f => f.GetType().GetProperty("Kind", Members).GetValue(f).ToString());
                var door = GameObject.Find("Cupboard Door").GetComponent<Collider>();
                var drawer = GameObject.Find("Drawer Front").GetComponent<Collider>();
                var lightSwitch = GameObject.Find("Light Switch").GetComponent<Collider>();
                var powerSwitch = GameObject.Find("Power Switch").GetComponent<Collider>();
                var indicator = GameObject.Find("Power Indicator").GetComponent<Renderer>();
                var lamp = GameObject.Find("Bare Bulb").GetComponent<Light>();
                int Flags() => Convert.ToInt32(Field(Field(game, "current"), "homeRoom"));
                bool InMode(string mode) => Field(shelter, "mode").ToString() == mode;
                int PaintVertices() => Object.FindObjectsByType<MeshFilter>().Where(m => m.name == "Spray paint")
                    .Sum(m => m.sharedMesh.vertexCount);
                void FitPanel()
                {
                    Canvas.ForceUpdateCanvases();
                    foreach (var name in new[] { "heading", "subtitle", "body", "actions", "feedback" })
                    {
                        var label = (UnityEngine.UI.Text)Field(hud.Expedition, name);
                        Check(label.preferredHeight <= label.rectTransform.rect.height + 1, "Home panel fits: " + name);
                    }
                }

                async Task WalkTo(Vector3 point)
                {
                    for (int attempt = 0; attempt < 110; attempt++)
                    {
                        var remaining = Vector3.ProjectOnPlane(point - hero.transform.position, Vector3.up);
                        if (remaining.magnitude < .36f) break;
                        await AimAt(hero, hero.ViewCamera.transform.position + remaining);
                        await MoveKeys(Key.W, 8);
                    }
                    Check(Vector3.ProjectOnPlane(point-hero.transform.position, Vector3.up).magnitude < .40f &&
                        Mathf.Abs(hero.transform.position.y) < .20f,
                        $"Walk reached {point:F2}, player={hero.transform.position:F2}");
                }

                async Task AimFixture(Collider collider)
                {
                    var target = FindAim(hero.ViewCamera.transform.position, collider);
                    Check(target.HasValue, "Fixture visible: " + collider.name + DescribeAimFailure(hero,collider));
                    await AimAt(hero, target.Value);
                    Check(Physics.Raycast(hero.ViewCamera.transform.position,hero.ViewCamera.transform.forward,out var hit,2.5f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider == collider,
                        "Crosshair hits " + collider.name + DescribeAimFailure(hero, collider));
                }

                async Task Use(Collider collider)
                {
                    await AimFixture(collider);
                    await Tap(Key.E);
                }

                await Tap(Key.Enter);
                Check(InMode("Home") && game.Expedition == 5 && game.Home.Count == 2 && (bool)Field(Field(game, "current"), "hasAutoWasher"),
                    "Current home fixture loads inventory, washer and day");
                Check(parts.Count == 8 && parts.ContainsKey("Bed"), "Eight physical targets in Home, including the bed");
                FitPanel();
                if (phase == "resume")
                {
                    Check(Flags() == 11 && !lamp.enabled && !indicator.enabled, "Cold continuation restores lights, power and drawer");
                    var marks = Read(slot)["homePaint"].ToArray();
                    Check(marks.Any(mark => (int?)mark["fixture"] == 3) && PaintVertices() == marks.Length * 25,
                        "Old wall drawing and moving-panel paint both reload");
                    await Tap(Key.Tab);
                    Check(InMode("HomeWalk"), "Walking remains available after cold continuation");
                    await WalkTo(new Vector3(0,0,-.35f));
                    await WalkTo(new Vector3(-1.9f,0,-.35f));
                    await Use(drawer);
                    Check(Flags() == 3, "Restored drawer closes through physical input");
                    await Use(powerSwitch);
                    Check(Flags() == 1 && indicator.enabled, "Restored power circuit switches on");
                    await WalkTo(new Vector3(0,0,-.35f));
                    await WalkTo(new Vector3(0,0,2.0f));
                    await WalkTo(new Vector3(2.4f,0,3.0f));
                    await Use(lightSwitch);
                    Check(Flags() == 0 && lamp.enabled && GameObject.Find("Room Light").GetComponent<Light>().enabled,
                        "Restored room lighting switches on");
                    await Tap(Key.Tab);
                    await Tap(Key.M);
                    Check(InMode("Washer"), "Washer remains accessible after cold load");
                    return Report();
                }

                Check(Flags() == 0 && lamp.enabled && indicator.enabled && PaintVertices() == 25,
                    "Older slot defaults to working lighting and power, original wall mark restored");
                if (homePaintOnly)
                {
                    async Task PaintFloor()
                    {
                        await Tap(Key.R);
                        Check(InMode("Paint"), "Selected saved can equips in settlement");
                        if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
                        var eye = hero.ViewCamera.transform;
                        await AimAt(hero, eye.position + Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized - Vector3.up * 1.64f);
                        Check(Physics.Raycast(eye.position,eye.forward,out var hit,3f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) &&
                            hit.collider.name == "Floor", "The first raycast hit is the settlement floor");
                        await Click(1);
                        await Tap(Key.R);
                    }

                    await PaintFloor();
                    var floorMarks = Read(slot)["homePaint"].ToArray();
                    Check(floorMarks.Any(m => (int)m["color"] == 1) && floorMarks.Any(m => (int)m["color"] == 2 &&
                        (float)m["normal"]["y"] > .9f), "Existing ochre wall paint and new blue floor paint coexist");
                    await Tap(Key.Tab);
                    await WalkTo(new Vector3(0,0,-.35f));
                    await WalkTo(new Vector3(-1.9f,0,-.35f));
                    await Use(drawer);
                    Check(Flags() == 8, "Drawer opened before painting");
                    await Tap(Key.Tab);
                    await Tap(Key.R);
                    if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
                    await AimFixture(drawer);
                    await Click(1);
                    await Tap(Key.R);
                    Check(Read(slot)["homePaint"].Any(m => (int?)m["fixture"] == 4), "Drawer paint uses moving-part coordinates");
                    await Tap(Key.Tab);
                    await Use(drawer);
                    await Tap(Key.Tab);
                    var marks = Read(slot)["homePaint"].ToArray();
                    Check(Flags() == 0 && PaintVertices() == marks.Length * 25, "Closed drawer carries its paint mesh");
                    await Tap(Key.T);
                    await Tap(Key.Enter);
                    shelter = await WaitSettlement("Trader");
                    await UseTrader("Counter Top");
                    hero = (SearchPlayer)Field(shelter,"player");
                    Check(PaintVertices() == 0, "Home paint is unloaded during the trader visit");
                    await PaintFloor();
                    Check(PaintVertices() > 0 && Read(slot)["homePaint"].ToArray().SequenceEqual(marks, JToken.EqualityComparer),
                        "Painting at trader produces local marks without changing home paint");
                    await UseTrader("Door");
                    shelter = await WaitSettlement("Home");
                    Check(PaintVertices() == marks.Length * 25 && Read(slot)["homePaint"].ToArray().SequenceEqual(marks, JToken.EqualityComparer),
                        "Returning home replaces trader marks and restores all home surfaces");
                    return Report();
                }
                await Tap(Key.Tab);
                Check(InMode("HomeWalk") && VisibleText(homeRoomEnglish ? "Interact" : "Действие"), "Tab enters walking mode with controls");
                if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
                await WalkTo(new Vector3(2.4f,0,3.0f));
                await AimAt(hero, new Vector3(-.75f,1.02f,-3.15f));
                await Wait.Until(() => !ShaderUtil.anythingCompiling);
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "fd110-entry.png"));
                await Frames(3);
                await WalkTo(new Vector3(0,0,2.0f));
                await WalkTo(new Vector3(-2.01f,0,2.45f));
                await AimFixture(GameObject.Find("Utility Basin").GetComponent<Collider>());
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "fd110-wash.png"));
                await Frames(3);
                await WalkTo(new Vector3(0,0,2.0f));
                await WalkTo(new Vector3(0,0,-.35f));
                await WalkTo(new Vector3(2.1f,0,1.25f));
                var displayShelf = GameObject.Find("Display Shelving").GetComponentsInChildren<Collider>()
                    .Single(c => c.name == "Shelf" && Mathf.Abs(c.bounds.center.y - .98f) < .02f);
                await AimFixture(displayShelf);
                await WalkTo(new Vector3(0,0,-.35f));
                await WalkTo(new Vector3(-1.9f,0,-.35f));
                var position = door.transform.position;
                await AimFixture(door);
                Check(VisibleText(homeRoomEnglish ? "Open cabinet" : "Открыть дверцу"), "Localized door prompt");
                await Tap(Key.E);
                Check(Flags() == 4 && Vector3.Distance(position,door.transform.position) > .3f, "Door swings open and saves");
                if (homeRoomEnglish)
                {
                    await AimFixture(drawer);
                    Check(VisibleText("Open drawer"), "English drawer prompt is readable");
                    await WalkTo(new Vector3(0,0,-.35f));
                    await WalkTo(new Vector3(2.1f,0,-2.0f));
                    await AimFixture(GameObject.Find("Desk Top").GetComponent<Collider>());
                    await WalkTo(new Vector3(2.1f,0,1.25f));
                    var shelf = GameObject.Find("Display Shelving").GetComponentsInChildren<Collider>()
                        .Single(c => c.name == "Shelf" && Mathf.Abs(c.bounds.center.y - .98f) < .02f);
                    await AimFixture(shelf);
                    Check(GameObject.Find("Computer Outlet").GetComponentInChildren<Collider>() != null,
                        "Desk outlet and both fixed placement areas are accessible");
                    await Tap(Key.Tab);
                    Check(VisibleText("Explore shelter"), "English stock walking control");
                    FitPanel();
                    return Report();
                }

                var drawerPosition = drawer.transform.position;
                await Use(drawer);
                Check(Flags() == 12 && Vector3.Distance(drawer.transform.position, drawerPosition) > .3f,
                    "Drawer slides out and saves");
                await Use(powerSwitch);
                Check(Flags() == 14 && !indicator.enabled, "Socket strip switches off and indicator follows");
                var unchanged = File.ReadAllText(slot);
                await AimFixture(powerSwitch);
                using (new FileStream(Path.Combine(folder,"slot.pending"),FileMode.Create,FileAccess.ReadWrite,FileShare.None)) await Tap(Key.E);
                Check(Flags() == 14 && !indicator.enabled && File.ReadAllText(slot) == unchanged,
                    "Failed state write preserves socket state and saved slot");
                await Tap(Key.Tab);
                await Tap(Key.R);
                Check(InMode("Paint"), "Old spray paint remains usable in living area");
                if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
                await AimFixture(door);
                await Click(1);
                await Tap(Key.R);
                Check(Read(slot)["homePaint"].Any(mark => (int?)mark["fixture"] == 3), "Paint on moving door uses its own coordinates");
                await Tap(Key.Tab);
                await Use(door);
                Check(Flags() == 10 && Vector3.Distance(position, door.transform.position) < .01f,
                    "Door closes with painted mesh attached");
                await Use(GameObject.Find("Supply Crate").GetComponent<Collider>());
                Check(InMode("Supplies") && game.Expedition == 5, "Kitchen storage opens consolidated supplies without travel");
                await Tap(Key.Escape);
                await Tap(Key.DownArrow);
                await Tap(Key.Tab);
                await WalkTo(new Vector3(0,0,-.35f));
                await WalkTo(new Vector3(-1.9f,0,-3.35f));
                await AimFixture(parts["Bed"].transform.Find("Thin Mattress").GetComponent<Collider>());
                await WalkTo(new Vector3(0,0,-.35f));
                await AimAt(hero, new Vector3(-3.2f,.65f,-2.1f));
                await Wait.Until(() => !ShaderUtil.anythingCompiling);
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "gp110-living-area.png"));
                await Frames();
                await WalkTo(new Vector3(0,0,2.0f));
                await Use(GameObject.Find("Bench").GetComponent<Collider>());
                Check(InMode("Bench"), "Original workbench opens by aiming at it");
                await Tap(Key.Escape);
                await Tap(Key.M);
                Check(InMode("Washer"), "Purchased washer still opens with existing control");
                await Tap(Key.Escape);
                await Tap(Key.Tab);
                await WalkTo(new Vector3(2.4f,0,3.0f));
                await Use(GameObject.Find("Door").GetComponent<Collider>());
                Check(InMode("Departure"), "Original exit opens departure confirmation");
                await Tap(Key.Escape);
                Check(game.Expedition == 5 && game.Home.Count == 2, "Cancelled departure leaves day and stock intact");
                await Tap(Key.Tab);
                await Use(lightSwitch);
                Check(Flags() == 11 && !lamp.enabled && !GameObject.Find("Room Light").GetComponent<Light>().enabled,
                    "Wall switch turns off home lighting and saves");
                await Tap(Key.Tab);
                Check(GameObject.Find("Front Wall").GetComponent<Collider>().enabled && GameObject.Find("Ceiling").GetComponent<Collider>().enabled,
                    "Room perimeter and ceiling close previous open boundary");
                Check(game.Home.Count == 2 && game.Balance == 120 && game.Expedition == 5, "Furniture interactions do not charge money, consume goods or advance day");
                return Report();
            }

            if (fdDebtNotice)
            {
                var home = await WaitSettlement("Home");
                var game = (GameState)Field(home, "state");
                var snapshotType = Field(game, "current").GetType();
                var blockedPath = Path.Combine(folder, "slot.pending");
                string CopyText(string russian, string english) => debtEnglish ? english : russian;
                object Call(string method, params object[] args) => game.GetType().GetMethod(method, Members).Invoke(game, args);
                bool ReadState(string property) => (bool)game.GetType().GetProperty(property, Members).GetValue(game);
                long Day() => (long)game.GetType().GetProperty("Day", Members).GetValue(game);
                string Mode() => Field(home, "mode").ToString();
                bool PanelHas(string text) => new[] { "heading", "body", "actions" }.Any(name =>
                    ((UnityEngine.UI.Text)Field(Object.FindAnyObjectByType<SearchHud>().Expedition, name)).text.Contains(text));
                void CheckHidden()
                {
                    Check(!ReadState("DebtAvailable") && !ReadState("DebtNoticePending") &&
                        !PanelHas("5000000") && !PanelHas(CopyText("Долг", "Debt")) &&
                        !PanelHas(CopyText("Просрочка", "Overdue")), "Debt and arrears are hidden from the active panel.");
                }
                async Task UseFixture(string name, Vector3 position)
                {
                    await FocusHome((SearchPlayer)Field(home, "player"), name, position);
                    await Tap(Key.E);
                }

                async Task OpenDoor()
                {
                    await UseFixture("Door", new Vector3(2.4f, 0, 3f));
                    Check(Mode() == "Routes", "Door opens the available routes.");
                }

                async Task<SearchSession> Depart()
                {
                    await OpenDoor();
                    await Tap(Key.Enter);
                    Check(Mode() == "Departure", "The service-yard departure opens.");
                    if (game.Expedition < 5) CheckHidden();
                    await Tap(Key.Enter);
                    return await SearchReady();
                }
                async Task OpenReturn(SearchSession search)
                {
                    ((SearchPlayer)Field(search, "player")).Place((Transform)Field(search, "exit"));
                    await Frames();
                    await Tap(Key.E);
                    Check(Field(search, "mode").ToString() == "Return", "The exit opens return confirmation.");
                }
                void CheckNotice()
                {
                    Check(Mode() == "DebtNotice" && game.Expedition == 5 && Day() == 5 &&
                        ReadState("DebtNoticePending") && !ReadState("DebtAvailable") &&
                        PanelHas(CopyText("свежая царапина", "fresh scratch")) &&
                        PanelHas(CopyText("где тебя найти", "where to find you")) &&
                        PanelHas(CopyText("оборудование компании", "company's missing equipment")) &&
                        PanelHas(CopyText("600 ₽ до вылазки № 10", "600 ₽ before expedition #10")),
                        "The fifth return shows how the scratch leads the bank to the player and discloses the terms.");
                    Check(!(bool)Call("Sleep") && !(bool)Call("PayDebt", false) &&
                        !(bool)Call("TravelBetweenSettlements", RunLocation.Trader),
                        "Sleep, payment and leaving are blocked until the notice is read.");
                    Canvas.ForceUpdateCanvases();
                    var view = Object.FindAnyObjectByType<SearchHud>().Expedition;
                    foreach (var name in new[] { "heading", "body", "actions" })
                    {
                        var label = (UnityEngine.UI.Text)Field(view, name);
                        Check(label.preferredHeight <= label.rectTransform.rect.height + 1, "The incident text fits: " + name);
                    }
                }
                if (phase == "route")
                {
                    CheckHidden();
                    Check(!PanelHas(CopyText("миллионер", "millionaire")), "The opening does not reveal the hero's past.");
                    await Tap(Key.L);
                    Check(Mode() == "HomeWalk", "The debt key is inactive at the start.");
                    var draft = snapshotType.GetMethod("Copy", Members).Invoke(Field(game, "current"), null);
                    void Set(string name, object value) => snapshotType.GetField(name).SetValue(draft, value);
                    Set("expedition", 3);
                    Set("cash", 6000L);
                    Set("hasBag", true);
                    Set("food", 100);
                    Set("water", 100);
                    var boxed = (object)new HomeItem { expedition = 3, key = "radio-b" };
                    typeof(HomeItem).GetField("brandId", Members).SetValue(boxed, "radioolly");
                    var item = (HomeItem)boxed;
                    Set("home", new[] { item });
                    Check((bool)Call("Publish", draft), "Isolated home checkpoint with money and a saleable radio saved.");
                    Check(!(bool)Call("PayDebt", false) && !(bool)Call("PayDebt", true), "Both payment methods reject a hidden debt even with cash.");
                    await OpenDoor();
                    var routes = (System.Collections.IList)Field(home, "routes");
                    for (int i = 1; i < routes.Count; i++) await Tap(Key.DownArrow);
                    await Tap(Key.Enter);
                    await Tap(Key.Enter);
                    var trader = await WaitSettlement("Trader");
                    await UseTrader("Counter Top");
                    await Tap(Key.L);
                    Check(Field(trader, "mode").ToString() == "Trader", "The trader also keeps the debt command hidden.");
                    Check(game.Trade.Sell(game.Trade.Quote(item)) && Read(slot).Value<long>("debtRevenue") == 0,
                        "A real sale before the incident leaves debt revenue at zero.");
                    await Tap(Key.Escape);
                    await UseTrader("Door");
                    home = await WaitSettlement("Home");
                    var fourth = await Depart();
                    await OpenReturn(fourth);
                    await Tap(Key.Enter);
                    home = await WaitSettlement("Home");
                    Check(game.Expedition == 4 && Day() == 4 && Mode() == "HomeWalk", "The fourth return stays on day four.");
                    CheckHidden();
                    Check((bool)Call("Sleep"), "The next day opens after the ordinary fourth return.");
                    var fifth = await Depart();
                    Check(game.Expedition == 5 && Day() == 5 && !Read(slot)["debtArrears"].Any(),
                        "The fifth trip begins without debt or arrears.");
                    await OpenReturn(fifth);
                    var before = File.ReadAllText(slot);
                    using (new FileStream(blockedPath, FileMode.Create, FileAccess.ReadWrite, FileShare.None)) await Tap(Key.Enter);
                    Check(game.Location == RunLocation.Search && Field(fifth, "mode").ToString() == "Return" &&
                        File.ReadAllText(slot) == before && !ReadState("DebtNoticePending"),
                        "A rejected return write keeps the player in the yard without revealing the debt.");
                    await Tap(Key.Enter);
                    home = await WaitSettlement("Home");
                    Check(Mode() == "HomeWalk", "Return or continuation gives control at home.");
                    await UseFixture("Bank Letter", new Vector3(2f, 0, -2f));
                    CheckNotice();
                    Check(Read(slot).Value<int>("debtNotice") == 1 && Read(slot).Value<bool>("needsSleep"),
                        "The successful return persists the pending notice in the same slot write.");
                    if (!debtEnglish) return Report();
                }
                else
                {
                    Check(Mode() == "Continue" && ReadState("DebtNoticePending"), "Cold Play Mode restores the pending incident.");
                    await Tap(Key.Enter);
                    Check(Mode() == "HomeWalk", "Return or continuation gives control at home.");
                    await UseFixture("Bank Letter", new Vector3(2f, 0, -2f));
                    CheckNotice();
                }

                var pending = File.ReadAllText(slot);
                using (new FileStream(blockedPath, FileMode.Create, FileAccess.ReadWrite, FileShare.None)) await Tap(Key.Enter);
                Check(Mode() == "DebtNotice" && File.ReadAllText(slot) == pending && !ReadState("DebtAvailable"),
                    "A failed acknowledgement keeps the incident on screen and in the slot.");
                await Tap(Key.Enter);
                Check(Mode() == "Debt" && Day() == 5 && ReadState("DebtAvailable") && Read(slot).Value<int>("debtNotice") == 2,
                    "Acknowledging the notice opens the debt on day five.");
                var readNotice = File.ReadAllText(slot);
                Check(!(bool)Call("ReadDebtNotice") && File.ReadAllText(slot) == readNotice, "Acknowledgement cannot be committed twice.");
                if (debtEnglish) return Report();

                game.Dispose();
                Check((bool)Call("LoadSlot") && ReadState("DebtAvailable") && !ReadState("DebtNoticePending") && Day() == 5,
                    "Reopening the disk slot retains the acknowledgement and the evening.");
                Call("AcknowledgeResume");
                home.GetType().GetMethod("ShowStock", Members).Invoke(home, new object[] { null });
                Check(Mode() == "HomeWalk" && !PanelHas("свежая царапина"), "The incident does not replay after loading.");
                await UseFixture("Bank Letter", new Vector3(2f, 0, -2f));
                Check(Mode() == "Debt" && PanelHas("600 ₽") && PanelHas("выходом № 10"), "The first installment is accessible from the physical letter.");
                await Tap(Key.Escape);
                if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
                var homePlayer = (SearchPlayer)Field(home, "player");
                var bed = GameObject.Find("Thin Mattress").GetComponent<Collider>().bounds.center;
                var pose = new GameObject("Bed verification pose");
                pose.transform.position = new Vector3(bed.x + 1.2f, 0, bed.z);
                homePlayer.Place(pose.transform);
                Object.Destroy(pose);
                await Frames();
                await AimAt(homePlayer, bed);
                var camera = homePlayer.ViewCamera.transform;
                var found = Physics.Raycast(camera.position, camera.forward, out var hit, 2.5f);
                Check(found && hit.collider.GetComponentInParent<HomeFixture>()?.name == "Pallet Bed",
                    $"The sleep target is reachable: camera {camera.position}, aim {camera.forward}, target {bed}, first hit {hit.collider?.name}.");
                await Tap(Key.E);
                Check(Day() == 6 && game.Expedition == 5 && !Read(slot).Value<bool>("needsSleep") && ReadState("DebtAvailable"),
                    "Sleeping after the incident starts day six and keeps the bank terms.");
                var sixth = await Depart();
                Check(sixth != null && Day() == 6 && game.Expedition == 6 &&
                    Read(slot).Value<int>("debtNotice") == 2 && !Read(slot)["debtArrears"].Any(),
                    "The sixth expedition proceeds with the notice read and the first installment still in the future.");
                return Report();
            }

            if (debt)
            {
                var debtSearch = phase == "route" ? null : await SearchReady();
                var home = debtSearch == null ? await WaitSettlement("Home") : null;
                var game = (GameState)Field((Component)debtSearch ?? home, "state");
                var snapshotType = Field(game, "current").GetType();
                var publish = game.GetType().GetMethod("Publish", Members);
                var debtType = typeof(GameState).Assembly.GetType("TrashHunter.Debt", true);
                var installmentType = typeof(GameState).Assembly.GetType("TrashHunter.DebtInstallment", true);
                object Clone() => snapshotType.GetMethod("Copy", Members).Invoke(Field(game,"current"), null);
                void Set(object draft, string name, object value) => snapshotType.GetField(name).SetValue(draft, value);
                void MarkNoticeRead(object draft) =>
                    Set(draft, "debtNotice", Enum.Parse(snapshotType.GetField("debtNotice").FieldType, "Read"));
                void Write(object draft) => Check((bool)publish.Invoke(game,new[]{draft}), "Debt fixture saved: " + game.Error);
                long Number(string name) => Convert.ToInt64(Field(Field(game,"current"),name));
                bool Flag(string name) => (bool)Field(Field(game,"current"),name);
                bool Pay(bool full) => (bool)game.GetType().GetMethod("PayDebt",Members).Invoke(game,new object[]{full});
                bool DebtText(string russian, string english) => Object.FindAnyObjectByType<SearchHud>()
                    .GetComponentsInChildren<UnityEngine.UI.Text>()
                    .Any(label => label.text.IndexOf(debtEnglish ? english : russian, StringComparison.OrdinalIgnoreCase) >= 0);
                object DebtFixture(long remaining, long rate, long payment, long due, int expedition)
                {
                    var fixture = Activator.CreateInstance(snapshotType);
                    MarkNoticeRead(fixture);
                    Set(fixture, "debtRemaining", remaining);
                    Set(fixture, "debtRate", rate);
                    Set(fixture, "debtPayment", payment);
                    Set(fixture, "debtNextDue", due);
                    Set(fixture, "expedition", expedition);
                    Set(fixture, "debtArrears", Array.CreateInstance(installmentType, 0));
                    return fixture;
                }
                void Panel()
                {
                    Canvas.ForceUpdateCanvases();
                    var view = Object.FindAnyObjectByType<SearchHud>().Expedition;
                    foreach (var name in new[]{"heading","subtitle","body","actions","feedback"})
                    {
                        var label = (UnityEngine.UI.Text)Field(view,name);
                        Check(label.preferredHeight <= label.rectTransform.rect.height + 1, "Debt panel fits: " + name);
                    }
                }
                async Task RefreshHome()
                {
                    home = await WaitSettlement("Home");
                    home.GetType().GetMethod("ShowStock",Members).Invoke(home,new object[]{null});
                    await Frames();
                }
                async Task SleepAfterReturn()
                {
                    Check((bool)game.GetType().GetMethod("Sleep", Members).Invoke(game, null), "The saved sleep opens the next expedition.");
                    await RefreshHome();
                }
                async Task OpenDeparture()
                {
                    if (Field(home, "mode").ToString() == "HomeWalk")
                    {
                        await FocusHome((SearchPlayer)Field(home, "player"), "Door", new Vector3(2.4f, 0, 3f));
                        await Tap(Key.E);
                    }
                    Check(Field(home, "mode").ToString() == "Routes", "Door opens routes");
                    await Tap(Key.Enter);
                    Check(Field(home, "mode").ToString() == "Departure" &&
                        (Number("debtRemaining") == 0 ? DebtText("погашен", "paid") : DebtText("просроч", "overdue")),
                        "Departure shows debt and overdue amount");
                }
                async Task Go()
                {
                    await OpenDeparture();
                    await Tap(Key.Enter);
                    debtSearch = await SearchReady();
                    await Frames();
                }
                async Task Back()
                {
                    var hero = (SearchPlayer)Field(debtSearch,"player");
                    hero.Place((Transform)Field(debtSearch,"exit"));
                    await Frames();
                    await Tap(Key.E);
                    await Tap(Key.Enter);
                    home = await WaitSettlement("Home");
                    await Frames();
                }
                if (debtCalls)
                {
                    float Remaining() => (float)Field(Field(game, "current"), "debtCallSeconds");
                    string Stage() => Field(Field(game, "current"), "debtCall").ToString();
                    var delay = debtType.GetMethod("CallDelay", Members | BindingFlags.Static);
                    float Roll(int seed) => (float)delay.Invoke(null, new object[] {seed});
                    if (phase == "resume")
                    {
                        Check(Field(debtSearch,"mode").ToString() == "Continue" && Stage() == "Answered",
                            "Cold resume preserves the answered call.");
                        await Tap(Key.Enter);
                        Check(DebtText("Помнишь", "Remember") && Stage() == "Answered",
                            "Continue restores the line without answering again.");
                        await Tap(Key.Enter);
                        Check(Field(debtSearch,"mode").ToString() == "Search" && Stage() == "None" &&
                            Number("debtStrikes") == 0 && !Flag("debtBeaten"), "Resumed call ends without a penalty.");
                        await Back();
                        Check(Field(home,"mode").ToString() == "HomeWalk" && Remaining() == 0 && Stage() == "None",
                            "No further call on the same day after returning from the yard.");
                        var evening = Clone();
                        Set(evening, "debtCallSeconds", 80f);
                        Write(evening);
                        Check(Pay(true) && Remaining() == 0 && !Flag("debtCollectors"), "Full payment cancels a scheduled call.");
                        await SleepAfterReturn();
                        Check(Remaining() == 0 && Stage() == "None", "Cleared debt stays silent after sleep.");
                        return Report();
                    }

                    var rolls = Enumerable.Range(0, 10000).Select(Roll).ToArray();
                    var hits = rolls.Where(value => value > 0).ToArray();
                    Check(hits.Length is > 450 and < 550 && hits.Min() == 15 && hits.Max() == 120,
                        $"Daily calls on {hits.Length}/10000 seeds, range {hits.Min()}–{hits.Max()} seconds.");
                    var day14 = Clone();
                    MarkNoticeRead(day14);
                    Set(day14, "expedition", 13);
                    Set(day14, "debtNextDue", 14L);
                    Set(day14, "cash", 5000000L);
                    Set(day14, "hasBag", true);
                    Set(day14, "food", 100);
                    Set(day14, "water", 100);
                    Write(day14);
                    Check(Pay(true), "Paid off before transfer.");
                    await Go();
                    await Back();
                    Check(game.Expedition == 14 && !Flag("debtCollectors") && Stage() == "None" &&
                        Field(home, "mode").ToString() == "HomeWalk", "No call on paid-off fourteenth return.");

                    Write(day14);
                    Check(Pay(false), "Second installment paid on time.");
                    await Go();
                    await Back();
                    Check(Stage() == "Incoming" && !Read(slot)["debtArrears"].Any() &&
                        DebtText("Входящий вызов", "Incoming call"), "Transfer calls even when current.");
                    var incoming = File.ReadAllText(slot);
                    await Tap(Key.Escape);
                    using (new FileStream(Path.Combine(folder,"slot.pending"),FileMode.Create,FileAccess.ReadWrite,FileShare.None))
                        await Tap(Key.Enter);
                    Check(Stage() == "Incoming" && File.ReadAllText(slot) == incoming && game.Error != null,
                        "Escape and a rejected answer leave the call incoming.");
                    await Tap(Key.Enter);
                    Check(Stage() == "Answered" && DebtText("Пропустишь", "Miss a payment"), "On-time threat uses future tense.");
                    using (new FileStream(Path.Combine(folder,"slot.pending"),FileMode.Create,FileAccess.ReadWrite,FileShare.None))
                        await Tap(Key.Enter);
                    Check(Stage() == "Answered" && game.Error != null, "Failed hang-up keeps the line.");
                    await Tap(Key.Enter);
                    await Tap(Key.F5);
                    home = await WaitSettlement("Home");
                    Check(Stage() == "None" && Field(home,"mode").ToString() == "HomeWalk", "F5 does not replay the call.");

                    // Pick isolated run IDs for day 15, using the same seed function as Sleep.
                    var seedFor = game.GetType().GetMethod("SeedForExpedition", Members | BindingFlags.Static);
                    var evening14 = Clone();
                    foreach (var shouldRing in new[] { false, true })
                    {
                        var id = Enumerable.Range(1, 10000).Select(i => new Guid(i, 0, 0, new byte[8]).ToString("N"))
                            .First(value =>
                            {
                                var seconds = Roll((int)seedFor.Invoke(null, new object[] {value, 15}));
                                return shouldRing ? seconds >= 30 : seconds == 0;
                            });
                        Set(evening14, "runId", id);
                        Write(evening14);
                        await SleepAfterReturn();
                        Check((Remaining() > 0) == shouldRing, "Wake-up schedules expected call: " + shouldRing);
                    }
                    var scheduled = Read(slot).Value<float>("debtCallSeconds");
                    await Tap(Key.Escape);
                    var paused = Remaining();
                    await Frames(10);
                    Check(paused < scheduled && Remaining() == paused, "Timer advances during walking and stops in pause.");
                    await Tap(Key.Escape);
                    await Tap(Key.F5);
                    home = await WaitSettlement("Home");
                    Check(Read(slot).Value<float>("debtCallSeconds") < paused && Remaining() > 0, "F5 stores remaining time.");
                    await Go();
                    await Tap(Key.Tab);
                    Check((bool)Field(debtSearch,"bagOpen"), "Bag opens before call.");
                    var soon = Clone();
                    Set(soon, "debtCallSeconds", .05f);
                    Write(soon);
                    await Frames(12);
                    Check(Stage() == "None" && Remaining() == .05f, "Call leaves the open bag alone.");
                    await Tap(Key.Tab);
                    await Wait.Until(() => Stage() == "Incoming", because: "walking resumes the timer");
                    Check(DebtText("Входящий вызов", "Incoming call") && Read(slot).Value<int>("debtCall") != 0,
                        "Timed call reaches the yard and saves.");
                    await Tap(Key.Enter);
                    Check(Stage() == "Answered" && DebtText("Помнишь", "Remember"), "Reminder is distinct from the transfer.");
                    return Report();
                }
                if (phase == "route")
                {
                    foreach (var key in comfortKeys) PlayerPrefs.SetInt(key, 1);
                    Check(Number("debtRemaining") == 5000000 && Number("debtPayment") == 600 && Number("debtNextDue") == 10 && Number("debtNotice") == 0, "New run records an unrevealed debt and the first due date");
                    var legacyFolder = Path.Combine(folder, "format12");
                    Directory.CreateDirectory(legacyFolder);
                    var legacy = Read("AgentScripts/Fixtures/gp010-ContainerSearch.json");
                    legacy["format"] = 12;
                    foreach (var field in legacy.Properties().Where(p => p.Name.StartsWith("debt", StringComparison.Ordinal)).ToArray()) field.Remove();
                    var payload = legacy.ToString(Formatting.None);
                    using (var hash = System.Security.Cryptography.SHA256.Create())
                    {
                        var checksum = Convert.ToBase64String(hash.ComputeHash(System.Text.Encoding.UTF8.GetBytes(payload)));
                        File.WriteAllText(Path.Combine(legacyFolder, "slot.json"), new JObject { ["payload"] = payload, ["checksum"] = checksum }.ToString(Formatting.None));
                    }
                    Exception legacyError = null;
                    var legacySlot = game.GetType().GetMethod("OpenSlot", Members).Invoke(game, new object[] { legacyFolder });
                    try
                    {
                        legacySlot.GetType().GetMethod("Load", Members).Invoke(legacySlot, null);
                    }
                    catch (TargetInvocationException exception)
                    {
                        legacyError = exception.InnerException ?? exception;
                    }
                    finally
                    {
                        ((IDisposable)legacySlot).Dispose();
                    }
                    Check(legacyError?.GetType().Name == "UnsupportedFormat", "Format 12 slot is rejected without migration");
                    var capped = DebtFixture(1250, 600, 600, 10, 10);
                    debtType.GetMethod("Depart", BindingFlags.Static | Members).Invoke(null, new[]{capped});
                    Set(capped, "expedition", 14);
                    debtType.GetMethod("Depart", BindingFlags.Static | Members).Invoke(null, new[]{capped});
                    Check(Convert.ToInt64(Field(capped, "debtPayment")) == 50, "Last installment is capped by the remaining principal");
                    var duplicate = ((Array)Field(capped, "debtArrears")).GetValue(0);
                    var duplicateArrears = Array.CreateInstance(installmentType, 2);
                    duplicateArrears.SetValue(duplicate, 0);
                    duplicateArrears.SetValue(duplicate, 1);
                    Set(capped, "debtArrears", duplicateArrears);
                    Check(!(bool)debtType.GetMethod("Validate", BindingFlags.Static | Members).Invoke(null, new[]{capped}),
                        "Debt validation rejects duplicate arrears");
                    var draft = Clone();
                    MarkNoticeRead(draft);
                    Set(draft,"cash",10000L);
                    Set(draft,"expedition",9);
                    Set(draft,"hasBag",true);
                    Check(Number("food") == 0 && Number("water") == 0, "New game still starts at zero.");
                    var survivalType = typeof(GameState).Assembly.GetType("TrashHunter.Survival", true);
                    var consume = survivalType.GetMethod("Consume", Members | BindingFlags.Static);
                    Set(draft,"food",275);
                    Set(draft,"water",280);
                    foreach (var portion in new[] { "supply-crackers", "supply-water" })
                        consume.Invoke(null, new object[] {draft, portion, Type.Missing});
                    Check((int)Field(draft,"food") == 300 && (int)Field(draft,"water") == 300,
                        "A meal and a bottle clamp both reserves to 300.");
                    foreach (var (cash, expected) in new[] { (0L, 90), (320L, 150), (640L, 300) })
                    {
                        var aid = Clone();
                        Set(aid, "cash", cash);
                        Set(aid, "exhaustedStart", true);
                        Set(aid, "exhaustedReturns", 1);
                        survivalType.GetMethod("CompleteExpedition", Members | BindingFlags.Static).Invoke(null, new[] {aid});
                        Check((int)Field(aid,"food") == expected && (int)Field(aid,"water") == expected,
                            $"Medical aid restores both reserves to {expected} for {cash}.");
                    }
                    Set(draft,"debtRevenue",2000L);
                    var stockObject = (object)new HomeItem { expedition = 1, key = "radio-b" };
                    typeof(HomeItem).GetField("brandId", Members).SetValue(stockObject, "radioolly");
                    var stock = (HomeItem)stockObject;
                    Set(draft,"home",new[]{stock});
                    Set(draft,"hasHomePlayerPose",false);
                    Set(draft,"location",RunLocation.Trader);
                    Write(draft);
                    var sale = game.Trade.Quote(stock);
                    Check(sale.Price > 0 && game.Trade.Sell(sale), "Real sale of old stock succeeds");
                    var startingCash = game.Balance;
                    var revenueBeforeRoll = Number("debtRevenue");
                    Check(revenueBeforeRoll == 2000 + sale.Price && game.Home.Count == 0,
                        "Sale adds its actual price to the debt period revenue");
                    draft = Clone();
                    Set(draft,"location",RunLocation.Home);
                    Write(draft);
                    await RefreshHome();
                    Check(Read(slot).Value<int>("food") == 300 && Read(slot).Value<int>("water") == 300 &&
                        DebtText("Еда 300/300", "Food 300/300") && DebtText("Вода 300/300", "Water 300/300"),
                        "Home HUD and slot show the full reserves.");
                    var before = File.ReadAllText(slot);
                    await FocusHome((SearchPlayer)Field(home, "player"), "Bank Letter", new Vector3(2f, 0, -2f));
                    await Tap(Key.E);
                    Panel();
                    Check(DebtText("банк", "bank") && VisibleText("5000000"), "Read bank notice exposes the balance and terms");
                    await Tap(Key.Enter);
                    await Tap(Key.Escape);
                    Check(File.ReadAllText(slot) == before, "Cancel payment leaves all state unchanged");
                    await Tap(Key.Enter);
                    using (new FileStream(Path.Combine(folder,"slot.pending"),FileMode.Create,FileAccess.ReadWrite,FileShare.None)) await Tap(Key.Enter);
                    Check(File.ReadAllText(slot) == before && game.Balance == startingCash && Number("debtPayment") == 600, "Failed payment preserves cash and debt");
                    await Tap(Key.Enter);
                    await Tap(Key.Enter);
                    Check(game.Balance == startingCash - 600 && Number("debtRemaining") == 4999400 && Number("debtPayment") == 0, "Retry pays one entire installment toward principal");
                    Check(!Pay(false), "Cannot pay further future installments early");
                    await Tap(Key.Escape);
                    draft = Clone();
                    Write(draft);
                    await Go();
                    var expectedRate = Math.Max(600, (revenueBeforeRoll + 1) / 2);
                    Check(DebtText("Еда 280/300", "Food 280/300") && DebtText("Вода 275/300", "Water 275/300"),
                        "Yard HUD shows unchanged travel costs against 300.");
                    Check(game.Expedition == 10 && Number("debtRate") == expectedRate && Number("debtPayment") == expectedRate &&
                        Number("debtRevenue") == 0 && !Flag("debtBeaten"), "Period rolls once from actual sales and rounds half revenue upward");
                    await Back();
                    Check(!Flag("debtCollectors") && Number("debtNextDue") == 14, "The tenth return starts no collector pressure, and the next installment is due before expedition fourteen.");
                    draft = Clone();
                    Set(draft,"expedition",12);
                    Set(draft,"debtRevenue",200L);
                    Write(draft);
                    await SleepAfterReturn();
                    await Go();
                    Check(!Flag("debtCollectors") && !Read(slot)["debtArrears"].Any(), "Expedition thirteen is before the second due date.");
                    await Back();
                    Check(!Flag("debtCollectors") && Field(home,"mode").ToString() == "HomeWalk" &&
                        !DebtText("Неизвестный номер", "Unknown number"), "Thirteenth return stays with the bank without a call.");
                    await SleepAfterReturn();
                    await Go();
                    Check(game.Expedition == 14 && !Flag("debtCollectors") && !Flag("debtBeaten") &&
                        Number("debtNextDue") == 18 && Number("debtRate") == expectedRate &&
                        Read(slot)["debtArrears"].Single().Value<long>("due") == 14,
                        "The missed second installment is recorded at the bank and the rate does not decrease.");
                    await Back();
                    Check(Flag("debtCollectors") &&
                        Read(slot)["debtArrears"].Single().Value<long>("amount") == expectedRate,
                        "The fourteenth return transfers the outstanding debt and preserves bank arrears.");
                    Check(game.Home.Count == 0 && DebtText("Входящий вызов", "Incoming call") &&
                        DebtText("Ответить", "Answer") && !DebtText("Банк продал", "The bank sold"),
                        "Empty stock, no phone: incoming call precedes the threat.");
                    Panel();
                    var outstanding = Number("debtRemaining");
                    var balance = game.Balance;
                    await Tap(Key.Enter);
                    Check(DebtText("Банк продал", "The bank sold") && DebtText("Срок уже вышел", "already late") &&
                        DebtText("Положить трубку", "Hang up"), "Answer reveals the overdue threat.");
                    Panel();
                    await Tap(Key.Enter);
                    Check(Field(home,"mode").ToString() == "HomeWalk" && Number("debtRemaining") == outstanding &&
                        game.Balance == balance && Number("debtStrikes") == 0 && !Flag("debtBeaten"),
                        "Hanging up returns control without a charge or a strike.");
                    await SleepAfterReturn();
                    await OpenDeparture();
                    Panel();
                    Check(DebtText("банк продал", "bank sold") && DebtText("изобьют", "beating"),
                        "Transfer notice and first collector departure warning are intact");
                    before = File.ReadAllText(slot);
                    await Tap(Key.Escape);
                    Check(File.ReadAllText(slot) == before && Number("debtStrikes") == 0, "Cancel departure leaves day, schedule and series intact");
                    var scheduled = Clone();
                    Set(scheduled, "debtCallSeconds", 12f);
                    Write(scheduled);
                    await Go();
                    Check(game.Expedition == 15 && Flag("debtBeaten") && Number("debtStrikes") == 1 && Flag("debtEncounterPending"),
                        "First collector encounter is pending in the saved expedition");
                    var hero = (SearchPlayer)Field(debtSearch,"player");
                    var pitch = (float)Field(hero, "pitch");
                    var baseline = Quaternion.Euler(pitch, 0f, 0f);
                    var debtHud = Object.FindAnyObjectByType<SearchHud>();
                    var pair = (GameObject)Field(debtSearch, "collectors");
                    var remaining = (float)Field(Field(game, "current"), "debtCallSeconds");
                    Check(remaining > 0 && pair && pair.GetComponentsInChildren<SkinnedMeshRenderer>().Length == 2 &&
                        !pair.GetComponentInChildren<Collider>(), "Two visible collectors without gameplay collisions");
                    var encounterStart = (float)Field(debtSearch, "debtImpactStarted");
                    async Task Moment(float seconds, string label)
                    {
                        await Wait.Until(() => Time.unscaledTime - encounterStart >= seconds);
                        if (!debtEnglish) ScreenCapture.CaptureScreenshot(Path.Combine(folder, "collectors-" + label + ".png"));
                    }
                    await Moment(.45f, "pair");
                    var head = pair.transform.Find("Coat").GetComponentInChildren<SkinnedMeshRenderer>().bones.Single(b => b.name == "Head");
                    var neutral = head.forward.y;
                    await Moment(1.11f, "nod");
                    Check(head.forward.y < neutral - .15f, "The senior nods before either blow");
                    foreach (var hit in new[]{ (1.66f, "hand_r"), (2.26f, "hand_l") })
                    {
                        await Moment(hit.Item1, hit.Item2);
                        var hand = pair.transform.Find("Jacket").GetComponentInChildren<SkinnedMeshRenderer>().bones.Single(b => b.name == hit.Item2);
                        Check(Vector3.Distance(hand.position, hero.ViewCamera.transform.position) < .36f &&
                            Quaternion.Angle(hero.ViewCamera.transform.localRotation, baseline) > 4f, "Impact matches " + hit.Item2);
                    }
                    await Wait.Until(() => Quaternion.Angle(hero.ViewCamera.transform.localRotation, baseline) > 15f &&
                        ((UnityEngine.UI.Image)Field(debtHud, "exhaustionShade")).color.a > .4f, because: "first-person collector impact changes the view");
                    Check(Field(debtSearch,"mode").ToString() == "DebtImpact", "Collector encounter animates camera and dimming before search");
                    await Moment(3f, "fall");
                    await Wait.Until(() => Field(debtSearch,"mode").ToString() == "DebtEncounter", because: "collector encounter finishes");
                    Check((!pair || !pair.activeSelf) && (float)Field(Field(game,"current"),"debtCallSeconds") == remaining,
                        "Collectors leave and the encounter consumes no call delay");
                    Check(DebtText("Удар сбивает", "A blow knocks you down") && Quaternion.Angle(hero.ViewCamera.transform.localRotation, baseline) < .1f &&
                        hero.ViewCamera.transform.localPosition == (Vector3)Field(debtSearch,"preEncounterCameraPosition"),
                        "Encounter recap is shown after camera returns to its normal pose");
                    Panel();
                    before = File.ReadAllText(slot);
                    using (new FileStream(Path.Combine(folder,"slot.pending"),FileMode.Create,FileAccess.ReadWrite,FileShare.None)) await Tap(Key.Enter);
                    Check(Flag("debtEncounterPending") && Field(debtSearch,"mode").ToString() == "DebtEncounter" && File.ReadAllText(slot) == before,
                        "Failed encounter confirmation keeps the recap and pending save");
                    if (debtEnglish)
                    {
                        await Tap(Key.Enter);
                        Check(!Flag("debtEncounterPending") && Field(debtSearch,"mode").ToString() == "Search", "Successful confirmation opens search");
                    }
                    Check(Mathf.Approximately((float)Field(hero,"debtSpeedMultiplier"),.8f), "Walking and sprinting share debt multiplier");
                    return Report();
                }
                Check(game.Expedition == 15 && Flag("debtBeaten") && Flag("debtEncounterPending") && Number("debtStrikes") == 1, "Cold resume retains pending encounter and expedition");
                Check(Number("food") == 220 && Number("water") == 200, "Cold resume preserves reserves over 100.");
                var resumedHero = (SearchPlayer)Field(debtSearch,"player");
                var resumedHud = Object.FindAnyObjectByType<SearchHud>();
                var pendingSlot = File.ReadAllText(slot);
                var originalView = resumedHero.ViewCamera.transform.localRotation;
                var originalPosition = resumedHero.ViewCamera.transform.localPosition;
                for (int pass = 0; pass < 3; pass++)
                {
                    PlayerPrefs.SetInt(comfortKeys[0], pass == 1 ? 1 : 0);
                    PlayerPrefs.SetInt(comfortKeys[1], pass == 0 ? 1 : 0);
                    if (pass == 0) await Tap(Key.Enter);
                    else debtSearch.GetType().GetMethod("StartDebtEncounter", Members).Invoke(debtSearch, null);
                    await Frames();
                    if (pass == 2) break;
                    var replay = (GameObject)Field(debtSearch, "collectors");
                    var shade = (UnityEngine.UI.Image)Field(resumedHud, "exhaustionShade");
                    Check(replay && Field(debtSearch,"mode").ToString() == "DebtImpact", "Pending encounter plays with one effect enabled");
                    await Wait.Until(() => Time.unscaledTime - (float)Field(debtSearch,"debtImpactStarted") > 2.85f);
                    Check((pass == 0 ? shade.gameObject.activeSelf && shade.color.a > .4f : !shade.gameObject.activeSelf) &&
                        (pass == 0 ? Quaternion.Angle(originalView, resumedHero.ViewCamera.transform.localRotation) < .1f :
                            Quaternion.Angle(originalView, resumedHero.ViewCamera.transform.localRotation) > 40f), "Comfort effects are independent");
                    await Tap(Key.Escape);
                    Check(!replay && Field(debtSearch,"mode").ToString() == "DebtEncounter" && File.ReadAllText(slot) == pendingSlot &&
                        resumedHero.ViewCamera.transform.localPosition == originalPosition &&
                        Quaternion.Angle(originalView, resumedHero.ViewCamera.transform.localRotation) < .1f, "Skip restores camera and keeps the pending save");
                }
                Check(Field(debtSearch,"mode").ToString() == "DebtEncounter" && Field(debtSearch,"collectors") == null &&
                    resumedHero.ViewCamera.transform.localPosition == originalPosition && !((UnityEngine.UI.Image)Field(resumedHud,"exhaustionShade")).gameObject.activeSelf &&
                    Quaternion.Angle(resumedHero.ViewCamera.transform.localRotation, Quaternion.Euler((float)Field(resumedHero,"pitch"),0f,0f)) < .1f,
                    "Resume presents recap without animation or dimming when both comfort options are disabled");
                await Tap(Key.Enter);
                Check(!Flag("debtEncounterPending") && Field(debtSearch,"mode").ToString() == "Search" &&
                    Mathf.Approximately((float)Field(resumedHero,"debtSpeedMultiplier"),.8f), "Confirmation persists and debuff applies with effects disabled");
                await Back();
                Check(!Flag("debtBeaten") && Number("debtStrikes") == 1 && !GameObject.Find("Collectors(Clone)"),
                    "Home clears debuff and has no collectors but retains collector series");
                await SleepAfterReturn();
                await FocusHome((SearchPlayer)Field(home, "player"), "Door", new Vector3(2.4f, 0, 3f));
                await Tap(Key.E);
                var destinations = (System.Collections.IList)Field(home, "routes");
                for (int i = 1; i < destinations.Count; i++) await Tap(Key.DownArrow);
                await Tap(Key.Enter);
                Check(Field(home,"mode").ToString() == "Departure", "Trip to the trader is available.");
                await Tap(Key.Enter);
                var shopVisit = await WaitSettlement("Trader");
                var timed = Clone();
                Set(timed, "debtCallSeconds", .05f);
                Write(timed);
                await Wait.Until(() => Field(shopVisit,"mode").ToString() == "DebtCall", because: "call in the shop");
                Check(DebtText("Входящий вызов", "Incoming call"), "Trader walk yields to a scheduled call.");
                game.Dispose();
                Check((bool)game.GetType().GetMethod("LoadSlot", Members).Invoke(game, null) &&
                    Field(Field(game, "current"), "debtCall").ToString() == "Incoming", "Incoming stage reloads from disk.");
                game.GetType().GetMethod("AcknowledgeResume", Members).Invoke(game, null);
                await Tap(Key.Enter);
                Check(DebtText("Деньги так и не пришли", "Still no money"), "Late reminder reflects the unpaid installment.");
                await Tap(Key.Enter);
                Check(Field(shopVisit,"mode").ToString() == "TraderWalk" && Number("debtStrikes") == 1 &&
                    !Flag("debtBeaten"), "Shop control returns with the same strike and no new penalty.");
                await UseTrader("Door");
                home = await WaitSettlement("Home");
                var recovered = Clone();
                Set(recovered,"cash",10000L);
                Write(recovered);
                var recoveredPayment = Pay(false);
                Check(recoveredPayment && Number("debtStrikes") == 0, $"Paying all arrears interrupts collector series (paid={recoveredPayment}, cash={game.Balance}, strikes={Number("debtStrikes")}, location={game.Location}, error={game.Error})");
                var final = Clone();
                Set(final,"debtRemaining",50L);
                Set(final,"debtPayment",50L);
                Set(final,"cash",50L);
                Set(final,"debtRevenue",170L);
                Write(final);
                Check(Pay(false) && game.Balance == 0 && Number("debtRemaining") == 0 && Number("debtRevenue") == 0 &&
                    !Flag("debtCollectors") && (long)Read(slot)["debtRemaining"] == 0, "Ordinary last installment fully settles debt and persists");
                var lastArrear = Clone();
                Set(lastArrear,"debtRemaining",50L);
                Set(lastArrear,"cash",50L);
                Set(lastArrear,"debtCollectors",true);
                Set(lastArrear,"debtStrikes",1);
                var installment = Activator.CreateInstance(installmentType);
                installmentType.GetField("amount").SetValue(installment,50L);
                installmentType.GetField("due").SetValue(installment,14L);
                var arrears = Array.CreateInstance(installmentType,1);
                arrears.SetValue(installment,0);
                Set(lastArrear,"debtArrears",arrears);
                Write(lastArrear);
                Check(Pay(false) && game.Balance == 0 && Number("debtRemaining") == 0 && Number("debtStrikes") == 0 &&
                    !Flag("debtCollectors") && !Read(slot)["debtArrears"].Any(), "Paying the final arrear also clears all debt pressure and persists");
                Write(recovered);
                var cleared = Clone();
                Set(cleared,"cash",5000000L);
                Write(cleared);
                Check(Pay(true) && Number("debtRemaining") == 0 && Number("debtPayment") == 0 && Number("debtStrikes") == 0, "Full settlement clears debt pressure");
                Check(!Pay(false) && !Pay(true), "No unsupported zero or partial debt payment");
                var repeat = recovered;
                Set(repeat,"food",100);
                Set(repeat,"water",100);
                Write(repeat);
                await RefreshHome();
                await OpenDeparture();
                Check(DebtText("завершит игру", "ends the game"), "Second collector exit warns of saved game over");
                await Tap(Key.Escape);
                var unchanged = File.ReadAllText(slot);
                await OpenDeparture();
                using (new FileStream(Path.Combine(folder,"slot.pending"),FileMode.Create,FileAccess.ReadWrite,FileShare.None)) await Tap(Key.Enter);
                Check(game.AtHome && !Flag("debtDefeated") && game.Expedition == 15 && File.ReadAllText(slot) == unchanged, "Failed defeat write preserves prior home and day");
                await OpenDeparture();
                await Tap(Key.Enter);
                Check(game.AtHome && Flag("debtDefeated") && game.Expedition == 16 && DebtText("Игра окончена", "Game over"), "Second exit saves defeat before search");
                Panel();
                game.Dispose();
                Check((bool)game.GetType().GetMethod("LoadSlot",Members).Invoke(game,null), "Saved defeat reloads from disk");
                await RefreshHome();
                Check(VisibleText("Игра окончена"), "Continue returns to defeat screen");
                unchanged = File.ReadAllText(slot);
                await Tap(Key.N);
                await Tap(Key.Escape);
                Check(File.ReadAllText(slot) == unchanged && Flag("debtDefeated"), "Cancel new game preserves defeated slot");
                await Tap(Key.N);
                using (new FileStream(Path.Combine(folder,"slot.pending"),FileMode.Create,FileAccess.ReadWrite,FileShare.None)) await Tap(Key.Enter);
                Check(Flag("debtDefeated") && File.ReadAllText(slot) == unchanged, "Failed new-game write retains defeat");
                await Tap(Key.Enter);
                    Check(!Flag("debtDefeated") && game.Expedition == 0 && game.Balance == 0 && Number("debtRemaining") == 5000000, "Only confirmed successful new game replaces slot");
                    return Report();
                }

            if (shopEnglish)
            {
                var home = await WaitSettlement("Home");
                var game = (GameState)Field(home,"state");
                await Tap(Key.Enter);
                Check(game.Expedition == 5 && VisibleText("Day 6"), "Legacy v44 slot derives its current day");
                await Tap(Key.P);
                Check(VisibleText("Shop near the shelter") && VisibleText("Crackers") && VisibleText("Canned food") &&
                    VisibleText("Water bottle") && VisibleText("Stock 1/2"), "English shop labels and legacy stock");
                var view = Object.FindAnyObjectByType<SearchHud>().Expedition;
                Canvas.ForceUpdateCanvases();
                foreach (var name in new[] { "heading", "subtitle", "body", "actions", "feedback" })
                {
                    var label = (UnityEngine.UI.Text)Field(view,name);
                    Check(label.preferredHeight <= label.rectTransform.rect.height+1,"English shop fits: " + name);
                }
                await Tap(Key.DownArrow);
                await Tap(Key.Enter);
                Check(game.Balance == 40 && Read(slot)["supplies"].Count() == 2 && VisibleText("Day 6"),
                    "Can purchase same product and expedition as legacy portion");
                await Tap(Key.Enter);
                Check(game.Balance == 40 && VisibleText("Stock is full"),"English full-stock feedback");
                return Report();
            }

            if (healthEnglish)
            {
                var home = await WaitSettlement("Home");
                var game = (GameState)Field(home,"state");
                await Tap(Key.Enter);
                await Tap(Key.U);
                var hud = Object.FindAnyObjectByType<SearchHud>();
                var englishSupplyRows = (UnityEngine.UI.Text)Field(hud.Expedition,"body");
                Canvas.ForceUpdateCanvases();
                Check(VisibleText("Safe (0%)") && englishSupplyRows.preferredHeight <= englishSupplyRows.rectTransform.rect.height+1,"English risk row fits and legacy portion is safe");
                await Tap(Key.Escape);
                var current = Field(game,"current");
                var copy = current.GetType().GetMethod("Copy",Members).Invoke(current,null);
                foreach (var effect in new[] { ("poisonSeconds",20f), ("vomitSeconds",2f), ("hallucinationSeconds",6f), ("boostSeconds",15f) })
                    copy.GetType().GetField(effect.Item1).SetValue(copy,effect.Item2);
                Check((bool)game.GetType().GetMethod("Publish",Members).Invoke(game,new[]{copy}),"Controlled English effect fixture saved");
                await Frames();
                var needsText = (UnityEngine.UI.Text)Field(hud,"needs");
                Canvas.ForceUpdateCanvases();
                Check(VisibleText("Food poisoning") && VisibleText("Food hallucination") && VisibleText("Crackers: sprint") &&
                    needsText.preferredHeight <= needsText.rectTransform.rect.height+1,"English symptom and bonus labels fit HUD");
                await Tap(Key.Escape);
                var settingsText = (UnityEngine.UI.Text)Field(hud.Expedition,"actions");
                Canvas.ForceUpdateCanvases();
                Check(VisibleText("Hallucination audio") && VisibleText("Vomiting scene") && settingsText.preferredHeight <= settingsText.rectTransform.rect.height+1,
                    "English comfort controls fit the pause panel");
                return Report();
            }

            if (survival)
            {
                SearchSession yard = (health || shop) && phase == "resume" ? await SearchReady() : null;
                var shelter = yard == null ? await WaitSettlement("Home") : null;
                var game = (GameState)Field(yard != null ? (Component)yard : shelter, "state");
                SearchPlayer hero = yard == null ? null : (SearchPlayer)Field(yard, "player");
                if (fdTravel)
                {
                    if (phase == "route")
                    {
                        await Depart(Key.E);
                        var bag = (Collider)Field(yard, "starterBag");
                        hero.Place((Transform)Field(yard, "outside"));
                        await Frames();
                        await AimAt(hero, bag.bounds.center);
                        await Tap(Key.E);
                        await Consume("supply-crackers");
                        await Consume("supply-water");
                        await Return();

                        var original = File.ReadAllText(slot);
                        await Tap(Key.T);
                        Check(VisibleText("еда −10, вода −10"), "First visit previews the full debit.");
                        await Tap(Key.Escape);
                        Check(File.ReadAllText(slot) == original, "Cancelling leaves the day uncharged.");
                        await Tap(Key.T);
                        using (new FileStream(Path.Combine(folder, "slot.pending"), FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                            await Tap(Key.Enter);
                        Check(game.AtHome && File.ReadAllText(slot) == original && !string.IsNullOrEmpty(game.Error),
                            "Write failure preserves needs and the unpaid day.");
                        await Visit("еда −10, вода −10");
                        Check(Needs(35, 40) && Read(slot).Value<bool>("traderTripPaid"), "First confirmed visit debits and saves once.");
                        await LeaveTrader();
                        await Visit("Сегодня повторный визит");
                        Check(Needs(35, 40), "Same-day second visit costs zero.");
                        await LeaveTrader();
                        return Report();
                    }

                    await Tap(Key.Enter);
                    Check(VisibleText("День 1") && Needs(35, 40) && Read(slot).Value<bool>("traderTripPaid"),
                        "Cold resume restores the paid day at home.");
                    await Visit("Сегодня повторный визит");
                    await LeaveTrader();
                    Check(Needs(35, 40), "Cold resume does not introduce another charge.");
                    foreach (var (food, water) in new[] { (0, 40), (35, 0) })
                    {
                        SetNeeds(food, water);
                        await CheckBlocked();
                    }
                    SetNeeds(7, 30);
                    await SleepBetweenTrips();
                    Check(VisibleText("День 2") && !Read(slot).Value<bool>("traderTripPaid"), "Sleep opens a new billing day.");
                    await Visit("еда −7, вода −10");
                    Check(Needs(0, 20) && Read(slot).Value<bool>("traderTripPaid"), "First visit after sleep clamps the debit to available reserves.");
                    await LeaveTrader();
                    await CheckBlocked();
                    return Report();

                    async Task Visit(string price)
                    {
                        await Tap(Key.T);
                        Check(VisibleText(price), "Departure displays the current price: " + price);
                        await Tap(Key.Enter);
                        await WaitSettlement("Trader");
                    }

                    async Task LeaveTrader()
                    {
                        var previous = Read(slot);
                        await UseTrader("Door");
                        await WaitSettlement("Home");
                        Check(Needs(previous.Value<int>("food"), previous.Value<int>("water")), "Returning home is free, even at zero.");
                    }

                    void SetNeeds(int food, int water)
                    {
                        var snapshot = Field(game, "current");
                        var draft = snapshot.GetType().GetMethod("Copy", Members).Invoke(snapshot, null);
                        draft.GetType().GetField("food").SetValue(draft, food);
                        draft.GetType().GetField("water").SetValue(draft, water);
                        Check((bool)game.GetType().GetMethod("Publish", Members).Invoke(game, new[] { draft }), "Set controlled reserves.");
                    }

                    async Task CheckBlocked()
                    {
                        var before = File.ReadAllText(slot);
                        await Tap(Key.T);
                        Check(game.AtHome && VisibleText("Для поездки к старьёвщику") && File.ReadAllText(slot) == before,
                            "Zero in either reserve blocks the repeat even with the day paid.");
                        Check(!(bool)game.GetType().GetMethod("TravelBetweenSettlements", Members).Invoke(game, new object[] { RunLocation.Trader }),
                            "The state transaction also rejects the trip at zero.");
                    }
                }
                if (fdDay)
                {
                    if (phase == "resume") await Tap(Key.Enter);
                    await Frames();
                    if (phase == "route")
                    {
                        Check(game.Expedition == 0 && VisibleText("День 1"), "Day one begins at home.");
                        await AimAtBed(shelter);
                        var before = File.ReadAllText(slot);
                        Check(VisibleText("Сон доступен после вылазки"), "Bed explains the condition before the first trip.");
                        await Tap(Key.E);
                        Check(File.ReadAllText(slot) == before && VisibleText("День 1"), "The first trip cannot be skipped by sleeping.");
                        await Tap(Key.Tab);
                        await Depart(Key.E);
                        Check(game.Expedition == 1 && VisibleText("День 1") &&
                            !Read(slot).Value<bool>("exhaustedStart") && !VisibleText("Истощение"),
                            "First departure stays on day one and has no exhaustion even at zero.");
                        var bag = (Collider)Field(yard, "starterBag");
                        hero.Place((Transform)Field(yard, "outside"));
                        await Frames();
                        await AimAt(hero, bag.bounds.center);
                        await Tap(Key.E);
                        Check(game.HasBag, "Starter bag picked up.");
                        await Return();
                        shelter = await WaitSettlement("Home");
                    }

                    if (phase == "route" || !fdMorning)
                    {
                        var evening = Read(slot);
                        Check(game.AtHome && game.Expedition == 1 && VisibleText("День 1") &&
                            evening.Value<bool>("needsSleep") && !evening.Value<bool>("hasSold") &&
                            evening.Value<int>("exhaustedReturns") == 0 &&
                            Needs(0, 0) && game.Balance == 0 && game.Home.Count == 0 && !evening["supplies"].Any(),
                            "Empty return keeps day one and records the requirement to sleep, with zero needs, stock and cash.");
                        var canDepart = game.GetType().GetMethod("CanDepart", Members);
                        foreach (var yardKind in Enum.GetValues(canDepart.GetParameters()[0].ParameterType))
                            Check(!(bool)canDepart.Invoke(game, new[] { yardKind }), $"Evening blocks {yardKind}.");
                        var before = File.ReadAllText(slot);
                        await Tap(Key.E);
                        await Tap(Key.G);
                        await Tap(Key.Enter);
                        Check(game.AtHome && VisibleText("До следующей вылазки нужно поспать.") &&
                            File.ReadAllText(slot) == before, "Departure keys explain the limit without changing the slot.");
                        if (!fdMorning && phase == "route") return Report();

                        await AimAtBed(shelter);
                        Check(VisibleText("Спать до утра"), "Bed offers sleep after an empty return.");
                        using (new FileStream(Path.Combine(folder, "slot.pending"), FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                            await Tap(Key.E);
                        Check(File.ReadAllText(slot) == before && VisibleText("День 1") && !string.IsNullOrEmpty(game.Error),
                            "A failed sleep write leaves the day and departure lock intact.");
                        await Tap(Key.E);
                        var morning = Read(slot);
                        Check(morning.Value<int>("format") == Read("AgentScripts/Fixtures/gp070-departure.json").Value<int>("format") && !morning.Value<bool>("needsSleep") &&
                            morning.Value<long>("revision") == evening.Value<long>("revision") + 1 &&
                            game.Expedition == 1 && VisibleText("День 2") && Needs(0, 0) && game.Balance == 0,
                            "Sleep saves day two exactly once, with the same expedition count, needs and cash.");
                        before = File.ReadAllText(slot);
                        await Tap(Key.E);
                        Check(File.ReadAllText(slot) == before && VisibleText("День 2"), "Sleep cannot be repeated before another return.");
                        return Report();
                    }

                    Check(game.Expedition == 1 && VisibleText("День 2") && !Read(slot).Value<bool>("needsSleep"),
                        "Cold continuation at home restores the morning after sleep.");
                    await Depart(Key.E);
                    var recovery = Read(slot);
                    var foodId = FoodId();
                    Check(game.Expedition == 2 && VisibleText("День 2") && recovery.Value<bool>("recoverySupplies") &&
                        Find(foodId) != null && Find("supply-water") != null &&
                        recovery["world"].Where(item => (string)item["key"] == foodId || (string)item["key"] == "supply-water")
                            .All(item => (int)item["foodRisk"] == 0 && (int)item["foodEffect"] == 0),
                        "The next service-yard expedition starts on day two and provides safe food and water.");
                    await CheckFatigue(foodId);
                    Check(Read(slot).Value<int>("food") > 0 && Read(slot).Value<int>("water") > 0 && game.Balance == 0,
                        "Both needs recover through the available supplies without money.");
                    await Return();
                    Check(Read(slot).Value<bool>("needsSleep") && !Read(slot).Value<bool>("recoverySupplies") && VisibleText("День 2"),
                        "Second return closes departure on the same day and clears the recovery manifest marker.");
                    return Report();

                    async Task CheckFatigue(string meal)
                    {
                        var hud = Object.FindAnyObjectByType<SearchHud>();
                        var shade = (UnityEngine.UI.Image)Field(hud, "exhaustionShade");
                        var exertion = (AudioSource)Field(Field(yard, "feedback"), "exertion");
                        var controller = hero.GetComponent<CharacterController>();
                        var item = ((SearchItem[])Field(yard, "items")).Where(candidate => candidate.gameObject.activeSelf &&
                            candidate.Id != meal && candidate.Id != "supply-water")
                            .OrderBy(candidate => candidate.GetComponent<Rigidbody>().mass).First();
                        const string dim = "TrashHunter.ExhaustionDim", sway = "TrashHunter.Sway";
                        var preferences = new[] { dim, sway }.Select(key => (key, PlayerPrefs.HasKey(key), PlayerPrefs.GetInt(key))).ToArray();
                        try
                        {
                            PlayerPrefs.SetInt(dim, 1);
                            PlayerPrefs.SetInt(sway, 1);
                            await Frames();
                            Check(Read(slot).Value<bool>("exhaustedStart") && shade.gameObject.activeSelf && !exertion.isPlaying &&
                                exertion.clip != null && !HasRoll(), "Late zero-reserve departure shows the optional shade without idle sway or breath.");
                            var fatiguedPull = GripForce();
                            var fatiguedWalk = await MovementSpeed(false);
                            var fatiguedSprint = await MovementSpeed(true, checkAudio: true);
                            Check(!HasRoll(), "Sprinting exhausted leaves the camera level.");
                            await Tap(Key.Escape);
                            Check(!exertion.isPlaying, "Pausing stops the exertion sound.");
                            await Tap(Key.D);
                            Check(!shade.gameObject.activeSelf && Read(slot).Value<bool>("exhaustedStart"),
                                "Disabling darkness leaves the fatigue state intact.");
                            await Tap(Key.Escape);
                            await Consume(meal);
                            Check(Read(slot).Value<bool>("exhaustedStart") && !shade.gameObject.activeSelf,
                                "Food alone leaves the effect when water is still zero.");
                            await Consume("supply-water");
                            Check(!Read(slot).Value<bool>("exhaustedStart") && !exertion.isPlaying && !HasRoll(),
                                "Both needs replenished clears fatigue, breath and camera effects.");
                            var restedPull = GripForce();
                            var restedWalk = await MovementSpeed(false);
                            var restedSprint = await MovementSpeed(true);
                            Check(Mathf.Abs(fatiguedWalk - restedWalk) < .1f && restedWalk > 2f &&
                                Mathf.Abs(fatiguedSprint / restedSprint - .8f) < .03f && restedSprint > restedWalk,
                                $"Measured walk {fatiguedWalk:F2}/{restedWalk:F2} and sprint {fatiguedSprint:F2}/{restedSprint:F2} m/s.");
                            Check(fatiguedPull > 0f && Mathf.Abs(fatiguedPull / restedPull - .72f) < .04f &&
                                !exertion.isPlaying, $"Same grip measured {fatiguedPull:F1}/{restedPull:F1} N horizontally.");
                        }
                        finally
                        {
                            foreach (var (key, existed, value) in preferences)
                            {
                                if (existed) PlayerPrefs.SetInt(key, value);
                                else PlayerPrefs.DeleteKey(key);
                            }
                            PlayerPrefs.Save();
                        }

                        bool HasRoll() => Mathf.Abs(Mathf.DeltaAngle(0f, hero.ViewCamera.transform.localEulerAngles.z)) > .1f;

                        async Task<float> MovementSpeed(bool sprint, bool checkAudio = false)
                        {
                            hero.Place((Transform)Field(yard, "outside"));
                            hero.transform.Rotate(0f, 180f, 0f);
                            await Frames();
                            InputSystem.QueueStateEvent(keyboard, sprint ?
                                new KeyboardState(Key.W, Key.LeftShift) : new KeyboardState(Key.W));
                            await Frames(5);
                            var velocity = controller.velocity;
                            if (checkAudio)
                            {
                                await Wait.Until(() => exertion.isPlaying, because: "exertion audio starts during a sustained exhausted sprint");
                                Check(exertion.clip.length > .5f && exertion.time < exertion.clip.length,
                                    "The imported exertion clip plays during real sprint input.");
                            }
                            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                            await Frames();
                            return new Vector2(velocity.x, velocity.z).magnitude;
                        }

                        float GripForce()
                        {
                            hero.Place((Transform)Field(yard, "outside"));
                            var camera = hero.ViewCamera.transform;
                            var body = item.GetComponent<Rigidbody>();
                            var position = body.position;
                            var velocity = body.linearVelocity;
                            var sessionType = yard.GetType();
                            var itemType = item.GetType();
                            var take = itemType.GetMethod("TakeInHand", Members);
                            var restore = itemType.GetField("<IsHeld>k__BackingField", Members);
                            var restoreWorld = itemType.GetField("<HeldInWorld>k__BackingField", Members);
                            var heldField = sessionType.GetField("held", Members);
                            var gripDistance = sessionType.GetField("holdDistance", Members);
                            var beforeDistance = gripDistance.GetValue(yard);
                            var beforeForce = body.GetAccumulatedForce();
                            try
                            {
                                take.Invoke(item, new object[] { true });
                                heldField.SetValue(yard, item);
                                gripDistance.SetValue(yard, 2f);
                                body.position = camera.TransformPoint(new Vector3(1.24f, -.12f, 2f));
                                body.linearVelocity = Vector3.zero;
                                sessionType.GetMethod("FixedUpdate", Members).Invoke(yard, null);
                                var force = body.GetAccumulatedForce() - beforeForce;
                                return Mathf.Abs(Vector3.Dot(force, camera.right));
                            }
                            finally
                            {
                                body.AddForce(beforeForce - body.GetAccumulatedForce());
                                body.position = position;
                                body.linearVelocity = velocity;
                                heldField.SetValue(yard, null);
                                gripDistance.SetValue(yard, beforeDistance);
                                restore.SetValue(item, false);
                                restoreWorld.SetValue(item, false);
                            }
                        }
                    }
                }
                if (shop)
                {
                    var type = Field(game,"current").GetType();
                    var publish = game.GetType().GetMethod("Publish", Members);
                    var buy = game.GetType().GetMethod("BuySupply", Members);
                    bool DayIs(int day) => VisibleText("День " + day);
                    JArray Stock() => (JArray)Read(slot)["supplies"];
                    bool Safe(JToken portion) => (int)portion["risk"] == 0 && (int)portion["effect"] == 0;
                    void CheckPanel()
                    {
                        var hud = Object.FindAnyObjectByType<SearchHud>();
                        Canvas.ForceUpdateCanvases();
                        foreach (var name in new[] { "heading", "subtitle", "body", "actions", "feedback" })
                        {
                            var label = (UnityEngine.UI.Text)Field(hud.Expedition,name);
                            Check(label.preferredHeight <= label.rectTransform.rect.height+1,"Shop text fits: " + name);
                        }
                        var needs = (UnityEngine.UI.Text)Field(hud,"needs");
                        Check(needs.preferredHeight <= needs.rectTransform.rect.height+1,"Day and needs fit HUD");
                    }
                    if (phase == "route")
                    {
                        await Frames();
                        Check(DayIs(1) && Needs(0,0) && game.Balance == 0,"First day begins at home without funds or supplies");
                        var initial = File.ReadAllText(slot);
                        await Tap(Key.P);
                        Check(VisibleText("Магазин у убежища") && VisibleText("Недостаточно денег") && DayIs(1),"Shop accessible before first trip and at zero needs");
                        CheckPanel();
                        await Tap(Key.Enter);
                        Check(!(bool)buy.Invoke(game,new object[]{"supply-water"}) && File.ReadAllText(slot) == initial,"No money: no purchase or write");
                        await Tap(Key.Escape);
                        await Tap(Key.E);
                        await Tap(Key.Escape);
                        Check(DayIs(1) && File.ReadAllText(slot) == initial,"Cancel shop and departure leaves day and slot unchanged");
                        await Depart(Key.E);
                        Check(DayIs(1),"First confirmed departure stays on day one");
                        var bag = (Collider)Field(yard,"starterBag");
                        hero.Place((Transform)Field(yard,"outside"));
                        await Frames();
                        await AimAt(hero,bag.bounds.center);
                        await Tap(Key.E);
                        Check(game.HasBag,"Starter bag acquired");
                        await Tap(Key.E);
                        await PackSupply("supply-crackers",0,0);
                        await Return();
                        Check(DayIs(1) && Needs(0,0) && Stock().Count == 1 && (int)Stock()[0]["purchase"] == 0,
                            "Return preserves day and found portion identity");

                        var draft = type.GetMethod("Copy",Members).Invoke(Field(game,"current"),null);
                        type.GetField("cash").SetValue(draft,700L);
                        Check((bool)publish.Invoke(game,new[]{draft}),"Controlled funds saved after first expedition");
                        var before = File.ReadAllText(slot);
                        await Tap(Key.P);
                        await Tap(Key.Escape);
                        Check(File.ReadAllText(slot) == before && Needs(0,0),"Browse and cancel consumes no resources");
                        await Tap(Key.P);
                        using (new FileStream(Path.Combine(folder,"slot.pending"),FileMode.Create,FileAccess.ReadWrite,FileShare.None))
                            await Tap(Key.Enter);
                        Check(game.Balance == 700 && Stock().Count == 1 && File.ReadAllText(slot) == before && game.Error != null,
                            "Failed purchase preserves cash, stock and day");
                        await Tap(Key.Enter);
                        Check(game.Balance == 600 && Stock().Count == 2 &&
                            Stock().All(p => (string)p["id"] == "supply-crackers" && (int)p["risk"] == 0) &&
                            Stock().Where(p => (int)p["purchase"] > 0).All(Safe) &&
                            Stock().Select(p => (int)p["purchase"]).Distinct().Count() == 2 && Needs(0,0) && DayIs(1),
                            "Retry buys one safe cracker alongside identical found portion");
                        before = File.ReadAllText(slot);
                        await Tap(Key.Enter);
                        Check(VisibleText("Запас полон") && File.ReadAllText(slot) == before && !(bool)buy.Invoke(game,new object[]{"supply-water"}),
                            "Full stock blocks purchase without a write");
                        await Tap(Key.Escape);
                        await Tap(Key.U);
                        await Tap(Key.Enter);
                        Check(Needs(45,0) && Stock().Count == 1, "Consume found portion separately");
                        await Tap(Key.Escape);
                        await Tap(Key.P);
                        await Tap(Key.Enter);
                        Check(game.Balance == 500 && Stock().Count == 2 && Stock().All(p => (int)p["purchase"] > 0) &&
                            Stock().Select(p => (int)p["purchase"]).Distinct().Count() == 2, "Two purchased identical portions coexist");
                        await Tap(Key.Escape);
                        draft = type.GetMethod("Copy",Members).Invoke(Field(game,"current"),null);
                        type.GetField("water").SetValue(draft,50);
                        type.GetField("exhaustedReturns").SetValue(draft,0);
                        Check((bool)publish.Invoke(game,new[]{draft}),"Prepared departure with positive needs");
                        await Tap(Key.T);
                        await Tap(Key.Enter);
                        await WaitSettlement("Trader");
                        Check(DayIs(1) && Needs(35,40),"Trader visit preserves day and charges usual needs");
                        Check(!(bool)buy.Invoke(game,new object[]{"supply-water"}),"Purchases unavailable at trader");
                        await UseTrader("Door");
                        await WaitSettlement("Home");
                        Check(DayIs(1),"Trader return preserves day");
                        await SleepBetweenTrips();
                        Check(DayIs(2),"Sleep advances the day");
                        before = File.ReadAllText(slot);
                        await Tap(Key.G);
                        using (new FileStream(Path.Combine(folder,"slot.pending"),FileMode.Create,FileAccess.ReadWrite,FileShare.None))
                            await Tap(Key.Enter);
                        Check(game.AtHome && game.Expedition == 1 && File.ReadAllText(slot) == before,"Failed departure keeps day and purchases");
                        // Failed scene preparation returns to Home; reopen the confirmation if needed.
                        shelter = await WaitSettlement("Home");
                        if (Field(shelter,"mode").ToString() == "Departure") await Tap(Key.Escape);
                        await Depart(Key.G);
                        Check(DayIs(2) && Stock().Count == 2,"Confirmed next yard stays on day two with two purchased portions");
                        return Report();
                    }

                    Check(game.Expedition == 2 && Stock().Count == 2 && Stock().All(Safe) && Stock().Select(p => (int)p["purchase"]).Distinct().Count() == 2,
                        "Cold resume retains day and two separately identified safe purchases");
                    await Tap(Key.Enter);
                    Check(DayIs(2),"Resuming an active expedition does not advance day");
                    await Return();
                    Check(DayIs(2),"Return from resumed day leaves date unchanged");
                    await Tap(Key.U);
                    var food = (int)Read(slot)["food"];
                    await Tap(Key.Enter);
                    Check((int)Read(slot)["food"] == Math.Min(300,food+45) && Stock().Count == 1, "One purchased cracker consumed safely");
                    await Tap(Key.Delete);
                    Check(Stock().Count == 0,"Remaining identical purchase can be discarded separately");
                    await Tap(Key.Escape);
                    await Tap(Key.P);
                    await Tap(Key.DownArrow);
                    await Tap(Key.Enter);
                    await Tap(Key.DownArrow);
                    await Tap(Key.Enter);
                    Check(game.Balance == 340 && Stock().Count == 2 && Stock().All(Safe) &&
                        (string)Stock()[0]["id"] == "supply-can" && (string)Stock()[1]["id"] == "supply-water" && DayIs(2),
                        "Canned food and water each cost 80 and preserve day");
                    CheckPanel();
                    return Report();
                }
                if (health)
                {
                    var type = Field(game,"current").GetType();
                    var publish = game.GetType().GetMethod("Publish", Members);
                    var copy = type.GetMethod("Copy", Members);
                    var returnHome = game.GetType().GetMethod("ReturnHome", Members);
                    var validate = game.GetType().GetMethod("Validate", Members);
                    object Clone() => copy.Invoke(Field(game,"current"),null);
                    void Set(object snapshot, string key, object value) => type.GetField(key).SetValue(snapshot,value);
                    void Write(object snapshot) => Check((bool)publish.Invoke(game,new[]{snapshot}), "Controlled snapshot saved: " + game.Error);
                    float Remaining(string key) => (float)Field(Field(game,"current"),key);
                    JToken Portion() => Read(slot)["world"].Single(row => (string)row["key"] == FoodId());

                    if (phase == "route")
                    {
                        // The third trip triggers aid. The fourth serves the controlled poisoning.
                        int seed = Enumerable.Range(1,100000).First(s =>
                        {
                            var third = new System.Random(unchecked((s + 3 * 1009) ^ 0x19082026));
                            if (third.Next(100) < 90) return false;
                            var fourth = new System.Random(unchecked((s + 4 * 1009) ^ 0x19082026));
                            var risk = fourth.Next(100);
                            return risk >= 70 && fourth.Next(100) < (risk >= 90 ? 80 : 30) && fourth.Next(3) == 0;
                        });
                        var start = Clone();
                        Set(start,"runId",new Guid(seed,0,0,new byte[8]).ToString("N"));
                        Write(start);
                        await Depart(Key.E);
                        Check((int)Portion()["foodRisk"] == 0 && (int)Read(slot)["world"].Single(row => (string)row["key"] == "supply-water")["foodRisk"] == 0,
                            "First meal and water are safe");
                        var survivalType = typeof(GameState).Assembly.GetType("TrashHunter.Survival");
                        var assign = survivalType.GetMethod("AssignFoodRisks",Members | BindingFlags.Static);
                        var consume = survivalType.GetMethod("Consume",Members | BindingFlags.Static);
                        var sample = Clone();
                        Set(sample,"expedition",2);
                        var world = (Array)Field(sample,"world");
                        var risks = new int[3];
                        var poison = new int[3];
                        int boosts = 0;
                        for (int i = 0; i < 10000; i++)
                        {
                            Set(sample,"pileSeed",unchecked(i*1597334677));
                            var result = (Array)assign.Invoke(null,new object[]{sample,world.Clone()});
                            var meal = result.Cast<object>().Single(row => (string)Field(row,"key") == "supply-crackers");
                            var risk = Convert.ToInt32(Field(meal,"foodRisk"));
                            var effect = Convert.ToInt32(Field(meal,"foodEffect"));
                            risks[risk]++;
                            if ((effect & 1) != 0) poison[risk]++;
                            if (effect == 4) boosts++;
                            if (Convert.ToInt32(Field(result.Cast<object>().Single(row => (string)Field(row,"key") == "supply-water"),"foodRisk")) != 0)
                                throw new InvalidOperationException("Water cannot be risky");
                        }
                        Check(Math.Abs(risks[0]-7000)<200 && Math.Abs(risks[1]-2000)<150 && Math.Abs(risks[2]-1000)<150 &&
                            poison[0] == 0 && Math.Abs((double)poison[1]/risks[1]-.3)<.05 && Math.Abs((double)poison[2]/risks[2]-.8)<.06 && boosts>1000,
                            $"10,000 deterministic food rolls: risks {string.Join("/",risks)}, poison {string.Join("/",poison)}, boosts {boosts}");
                        var recovery = Clone();
                        Set(recovery,"exhaustedReturns",1);
                        Set(recovery,"water",1);
                        Set(recovery,"food",0);
                        consume.Invoke(null,new[]{recovery,"supply-crackers",Enum.ToObject(Field(world.GetValue(0),"foodEffect").GetType(),4)});
                        Check((int)Field(recovery,"exhaustedReturns") == 0 && !(bool)Field(recovery,"exhaustedStart") &&
                            (float)Field(recovery,"boostSeconds") == 15f,"Replenishing both needs resets series; safe cracker bonus lasts 15 seconds");
                        var present = hero.GetType().GetMethod("PresentSurvival",Members);
                        var speed = hero.GetType().GetProperty("FoodSpeedMultiplier",Members);
                        present.Invoke(hero,new[]{recovery,(object)false,false});
                        Check(Mathf.Approximately((float)speed.GetValue(hero),1.2f),"Player sprint multiplier includes the cracker bonus");
                        survivalType.GetMethod("Tick",Members|BindingFlags.Static).Invoke(null,new[]{recovery,(object)15f});
                        present.Invoke(hero,new[]{recovery,(object)false,false});
                        Check(Mathf.Approximately((float)speed.GetValue(hero),1f),"Sprint multiplier returns to normal after expiration");
                        var bag = (Collider)Field(yard,"starterBag");
                        hero.Place((Transform)Field(yard,"outside"));
                        await Frames();
                        await AimAt(hero,bag.bounds.center);
                        await Tap(Key.E);
                        Check(game.HasBag,"Starter bag acquired");
                        await Return();
                        Check((int)Read(slot)["exhaustedReturns"] == 0 && game.Balance == 0 && Needs(0,0), "The empty first trip does not start the aid series.");
                        var partialCash = Clone();
                        Set(partialCash,"cash",300L);
                        Write(partialCash);
                        await SleepBetweenTrips();
                        await Depart(Key.G);
                        await Return();
                        Check((int)Read(slot)["exhaustedReturns"] == 1 && game.Balance == 300 && Needs(0,0), "The first later exhausted return starts the series.");
                        await SleepBetweenTrips();
                        await Depart(Key.G);
                        Check((int)Portion()["foodRisk"] == 2, "Generator selected a spoiled portion");
                        await AimSupply(FoodId());
                        Check(VisibleText("Следы порчи упаковки") && !VisibleText("Испорченная (80%)"),"External signs conceal exact risk");
                        await PackSupply(FoodId(),0,0);
                        await PackSupply("radio-b",3,0);
                        var pending = Clone();
                        foreach (var cash in new[] { 0L, 1200L })
                        {
                            var draft = copy.Invoke(pending,null);
                            Set(draft,"cash",cash);
                            Set(draft,"food",210);
                            Write(draft);
                            var before = File.ReadAllText(slot);
                            using (new FileStream(Path.Combine(folder,"slot.pending"),FileMode.Create,FileAccess.ReadWrite,FileShare.None))
                                Check(!(bool)returnHome.Invoke(game,new object[]{game.Expedition}),"Aid return rejects a failed slot write");
                            Check(File.ReadAllText(slot) == before && game.Balance == cash && game.Bag.Count == 2,"Failed aid keeps cash, cargo and series");
                            Check((bool)returnHome.Invoke(game,new object[]{game.Expedition}),"Controlled return publishes aid");
                            Check(Needs(cash == 0 ? 210 : 300,cash == 0 ? 90 : 300) && game.Balance == Math.Max(0,cash-640) &&
                                game.Home.Count == 1 && Read(slot)["supplies"].Count() == 1 && (int)Read(slot)["exhaustedReturns"] == 0,
                                "Aid floors needs, preserves cargo and charges once (cash " + cash + ")");
                            Check(!(bool)returnHome.Invoke(game,new object[]{game.Expedition}),"Repeated return cannot charge twice");
                            Write(copy.Invoke(pending,null));
                        }
                        await Return();
                        Check(Needs(141,141) && game.Balance == 0 && game.Home.Count == 1 && (int)Read(slot)["medicalAidPaid"] == 300 &&
                            (int)Read(slot)["exhaustedReturns"] == 0, "Partial aid through normal return retains loot and resets series");
                        Check(VisibleText("Медпомощь"),"Home shows aid receipt");
                        await Tap(Key.U);
                        Check(VisibleText("Испорченная (80%)"),"Home discloses actual risk of the same portion");
                        var riskRows = (UnityEngine.UI.Text)Field(Object.FindAnyObjectByType<SearchHud>().Expedition,"body");
                        Canvas.ForceUpdateCanvases();
                        Check(riskRows.preferredHeight <= riskRows.rectTransform.rect.height+1,"Risk label fits the supplies view");
                        await Tap(Key.Escape);
                        await SleepBetweenTrips();
                        await Depart(Key.G);
                        Check((int)Portion()["foodEffect"] == 3,"Real risky meal has the controlled hidden outcome");
                        var old = Read(slot);
                        old["pileGeneratorVersion"] = 44;
                        foreach (var row in old["world"])
                        {
                            ((JObject)row).Remove("foodRisk");
                            ((JObject)row).Remove("foodEffect");
                        }
                        Check((bool)validate.Invoke(game,new[]{JsonUtility.FromJson(old.ToString(Formatting.None),type)}),"Existing v44 manifest remains valid with default safe portions");
                        var id = FoodId();
                        var foodBefore = (int)Read(slot)["food"];
                        var waterBefore = (int)Read(slot)["water"];
                        await Consume(id);
                        Check(Needs(Math.Min(300,foodBefore+(id == "supply-crackers" ? 45 : 25)),waterBefore) && Remaining("poisonSeconds") > 0 &&
                            Remaining("vomitSeconds") > 0 && Remaining("hallucinationSeconds") > 0,"Poisoning replenishes and preserves both needs during vomiting");
                        Check(VisibleText("Пищевое отравление") && VisibleText("Пищевая галлюцинация"),"HUD identifies effects through text");
                        await Tap(Key.Escape);
                        var savedRemaining = Remaining("poisonSeconds");
                        await Frames(15);
                        Check(Mathf.Abs(savedRemaining-Remaining("poisonSeconds")) < .001f,"Pause freezes timers");
                        Check((bool)game.GetType().GetMethod("Save",Members).Invoke(game,null),"Save remaining effects");
                    }
                    else
                    {
                        var healthSave = Read(slot);
                        Check((float)healthSave["poisonSeconds"] > 0 && Remaining("poisonSeconds") == (float)healthSave["poisonSeconds"] &&
                            (float)healthSave["hallucinationSeconds"] > 0 && (bool)Portion()["consumed"], "Cold resume retains elapsed effect and consumed portion");
                        await Tap(Key.Enter);
                        Check(Remaining("poisonSeconds") < (float)healthSave["poisonSeconds"] && VisibleText("Пищевое отравление"),"Effects continue after accepting resume");
                        var hud = Object.FindAnyObjectByType<SearchHud>();
                        var settingsKeys = new[] { "ExhaustionDim", "Sway", "HallucinationImage", "HallucinationSound", "VomitScene" };
                        var originals = settingsKeys.Select(key => (PlayerPrefs.HasKey("TrashHunter."+key), PlayerPrefs.GetInt("TrashHunter."+key,1))).ToArray();
                        try
                        {
                            foreach (var key in settingsKeys) PlayerPrefs.SetInt("TrashHunter."+key,1);
                            await Frames();
                            Check(((UnityEngine.UI.Text)Field(hud,"hallucination")).gameObject.activeSelf &&
                                ((AudioSource)Field(hud,"hallucinationSound")).isPlaying,"Image and audio presentation are active when enabled");
                            var needsLabel = (UnityEngine.UI.Text)Field(hud,"needs");
                            Canvas.ForceUpdateCanvases();
                            Check(needsLabel.preferredHeight <= needsLabel.rectTransform.rect.height+1,"Effect status text fits HUD");
                            await Tap(Key.Escape);
                            foreach (var key in new[] { Key.D, Key.S, Key.V, Key.A, Key.R }) await Tap(key);
                            Check(settingsKeys.All(key => PlayerPrefs.GetInt("TrashHunter."+key,1) == 0),"Five comfort switches act independently");
                            var actions = (UnityEngine.UI.Text)Field(hud.Expedition,"actions");
                            Canvas.ForceUpdateCanvases();
                            Check(actions.preferredHeight <= actions.rectTransform.rect.height+1,"Pause comfort text fits");
                            await Tap(Key.Escape);
                            Check(VisibleText("Пищевое отравление") && !((UnityEngine.UI.Image)Field(hud,"exhaustionShade")).gameObject.activeSelf &&
                                !((UnityEngine.UI.Text)Field(hud,"hallucination")).gameObject.activeSelf &&
                                !((AudioSource)Field(hud,"hallucinationSound")).isPlaying &&
                                Quaternion.Angle(hero.ViewCamera.transform.localRotation,Quaternion.Euler((float)Field(hero,"pitch"),0,0)) < .1f,
                                "Text remains with visual, audio and camera effects disabled");
                            await Return();
                            Check(game.AtHome && game.Home.Count == 1 && Remaining("poisonSeconds") > 0,"Voluntary return during poisoning preserves loot and effect");
                            var previousScale = Time.timeScale;
                            try
                            {
                                Time.timeScale = 8;
                                await Wait.Until(() => Remaining("poisonSeconds") == 0, because: "poison expires in game time");
                            }
                            finally { Time.timeScale = previousScale; }
                            Check(Remaining("vomitSeconds") == 0 && Remaining("hallucinationSeconds") == 0 && !VisibleText("Пищевое отравление"),"All expired symptoms disappear");
                        }
                        finally
                        {
                            for (var i = 0; i < settingsKeys.Length; i++)
                            {
                                var key = "TrashHunter."+settingsKeys[i];
                                if (originals[i].Item1) PlayerPrefs.SetInt(key,originals[i].Item2);
                                else PlayerPrefs.DeleteKey(key);
                            }
                            PlayerPrefs.Save();
                        }
                    }
                }
                else if (yardProbe)
                {
                    await Tap(Key.Enter);
                    await Depart(Key.E);
                    Check(yard.gameObject.scene.name == "ContainerSearch" && FoodId() != null, "Previously failing deterministic ordinary departure succeeds");
                    await CheckSamples();
                }
                else if (phase == "route")
                {
                    Check(game.Expedition == 0 && game.AtHome && Needs(0, 0), "New game starts hungry and thirsty in Home");
                    CheckLegacy(initialHome: true);
                    var original = File.ReadAllText(slot);
                    await Tap(Key.E);
                    Check(VisibleText("Расход за поездку") && !VisibleText("Истощённый старт"), "First departure shows costs without an exhaustion warning.");
                    await Tap(Key.Escape);
                    Check(File.ReadAllText(slot) == original && game.Expedition == 0, "Cancel preserves slot and needs");
                    await Depart(Key.E);
                    Check(game.Expedition == 1 && Needs(0, 0) && !(bool)Read(slot)["exhaustedStart"], "First trip has no exhaustion at zero.");
                    Check(Find("supply-crackers") != null && Find("supply-water") != null && Find("radio-b") != null,
                        "Small starter yard guarantees crackers, water and radio");
                    var bag = (Collider)Field(yard, "starterBag");
                    hero.Place((Transform)Field(yard, "outside"));
                    await Frames();
                    await AimAt(hero, bag.bounds.center);
                    await Tap(Key.E);
                    Check(game.HasBag, "Tutorial bag equipped");
                    CheckLegacy(initialHome: false);
                    await Tap(Key.E);
                    await Consume("supply-crackers");
                    Check(Needs(45, 0) && !(bool)Read(slot)["exhaustedStart"], "Food replenishes on the fatigue-free first trip.");
                    await PackSupply("supply-water", 0, 0);
                    await Tap(Key.Tab);
                    var grid = (RectTransform)Object.FindAnyObjectByType<SearchHud>().Bag.transform.Find("BagPanel/BagGrid");
                    Canvas.ForceUpdateCanvases();
                    var pointer = RectTransformUtility.WorldToScreenPoint(null, grid.TransformPoint(new Vector3(BagView.CellSize*.5f,-BagView.CellSize*.5f)));
                    InputSystem.QueueStateEvent(mouse,new MouseState { position = pointer });
                    await Frames();
                    await Tap(Key.U);
                    Check(!game.Bag.TryGetPlacement("supply-water",out _) && (bool)Read(slot)["world"].Single(row => (string)row["key"] == "supply-water")["consumed"],
                        "Consume packed water frees its exact grid space and saves once");
                    await Tap(Key.Tab);
                    Check(Needs(45, 50) && !(bool)Read(slot)["exhaustedStart"], "Food and water replenish and clear exhaustion");
                    var afterFood = File.ReadAllText(slot);
                    await Frames(80);
                    Check(File.ReadAllText(slot) == afterFood, "Waiting leaves needs and slot unchanged");
                    await PackSupply("radio-b", 0, 0);
                    await Return();
                    Check(game.Home.Count == 1 && Needs(45, 50), "Return delivers radio without another debit");
                    await Tap(Key.T);
                    await Tap(Key.Escape);
                    Check(game.AtHome && Needs(45, 50), "Cancel trader travel preserves resources");
                    var beforeFailedTravel = File.ReadAllText(slot);
                    await Tap(Key.T);
                    using (new FileStream(Path.Combine(folder,"slot.pending"), FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                        await Tap(Key.Enter);
                    Check(game.AtHome && Needs(45, 50) && File.ReadAllText(slot) == beforeFailedTravel,
                        "Rejected trip write preserves location, revision and both needs");
                    await Tap(Key.T);
                    await Tap(Key.Enter);
                    var trader = await WaitSettlement("Trader");
                    await UseTrader("Counter Top");
                    Check(Needs(35, 40), "Trader departure charges 10/10 once");
                    await Tap(Key.Enter);
                    var offer = (SaleOffer)Field(trader, "offer");
                    await Tap(Key.Enter);
                    Check(game.Balance == offer.Price && offer.Price > 0, "First radio sale remains possible");
                    await UseTrader("Door");
                    await WaitSettlement("Home");
                    Check(Needs(35, 40), "Return from trader is part of same visit");
                    await SleepBetweenTrips();
                    await Depart(Key.G);
                    Check(Needs(15, 15) && !(bool)Read(slot)["exhaustedStart"], "Positive pre-debit reserves start normally");
                    await Return();
                    await SleepBetweenTrips();
                    await Depart(Key.G);
                    Check(Needs(0, 0) && !(bool)Read(slot)["exhaustedStart"], "Debit to zero does not retroactively exhaust current trip");
                    await Return();
                    await Tap(Key.T);
                    Check(game.AtHome && VisibleText("Для поездки к старьёвщику"), "Contact trip blocked at zero");
                    await SleepBetweenTrips();
                    await Depart(Key.G);
                    Check((bool)Read(slot)["exhaustedStart"] && Find("supply-water") != null, "Recovery yard guarantees water at zero");
                    await PackSupply(FoodId(), 0, 0);
                    await PackSupply("supply-water", 3, 0);
                    await Return();
                    Check(Read(slot)["supplies"].Count() == 2 && game.Home.Count == 0, "Food and water share two stock slots, separate from trade goods");
                    await SleepBetweenTrips();
                    await Depart(Key.G);
                    await PackSupply(FoodId(), 0, 0);
                    await PackSupply("supply-water", 3, 0);
                    await Return();
                    Check(Read(slot)["supplies"].Count() == 4 && Read(slot)["supplies"].Count(p => (bool)p["inCarrier"]) == 2,
                        "Excess portions retained in carrier with limited home stock");
                    await SleepBetweenTrips();
                    await Tap(Key.G);
                    Check(game.AtHome && VisibleText("Разберите лишние порции"), "Overflow blocks next departure");
                }
                else
                {
                    Check(game.AtHome && (int)Read(slot)["food"] >= 30 && (int)Read(slot)["water"] >= 30 && Read(slot)["supplies"].Count() == 4 &&
                        Read(slot)["supplies"].Count(p => (bool)p["inCarrier"]) == 2, "Cold resume retains needs and carrier overflow");
                    await Tap(Key.Enter);
                    await Tap(Key.U);
                    Check(VisibleText("Припасы") && VisibleText("Переноска"), "Stock and overflow visible after resume");
                    await Tap(Key.Enter);
                    Check(Read(slot)["supplies"].Count() == 3 && (int)Read(slot)["food"] > 0, "Consume one stored food portion");
                    await Tap(Key.Enter);
                    Check(Read(slot)["supplies"].Count() == 2 && (int)Read(slot)["water"] > 0, "Consume stored water");
                    await Tap(Key.Space);
                    Check(Read(slot)["supplies"].Count(p => (bool)p["inCarrier"]) == 1, "Move one overflow portion into freed reserve");
                    await Tap(Key.DownArrow);
                    await Tap(Key.Delete);
                    Check(Read(slot)["supplies"].Count(p => (bool)p["inCarrier"]) == 0, "Discard remaining overflow");
                    await Tap(Key.Escape);
                    await Depart(Key.E);
                    var pileType = typeof(GameState).Assembly.GetType("TrashHunter.SearchPile", true);
                    var generatorVersion = (int)pileType.GetField("GeneratorVersion").GetRawConstantValue();
                    Check(yard.gameObject.scene.name == "ContainerSearch" && FoodId() != null &&
                        (int)Read(slot)["pileGeneratorVersion"] == generatorVersion,
                        "Ordinary yard accessible after sorting and contains food");
                    await CheckSamples();
                }
                return Report();

                void CheckLegacy(bool initialHome)
                {
                    var json = Read(slot);
                    var previousVersion = initialHome ? 0 : 43;
                    json["pileGeneratorVersion"] = previousVersion;
                    json["world"] = new JArray(json["world"].Where(row => !((string)row["key"]).StartsWith("supply-")));
                    foreach (var name in new[] { "food", "water", "exhaustedStart", "survivalInitialized", "supplies" }) json.Remove(name);
                    if (!initialHome)
                    {
                        json["starterMealTaken"] = true;
                        json["introFoodFound"] = true;
                    }
                    var current = Field(game,"current");
                    var old = JsonUtility.FromJson(json.ToString(Formatting.None),current.GetType());
                    var validate = game.GetType().GetMethod("Validate", Members);
                    Check((bool)validate.Invoke(game,new[] { old }), "Current-format slot with a legacy pile validates before initializing survival (v" + previousVersion + ")");
                    var world = JsonUtility.ToJson(old);
                    var migrate = typeof(GameState).Assembly.GetType("TrashHunter.Survival").GetMethod("InitializeLegacy", Members | BindingFlags.Static);
                    migrate.Invoke(null,new[] { old });
                    var migrated = JObject.Parse(JsonUtility.ToJson(old));
                    Check((int)migrated["food"] == (initialHome ? 0 : 45) && (int)migrated["water"] == (initialHome ? 0 : 50) &&
                        JToken.DeepEquals(JObject.Parse(world)["world"],migrated["world"]) && (bool)validate.Invoke(game,new[] { old }),
                        "Migration preserves old manifest and recognized meal, including the empty Home slot");
                    migrate.Invoke(null,new[] { old });
                    Check(JToken.DeepEquals(migrated,JObject.Parse(JsonUtility.ToJson(old))), "Migration is idempotent");
                }
                async Task CheckSamples()
                {
                    var current = Field(game,"current");
                    var rules = Field(game,"pileRules");
                    var catalog = Field(game,"catalog");
                    var originalSlot = File.ReadAllText(slot);
                    foreach (var name in new[] { "ContainerSearch", "SecondYard", "ResidentialYard" })
                    {
                        var scene = SceneManager.GetSceneByName(name);
                        bool added = !scene.isLoaded;
                        if (added)
                        {
                            var load = SceneManager.LoadSceneAsync("Assets/TrashHunter/Scenes/" + name + ".unity", LoadSceneMode.Additive);
                            await Wait.Until(() => load.isDone);
                            scene = SceneManager.GetSceneByName(name);
                        }
                        try
                        {
                            var session = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SearchSession>(true)).Single();
                            var pile = Field(session,"pile") ?? session.GetType().GetMethod("PreparePile",Members).Invoke(session,new[] { catalog });
                            var generate = pile.GetType().GetMethod("Generate",Members);
                            int water = 0, count = 0;
                            var stages = (Array)Field(rules,"stages");
                            var largeFacts = (int)Field(stages.GetValue(1),"facts");
                            foreach (var facts in new[] { 0, largeFacts })
                            for (int grade = 0; grade < 3; grade++)
                            for (int seed = -8; seed < 8; seed++)
                            {
                                var copy = current.GetType().GetMethod("Copy",Members).Invoke(current,null);
                                var type = copy.GetType();
                                type.GetField("pileSeed").SetValue(copy,unchecked(seed * 1597334677));
                                type.GetField("story").SetValue(copy,facts);
                                type.GetField("secondYard").SetValue(copy,name == "SecondYard");
                                type.GetField("residentialYard").SetValue(copy,name == "ResidentialYard");
                                type.GetField("hasResidentialAccess").SetValue(copy,true);
                                type.GetField("pileEvent").SetValue(copy,Enum.ToObject(type.GetField("pileEvent").FieldType,0));
                                var rows = ((Array)generate.Invoke(pile,new[] { copy,rules,null,null,(object)grade })).Cast<object>().ToArray();
                                var ids = rows.Select(row => (string)Field(row,"key")).ToArray();
                                if (ids.Count(id => id is "supply-crackers" or "supply-can") != 1 || ids.Distinct().Count() != ids.Length)
                                    throw new InvalidOperationException($"{name} facts={facts} grade={grade} seed={seed}: invalid portions");
                                water += ids.Contains("supply-water") ? 1 : 0;
                                type.GetField("recoverySupplies").SetValue(copy, true);
                                var recovery = ((Array)generate.Invoke(pile, new[] { copy, rules, null, null, (object)grade }))
                                    .Cast<object>().Where(row => ((string)Field(row, "key")).StartsWith("supply-")).ToArray();
                                if (recovery.Length != 2 || recovery.Count(row => (string)Field(row, "key") == "supply-water") != 1 ||
                                    recovery.Any(row => Convert.ToInt32(Field(row, "foodRisk")) != 0 || Convert.ToInt32(Field(row, "foodEffect")) != 0))
                                    throw new InvalidOperationException($"{name} facts={facts} grade={grade} seed={seed}: invalid recovery portions");
                                count++;
                            }
                            Check(water > 0 && water < count, $"{name}: {count} layouts always contain food; water in {water}");
                            Check(count > 0, $"{name}: {count} recovery layouts contain safe food and water");
                        }
                        finally
                        {
                            if (added)
                            {
                                var unload = SceneManager.UnloadSceneAsync(scene);
                                await Wait.Until(() => unload.isDone);
                            }
                        }
                    }
                    Check(originalSlot == File.ReadAllText(slot), "Sampling all yards leaves actual manifest and save untouched");
                    var oldJson = Read(slot);
                    oldJson["world"] = new JArray(oldJson["world"].Where(row => !((string)row["key"]).StartsWith("supply-")));
                    oldJson["pileGeneratorVersion"] = 43;
                    foreach (var name in new[] { "food", "water", "exhaustedStart", "survivalInitialized", "supplies" }) oldJson.Remove(name);
                    var legacy = JsonUtility.FromJson(oldJson.ToString(Formatting.None),current.GetType());
                    Check((bool)game.GetType().GetMethod("Validate",Members).Invoke(game,new[] { legacy }), "Ordinary v43 manifest remains valid unchanged");
                    typeof(GameState).Assembly.GetType("TrashHunter.Survival").GetMethod("InitializeLegacy",Members | BindingFlags.Static).Invoke(null,new[] { legacy });
                    var migrated = JObject.Parse(JsonUtility.ToJson(legacy));
                    Check((int)migrated["food"] == 300 && (int)migrated["water"] == 300 && migrated["world"].Count() == oldJson["world"].Count(),
                        "Current-format runs with legacy survival data receive full needs once and keep their original cargo");
                }
                bool Needs(int food, int water) => (int)Read(slot)["food"] == food && (int)Read(slot)["water"] == water;
                string FoodId() => Read(slot)["world"].Select(p => (string)p["key"]).FirstOrDefault(id => id is "supply-crackers" or "supply-can");
                SearchItem Find(string id) => ((SearchItem[])Field(yard,"items")).SingleOrDefault(item => item.Id == id && item.gameObject.activeSelf);
                async Task Depart(Key key)
                {
                    var revision = (long)Read(slot)["revision"];
                    await Tap(key);
                    var settlement = Object.FindAnyObjectByType<SettlementSession>();
                    Check(settlement != null && Field(settlement,"mode").ToString() == "Departure",
                        "Departure confirmation opened: " + (settlement == null ? "no settlement" : Field(settlement,"mode").ToString()));
                    await Tap(Key.Enter);
                    await Wait.Until(() => game.Location == RunLocation.Search || !string.IsNullOrEmpty(game.Error), because: "departure generated or reported its error");
                    Check(string.IsNullOrEmpty(game.Error), "Departure result " + game.Error);
                    yard = await SearchReady();
                    hero = (SearchPlayer)Field(yard, "player");
                    Check((long)Read(slot)["revision"] == revision + 1, "Departure publishes exactly one revision");
                    if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
                }
                async Task Return()
                {
                    hero.Place((Transform)Field(yard,"exit"));
                    await Frames();
                    await Tap(Key.E);
                    await Tap(Key.Enter);
                    await WaitSettlement("Home");
                }
                async Task AimAtBed(SettlementSession home)
                {
                    await Tap(Key.Tab);
                    if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
                    var player = (SearchPlayer)Field(home, "player");
                    var target = GameObject.Find("Thin Mattress").GetComponent<Collider>();
                    var marker = new GameObject("Bed verification pose");
                    var center = target.bounds.center;
                    marker.transform.position = new Vector3(center.x + 1.2f, 0, center.z);
                    player.Place(marker.transform);
                    Object.Destroy(marker);
                    await Frames(3);
                    await AimAt(player, center);
                    var camera = player.ViewCamera.transform;
                    var found = Physics.Raycast(camera.position, camera.forward, out var hit, 2.5f);
                    Check(found && hit.collider.GetComponentInParent<HomeFixture>()?.name == "Pallet Bed",
                        $"Bed ray: camera {camera.position}, aim {camera.forward}, target {target.bounds}, first hit {hit.collider?.name}.");
                }
                async Task SleepBetweenTrips()
                {
                    await AimAtBed(await WaitSettlement("Home"));
                    await Tap(Key.E);
                    Check(!Read(slot).Value<bool>("needsSleep"), "Sleep opens the next expedition.");
                    await Tap(Key.Tab);
                }
                async Task AimSupply(string id)
                {
                    var item = Find(id);
                    Check(item != null, "Present " + id);
                    var landing = (Transform)Field(yard, "inside");
                    hero.Place(landing);
                    await Frames();
                    var collider = item.GetComponent<BoxCollider>();
                    var target = FindAim(hero.ViewCamera.transform.position, collider);
                    if (!target.HasValue && yard.gameObject.scene.name == "ContainerSearch")
                    {
                        var marker = new GameObject("Supply aisle verification pose");
                        foreach (var depth in new[] { 1.1f, 1.7f, 2.2f })
                        {
                            marker.transform.position = landing.position + new Vector3(-1.1f, 0, depth);
                            hero.Place(marker.transform);
                            await Frames();
                            target = FindAim(hero.ViewCamera.transform.position, collider);
                            if (target.HasValue) break;
                        }
                        Object.Destroy(marker);
                    }
                    Check(target.HasValue, "Reachable " + id + (target.HasValue ? "" : DescribeAimFailure(hero,collider)));
                    await AimAt(hero,target.Value);
                    var camera = hero.ViewCamera.transform;
                    Check(Physics.Raycast(camera.position,camera.forward,out var hit,3f) && hit.collider == collider,
                        "Raycast hits " + id + DescribeAimFailure(hero,collider));
                }
                async Task Consume(string id)
                {
                    await AimSupply(id);
                    Check(VisibleText("Употребить"), "Consume action displayed");
                    await Tap(Key.U);
                    Check(Find(id) == null && (bool)Read(slot)["world"].Single(row => (string)row["key"] == id)["consumed"], "Consumed once " + id);
                }
                async Task PackSupply(string id, int x, int y)
                {
                    await AimSupply(id);
                    InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
                    await Frames();
                    Check(game.HeldItemId == id, "Took " + id);
                    await Tap(Key.Tab);
                    InputSystem.QueueStateEvent(mouse, new MouseState());
                    await Frames();
                    var grid = (RectTransform)Object.FindAnyObjectByType<SearchHud>().Bag.transform.Find("BagPanel/BagGrid");
                    Canvas.ForceUpdateCanvases();
                    await Click(1, RectTransformUtility.WorldToScreenPoint(null, grid.TransformPoint(new Vector3(BagView.CellSize*(x+.5f),-BagView.CellSize*(y+.5f)))));
                    Check(game.Bag.TryGetPlacement(id,out _), "Grid packed " + id);
                    await Tap(Key.Tab);
                }
            }

            if (leadOnly && phase == "resume")
            {
                var home = await WaitSettlement("Home");
                var homeState = (GameState)Field(home,"state");
                var pending = Read(slot);
                Check(homeState.AtHome && (int)pending["eventLead"] == 1 && (int)pending["eventLeadYard"] == 1 &&
                    (bool)pending["eventLeadChecked"], "Cold resume retained the next-trip workshop hint");
                await Tap(Key.Enter);
                await Frames();
                Check(Object.FindAnyObjectByType<SearchHud>().GetComponentsInChildren<UnityEngine.UI.Text>()
                    .Any(label => label.text.Contains("Двор мастерских: Переезд")), "Home shows the saved direction and event");
                await Tap(Key.E);
                var regular = await SearchReady();
                var departed = Read(slot);
                Check(regular.gameObject.scene.name == "ContainerSearch" && (int)departed["pileEvent"] == 0 &&
                    (int)departed["eventLead"] == 0 && !(bool)departed["eventLeadChecked"],
                    "Travelling elsewhere expires the hint and does not apply its event to the wrong yard");
                return Report();
            }

            if (training && phase == "route")
            {
                var shelter = await WaitSettlement("Home");
                var initial = (GameState)Field(shelter, "state");
                Check(initial.AtHome && initial.Expedition == 0 && initial.Balance == 0 && !initial.HasBag && File.Exists(slot),
                    "Fresh run creates an autoslot in the shelter before the first trip");
                Check(VisibleText("Когда-то я был миллионером") && VisibleText("Найти еду"), "Opening monologue and food goal are displayed");
                Canvas.ForceUpdateCanvases();
                var opening = Object.FindAnyObjectByType<SearchHud>().Expedition;
                var body = (UnityEngine.UI.Text)Field(opening, "body");
                var actions = (UnityEngine.UI.Text)Field(opening, "actions");
                Check(body.preferredHeight <= body.rectTransform.rect.height + 1f && actions.preferredHeight <= actions.rectTransform.rect.height + 1f,
                    $"Opening text fits: body {body.preferredHeight}/{body.rectTransform.rect.height}, actions {actions.preferredHeight}/{actions.rectTransform.rect.height}");
                // Demonstrate the introductory story with a safe second meal from the ordinary generator.
                var introSnapshot = Field(initial,"current");
                var safeSeed = Enumerable.Range(1,10000).First(seed =>
                    new System.Random(unchecked((seed+2*1009)^0x19082026)).Next(100) < 70);
                var safeStart = introSnapshot.GetType().GetMethod("Copy",Members).Invoke(introSnapshot,null);
                introSnapshot.GetType().GetField("runId").SetValue(safeStart,new Guid(safeSeed,0,0,new byte[8]).ToString("N"));
                Check((bool)initial.GetType().GetMethod("Publish",Members).Invoke(initial,new[]{safeStart}),"Controlled safe introduction seed saved");
                await Tap(Key.T);
                Check(initial.AtHome, "Trader is unavailable before the first search");
                await Tap(Key.E);
                await Tap(Key.Enter);
            }
            var session = await SearchReady();
            var state = (GameState)Field(session, "state");
            if (training)
            {
                var hero = (SearchPlayer)Field(session,"player");
                var starter = (Collider)Field(session,"starterBag");
                if (phase == "route")
                {
                    Check(session.gameObject.scene.name == "StarterYard" && !state.HasBag && state.Expedition == 1 &&
                        (bool)Read(slot)["starterYard"] && (int)Read(slot)["goodsCount"] == 4 && state.TryGetPose("radio-b", out _),
                        "First trip is the free small dumpster with broken radio and four goods");
                    CheckStarterSamples();
                    if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
                    await Tap(Key.Tab);
                    Check(!Object.FindAnyObjectByType<SearchHud>().Bag.gameObject.activeSelf, "Bag gated");
                    hero.Place((Transform)Field(session,"exit"));
                    await Tap(Key.E);
                    Check(state.Location == RunLocation.Search && Field(session, "mode").ToString() == "Search", "Exit gated before bag pickup");
                    hero.Place((Transform)Field(session,"outside"));
                    await Frames();
                    await AimAt(hero,starter.bounds.center);
                    await Tap(Key.E);
                    Check(state.HasBag && !starter.gameObject.activeSelf && File.Exists(slot),
                        "Starter bag has been equipped and saved"+(state.HasBag?"":DescribeAimFailure(hero,starter)));
                    hero.Place((Transform)Field(session,"outside"));
                    await Frames();
                    await Tap(Key.E);
                    await EatFood();
                    Check((bool)Read(slot)["introFoodFound"] && VisibleText("Осмотреть сломанное радио") && (float)Read(slot)["poisonSeconds"] == 0,
                        "Eating safely advances the introductory goal");
                    await GoHome();
                    Check(state.AtHome && state.Home.Count == 0 && state.Balance == 0, "Empty return is permitted without a sale");
                    await Tap(Key.G);
                    await Tap(Key.Enter);
                    session = await SearchReady();
                    hero = (SearchPlayer)Field(session,"player");
                    Check(session.gameObject.scene.name == "StarterYard" && state.Expedition == 2 && state.HasBag &&
                        state.Balance == 0 && state.TryGetPose("radio-b", out _) && !(bool)Read(slot)["starterMealTaken"],
                        "Repeat recovery trip is free, retains bag and has a fresh meal and broken radio");
                    if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
                    hero.Place((Transform)Field(session,"outside"));
                    await Frames();
                    await Tap(Key.E);
                    await EatFood();
                    Check((float)Read(slot)["poisonSeconds"] == 0,"Repeat introductory meal is safe on the controlled seed");
                    var radio = ((SearchItem[])Field(session,"items")).Single(item => item.Id == "radio-b");
                    await AimCollider(radio.GetComponent<Collider>());
                    InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
                    await Frames();
                    Check(state.HeldItemId == "radio-b", "Grab broken radio");
                    await Tap(Key.Q);
                    Check((bool)Read(slot)["introRadioInspected"] && VisibleText("Ручки настройки нет"), "Separate inspection reveals the defect and is saved");
                    await Tap(Key.Tab);
                    InputSystem.QueueStateEvent(mouse, new MouseState());
                    await Frames();
                    var grid = (RectTransform)Object.FindAnyObjectByType<SearchHud>().Bag.transform.Find("BagPanel/BagGrid");
                    Canvas.ForceUpdateCanvases();
                    await Click(1, RectTransformUtility.WorldToScreenPoint(null, grid.TransformPoint(new Vector3(BagView.CellSize * .5f, -BagView.CellSize * .5f))));
                    Check(state.Bag.TryGetPlacement("radio-b", out _), "Radio packed using the existing grid");
                    await Tap(Key.Tab);
                    Check(VisibleText("Отнести радио домой"), "Goal changes after packing");
                    hero.Place((Transform)Field(session,"exit"));
                    await Frames();
                    await AimAt(hero, new Vector3(0, .8f, 1.3f));
                }
                else
                {
                    Check(session.gameObject.scene.name == "StarterYard" && state.Expedition == 2 && state.HasBag &&
                        state.Bag.TryGetPlacement("radio-b", out _) && !starter.gameObject.activeSelf &&
                        (bool)Read(slot)["introFoodFound"] && (bool)Read(slot)["introRadioInspected"] &&
                        (bool)Read(slot)["starterMealTaken"] && !((Collider)Field(session,"starterFood")).gameObject.activeSelf,
                        "Cold resume restores the meal, inspected radio, bag and second trip");
                    Check(Read(slot)["world"].Any(row => (string)row["key"] is "supply-crackers" or "supply-can" && (bool)row["consumed"]) &&
                        ((SearchItem[])Field(session,"items")).All(item => item.Id is not ("supply-crackers" or "supply-can") || !item.gameObject.activeSelf),
                        "Consumed food stays absent after cold resume");
                    await Tap(Key.Enter);
                    await GoHome();
                    Check(state.Home.Count == 1 && state.Home[0].key == "radio-b", "Returned with exactly the radio");
                    var homeView = Object.FindAnyObjectByType<SearchHud>().Expedition;
                    var homeActions = (UnityEngine.UI.Text)Field(homeView,"actions");
                    var divider = (RectTransform)Field(homeView,"actionDivider");
                    Canvas.ForceUpdateCanvases();
                    Check(homeActions.text.Contains("P  Магазин") && homeActions.text.Contains("На стол") &&
                        homeActions.preferredHeight <= homeActions.rectTransform.rect.height+1 &&
                        homeActions.rectTransform.anchoredPosition.y + homeActions.rectTransform.rect.height/2 <= divider.anchoredPosition.y,
                        "Home actions with the bench and shop fit above the divider");
                    await Tap(Key.T);
                    await Tap(Key.Enter);
                    var trader = await WaitSettlement("Trader");
                    await UseTrader("Counter Top");
                    await Tap(Key.Enter);
                    var offer = (SaleOffer)Field(trader,"offer");
                    Check(offer.Item.key == "radio-b" && offer.Price > 0, "Trader quotes a positive price for broken radio");
                    await Tap(Key.Enter);
                    Check(state.Balance == offer.Price && state.Home.Count == 0 && (bool)Read(slot)["hasSold"], "First sale pays exactly the quoted amount");
                    await UseTrader("Door");
                    await WaitSettlement("Home");
                    Check(!VisibleText("Когда-то я был миллионером"), "Returning home after the first sale does not replay the intro");
                    await Tap(Key.E);
                    await Tap(Key.Enter);
                    session = await SearchReady();
                    Check(session.gameObject.scene.name == "ContainerSearch" && state.TryGetPose("home-tag", out _), "Ordinary yard now supplies the required story clue");
                }
                return Report();

                void CheckStarterSamples()
                {
                    var pile = Field(session, "pile");
                    var current = Field(state, "current");
                    var generate = pile.GetType().GetMethod("Generate", Members);
                    var slotBefore = File.ReadAllText(slot);
                    for (int seed = -32; seed < 32; seed++)
                    {
                        foreach (var sold in new[] { false, true })
                        {
                            var sample = JsonUtility.FromJson(JsonUtility.ToJson(current), current.GetType());
                            sample.GetType().GetField("pileSeed").SetValue(sample, seed);
                            sample.GetType().GetField("hasSold").SetValue(sample, sold);
                            var rows = ((Array)generate.Invoke(pile, new[] { sample, null, null, null, (object)-1 })).Cast<object>().ToArray();
                            var ids = rows.Select(row => (string)Field(row,"key")).ToArray();
                            if (ids.Count(id => !id.StartsWith("supply-")) != 4 || ids.Distinct().Count() != ids.Length ||
                                ids.Contains("radio-b") == sold || ids.Count(id => id is "supply-crackers" or "supply-can") != 1 ||
                                !ids.Contains("supply-water"))
                                throw new InvalidOperationException($"Invalid starter pile for seed {seed}, sold={sold}: {string.Join(",", ids)}");
                            var repeated = ((Array)generate.Invoke(pile, new[] { sample, null, null, null, (object)-1 })).Cast<object>();
                            if (!rows.Select(row => JsonUtility.ToJson(row)).SequenceEqual(repeated.Select(row => JsonUtility.ToJson(row))))
                                throw new InvalidOperationException($"Starter pile rerolled for seed {seed}, sold={sold}");
                        }
                    }
                    Check(slotBefore == File.ReadAllText(slot), "128 starter piles and repetitions have four distinct goods, food and water, expected radio and identical placement; real slot unchanged");
                }

                async Task AimCollider(Collider collider)
                {
                    var aim = FindAim(hero.ViewCamera.transform.position, collider);
                    Check(aim.HasValue, "Reachable " + collider.name + (aim.HasValue ? "" : DescribeAimFailure(hero, collider)));
                    await AimAt(hero, aim.Value);
                    var camera = hero.ViewCamera.transform;
                    Check(Physics.Raycast(camera.position, camera.forward, out var hit, 3f, Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore) && hit.collider == collider, "Raycast hits " + collider.name);
                }

                async Task EatFood()
                {
                    var views = ((SearchItem[])Field(session,"items"));
                    var food = views.Single(item => item.gameObject.activeSelf && item.Id is "supply-crackers" or "supply-can");
                    await AimCollider(food.GetComponent<Collider>());
                    Check(VisibleText("Употребить"), "Food action is visible");
                    await Tap(Key.U);
                    Check(!food.gameObject.activeSelf && (bool)Read(slot)["starterMealTaken"], "Meal taken once and saved");
                    var water = views.Single(item => item.Id == "supply-water");
                    if (water.gameObject.activeSelf)
                    {
                        await AimCollider(water.GetComponent<Collider>());
                        await Tap(Key.U);
                        Check(!water.gameObject.activeSelf, "Water taken once and saved");
                    }
                }

                async Task GoHome()
                {
                    hero.Place((Transform)Field(session,"exit"));
                    await Frames();
                    await Tap(Key.E);
                    await Tap(Key.Enter);
                    await WaitSettlement("Home");
                }
            }
            var player = Object.FindAnyObjectByType<SearchPlayer>();
            var items = ((SearchItem[])Field(session,"items")).ToDictionary(i=>i.Id);
            if (itemTest)
            {
                Check(session.gameObject.scene.name == "ItemTest" && Field(state, "slot") == null &&
                    state.HasBag && state.HeldItemId == null, "Test session started without opening a save " +
                    $"(scene={session.gameObject.scene.name}, active={SceneManager.GetActiveScene().name}, " +
                    $"slotOpen={Field(state, "slot") != null}, bag={state.HasBag}, held={state.HeldItemId})");
                var ids = JObject.Parse(Resources.Load<TextAsset>("LootCatalog").text)["items"]
                    .Select(entry => (string)entry["id"]).ToHashSet();
                await Frames(45);
                Check(ids.SetEquals(items.Keys) && items.Values.All(item => item.gameObject.activeInHierarchy),
                    $"All {ids.Count} items active");
                if (powerLampOnly)
                {
                    var lamp = items["lamp-power-open"];
                    var collider = (Collider)typeof(SearchItem).GetProperty("Shape", Members).GetValue(lamp);
                    var origin = new Vector3(collider.bounds.center.x, 1.55f, collider.bounds.center.z - 1.35f);
                    var point = FindAim(origin, collider);
                    Check(collider.bounds.min.y >= .76f && point.HasValue,
                        "The power-fault SV-04 is supported on the table and reachable from the aisle" + DescribeAimFailure(player, collider));
                    var marker = new GameObject("GP-140 ItemTest aim");
                    marker.transform.position = new Vector3(origin.x, 0f, origin.z);
                    marker.transform.rotation = Quaternion.LookRotation(Vector3.forward);
                    player.Place(marker.transform);
                    Object.Destroy(marker);
                    await Frames();
                    if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
                    var actualAim = FindAim(player.ViewCamera.transform.position, collider);
                    Check(actualAim.HasValue, "The teleported player's current camera can reach the lamp" + DescribeAimFailure(player, collider));
                    await AimAt(player, actualAim.Value);
                    var hit = (RaycastHit)session.GetType().GetMethod("AimHit", Members).Invoke(session, null);
                    Check(hit.collider == collider, "The crosshair hits the variant before pickup" + DescribeAimFailure(player, collider));
                    InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
                    await Frames();
                    Check(state.HeldItemId == "lamp-power-open", "The new lamp can actually be picked up as its own item key");
                    InputSystem.QueueStateEvent(mouse, new MouseState());
                    await Frames();
                    Check(Field(state, "slot") == null && File.ReadAllBytes(slot).SequenceEqual(File.ReadAllBytes("AgentScripts/Fixtures/gp010-ContainerSearch.json")),
                        "GP-140 ItemTest uses no user save");
                    return Report();
                }
                if (fdInspection)
                {
                    if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
                    await VerifyFDInspection();
                    Check(File.ReadAllBytes(slot).SequenceEqual(File.ReadAllBytes("AgentScripts/Fixtures/gp010-ContainerSearch.json")),
                        "Inspection leaves the isolated fixture untouched");
                    return Report();
                }
                if (fdUse)
                {
                    if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
                    await VerifyDeskLamp();
                    await VerifyFridge();
                    await VerifyGlassDoor("oven-a");
                    await VerifyGlassDoor("washer-a");
                    await VerifyVintageCRT();
                    await VerifyFDUses();
                    Check(File.ReadAllBytes(slot).SequenceEqual(File.ReadAllBytes("AgentScripts/Fixtures/gp010-ContainerSearch.json")),
                        "ItemTest uses the isolated fixture without saving over it");
                    return Report();
                }
                foreach (var item in items.Values)
                {
                    var shape = (Collider)typeof(SearchItem).GetProperty("Shape", Members).GetValue(item);
                    var origin = new Vector3(shape.bounds.center.x, 1.55f,
                        shape.bounds.center.z - (item.Id == "vintage-crt-a" ? .1f : 1.35f));
                    if (item.Id is "fridge-a" or "oven-a" or "washer-a" or "generator-a" or "vintage-crt-a")
                    {
                        Check(Mathf.Abs(shape.bounds.min.y) < .015f &&
                            (item.Id == "generator-a" ? shape.bounds.max.x < -6.25f :
                                item.Id == "vintage-crt-a" ? shape.bounds.max.x < -7.5f : shape.bounds.min.x > 6.25f) &&
                            FindAim(origin, shape).HasValue, $"Upright {item.Id} on asphalt clear of first table");
                        continue;
                    }
                    if (shape.bounds.min.y < .76f || !FindAim(origin, shape).HasValue)
                        throw new InvalidOperationException(item.Id + DescribeAimFailure(player, shape));
                }
                Check(true, "All items supported and reachable from the aisle");
                if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
                if (phase == "route") Directory.CreateDirectory(Path.Combine(folder, "views"));
                await VerifyDeskLamp();
                await VerifyFridge();
                await VerifyGlassDoor("oven-a");
                await VerifyGlassDoor("washer-a");
                await VerifyVintageCRT();
                await Aim("lighter-a");
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
                await Frames();
                Check(state.HeldItemId == "lighter-a", "Picked up the lighter from the first row");
                await Tap(Key.R);
                InputSystem.QueueStateEvent(mouse, new MouseState());
                await Frames();
                Check(Field(session, "mode").ToString() == "Paint", "Equipped with R");
                await Tap(Key.F5);
                await Frames(8);
                Check(session && HasControl(session) && Field(state, "slot") == null &&
                    File.ReadAllBytes(slot).SequenceEqual(File.ReadAllBytes("AgentScripts/Fixtures/gp010-ContainerSearch.json")) &&
                    Directory.GetFiles(folder).Length == 1, "F5 kept the test scene and left the fixture untouched");
                return Report();
            }
            var saved = Read(slot);
            var rows = saved["world"].ToArray();
            var second = (bool)saved["secondYard"];
            var evidence = second ? "batch-recorder" : "home-tag";
            var run = Field(state,"current");
            var actual = JObject.Parse(JsonUtility.ToJson(run));
            Check(state.Error == null && state.RecoveryNotice == null &&
                JToken.DeepEquals(JObject.Parse(JsonUtility.ToJson(JsonUtility.FromJson(saved.ToString(Formatting.None),run.GetType())))["world"],actual["world"]), $"Restored {rows.Length} poses and item states");
            await Tap(Key.Enter);
            await Frames(15);
            if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
            if (fdUseSave)
            {
                var lamp = items["desk-lamp-a"];
                var beam = lamp.GetComponentInChildren<Light>(true);
                var phone = items["retro-mobile-a"];
                var antenna = phone.GetComponent<RetroMobileAntenna>();
                var folded = antenna.GetType().GetProperty("IsFolded", Members);
                JToken SavedItem(string id) => Read(slot)["world"].Single(row => (string)row["key"] == id);
                if (phase == "resume")
                {
                    Check(beam.enabled && (bool)SavedItem(lamp.Id)["lampOn"], "Lamp power restored by cold load");
                    Check((bool)folded.GetValue(antenna) && (bool)SavedItem(phone.Id)["antennaFolded"],
                        "Folded antenna restored by cold load");
                    Check(!items["supply-water"].gameObject.activeSelf && (bool)SavedItem("supply-water")["consumed"],
                        "Consumed supply cannot reappear on cold load");
                    Check(state.HeldItemId == null && state.Error == null, "Restored slot has no unintended held find");
                    return Report();
                }
                player.Place((Transform)Field(session, "outside"));
                await Frames();
                var view = player.ViewCamera.transform;
                async Task BringToAim(SearchItem item)
                {
                    item.Place(view.position + view.forward * 1.15f, Quaternion.identity);
                    item.GetComponent<Rigidbody>().isKinematic = true;
                    Physics.SyncTransforms();
                    await Aim(item.Id);
                }
                await BringToAim(lamp);
                var before = File.ReadAllText(slot);
                using (new FileStream(Path.Combine(folder, "slot.pending"), FileMode.Create, FileAccess.Write, FileShare.None))
                    await HoldE();
                Check(!beam.enabled && File.ReadAllText(slot) == before, "Failed lamp write does not change model or slot");
                await HoldE();
                Check(beam.enabled && (bool)SavedItem(lamp.Id)["lampOn"] && state.HeldItemId == null,
                    "World lamp E toggles power and saves once");
                var start = player.transform.position;
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
                await Frames();
                Check(state.HeldItemId == lamp.Id && !(bool)Field(session, "latchedGrip"),
                    "LMB grips interactive lamp at the rim");
                lamp.GetComponent<Rigidbody>().isKinematic = false;
                await HoldE();
                Check(!beam.enabled && state.HeldItemId == lamp.Id && Vector3.Distance(start, player.transform.position) < .15f,
                    "Long E uses physically gripped lamp without climbing");
                await HoldE();
                Check(beam.enabled && state.HeldItemId == lamp.Id, "Another hold turns lamp back on while LMB stays pressed");
                await Tap(Key.E);
                Check(Vector3.Distance(start, player.transform.position) > .5f && state.HeldItemId == lamp.Id,
                    "Short E still crosses rim with interactive physical grip");
                InputSystem.QueueStateEvent(mouse, new MouseState());
                await Frames();
                Check(state.HeldItemId == null && beam.enabled, "Release LMB drops the lit lamp");
                player.Place((Transform)Field(session, "outside"));
                await Frames();
                lamp.Place(view.position + view.right * 2f, Quaternion.identity);
                await BringToAim(phone);
                await HoldE();
                Check((bool)folded.GetValue(antenna) && (bool)SavedItem(phone.Id)["antennaFolded"],
                    "World antenna E folds and saves once");
                phone.Place(view.position - view.right * 2f, Quaternion.identity);
                await BringToAim(items["supply-water"]);
                await HoldE();
                Check((bool)SavedItem("supply-water")["consumed"] && !items["supply-water"].gameObject.activeSelf,
                    "World supply E consumes and saves once");
                await Tap(Key.F5);
                await Frames(15);
                return Report();
            }
            if (fdInteraction)
            {
                if (phase == "resume")
                {
                    Check(rows.Single(row => (string)row["key"] == "parcel-a")["opened"].Value<bool>() &&
                        rows.Single(row => (string)row["key"] == "parcel-a")["crushed"].Value<bool>() &&
                        rows.All(row => (string)row["package"] != "parcel-a") &&
                        rows.Select(row => (string)row["key"]).Distinct().Count() == rows.Length,
                        "Cold resume restores the opened shell and unique released items");
                    Check(state.HeldItemId == (string)saved["held"] && state.HeldItemId != null &&
                        VisibleText("E  Взять для переноса"), "Saved held find can be resumed with E");
                    await Tap(Key.E);
                    Check((bool)Field(session, "latchedGrip") && VisibleText("E  Отпустить"), "E resumes grip after cold load");
                    await Tap(Key.E);
                    Check(state.HeldItemId == null && string.IsNullOrEmpty((string)Read(slot)["held"]),
                        "E releases restored find exactly once");
                    return Report();
                }
                player.Place((Transform)Field(session, "outside"));
                await Frames();
                // Radio is interactive after FD-020; use a passive find for the no-action long press.
                var target = items["tin-a"];
                var shape = target.GetComponent<Collider>();
                var view = player.ViewCamera.transform;
                target.Place(view.position + view.forward * 1.1f, Quaternion.identity);
                target.GetComponent<Rigidbody>().isKinematic = true;
                Physics.SyncTransforms();
                await Aim(target.Id);
                var before = player.transform.position;
                var hints = Object.FindAnyObjectByType<SearchHud>().GetComponentsInChildren<UnityEngine.UI.Text>()
                    .Where(label => label.gameObject.activeInHierarchy && !string.IsNullOrEmpty(label.text))
                    .Select(label => label.text).ToArray();
                Check(VisibleText("E  Взять") && !VisibleText("E  Залезть"), "Find has a single E action at rim");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                await Frames();
                var until = Time.unscaledTime + .55f;
                await Wait.Until(() => Time.unscaledTime >= until);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Frames();
                Check(state.HeldItemId == null && Vector3.Distance(before, player.transform.position) < .15f,
                    "Long E does not grab or climb");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                await Frames(1);
                await AimAt(player, view.position + Vector3.up * 3f + view.forward);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Frames();
                Check(state.HeldItemId == null && Vector3.Distance(before, player.transform.position) < .15f,
                    "Changing aim during E cancels pickup without another action");
                await Aim(target.Id);
                var beforeTake = File.ReadAllText(slot);
                using (new FileStream(Path.Combine(folder, "slot.pending"), FileMode.Create, FileAccess.Write, FileShare.None))
                    await Tap(Key.E);
                Check(state.HeldItemId == null && File.ReadAllText(slot) == beforeTake,
                    "Failed E pickup write leaves the hand and slot unchanged");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                await Frames(1);
                Check(keyboard.eKey.isPressed && state.HeldItemId == null, "Short E waits for release");
                await Frames();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Frames();
                Check(state.HeldItemId == target.Id && Vector3.Distance(before, player.transform.position) < .15f,
                    $"E aimed at find does not climb: {before} -> {player.transform.position}; " +
                    $"camera={view.position}, target={target.Id}, bounds={shape.bounds}, hints={string.Join(" | ", hints)}");
                Check(!hints.Any(hint => hint.Contains("E  Залезть")), "No competing climb hint over find");
                Check(VisibleText("E  Отпустить") && (bool)Field(session, "latchedGrip"), "E latches physical grip without LMB");
                target.GetComponent<Rigidbody>().isKinematic = false;
                var beforePull = target.transform.position;
                var pullStarted = Time.fixedTime;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.S));
                await Frames(15);
                var movingBack = keyboard.sKey.isPressed;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Frames();
                var pullHit = Physics.Raycast(view.position, view.forward, out var pullRay, 3f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                Check(Vector3.Distance(before, player.transform.position) > .05f && state.HeldItemId == target.Id &&
                    Vector3.Distance(beforePull, target.transform.position) > .05f,
                    $"Latched find moves with player without LMB: player={before}->{player.transform.position}, " +
                    $"camera={view.position}, S={movingBack}, LMB={mouse.leftButton.isPressed}, fixedTime={Time.fixedTime - pullStarted:F3}, " +
                    $"target={beforePull}->{target.transform.position}, bounds={shape.bounds}, hit={(pullHit ? pullRay.collider.name : "none")}");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                await Frames();
                until = Time.unscaledTime + .55f;
                await Wait.Until(() => Time.unscaledTime >= until);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Frames();
                Check(state.HeldItemId == target.Id, "Long E does not drop the held item");
                var beforeDrop = File.ReadAllText(slot);
                using (new FileStream(Path.Combine(folder, "slot.pending"), FileMode.Create, FileAccess.Write, FileShare.None))
                    await Tap(Key.E);
                Check(state.HeldItemId == target.Id && (bool)Field(session, "latchedGrip") && File.ReadAllText(slot) == beforeDrop,
                    "Failed E drop write preserves the latched find and slot");
                await Tap(Key.E);
                Check(state.HeldItemId == null, "Short E releases the latched find");
                player.Place((Transform)Field(session, "outside"));
                await Frames();
                before = player.transform.position;
                target.Place(view.position + view.forward * 1.1f, Quaternion.identity);
                target.GetComponent<Rigidbody>().isKinematic = true;
                Physics.SyncTransforms();
                await Aim(target.Id);
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
                await Frames();
                Check(state.HeldItemId == target.Id && !(bool)Field(session, "latchedGrip"), "Direct LMB still grips the find");
                target.GetComponent<Rigidbody>().isKinematic = false;
                Check(VisibleText("E  Залезть"), "While dragging, E offers climbing at the rim");
                await Tap(Key.E);
                Check(Vector3.Distance(before, player.transform.position) > .5f && state.HeldItemId == target.Id,
                    "E crosses the rim with physical LMB grip intact");
                InputSystem.QueueStateEvent(mouse, new MouseState());
                await Frames();
                Check(state.HeldItemId == null, "Release LMB after crossing");
                player.Place((Transform)Field(session, "outside"));
                await Frames();
                before = player.transform.position;
                target.Place(view.position + view.right * 2f, Quaternion.identity);
                var parcel = items["parcel-a"];
                parcel.Place(view.position + view.forward * 1.2f, Quaternion.identity);
                parcel.GetComponent<Rigidbody>().isKinematic = true;
                Physics.SyncTransforms();
                await Aim(parcel.Id);
                Check(VisibleText("E  Открыть") && !VisibleText("E  Залезть"), "Only package action at rim");
                await Tap(Key.E);
                Check((bool)Read(slot)["world"].Single(row => (string)row["key"] == parcel.Id)["opened"] &&
                    Vector3.Distance(before, player.transform.position) < .15f, "E opens package without climbing");
                await Aim(parcel.Id);
                Check(VisibleText("E  Взять"), "Opened shell offers a pickup instead of a second spill");
                await Tap(Key.E);
                Check(state.HeldItemId == parcel.Id && (bool)Field(session, "latchedGrip"), "E takes the empty package");
                await HoldE();
                Check(state.HeldItemId == parcel.Id && (bool)Read(slot)["world"].Single(row => (string)row["key"] == parcel.Id)["crushed"],
                    "Long E crushes the held empty carton without releasing it");
                parcel.GetComponent<Rigidbody>().isKinematic = false;
                await Tap(Key.E);
                Check(state.HeldItemId == null && Read(slot)["world"].All(row => (string)row["package"] != parcel.Id),
                    "E releases empty shell without duplicating contents");
                await AimAt(player, view.position + Vector3.up * 3f + view.forward);
                Check(VisibleText("E  Залезть"), "Rim action returns when clear of loot");
                await Tap(Key.E);
                Check(Vector3.Distance(before, player.transform.position) > .5f, "E climbs only after clearing aim");
                player.Place((Transform)Field(session, "exit"));
                await Frames();
                before = player.transform.position;
                target.Place(view.position + view.forward * 1.1f, Quaternion.identity);
                target.GetComponent<Rigidbody>().isKinematic = true;
                Physics.SyncTransforms();
                await Aim(target.Id);
                Check(!VisibleText("E  Перелезть через забор"), "No competing gate hint over find");
                await Tap(Key.E);
                Check(state.HeldItemId == target.Id && Field(session, "mode").ToString() == "Search", "E takes find instead of opening return overlay");
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
                await Frames();
                Check(state.HeldItemId == target.Id && !(bool)Field(session, "latchedGrip"), "LMB transfers the E-held find to physical grip");
                target.GetComponent<Rigidbody>().isKinematic = false;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                await Frames(15);
                Check(Vector3.Distance(before, player.transform.position) > .05f && state.HeldItemId == target.Id,
                    "Grip remains while moving");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.QueueStateEvent(mouse, new MouseState());
                await Frames();
                Check(state.HeldItemId == null, "Releasing LMB drops the find");
                player.Place((Transform)Field(session, "exit"));
                await Frames();
                target.Place(view.position + view.forward * 1.1f, Quaternion.identity);
                target.GetComponent<Rigidbody>().isKinematic = true;
                Physics.SyncTransforms();
                await Aim(target.Id);
                await Tap(Key.E);
                Check(state.HeldItemId == target.Id, "E grips again before throw");
                target.GetComponent<Rigidbody>().isKinematic = false;
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 2 });
                await Frames(1);
                Check(state.HeldItemId == null && Vector3.Dot(target.GetComponent<Rigidbody>().linearVelocity, view.forward) > .3f,
                    "RMB releases and accelerates the same find in view direction");
                InputSystem.QueueStateEvent(mouse, new MouseState());
                await Frames();
                await AimAt(player, view.position + Vector3.up * 3f + view.forward);
                Check(VisibleText("E  Перелезть через забор"), "Return action available when aim is clear");
                await Tap(Key.E);
                Check(Field(session, "mode").ToString() == "Return", "E opens return overlay");
                await Tap(Key.Escape);
                Check(Field(session, "mode").ToString() == "Search", "Return can be cancelled");
                player.Place((Transform)Field(session, "exit"));
                await Frames();
                target.Place(view.position + view.forward * 1.1f, Quaternion.identity);
                target.GetComponent<Rigidbody>().isKinematic = true;
                Physics.SyncTransforms();
                await Aim(target.Id);
                await Tap(Key.E);
                target.GetComponent<Rigidbody>().isKinematic = false;
                Check(state.HeldItemId == target.Id, "E-held item prepared for continuation");
                await Tap(Key.F5);
                Check(state.Error == null && (string)Read(slot)["held"] == target.Id, "Save retains the same held instance");
                return Report();
            }
            if (legacyWorkshop)
            {
                Check(second && session.gameObject.scene.name == "SecondYard" && (int)saved["pileGeneratorVersion"] == 8 &&
                    state.Bag.TryGetPlacement("dial-a", out _) && saved["hasResidentialAccess"] == null,
                    "Existing workshop slot opens with its old yard and packed item, before residential fields existed");
                player.Place((Transform)Field(session,"outside"));
                await ReturnHome();
                Check(state.AtHome && state.Home.Any(item => item.key == "dial-a"), "Old workshop cargo returned home");
                return Report();
            }
            if (residential)
            {
                await VerifyResidential();
                return Report();
            }
            if (eventKind != 0)
            {
                await VerifyEvent();
                return Report();
            }
            if (cameraPan)
            {
                await VerifyWorkshopCamera();
                return Report();
            }
            if (fuseBox)
            {
                await VerifyFuseBox();
                return Report();
            }
            if (shoeBox)
            {
                await VerifyShoeBox();
                return Report();
            }
            if (phase == "resume")
            {
                Check(state.Bag.TryGetPlacement(evidence,out _) && (second || state.Bag.TryGetPlacement("turntable-rp07",out _)),
                    "Evidence still packed");
                Check(rows.Any(row=>(string)row["key"]=="sack-a" && (bool)row["opened"]) &&
                    rows.All(row=>string.IsNullOrEmpty((string)row["package"])), "No respawn in open shells");
                if (physical)
                {
                    var carton = items["parcel-a"];
                    Check((bool)rows.Single(row => (string)row["key"] == carton.Id)["crushed"] &&
                        carton.transform.localScale.y < 0.20f, "Crushed carton shape restored");
                }
                await Aim("sack-a");
                await Click(1);
                Check(Read(slot)["world"].Select(row => (string)row["key"]).SequenceEqual(rows.Select(row => (string)row["key"])) &&
                    Read(slot)["world"].All(row => string.IsNullOrEmpty((string)row["package"])), "No second spill");
                await Tap(Key.E);
                Check(player.transform.position.z < 0, "Climbed out");
                await ReturnHome();
                Check(state.AtHome && state.Home.Count(t=>t.key==evidence)==1, "One copy home");
                return Report();
            }
            Check(state.Bag.TryGetPlacement("dial-a",out _) && (int)saved["pileGeneratorVersion"] == (second?8:40),
                "Previous pile with one packed item");
            if (english)
            {
                await Aim("parcel-a");
                Check(VisibleText("E  Open"), "EN full carton action");
                await Click(1);
                await Frames(20);
                await Aim("parcel-a");
                Check(VisibleText("Hold E — Crush"), "EN empty carton action");
                await HoldE();
                Check(VisibleText("E  Take") && !VisibleText("Hold E — Crush"), "EN flattened carton action");
                return Report();
            }
            await Tap(Key.E);
            await ReturnHome();
            // Stage the progress flags at home, then use normal departure and all normal search actions.
            run = Field(state,"current");
            var flags = JObject.Parse(JsonUtility.ToJson(run));
            flags["hasSold"] = true;
            flags["story"] = second ? 7 : 0;
            flags["quests"] = new JArray(new JObject {["id"]="trader-turntable",["step"]="show-turntable",["acceptedExpedition"]=1});
            flags["runId"] = ChooseOrdinaryRun(state, (string)flags["runId"], (state.Expedition + 1, second ? 1 : 0));
            JsonUtility.FromJsonOverwrite(flags.ToString(Formatting.None),run);
            await Tap(second?Key.V:Key.E);
            session = await SearchReady();
            player = (SearchPlayer)Field(session,"player");
            items = ((SearchItem[])Field(session,"items")).ToDictionary(i=>i.Id);
            saved = Read(slot);
            Check((int)saved["pileGeneratorVersion"]==45 && (bool)saved["secondYard"]==second &&
                (int)saved["goodsCount"]==(second?12:10), $"New {saved["pileStage"]} pile, seed {saved["pileSeed"]}");
            player.Place((Transform)Field(session,"outside"));
            await Frames();
            if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
            await Tap(Key.E);
            Check(player.transform.position.z > .5f, $"Entered at {player.transform.position}");
            await Frames(45);
            var support = ((BoxCollider)Field(session,"containerFloor")).transform.parent.Find("Pile supports");
            Check(support && support.childCount > 0 && support.GetComponentsInChildren<MeshRenderer>()
                .Count(r=>r.enabled && r.GetComponent<MeshFilter>().sharedMesh != null)==support.childCount,
                "All support pieces rendered");
            if (!physical)
                await Sample(session,state,player,items,second,checks);
            await Frames(30);
            if (!second) await Pack("turntable-rp07",0,0);
            await Pack(evidence,second?0:4,0);
            var beforeClearing = physical ? await MeasureFrames() : "";
            foreach (var shell in second ? new[]{"parcel-a","sack-a"} : new[]{"sack-a"})
            {
                if (physical && shell == "parcel-a")
                {
                    var carton = items[shell];
                    var fullSlot = File.ReadAllText(slot);
                    await Aim(shell);
                    await Tap(Key.R);
                    Check(File.ReadAllText(slot) == fullSlot && VisibleText("E  Открыть"),
                        "Full carton offers opening and ignores crush");
                    var bounds = carton.GetComponent<Collider>().bounds;
                    var lid = new GameObject("GP020 blocked spill");
                    try
                    {
                        lid.transform.position = new Vector3(bounds.center.x, bounds.max.y + 0.13f, bounds.center.z);
                        lid.AddComponent<BoxCollider>().size = new Vector3(bounds.size.x, 0.14f, bounds.size.z);
                        Physics.SyncTransforms();
                        await Aim(shell);
                        await Click(1);
                        Check(File.ReadAllText(slot) == fullSlot, "Blocked spill preserves full carton and revision");
                    }
                    finally { Object.Destroy(lid); }
                    await Frames();
                }
                await Aim(shell);
                await Click(1);
                await Frames(20);
                var after = Read(slot)["world"];
                Check(after.Any(row=>(string)row["key"]==shell && (bool)row["opened"]) &&
                    after.All(row=>(string)row["package"]!=shell), shell+" opened");
                if (physical && shell == "parcel-a")
                {
                    await Aim(shell);
                    var carton = items[shell];
                    var fullHeight = carton.transform.localScale.y;
                    var openSlot = File.ReadAllText(slot);
                    using (new FileStream(Path.Combine(folder, "slot.pending"), FileMode.Create, FileAccess.Write, FileShare.None))
                        await Tap(Key.R);
                    Check(carton.transform.localScale.y == fullHeight && File.ReadAllText(slot) == openSlot,
                        "Failed write leaves open carton unchanged");
                    await Aim(shell);
                    await Tap(Key.R);
                    Check(carton.transform.localScale.y < fullHeight * 0.2f &&
                        (bool)Read(slot)["world"].Single(row => (string)row["key"] == shell)["crushed"],
                        "Smaller carton collider and mesh persisted together");
                    await Aim(shell);
                    var revision = Read(slot)["revision"].Value<long>();
                    await Tap(Key.R);
                    Check(Read(slot)["revision"].Value<long>() == revision, "Crush is idempotent");
                }
            }
            var released = Read(slot)["world"].Where(row=>(string)row["originalPackage"]=="sack-a").ToArray();
            var single = released.Select(row=>items[(string)row["key"]]).FirstOrDefault(i=>
                i.Placement(0,0,0).Width*i.Placement(0,0,0).Height==4);
            if (single!=null) await Pack(single.Id,4,second?0:2);
            if (physical)
            {
                await Aim("sack-a");
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
                await Frames();
                Check(state.HeldItemId == "sack-a" && VisibleText("ПКМ  Бросить"), "Grab empty sack");
                await Tap(Key.Tab);
                Check(!Object.FindAnyObjectByType<SearchHud>().Bag.gameObject.activeSelf,
                    "Empty shell cannot be placed in the bag");
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 3 });
                await Frames();
                Check(state.HeldItemId == null && Read(slot)["world"].All(row =>
                    string.IsNullOrEmpty((string)row["package"])), "Throw empty sack without spawning contents");
                InputSystem.QueueStateEvent(mouse, new MouseState());
                await Frames();
                await VerifyObstruction();
                checks.Add($"90 frame samples each. Before clearing {beforeClearing}. After clearing {await MeasureFrames()}.");
            }
            Check(state.Error == null && state.Bag.Count >= (second?1:2), "Partial pile saved");
            return Report();

            async Task ReturnHome()
            {
                player.Place((Transform)Field(session,"exit"));
                await Tap(Key.E);
                await Tap(Key.Enter);
                await Wait.Until(()=>Object.FindAnyObjectByType<SettlementSession>() is {} home && HasControl(home));
                await Frames();
            }

            async Task VerifyEvent()
            {
                var yard = eventKind == 1 ? 1 : eventKind == 2 ? 0 : 2;
                var yardName = yard == 1 ? "SecondYard" : yard == 2 ? "ResidentialYard" : "ContainerSearch";
                var eventName = eventKind == 1 ? "Переезд" : eventKind == 2 ? "Закрытие мастерской" : "Куча уже частично разобрана";
                if (phase == "resume")
                {
                    Check(session.gameObject.scene.name == yardName && (int)saved["pileEvent"] == eventKind &&
                        (int)saved["eventLead"] == 0 && !(bool)saved["eventLeadChecked"], "Cold resume retains the event and consumes the hint");
                    Check((int)saved["goodsCount"] == (eventKind == 3 ? 6 : yard == 1 ? 12 : 10) &&
                        state.Bag.Count == 1, "Saved event count and cargo restored");
                    Check(rows.Single(row => (string)row["key"] == "sack-a")["opened"].Value<bool>() &&
                        rows.All(row => (string)row["package"] != "sack-a"), "Opened sack remains empty");
                    await Frames();
                    await Tap(Key.Escape);
                    Check(VisibleText(eventName), "Pause shows saved event name");
                    await Tap(Key.Escape);
                    var cargo = rows.Single(row => (bool)row["packed"])["key"].Value<string>();
                    var trip = state.Expedition;
                    player.Place((Transform)Field(session,"outside"));
                    await ReturnHome();
                    Check(state.AtHome && (int)Read(slot)["pileEvent"] == 0 &&
                        state.Home.Count(item => item.key == cargo && item.expedition == trip) == 1,
                        "Returning home clears the visit and delivers the cargo once");
                    return;
                }

                player.Place((Transform)Field(session,"outside"));
                await ReturnHome();
                var current = Field(state,"current");
                var flags = JObject.Parse(JsonUtility.ToJson(current));
                flags["hasSold"] = true;
                flags["story"] = yard == 0 ? 0 : 7;
                flags["hasResidentialAccess"] = yard == 2;
                flags["quests"] = new JArray(new JObject { ["id"]="trader-turntable",["step"]="show-turntable",["acceptedExpedition"]=1 });
                // Choose a deterministic fixture with an ordinary first visit and a matching event on the following one.
                flags["runId"] = ChooseEventRun(state, state.Expedition, yard, eventKind);
                JsonUtility.FromJsonOverwrite(flags.ToString(Formatting.None),current);
                await Tap(Key.E);
                session = await SearchReady();
                player = (SearchPlayer)Field(session,"player");
                Check((int)Read(slot)["pileEvent"] == 0 && (int)Read(slot)["goodsCount"] == (yard == 0 ? 10 : 12),
                    "Normal visit uses the current progress profile");
                player.Place((Transform)Field(session,"outside"));
                await ReturnHome();

                if (eventKind == 1)
                {
                    await Tap(Key.T);
                    await WaitSettlement("Trader");
                    var before = File.ReadAllText(slot);
                    await UseTrader("Dealer");
                    using (new FileStream(Path.Combine(folder,"slot.pending"), FileMode.Create, FileAccess.Write, FileShare.None))
                        await SelectLeadTopic();
                    Check(File.ReadAllText(slot) == before && VisibleText("Не удалось сохранить ответ"), "Failed hint write leaves the previous slot");
                    await Tap(Key.Escape);
                    await UseTrader("Dealer");
                    await SelectLeadTopic();
                    Check(VisibleText("Двор мастерских: Переезд") && VisibleText("на следующую вылазку") &&
                        (int)Read(slot)["eventLead"] == 1 && (int)Read(slot)["eventLeadYard"] == 1,
                        "Trader reports the upcoming event in a specific accessible yard and saves it");
                    var hint = File.ReadAllText(slot);
                    await Tap(Key.Escape);
                    await UseTrader("Dealer");
                    await SelectLeadTopic();
                    Check(File.ReadAllText(slot) == hint && VisibleText("Двор мастерских: Переезд"), "Repeated question cannot reroll the hint");
                    await Tap(Key.Escape);
                    await UseTrader("Door");
                    await WaitSettlement("Home");
                    Check(VisibleText("Двор мастерских: Переезд"), "Home retains the direction before departure");
                    if (leadOnly) return;
                    before = File.ReadAllText(slot);
                    using (new FileStream(Path.Combine(folder,"slot.pending"), FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        await Tap(Key.V);
                        await WaitSettlement("Home");
                        await Frames(15);
                        Check(state.AtHome && File.ReadAllText(slot) == before, "Failed departure retains the saved hint");
                    }
                }

                await Tap(yard == 1 ? Key.V : yard == 2 ? Key.N : Key.E);
                session = await SearchReady();
                player = (SearchPlayer)Field(session,"player");
                items = ((SearchItem[])Field(session,"items")).ToDictionary(item => item.Id);
                var manifest = Read(slot);
                Check(session.gameObject.scene.name == yardName && (int)manifest["pileGeneratorVersion"] == 45 &&
                    (int)manifest["pileEvent"] == eventKind && (int)manifest["eventLead"] == 0 && !(bool)manifest["eventLeadChecked"],
                    "Correct event and yard committed with the manifest, pending hint cleared");
                Check((int)manifest["goodsCount"] == (eventKind == 3 ? 6 : yard == 1 ? 12 : 10) &&
                    (bool)manifest["hasParcel"] == (yard == 1), "Event uses the expected goods and packaging counts");
                player.Place((Transform)Field(session,"outside"));
                await Frames();
                if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
                await Tap(Key.E);
                Check(player.transform.position.z > .5f, "Event pile is accessible from the rim");
                await Frames(45);
                await Tap(Key.Escape);
                Check(VisibleText(eventName), "Event label is shown in the pause view");
                await Tap(Key.Escape);
                await Aim("sack-a");
                await Click(1);
                await Frames(20);
                Check(Read(slot)["world"].All(row => (string)row["package"] != "sack-a"), "Event sack opens and spills once");
                if (yard == 1) await Pack("batch-recorder",0,0);
                else if (yard == 0)
                {
                    await Aim("home-tag");
                    await Pack("turntable-rp07",0,0);
                }
                else
                {
                    var candidate = Read(slot)["world"].Where(row => string.IsNullOrEmpty((string)row["package"]) &&
                        (string)row["key"] is not ("sack-a" or "crate-a" or "cabinet-a"))
                        .Select(row => items[(string)row["key"]]).First(item => item.Placement(0,0,0).Width *
                            item.Placement(0,0,0).Height <= 8 && FindAim(player.ViewCamera.transform.position,item.GetComponent<Collider>()).HasValue);
                    await Pack(candidate.Id,0,0);
                }
                Check(state.Bag.Count == 1 && state.Error == null, "A find can be taken from the event pile and saved");
            }

            async Task SelectLeadTopic()
            {
                var button = Object.FindAnyObjectByType<SearchHud>().GetComponentsInChildren<UnityEngine.UI.Button>()
                    .Single(item => item.GetComponentInChildren<UnityEngine.UI.Text>()?.text == "Есть новости со дворов?");
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(button.gameObject);
                await Tap(Key.Enter);
            }

            async Task VerifyResidential()
            {
                if (phase == "route")
                {
                    Check(!second && session.gameObject.scene.name == "ContainerSearch" &&
                        (int)saved["pileGeneratorVersion"] == 40 && state.Bag.TryGetPlacement("dial-a", out _) &&
                        saved["hasResidentialAccess"] == null, "Existing service yard slot and packed item load");
                    player.Place((Transform)Field(session,"outside"));
                    await ReturnHome();
                    Check(state.AtHome && state.Home.Any(item => item.key == "dial-a"), "Old service cargo returned home");
                    await Tap(Key.V);
                    Check(state.AtHome, "Workshop departure is gated before the lead");

                    var noMoney = File.ReadAllText(slot);
                    await Tap(Key.N);
                    Check(VisibleText("5000 ₽") && VisibleText("Не хватает денег"), "Home access offer shows price and insufficient balance");
                    await Tap(Key.Enter);
                    Check(File.ReadAllText(slot) == noMoney && state.AtHome, "Insufficient funds leave the slot and location unchanged");
                    await Tap(Key.Escape);
                    Check(File.ReadAllText(slot) == noMoney, "Cancelling offer does not write");

                    var current = Field(state, "current");
                    var progression = JObject.Parse(JsonUtility.ToJson(current));
                    progression["cash"] = 5000;
                    progression["hasSold"] = true;
                    progression["story"] = 7;
                    progression["runId"] = ChooseOrdinaryRun(state, (string)progression["runId"],
                        (state.Expedition + 1, 1), (state.Expedition + 2, 2));
                    JsonUtility.FromJsonOverwrite(progression.ToString(Formatting.None), current);
                    await Tap(Key.F5);
                    await Tap(Key.V);
                    session = await SearchReady();
                    player = (SearchPlayer)Field(session,"player");
                    Check(session.gameObject.scene.name == "SecondYard" && Read(slot)["world"].Any(i => (string)i["key"] == "batch-recorder"),
                        "Workshop remains available after lead with its required evidence");
                    player.Place((Transform)Field(session,"outside"));
                    await ReturnHome();

                    var before = File.ReadAllText(slot);
                    await Tap(Key.N);
                    using (new FileStream(Path.Combine(folder,"slot.pending"), FileMode.Create, FileAccess.Write, FileShare.None))
                        await Tap(Key.Enter);
                    Check(state.Balance == 5000 && File.ReadAllText(slot) == before && !(bool)Read(slot)["hasResidentialAccess"],
                        "Failed access write preserves balance and locked access");
                    await Tap(Key.Enter);
                    Check(state.AtHome && state.Balance == 0 && (bool)Read(slot)["hasResidentialAccess"] &&
                        (int)Read(slot)["cash"] == 0 && VisibleText("Доступ куплен"), "Paid exactly 5000 and saved permanent access");
                    await Tap(Key.N);
                    session = await SearchReady();
                    player = (SearchPlayer)Field(session,"player");
                    items = ((SearchItem[])Field(session,"items")).ToDictionary(i=>i.Id);
                    Check(session.gameObject.scene.name == "ResidentialYard" && (bool)Read(slot)["residentialYard"] &&
                        !(bool)Read(slot)["secondYard"] && state.Balance == 0, "Purchased direction starts new residential expedition");
                    var world = Read(slot)["world"];
                    Check((int)Read(slot)["pileGeneratorVersion"] == 45 && (int)Read(slot)["goodsCount"] == 12 &&
                        world.All(i => (string)i["key"] is not ("home-tag" or "batch-recorder" or "turntable-rp07")),
                        "Shared progress profile with separate story locations");
                    var ambient = Object.FindObjectsByType<AudioSource>().Single(a => a.gameObject.name == "Residential ambience");
                    Check(ambient.isPlaying && ambient.loop && ambient.clip.length > 20, "Residential ambient loop playing");
                    player.Place((Transform)Field(session,"outside"));
                    await Frames();
                    if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
                    await Tap(Key.E);
                    Check(player.transform.position.z > .5f, "Climbed into lifting skip");
                    await Frames(45);
                    await Sample(session, state, player, items, false, checks, residential: true);
                    await Frames(30);
                    await Aim("sack-a");
                    await Click(1);
                    await Frames(20);
                    Check((bool)Read(slot)["world"].Single(i => (string)i["key"] == "sack-a")["opened"] &&
                        Read(slot)["world"].All(i => (string)i["package"] != "sack-a"), "Sack opened and contents released");
                    await Aim("parcel-a");
                    await Click(1);
                    await Frames(20);
                    await Aim("parcel-a");
                    await Tap(Key.R);
                    Check((bool)Read(slot)["world"].Single(i => (string)i["key"] == "parcel-a")["crushed"], "Empty carton crushed and saved");
                    var candidate = Read(slot)["world"].Where(row => string.IsNullOrEmpty((string)row["package"]) &&
                        (string)row["key"] is not ("sack-a" or "parcel-a" or "crate-a" or "cabinet-a"))
                        .Select(row => items[(string)row["key"]]).First(item =>
                            item.Placement(0,0,0).Width * item.Placement(0,0,0).Height <= 8 &&
                            FindAim(player.ViewCamera.transform.position,item.GetComponent<Collider>()).HasValue);
                    await Pack(candidate.Id,0,0);
                    Check(state.Bag.Count == 1 && state.Error == null, "Residential cargo and partial search saved");
                    return;
                }

                Check(session.gameObject.scene.name == "ResidentialYard" && (bool)saved["residentialYard"] &&
                    (bool)saved["hasResidentialAccess"] && state.Balance == 0 && state.Bag.Count == 1,
                    "Cold resume restores selected yard, paid access, cash and one cargo item");
                Check(rows.Single(i => (string)i["key"] == "parcel-a")["crushed"].Value<bool>() &&
                    items["parcel-a"].transform.localScale.y < .2f && rows.All(i => string.IsNullOrEmpty((string)i["package"])),
                    "Opened shells and crushed carton restored");
                await Aim("sack-a");
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
                await Frames();
                Check(state.HeldItemId == "sack-a", "Restored empty sack can be grabbed");
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 3 });
                await Frames();
                InputSystem.QueueStateEvent(mouse, new MouseState());
                await Frames();
                Check(state.HeldItemId == null && Read(slot)["world"].All(i => string.IsNullOrEmpty((string)i["package"])) &&
                    Read(slot)["world"].Select(i => (string)i["key"]).SequenceEqual(rows.Select(i => (string)i["key"])),
                    "Throwing the empty sack produces no duplicate contents");
                var cargo = rows.Single(i => (bool)i["packed"])["key"].Value<string>();
                var expedition = state.Expedition;
                await Tap(Key.E);
                Check(player.transform.position.z < 0, "Climbed out of residential skip");
                await ReturnHome();
                Check(state.AtHome && state.Home.Count(i => i.key == cargo && i.expedition == expedition) == 1 &&
                    (bool)Read(slot)["hasResidentialAccess"] && !(bool)Read(slot)["residentialYard"],
                    "Cargo delivered once, visit flag cleared and paid access persists");
                await Tap(Key.N);
                session = await SearchReady();
                Check(session.gameObject.scene.name == "ResidentialYard" && state.Expedition == expedition + 1 &&
                    state.Balance == 0 && (bool)Read(slot)["hasResidentialAccess"], "Repeated visit requires no new payment");
                player = (SearchPlayer)Field(session,"player");
                if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
                await AimAt(player, new Vector3(8, 1.4f, 3.2f));
                await Frames();
            }

            async Task Aim(string id)
            {
                var shape=items[id].GetComponent<Collider>();
                var aim=FindAim(player.ViewCamera.transform.position,shape);
                if (aim.HasValue) await AimAt(player,aim.Value);
                var view=player.ViewCamera.transform;
                var ok=aim.HasValue && Physics.Raycast(view.position,view.forward,out var hit,3f,Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) && hit.collider==shape;
                Check(ok, "Aim "+id+(ok?"":DescribeAimFailure(player,shape)+$" delta={mouse.delta.ReadValue()}"));
            }

            async Task HoldE(float seconds = .65f)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                await Wait.Until(() => keyboard.eKey.isPressed);
                var until = Time.unscaledTime + seconds;
                await Wait.Until(() => Time.unscaledTime >= until);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Frames();
            }

            async Task UseLegacyOrE()
            {
                if (fdUse) await HoldE();
                else await Tap(Key.R);
            }

            async Task VerifyFDInspection()
            {
                async Task Scroll(float direction, int count)
                {
                    for (int i = 0; i < count; i++)
                    {
                        InputSystem.QueueDeltaStateEvent(mouse.scroll, new Vector2(0, direction * 120));
                        await Frames();
                    }
                }

                void CheckFrustum(SearchItem item, bool fullyVisible)
                {
                    var camera = player.ViewCamera;
                    var corners = item.GetComponentsInChildren<Renderer>()
                        .Where(r => r.enabled && r is MeshRenderer or SkinnedMeshRenderer)
                        .SelectMany(r => Enumerable.Range(0, 8).Select(i => r.transform.TransformPoint(r.localBounds.center + Vector3.Scale(r.localBounds.extents,
                            new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)))))
                        .Select(camera.WorldToViewportPoint).ToArray();
                    Check(corners.Length > 0 && corners.Min(p => p.z) > camera.nearClipPlane,
                        item.Id + " stays ahead of the near clipping plane");
                    if (fullyVisible)
                        Check(corners.All(p => p.x >= 0 && p.x <= 1 && p.y >= 0 && p.y <= 1),
                            item.Id + " fits completely in the viewport");
                }

                foreach (var id in new[] { "radio-a", "dial-a", "home-tag", "fridge-a" })
                {
                    var item = items[id];
                    var shape = item.GetComponent<Collider>();
                    var center = shape.bounds.center;
                    var marker = new GameObject("FD-040 aim position");
                    marker.transform.position = new Vector3(center.x, .035f, center.z - 1.35f);
                    player.Place(marker.transform);
                    Object.Destroy(marker);
                    await Frames();
                    await Aim(id);
                    await Tap(Key.E);
                    Check(state.HeldItemId == id, "E takes " + id);
                    var scale = item.transform.localScale;
                    var distance = (float)Field(session, "holdDistance");
                    await Tap(Key.Q);
                    Check((bool)Field(session, "inspecting") && !shape.enabled, "Q isolates " + id + " for inspection");
                    var initial = item.transform.localScale.magnitude;
                    CheckFrustum(item, true);
                    var controls = (UnityEngine.UI.Text)Field(Object.FindAnyObjectByType<SearchHud>(), "controls");
                    Check(controls.preferredWidth <= controls.rectTransform.rect.width + 2f &&
                        controls.preferredHeight <= controls.rectTransform.rect.height + 2f, id + " inspection controls fit in HUD");
                    await Scroll(1, 14);
                    Check(item.transform.localScale.magnitude > initial * 1.7f, id + " wheel gives substantially closer detail");
                    CheckFrustum(item, false);
                    if (id != "fridge-a")
                    {
                        ScreenCapture.CaptureScreenshot(Path.Combine(folder, id + "-close.png"));
                        await Frames(5);
                    }
                    var orientation = item.transform.rotation;
                    InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(110, 30));
                    await Frames();
                    Check(Quaternion.Angle(item.transform.rotation, orientation) > 10f, id + " rotates at close range");
                    CheckFrustum(item, false);
                    await Scroll(-1, 20);
                    Check(item.transform.localScale.magnitude < initial, id + " wheel zooms out");
                    CheckFrustum(item, true);
                    if (id == "fridge-a")
                    {
                        ScreenCapture.CaptureScreenshot(Path.Combine(folder, id + "-far.png"));
                        await Frames(5);
                    }
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Q));
                    await Wait.Until(() => (float)Field(session, "inspectionExitStarted") >= 0f,
                        because: "inspection return started");
                    Check(!shape.enabled && (bool)Field(session, "inspecting"), id + " keeps physics suspended during the return animation");
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    await Wait.Until(() => (float)Field(session, "inspectionExitStarted") < 0f,
                        because: "inspection return finished");
                    await Frames();
                    Check(!(bool)Field(session, "inspecting") && shape.enabled && state.HeldItemId == id &&
                        Vector3.Distance(item.transform.localScale, scale) < .001f &&
                        Mathf.Abs((float)Field(session, "holdDistance") - distance) < .001f,
                        id + " returns to the physical grip and original scale/distance");
                    await Scroll(1, 1);
                    if (Mathf.Abs((float)Field(session, "holdDistance") - distance) < .001f) await Scroll(-1, 1);
                    Check(Mathf.Abs((float)Field(session, "holdDistance") - distance) > .001f, id + " wheel outside inspection adjusts physical grip");
                    await Tap(Key.E);
                    Check(state.HeldItemId == null, id + " releases normally after inspection");
                }
            }

            async Task VerifyFDUses()
            {
                async Task Approach(string id)
                {
                    var shape = items[id].GetComponent<Collider>();
                    var center = shape.bounds.center;
                    var marker = new GameObject("FD-020 aim position");
                    marker.transform.position = new Vector3(center.x, .035f, center.z - 1.35f);
                    player.Place(marker.transform);
                    Object.Destroy(marker);
                    await Frames();
                    await Aim(id);
                }

                void HintFits(string fragment)
                {
                    var labels = Object.FindAnyObjectByType<SearchHud>().GetComponentsInChildren<UnityEngine.UI.Text>()
                        .Where(label => label.gameObject.activeInHierarchy && label.enabled && label.text.Contains(fragment)).ToArray();
                    Check(labels.Length > 0 && labels.All(label => label.preferredHeight <= label.rectTransform.rect.height + 2f &&
                        label.preferredWidth <= label.rectTransform.rect.width + 2f),
                        "Visible hint fits: " + fragment + " " + string.Join(" | ", labels.Select(label =>
                            $"{label.preferredWidth:F1}x{label.preferredHeight:F1} in {label.rectTransform.rect.size}")));
                }

                await Approach("radio-a");
                HintFits("Удерживать E — Осмотреть");
                await HoldE();
                Check(state.HeldItemId == "radio-a" && (bool)Field(session, "inspecting"),
                    "Long E from world takes radio and enters inspection once");
                var radio = Field(session, "radioInspection");
                var tuning = Field(radio, "tuning");
                Check((int)Field(tuning, "setting") == 0, "Opening inspection does not tune on the same press");
                HintFits("Удерживать E — Настроить радио");
                await Tap(Key.E);
                Check((int)Field(tuning, "setting") == 0, "Short E in inspection does not tune");
                await HoldE(1.0f);
                Check((int)Field(tuning, "setting") == 1, "One long press tunes exactly one step");
                await Tap(Key.RightArrow);
                Check((int)Field(tuning, "setting") == 2, "Arrow tuning remains available");
                await Tap(Key.Q);
                Check(!(bool)Field(session, "inspecting") && state.HeldItemId == "radio-a", "Q returns radio to the hand");
                await HoldE();
                Check((bool)Field(session, "inspecting"), "Long E from hand enters radio inspection");
                await Tap(Key.Q);
                await Tap(Key.E);
                Check(state.HeldItemId == null, "Short E still releases the radio");

                await Approach("radio-b");
                await HoldE();
                Check(state.HeldItemId == "radio-b" && (bool)Field(session, "inspecting") &&
                    Field(Field(session, "radioInspection"), "tuning") == null, "Broken radio remains without tuning");
                await Tap(Key.Q);
                await Tap(Key.E);

                await Approach("teddy-bear-a");
                var bear = items["teddy-bear-a"];
                var mesh = bear.GetComponentInChildren<SkinnedMeshRenderer>();
                HintFits("Удерживать E — Сжать медведя");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                await Wait.Until(() => mesh.GetBlendShapeWeight(0) >= 99f,
                    because: "Bear did not compress with E in the world");
                Check(state.HeldItemId == null, "Squeezing in world does not pick the bear up");
                await AimAt(player, player.ViewCamera.transform.position + Vector3.up * 3f);
                await Wait.Until(() => mesh.GetBlendShapeWeight(0) == 0f, because: "Changing aim did not release compression");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Frames();
                Check(state.HeldItemId == null, "Release after changing aim does not pick up");
                await Approach("teddy-bear-a");
                await Tap(Key.E);
                Check(state.HeldItemId == bear.Id, "Short E takes the bear");
                await Tap(Key.Q);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                await Wait.Until(() => mesh.GetBlendShapeWeight(0) >= 99f, because: "Bear did not compress in inspection");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Wait.Until(() => mesh.GetBlendShapeWeight(0) == 0f, because: "Released E did not relax bear");
                Check((bool)Field(session, "inspecting") && state.HeldItemId == bear.Id, "Squeeze and release preserve inspection");
                await Tap(Key.Q);
                await Tap(Key.E);

                await Approach("retro-mobile-a");
                var antenna = items["retro-mobile-a"].GetComponent<RetroMobileAntenna>();
                await HoldE();
                Check((bool)antenna.GetType().GetProperty("IsFolded", Members).GetValue(antenna) && state.HeldItemId == null,
                    "World E folds antenna without picking it up");
                await Tap(Key.E);
                await HoldE();
                Check(!(bool)antenna.GetType().GetProperty("IsFolded", Members).GetValue(antenna) && state.HeldItemId == "retro-mobile-a",
                    "Held E extends antenna without dropping phone");
                await Tap(Key.E);

                await Approach("supply-water");
                await HoldE();
                Check(!items["supply-water"].gameObject.activeSelf && state.HeldItemId == null,
                    "World E consumes supply without pickup");
                await Approach("supply-crackers");
                await Tap(Key.E);
                await Tap(Key.Q);
                await HoldE();
                Check(!items["supply-crackers"].gameObject.activeSelf && state.HeldItemId == null &&
                    !(bool)Field(session, "inspecting"), "Inspection E consumes supply and clears inspection and hand");

                await Approach("lighter-a");
                await HoldE();
                Check(Field(session, "mode").ToString() == "Paint" && state.HeldItemId == "lighter-a",
                    "World long E equips tool and release leaves it equipped");
                HintFits("E / Esc");
                await Tap(Key.E);
                Check(Field(session, "mode").ToString() == "Search" && state.HeldItemId == "lighter-a",
                    "New E exits working mode and preserves find");
                await Tap(Key.E);
                await HoldE();
                Check(Field(session, "mode").ToString() == "Paint", "Held long E equips tool");
                await Tap(Key.Escape);
                Check(Field(session, "mode").ToString() == "Search", "Esc also exits working mode");
                await Tap(Key.E);
                await Tap(Key.E);
                Check(state.HeldItemId == null, "Two short E gestures resume the grip and put the lighter down");

                await Approach("spring-toy-a");
                var spring = items["spring-toy-a"].GetComponentInChildren<SkinnedMeshRenderer>();
                HintFits("Удерживать E — Сжать витки");
                Check(spring.GetBlendShapeWeight(0) <= .01f, "The intact spring starts relaxed even with an imported blend shape weight");
                await Tap(Key.E);
                await Tap(Key.Q);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                await Wait.Until(() => spring.GetBlendShapeWeight(0) >= 99f, because: "The intact spring did not compress");
                Check(state.HeldItemId == "spring-toy-a", "Holding E compresses the intact spring in inspection");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Frames();
                var releaseDeadline = Time.unscaledTime + 1.5f;
                await Wait.Until(() => spring.GetBlendShapeWeight(0) <= .01f || Time.unscaledTime >= releaseDeadline);
                var squeeze = items["spring-toy-a"].GetComponent<SqueezableLoot>();
                Check(spring.GetBlendShapeWeight(0) <= .01f && (bool)Field(session, "inspecting"),
                    $"Releasing E restores the spring without leaving inspection (E={keyboard.eKey.isPressed}, R={keyboard.rKey.isPressed}, " +
                    $"pressed={Field(squeeze, "pressed")}, compression={Field(squeeze, "compression")}, mesh={spring.GetBlendShapeWeight(0)})");
                await Tap(Key.Q);
                await Tap(Key.E);
                await Approach("spring-toy-crushed");
                var crushed = items["spring-toy-crushed"];
                await Tap(Key.E);
                await Tap(Key.Q);
                await HoldE();
                Check(state.HeldItemId == crushed.Id && (bool)Field(session, "inspecting") &&
                    !crushed.TryGetComponent<SqueezableLoot>(out _), "The permanently crushed spring offers no squeeze action");
                await Tap(Key.Q);
                await Tap(Key.E);

                await Approach("lava-lamp-a");
                var lavaLamp = items["lava-lamp-a"].gameObject;
                var parts = lavaLamp.GetComponentsInChildren<Transform>(true);
                var cap = parts.Single(part => part.name == "LavaCap");
                var blob = parts.Single(part => part.name == "LavaWaxLower");
                var light = cap.GetComponentInChildren<Light>(true);
                var wax = cap.GetComponent<LavaLampEffect>();
                var renderer = blob.GetComponent<MeshRenderer>();
                var coldPosition = blob.localPosition;
                var coldMaterial = renderer.sharedMaterial;
                Check(!light.isActiveAndEnabled && !wax.isActiveAndEnabled, "The broken lava lamp in ItemTest starts cold");
                var show = typeof(LootVisualState).GetMethod("Show", BindingFlags.Static | BindingFlags.NonPublic);
                var clean = Enum.Parse(show.GetParameters()[2].ParameterType, "Clean");
                show.Invoke(null, new[] { lavaLamp, "lava-lamp-a", clean, true });
                await Frames(15);
                Check(light.isActiveAndEnabled && wax.isActiveAndEnabled && renderer.sharedMaterial != coldMaterial &&
                    Vector3.Distance(blob.localPosition, coldPosition) > .00001f,
                    "The same ItemTest lamp emits light, warms the wax and animates it when shown as repaired");
                show.Invoke(null, new[] { lavaLamp, "lava-lamp-a", clean, false });
                Check(!light.isActiveAndEnabled && !wax.isActiveAndEnabled && renderer.sharedMaterial == coldMaterial &&
                    blob.localPosition == coldPosition, "Switching the ItemTest sample back to broken restores the cold material and pose");

                var doll = items["roly-poly-doll-a"];
                var rocker = doll.GetComponent<CapsuleCollider>();
                var body = doll.GetComponent<Rigidbody>();
                var stand = new GameObject("ItemTest doll viewpoint");
                var dollCenter = rocker.bounds.center;
                stand.transform.position = new Vector3(dollCenter.x, .035f, dollCenter.z - 1.35f);
                player.Place(stand.transform);
                await Frames();
                await AimDoll();
                await Tap(Key.E);
                Check(state.HeldItemId == doll.Id, "Short E picks up the doll from its table");
                stand.transform.position = new Vector3(3f, .035f, -6.5f);
                player.Place(stand.transform);
                Object.Destroy(stand);
                await Frames();
                var dollView = player.ViewCamera.transform;
                await AimAt(player, dollView.position + Vector3.forward - Vector3.up * .55f);
                await Tap(Key.Tab);
                var bag = Object.FindAnyObjectByType<SearchHud>().Bag;
                var hand = ((ItemTileView)Field(bag, "handSlot")).Rect;
                Canvas.ForceUpdateCanvases();
                var handPoint = RectTransformUtility.WorldToScreenPoint(null, hand.TransformPoint(hand.rect.center));
                InputSystem.QueueStateEvent(mouse, new MouseState { position = handPoint });
                await Frames();
                await Tap(Key.G);
                Check(state.HeldItemId == null && rocker.enabled && !body.isKinematic,
                    "G drops the ItemTest doll with its rounded physics collider" + DescribeAimFailure(player, rocker));
                var settleUntil = Time.fixedTime + 6f;
                bool Upright() => Vector3.Angle(doll.transform.up, Vector3.up) <= 5f && body.angularVelocity.magnitude < .18f;
                await Wait.Until(() => Upright() || Time.fixedTime >= settleUntil, timeoutMs: 20000);
                Check(Upright() && Mathf.Abs(rocker.bounds.min.y) < .02f, "The doll settles upright on the asphalt" +
                    $" (tilt={Vector3.Angle(doll.transform.up, Vector3.up):F2}, spin={body.angularVelocity.magnitude:F2}, bottom={rocker.bounds.min.y:F3})");
                if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
                await AimDoll();
                await Tap(Key.E);
                Check(state.HeldItemId == doll.Id, "Short E picks up the settled doll");
                await Tap(Key.E);

                async Task AimDoll()
                {
                    var eye = player.ViewCamera.transform;
                    var aim = FindAim(eye.position, rocker);
                    Check(aim.HasValue, "The doll is reachable" + DescribeAimFailure(player, rocker));
                    await AimAt(player, aim.Value);
                    Check(Physics.Raycast(eye.position, eye.forward, out var hit, 3f, Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore) && hit.collider == rocker,
                        "First ray hits the doll" + DescribeAimFailure(player, rocker));
                }

                var testLane = -7f;
                foreach (var id in new[] { "gas-can-a", "fire-extinguisher-a", "spray-paint-ochre", "spray-paint-blue", "spray-paint-red" })
                {
                    await Approach(id);
                    await HoldE();
                    Check(Field(session, "mode").ToString() == "Paint" && state.HeldItemId == id,
                        $"Holding E equips {id} from the ItemTest table");
                    var marker = new GameObject("ItemTest tool position");
                    marker.transform.SetPositionAndRotation(new Vector3(testLane, .035f, -6.5f), Quaternion.identity);
                    player.Place(marker.transform);
                    Object.Destroy(marker);
                    await Frames();
                    await AimAt(player, new Vector3(testLane, 0f, -5.2f));
                    testLane += 1f;
                    var eye = player.ViewCamera.transform;
                    Check(Physics.Raycast(eye.position, eye.forward, out var hit, 3f, Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore) && hit.collider.name == "Asphalt",
                        $"Tool ray hits asphalt: {hit.collider?.name}, position={player.transform.position:F2}, eye={eye.position:F2}");
                    var paintVertices = PaintMeshes().Sum(mesh => mesh.vertexCount);
                    InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
                    await Frames(8);
                    var applied = id switch
                    {
                        "gas-can-a" => GameObject.Find("Wet fuel").GetComponent<ParticleSystem>().particleCount > 0,
                        "fire-extinguisher-a" => GameObject.Find("Surface foam").GetComponent<ParticleSystem>().particleCount > 0,
                        _ => PaintMeshes().Sum(mesh => mesh.vertexCount) > paintVertices
                    };
                    Check(applied, $"Actual LMB use of {id} leaves a visible effect on the test surface");
                    InputSystem.QueueStateEvent(mouse, new MouseState());
                    await Frames();
                    await Tap(Key.Escape);
                    await Tap(Key.E);
                    await Tap(Key.E);
                    Check(state.HeldItemId == null, $"Esc followed by two short E gestures exits tool use and releases {id}");
                }
                Check(PaintMeshes().SelectMany(mesh => mesh.colors32).Distinct().Count() == 3,
                    "Three spray paint cans leave three distinct colors in the same asphalt mesh batch");

                static IEnumerable<Mesh> PaintMeshes() => Object.FindObjectsByType<MeshFilter>()
                    .Where(filter => filter.name == "Spray paint").Select(filter => filter.sharedMesh);
            }

            async Task VerifyDeskLamp()
            {
                const string id = "desk-lamp-a";
                var lamp = items[id];
                var beam = lamp.GetComponentInChildren<Light>(true);
                var shape = lamp.GetComponent<BoxCollider>();
                var marker = new GameObject("Desk lamp test position");
                marker.transform.position = new Vector3(shape.bounds.center.x + .43f, .035f, shape.bounds.center.z + 1.15f);
                player.Place(marker.transform);
                Object.Destroy(marker);
                await Frames();
                await Aim(id);
                Check(!beam.enabled && VisibleText("Включить лампу") &&
                    items["lamp-intact"].GetComponent<DeskLamp>() == null, "Only the new desk lamp has a switch");
                await UseLegacyOrE();
                Check(beam.isActiveAndEnabled && VisibleText("Выключить лампу") &&
                    Physics.Raycast(beam.transform.position, beam.transform.forward, out var hit, beam.range) &&
                    hit.collider.name == "Worktop", "Lamp illuminates the worktop");
                if (!fdUse && phase == "route")
                {
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, "views", "desk-lamp.png"));
                    await Frames();
                }
                await UseLegacyOrE();
                Check(!beam.enabled && state.HeldItemId == null, "Second use turns off the lamp without picking it up");
                player.Place((Transform)Field(session, "yardEntry"));
                await Frames();
            }

            async Task VerifyVintageCRT()
            {
                const string id = "vintage-crt-a";
                var television = items[id].GetComponent<VintageCRTDisplay>();
                Check(television != null && !television.IsPlaying,
                    "The test television starts with its film stopped");
                var marker = new GameObject("Vintage CRT test position");
                marker.transform.position = new Vector3(items[id].transform.position.x, .035f,
                    items[id].transform.position.z - 1.35f);
                player.Place(marker.transform);
                Object.Destroy(marker);
                await Frames();
                await Aim(id);
                await UseLegacyOrE();
                Check(television.IsPlaying, "Use starts the film while aiming at the test television");
                await UseLegacyOrE();
                Check(!television.IsPlaying, "A second use stops the film while aiming at the test television");
                player.Place((Transform)Field(session, "yardEntry"));
                await Frames();
            }

            async Task VerifyGlassDoor(string id)
            {
                var washer = id == "washer-a";
                var appliance = items[id];
                var shape = appliance.GetComponent<BoxCollider>();
                var door = appliance.transform.Find("Housing/Door");
                var interior = appliance.transform.Find(washer ? "Housing/Case" : "Housing/Tray");
                var closed = door.localRotation;
                var pivot = door.localPosition;
                var position = interior.localPosition;
                var rotation = interior.localRotation;
                var marker = new GameObject("Appliance test position");
                marker.transform.position = new Vector3(shape.bounds.center.x + (washer ? .16f : -.3f), .035f, -1.55f);
                player.Place(marker.transform);
                Object.Destroy(marker);
                await Frames();
                await AimAt(player, shape.bounds.center + appliance.transform.forward * .26f);
                var view = player.ViewCamera.transform;
                foreach (var open in new[] { true, false })
                {
                    var hint = (open ? "Открыть " : "Закрыть ") + (washer ? "люк" : "духовку");
                    var matches = Physics.Raycast(view.position, view.forward, out var hit, 3f) &&
                        hit.collider == shape && VisibleText(hint);
                    Check(matches, hint + (matches ? "" : DescribeAimFailure(player, shape) +
                        $" delta={mouse.delta.ReadValue()} hit={hit.collider}"));
                    await UseLegacyOrE();
                    var until = Time.time + .9f;
                    await Wait.Until(() => Time.time >= until || !appliance.GetComponent<GlassApplianceDoor>().enabled);
                    var swing = washer ? Quaternion.Euler(0, 105, 0) : Quaternion.Euler(90, 0, 0);
                    var target = open ? swing * closed : closed;
                    var panel = door.GetComponent<Renderer>();
                    var glass = new MaterialPropertyBlock();
                    panel.GetPropertyBlock(glass, 1);
                    Check(glass.HasColor("_BaseColor") && glass.GetColor("_BaseColor").a < .2f,
                        "Door glass stays transparent while highlighted");
                    var bounds = panel.bounds;
                    Check(Quaternion.Angle(door.localRotation, target) < .1f && door.localPosition == pivot &&
                        bounds.min.y > 0 && (!open || bounds.min.z < shape.bounds.min.z - .4f),
                        $"{id} open={open}, door clears asphalt at {bounds.min.y:F3} m");
                    Check(interior.localPosition == position && interior.localRotation == rotation &&
                        state.HeldItemId == null && state.Bag.Count == 0, "Interior stays fixed, no cargo");
                    if (!fdUse && open && phase == "route")
                    {
                        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "views", washer ? "washer-open.png" : "oven-open.png"));
                        await Frames();
                    }
                }
                if (washer)
                {
                    await UseLegacyOrE();
                    var stop = Time.time + .9f;
                    await Wait.Until(() => !appliance.GetComponent<WasherDoor>().enabled || Time.time >= stop);
                    await AimAt(player, view.position + Vector3.left);
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                    var deadline = Time.time + 2f;
                    await Wait.Until(() => player.transform.position.x < 8.1f || Time.time > deadline);
                    var pressed = keyboard.wKey.isPressed;
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    await Frames();
                    Check(pressed && player.transform.position.x < 8.1f && Quaternion.Angle(closed, door.localRotation) > 104f,
                        $"Walked past the open hatch at {player.transform.position:F3}, W={pressed}");
                }
                player.Place((Transform)Field(session, "yardEntry"));
                await Frames();
            }

            async Task VerifyFridge()
            {
                var fridge = items["fridge-a"];
                var shape = fridge.GetComponent<BoxCollider>();
                var top = fridge.transform.Find("Housing/FreezerDoor");
                var bottom = fridge.transform.Find("Housing/CoolerDoor");
                var closedTop = top.localRotation;
                var closedBottom = bottom.localRotation;
                var marker = new GameObject("Fridge test position");
                marker.transform.position = new Vector3(shape.bounds.center.x - .4f, .035f, -2.05f);
                player.Place(marker.transform);
                Object.Destroy(marker);
                await Frames();
                await Toggle(top, "Открыть морозилку", true, false);
                await Toggle(bottom, "Открыть нижнюю дверцу", true, true);
                if (!fdUse && phase == "route")
                {
                    await AimAt(player, shape.bounds.center + Vector3.right * .15f);
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, "views", "fridge-open.png"));
                    await Frames();
                }
                await Toggle(top, "Закрыть морозилку", false, true);
                await Toggle(bottom, "Закрыть нижнюю дверцу", false, false);
                if (fdUse)
                {
                    await AimAt(player, fridge.transform.position + fridge.transform.up * .58f + fridge.transform.forward * .33f);
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                    await Frames(1);
                    await AimAt(player, fridge.transform.position - fridge.transform.up * .15f + fridge.transform.forward * .33f);
                    var stop = Time.unscaledTime + .55f;
                    await Wait.Until(() => Time.unscaledTime >= stop);
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    await Frames();
                    Check(top.localRotation == closedTop && bottom.localRotation == closedBottom && state.HeldItemId == null,
                        "Changing fridge compartment during E cancels the gesture");
                }
                if (!fdUse && phase == "route")
                {
                    await AimAt(player, shape.bounds.center);
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, "views", "fridge-closed.png"));
                    await Frames();
                }
                Check(state.HeldItemId == null && state.Bag.Count == 0, "Doors do not grant cargo");
                player.Place((Transform)Field(session, "yardEntry"));
                await Frames();

                async Task Toggle(Transform door, string hint, bool upper, bool lower)
                {
                    await AimAt(player, fridge.transform.position + fridge.transform.up * (door == top ? .58f : -.15f)
                        + fridge.transform.forward * .33f);
                    var view = player.ViewCamera.transform;
                    var first = Physics.Raycast(view.position, view.forward, out var hit, 3f);
                    var matches = first && hit.collider == shape && VisibleText(hint);
                    Check(matches, hint + (matches ? "" : DescribeAimFailure(player, shape) +
                            $" delta={mouse.delta.ReadValue()} hit={hit.collider}"));
                    await UseLegacyOrE();
                    var until = Time.time + .65f;
                    await Wait.Until(() => Time.time >= until || !fridge.GetComponent<FridgeDoors>().enabled);
                    var a = Quaternion.Angle(closedTop, top.localRotation);
                    var b = Quaternion.Angle(closedBottom, bottom.localRotation);
                    // Match ApplianceDoors.Move's quaternion comparison at the end of the swing.
                    var swing = Quaternion.AngleAxis(-110f, Vector3.up);
                    Check(!fridge.GetComponent<FridgeDoors>().enabled &&
                        top.localRotation == (upper ? swing * closedTop : closedTop) &&
                        bottom.localRotation == (lower ? swing * closedBottom : closedBottom),
                        $"Independent doors at {a:F2}, {b:F2}");
                }
            }

            async Task VerifyWorkshopCamera()
            {
                var head = Object.FindObjectsByType<WorkshopCameraPan>().Single().transform;
                var mount = head.parent.Find("Mount");
                var shape = head.GetComponent<MeshCollider>();
                var parts = head.parent.GetComponentsInChildren<MeshRenderer>();
                Check(second && mount && shape.convex && shape.attachedRigidbody.isKinematic &&
                    !head.parent.GetComponentInChildren<SearchItem>() && parts.Length == 2 &&
                    parts.All(p => p.enabled && p.sharedMaterials.All(m => m && m.shader.name == "Universal Render Pipeline/Lit")) &&
                    head.GetComponent<MeshRenderer>().sharedMaterials.Any(m => m.name == "WeatheredIvory" && m.GetTexture("_BaseMap")),
                    "One mounted CCTV in SecondYard with textured URP housing and moving collision");
                var pivot = head.position;
                var fixedMount = mount.localToWorldMatrix;
                var plate = mount.GetComponent<MeshRenderer>().bounds;
                Check(Mathf.Abs(plate.max.x - 4.8f) < .001f && plate.min.y > 2.3f &&
                    Vector3.Distance(pivot, new Vector3(4.455f, 2.55f, -2.5f)) < .001f,
                    $"Bracket flush with wall, pivot {pivot:F3}");

                var view = player.ViewCamera.transform;
                player.Place((Transform)Field(session, "yardEntry"));
                await Frames();
                await AimAt(player, view.position + Vector3.forward);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                var deadline = Time.time + 3f;
                await Wait.Until(() => player.transform.position.z >= -1.75f || Time.time >= deadline);
                var pressed = keyboard.wKey.isPressed;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Frames();
                Check(pressed && player.transform.position.z >= -1.75f && Mathf.Abs(player.transform.position.x - 3.5f) < .2f,
                    $"Walk past camera from gate to {player.transform.position}, W={pressed}");
                await AimAt(player, shape.bounds.center);
                var visible = Physics.Raycast(view.position, view.forward, out var hit, 3f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider == shape;
                Check(visible, "First hit is camera head" + (visible ? "" : DescribeAimFailure(player, shape)
                    + $" delta={mouse.delta.ReadValue()} actual={hit.collider}"));
                var prompt = (UnityEngine.UI.Text)Field(Object.FindAnyObjectByType<SearchHud>(), "prompt");
                var before = File.ReadAllText(slot);
                Check(!prompt.enabled && Field(session, "aimedItem") == null, "No action prompt or item focus");
                await Click(1);
                Check(File.ReadAllText(slot) == before && Field(session, "held") == null && !prompt.enabled,
                    "Click leaves slot and hand unchanged");

                // The FBX lens faces local -Y before the import axis conversion.
                float Yaw() => Vector3.SignedAngle(head.parent.forward, -head.up, Vector3.up);
                var min = 180f;
                var max = -180f;
                var end = Time.time + 10.2f;
                await Wait.Until(() =>
                {
                    min = Mathf.Min(min, Yaw());
                    max = Mathf.Max(max, Yaw());
                    if (mount.localToWorldMatrix != fixedMount || Vector3.Distance(pivot, head.position) > .001f ||
                        shape.bounds.max.x >= 4.8f || shape.bounds.min.y < 2.5f)
                        throw new InvalidOperationException($"CCTV mount, pivot or clearance changed: {head.position}, {shape.bounds}");
                    return Time.time >= end;
                }, timeoutMs: 25000);
                Check(Mathf.Abs(min + 40f) < 1f && Mathf.Abs(max - 40f) < 1f,
                    $"Fixed mount and pivot, sweep {min:F1} to {max:F1} degrees clear of wall and path");
                await AimAt(player, pivot + Vector3.up * .08f);
            }

            async Task VerifyFuseBox()
            {
                var box = Object.FindObjectsByType<WorkshopFuseBox>().Single();
                Check(second && box && !box.IsOpen && !box.GetComponent<SearchItem>(),
                    "The workshop starts with one closed, fixed fuse box");
                var body = box.GetComponent<BoxCollider>();
                var door = box.transform.Find("Lid").GetComponent<BoxCollider>();
                var closed = door.transform.localRotation;
                var parts = box.GetComponentsInChildren<MeshRenderer>();
                Check(parts.Length == 2 && parts.All(p => p.enabled && p.sharedMaterials.All(m =>
                    m && m.shader.name == "Universal Render Pipeline/Lit")) &&
                    parts.All(p => p.sharedMaterials.Any(m => m.name == "FuseBoxSteel" && m.GetTexture("_BaseMap"))) &&
                    Vector3.Distance(body.bounds.size, new Vector3(.18f, .64f, .48f)) < .001f &&
                    Mathf.Abs(body.bounds.max.x - 4.8f) < .001f, "Steel, URP parts and flush wall mount");
                if (phase == "route")
                {
                    await Aim("parcel-a");
                    Check(VisibleText("E  Открыть") && !VisibleText("Открыть щиток"),
                        "A nearby carton still has its package action");
                }
                var before = File.ReadAllText(slot);
                var active = items.Values.Count(i => i.gameObject.activeInHierarchy);
                var bag = state.Bag.Count;
                var view = player.ViewCamera.transform;
                player.Place((Transform)Field(session, "yardEntry"));
                await Frames();
                await WalkTo(-2.55f);
                await Face(door, "E  Открыть щиток");
                if (phase == "resume")
                {
                    Check(!items["fuse-a"].gameObject.activeSelf && !box.IsOpen,
                        "A fresh scene resets the lid and keeps the holder inside the carton");
                    return;
                }

                await Toggle(true);
                await Face(body, "E  Закрыть щиток");
                await Toggle(false);
                await Face(door, "E  Открыть щиток");
                await Toggle(true);
                await Face(door, "E  Закрыть щиток");
                await Toggle(false);
                await Face(door, "E  Открыть щиток");
                await Toggle(true);
                Check(File.ReadAllText(slot) == before && state.Bag.Count == bag && Field(session, "held") == null &&
                    active == items.Values.Count(i => i.gameObject.activeInHierarchy) && !items["fuse-a"].gameObject.activeSelf,
                    "Repeated use leaves the slot, hand, bag and workshop loot unchanged");
                await WalkTo(-1.25f);
                await WalkTo(-2.28f, true);
                await AimAt(player, (body.bounds.center + door.bounds.center) * .5f);

                async Task WalkTo(float z, bool back = false)
                {
                    await AimAt(player, view.position + (back ? Vector3.back : Vector3.forward));
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                    var deadline = Time.time + 2f;
                    bool Reached() => back ? player.transform.position.z <= z : player.transform.position.z >= z;
                    await Wait.Until(() => Reached() || Time.time > deadline);
                    var pressed = keyboard.wKey.isPressed;
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    await Frames();
                    Check(Reached() && pressed && Mathf.Abs(player.transform.position.x - 3.5f) < .2f,
                        $"Walk through gate lane to Z={z}" + (Reached() ? "" : $" W={pressed} " + DescribeAimFailure(player, body)));
                }

                async Task Face(Collider shape, string hint)
                {
                    await AimAt(player, shape.bounds.center);
                    var ok = Physics.Raycast(view.position, view.forward, out var hit, 3f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider == shape && VisibleText(hint);
                    Check(ok, $"First hit {shape.name}, {hint}" + (ok ? "" : DescribeAimFailure(player, shape)
                        + $" delta={mouse.delta.ReadValue()} actual={hit.collider}"));
                }

                async Task Toggle(bool open)
                {
                    await Tap(Key.E);
                    var until = Time.time + .55f;
                    await Wait.Until(() => Time.time >= until);
                    var angle = Quaternion.Angle(closed, door.transform.localRotation);
                    var ok = box.IsOpen == open && Mathf.Abs(angle - (open ? 165f : 0f)) < .1f &&
                        !Physics.ComputePenetration(body, body.transform.position, body.transform.rotation,
                            door, door.transform.position, door.transform.rotation, out _, out _);
                    Check(ok, $"Lid at {angle:F1} degrees" + (ok ? "" : DescribeAimFailure(player, door)
                        + $" E={keyboard.eKey.isPressed}"));
                }
            }

            async Task VerifyShoeBox()
            {
                const string shell = "parcel-a";
                var carton = items[shell];
                var closed = (GameObject)Field(carton, "packageClosure");
                var opened = (GameObject)Field(carton, "packageInterior");
                var contents = new[] { "adapter-a", "fuse-a" };
                Check(second && (int)saved["pileGeneratorVersion"] == 8, "Loaded the existing workshop pile");
                var closedLid = closed.transform.Find("Lid");
                var openLid = opened.transform.Find("Lid");
                Check(closedLid.GetComponent<MeshFilter>().sharedMesh == openLid.GetComponent<MeshFilter>().sharedMesh &&
                    carton.transform.InverseTransformPoint(closedLid.position).y > carton.transform.InverseTransformPoint(openLid.position).y,
                    "The same separate imported lid mesh has distinct closed and open positions");

                if (phase == "route")
                {
                    Check(closed.activeInHierarchy && !opened.activeSelf && contents.All(id => !items[id].gameObject.activeSelf),
                        "Closed lid and two nested finds restored");
                    await Aim(shell);
                    Check(VisibleText("E  Открыть"), "The standard carton interaction is available");
                    await Click(1);
                    await Frames(20);
                    Check(!closed.activeSelf && opened.activeInHierarchy && contents.All(id => items[id].gameObject.activeSelf),
                        "The lid moves beneath the open tray and both finds spill");
                    Check(ReleasedOnce(), "The same two instances were released once");
                    await Pack("fuse-a", 2, 0);
                    await Pack("adapter-a", 0, 2);
                    var focus = carton.GetComponent<BoxCollider>().bounds.center;
                    await AimAt(player, focus + player.ViewCamera.transform.right * 0.48f);
                    return;
                }

                Check(!closed.activeSelf && opened.activeInHierarchy && contents.All(id => state.Bag.TryGetPlacement(id, out _)),
                    "Open pose and both packed finds survived the new Play session");
                await Aim(shell);
                await Click(1);
                Check(ReleasedOnce() && contents.All(id => !items[id].gameObject.activeSelf), "No second spill on input after reload");
                await Aim(shell);
                await Tap(Key.R);
                Check(carton.transform.localScale.y < 0.2f && (bool)Read(slot)["world"].Single(row => (string)row["key"] == shell)["crushed"],
                    "The new shell uses the existing crush action and records it");
                await ReturnHome();
                Check(state.AtHome && contents.All(id => state.Home.Count(item => item.key == id) == 1),
                    "Exactly one holder and one adapter reached home stock");

                bool ReleasedOnce()
                {
                    var world = Read(slot)["world"].ToArray();
                    return (bool)world.Single(row => (string)row["key"] == shell)["opened"] &&
                        world.All(row => (string)row["package"] != shell) &&
                        contents.All(id => world.Count(row => (string)row["key"] == id) == 1);
                }
            }

            bool VisibleText(string text) => Object.FindAnyObjectByType<SearchHud>()
                .GetComponentsInChildren<UnityEngine.UI.Text>().Any(label => label.text.Contains(text));

            async Task<string> MeasureFrames()
            {
                var milliseconds = new float[90];
                for (var i = 0; i < milliseconds.Length; i++)
                {
                    await Frames(1);
                    milliseconds[i] = Time.unscaledDeltaTime * 1000;
                }
                Array.Sort(milliseconds);
                return $"median {milliseconds[45]:F2} ms, p95 {milliseconds[85]:F2} ms, max {milliseconds[89]:F2} ms";
            }

            async Task VerifyObstruction()
            {
                var playerMarker = new GameObject("GP020 player pose");
                var platform = new GameObject("GP020 verification platform");
                var cabinet = items["cabinet-a"];
                var crate = items["crate-a"];
                var find = released.Select(row => items[(string)row["key"]]).First(item => item.gameObject.activeSelf);
                var props = new[] { cabinet, crate, find };
                var poses = props.Select(item => (item.transform.position, item.transform.rotation)).ToArray();
                var deck = new Vector3(40, 10, 40);
                playerMarker.transform.SetPositionAndRotation(player.transform.position, player.transform.rotation);
                platform.transform.position = deck + Vector3.down * 0.1f;
                platform.AddComponent<BoxCollider>().size = new Vector3(8, 0.2f, 8);
                try
                {
                    var stand = new GameObject("GP020 aiming position");
                    stand.transform.position = deck + new Vector3(0, 0.03f, -1.7f);
                    player.Place(stand.transform);
                    Object.Destroy(stand);
                    cabinet.Place(deck + new Vector3(0, cabinet.HalfSize.y + 0.03f, -0.14f), Quaternion.identity);
                    crate.Place(deck + new Vector3(1.8f, crate.HalfSize.y + 1.05f, 0.2f), Quaternion.identity);
                    find.Place(deck + new Vector3(0, find.HalfSize.y + 0.03f, 0.62f), Quaternion.identity);
                    Physics.SyncTransforms();
                    await AimAt(player, find.GetComponent<Collider>().bounds.center);
                    var view = player.ViewCamera.transform;
                    var collider = cabinet.GetComponent<Collider>();
                    Check(Physics.Raycast(view.position, view.forward, out var hit, 3f) && hit.collider == collider,
                        "Cabinet is first hit in front of the hidden find");
                    var voices = session.GetComponentsInChildren<AudioSource>();
                    var dust = session.GetComponentInChildren<ParticleSystem>();
                    await Wait.Until(() => voices.Any(source => source.clip && source.clip.name == "Hollow wood"));
                    Check(voices.Any(source => source.clip && source.clip.name == "Hollow wood" && source.spatialBlend == 1f) &&
                        dust.particleCount > 0 && dust.GetComponent<ParticleSystemRenderer>().sharedMaterial.shader.isSupported,
                        "Wood collision played a spatial clip and emitted particles using the URP material");

                    var bounds = collider.bounds;
                    await AimAt(player, new Vector3(bounds.min.x + 0.10f, bounds.max.y - 0.08f, bounds.center.z));
                    var origin = cabinet.transform.position;
                    var rotation = cabinet.transform.rotation;
                    InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
                    await Frames();
                    Check(state.HeldItemId == "cabinet-a", "Grabbed cabinet near its upper edge");
                    await AimAt(player, deck + new Vector3(-2.0f, 2.6f, 0.4f));
                    var until = Time.time + 1.15f;
                    await Wait.Until(() => Time.time >= until);
                    var moved = cabinet.transform.position - origin;
                    var angle = Quaternion.Angle(rotation, cabinet.transform.rotation);
                    Check(Mathf.Abs(moved.x) > 0.32f && moved.y > 0.06f && angle > 12f,
                        $"Massive obstacle lifted and tilted. Delta {moved}, angle {angle:F1}");
                    InputSystem.QueueStateEvent(mouse, new MouseState());
                    await Frames();
                    await Aim(find.Id);
                    InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
                    await Frames();
                    Check(state.HeldItemId == find.Id, "Freed find can be grabbed");
                    InputSystem.QueueStateEvent(mouse, new MouseState());
                    await Frames();
                    await Wait.Until(() => voices.Any(source => source.clip && source.clip.name == "Sheet metal"));
                    Check(voices.Any(source => source.clip && source.clip.name == "Sheet metal" && source.spatialBlend == 1f),
                        "Cabinet collision chose a distinct spatial metal clip");
                }
                finally
                {
                    for (var i = 0; i < props.Length; i++)
                        props[i].Place(poses[i].position, poses[i].rotation);
                    player.Place(playerMarker.transform);
                    Object.Destroy(playerMarker);
                    Object.Destroy(platform);
                }
                await Frames();
                var save = session.GetType().GetMethod("SaveWorld", Members);
                Check((bool)save.Invoke(session, null), "Restored route poses written after verification fixture");
            }

            async Task Pack(string id,int x,int y)
            {
                await Aim(id);
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons=1 });
                await Frames();
                Check(state.HeldItemId==id,"Grab "+id);
                await Tap(Key.Q);
                if (id=="home-tag") await Tap(Key.R);
                await Tap(Key.Tab);
                InputSystem.QueueStateEvent(mouse,new MouseState());
                await Frames();
                var grid=(RectTransform)Object.FindAnyObjectByType<SearchHud>().Bag.transform.Find("BagPanel/BagGrid");
                Canvas.ForceUpdateCanvases();
                var pointer=RectTransformUtility.WorldToScreenPoint(null,grid.TransformPoint(
                    new Vector3(BagView.CellSize*(x+.5f),-BagView.CellSize*(y+.5f))));
                await Click(1,pointer);
                Check(state.Bag.TryGetPlacement(id,out _), "Packed "+id);
                await Tap(Key.Tab);
            }
        }
        finally
        {
            if (mouse?.added == true) InputSystem.RemoveDevice(mouse);
            if (keyboard?.added == true) InputSystem.RemoveDevice(keyboard);
            foreach (var device in isolatedDevices)
            {
                if (device.added) InputSystem.EnableDevice(device);
            }
            if (oldMouse?.added == true && oldMouse.enabled) oldMouse.MakeCurrent();
            if (oldKeyboard?.added == true && oldKeyboard.enabled) oldKeyboard.MakeCurrent();
            settings.backgroundBehavior = background;
            settings.editorInputBehaviorInPlayMode = input;
            if (savedComfort != null)
            {
                for (var i = 0; i < comfortKeys.Length; i++)
                {
                    if (savedComfort[i].Item1) PlayerPrefs.SetInt(comfortKeys[i], savedComfort[i].Item2);
                    else PlayerPrefs.DeleteKey(comfortKeys[i]);
                }
                PlayerPrefs.Save();
            }
        }

        object Report() => new { phase, folder, frames = Time.frameCount - started, passed = checks.Count, checks };

        void Check(bool success, string message)
        {
            if (!success)
                throw new InvalidOperationException(string.Join("\n", checks.Append("FAILED: " + message)));
            checks.Add(message);
        }

        async Task Tap(Key key)
        {
            await MoveKeys(key, 3);
            if (key is Key.Q or Key.Escape)
            {
                var search = Object.FindAnyObjectByType<SearchSession>();
                if (search != null && (float)Field(search, "inspectionExitStarted") >= 0f)
                    await Wait.Until(() => (float)Field(search, "inspectionExitStarted") < 0f,
                        because: "return from inspection to physical grip");
            }
            if (survival || training || debt || fdDebtNotice || homeRoom || appliances || placement || fdHome || fdKiosk || fdWorkbench) return;
            var settlement = Object.FindAnyObjectByType<SettlementSession>();
            if (settlement != null && Field(settlement,"mode").ToString() == "Departure")
                await MoveKeys(Key.Enter, 3);
        }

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

        async Task UseTrader(string target)
        {
            var trader = await WaitSettlement("Trader");
            if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
            var position = target == "Door" ? new Vector3(2.55f, 0, 3f) : new Vector3(-1.48f, 0, -.2f);
            await FocusHome((SearchPlayer)Field(trader, "player"), target, position);
            await Tap(Key.E);
        }

        async Task FocusHome(SearchPlayer hero, string name, Vector3? from = null)
        {
            if (from != null)
            {
                var marker = new GameObject("FD-120 test stand");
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

    private static string ChooseEventRun(GameState state, int expedition, int yard, int kind)
    {
        var rules = LoadEventRules(state);
        for (var runSeed = 1; runSeed < 10000; runSeed++)
        {
            int firstSeed = runSeed + (expedition + 1) * 1009;
            int nextSeed = firstSeed + 1009;
            if (RollEvent(rules,firstSeed,expedition+1,0) != 0 || RollEvent(rules,nextSeed,expedition+2,yard) != kind)
                continue;
            if (kind == 1 && (RollEvent(rules,nextSeed,expedition+2,0) != 0 ||
                new System.Random(unchecked(nextSeed ^ 0x375AE921)).Next(100) >= (int)Field(rules,"leadChancePercent"))) continue;
            return new Guid(runSeed,0,0,new byte[8]).ToString("N");
        }
        throw new InvalidOperationException("Could not find a deterministic event fixture");
    }

    private static string ChooseOrdinaryRun(GameState state, string original, params (int Expedition, int Yard)[] visits)
    {
        var rules = LoadEventRules(state);
        int originalSeed = BitConverter.ToInt32(Guid.ParseExact(original,"N").ToByteArray(),0);
        bool IsOrdinary(int seed) => visits.All(visit => RollEvent(rules,unchecked(seed + visit.Expedition*1009),visit.Expedition,visit.Yard) == 0);
        if (IsOrdinary(originalSeed)) return original;
        for (var seed = 1; seed < 10000; seed++)
            if (IsOrdinary(seed)) return new Guid(seed,0,0,new byte[8]).ToString("N");
        throw new InvalidOperationException("Could not find an ordinary fixture");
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

    private static async Task Sample(SearchSession session, GameState state, SearchPlayer player,
        Dictionary<string, SearchItem> items, bool second, List<string> checks, bool residential = false)
    {
        var run = Field(state,"current");
        var current = typeof(GameState).GetField("current",Members);
        var pile = Field(session,"pile");
        var rules = Field(state,"pileRules");
        var simulation = Physics.simulationMode;
        var targets = residential ? new[] {"sack-a","parcel-a"} :
            second ? new[] {"batch-recorder","sack-a","parcel-a"} : new[] {"home-tag","turntable-rp07","sack-a"};
        var reach = player.ViewCamera.transform;
        try
        {
            Physics.simulationMode = SimulationMode.Script;
            for (int grade=0;grade<3;grade++)
            {
                var samples=new List<string>();
                for (int i=1;i<=10;i++)
                {
                    var copy=run.GetType().GetMethod("Copy",Members).Invoke(run,null);
                    copy.GetType().GetField("pileSeed").SetValue(copy,unchecked(i*1597334677));
                    var world=(Array)pile.GetType().GetMethod("Generate",Members).Invoke(pile,new object[]{
                        copy,rules,second || residential ? null : "turntable-rp07",
                        residential ? null : second ? "batch-recorder" : "home-tag",grade});
                    copy.GetType().GetField("world").SetValue(copy,world);
                    current.SetValue(state,copy);
                    foreach(var view in items.Values) view.Restore(state);
                    Physics.SyncTransforms();
                    for(int frame=0;frame<100;frame++) Physics.Simulate(.02f);
                    var live=items.Values.Where(v=>v.gameObject.activeSelf).ToArray();
                    int misses=targets.Count(id=>!FindAim(reach.position,items[id].GetComponent<Collider>()).HasValue);
                    int lost=live.Count(item=>Mathf.Abs(item.transform.position.x)>(residential ? 2.45f : 2.09f) ||
                        item.transform.position.z<0 || item.transform.position.z>5.21f);
                    if(misses+lost!=0) throw new Exception($"grade={grade} n={i} missed={misses} lost={lost} "+
                        string.Join(" ",targets.Select(id=>DescribeAimFailure(player,items[id].GetComponent<Collider>()))));
                    int covered=0;
                    float peak=0;
                    // 5 cm grid over the goods zone, excluding landing, aisle and package apron.
                    for (int x=0;x<51;x++)
                    for (int z=0;z<49;z++)
                    {
                        var start=new Vector3(-.595f+x*.05f,3f,2.45f+z*.05f);
                        if (Physics.Raycast(start,Vector3.down,out var hit,3f,Physics.DefaultRaycastLayers,
                            QueryTriggerInteraction.Ignore) && hit.point.y > .210f)
                        {
                            covered++;
                            peak=Mathf.Max(peak,hit.point.y);
                        }
                    }
                    samples.Add($"{100f*covered/(51*49):F1}/{100f*(peak-.205f)/1.325f:F1}/{live.Length}");
                }
                checks.Add($"class {grade} coverage/height/bodies "+string.Join(" ",samples));
            }
        }
        finally
        {
            current.SetValue(state,run);
            foreach(var view in items.Values) view.Restore(state);
            Physics.SyncTransforms();
            Physics.simulationMode=simulation;
        }
        await Frames();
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
