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
using Object = UnityEngine.Object;

public static class CheckFD200Starter
{
    public static object PrepareRoute() => CheckFD200Opening.Prepare();
    public static Task<object> RunRoute() => CheckFD200Opening.Run("route", starterSeed: -64);
    public static Task<object> RunResume() => CheckFD200Opening.Run("resume", starterSeed: -64);
    public static void Restore() => CheckFD200Opening.Restore();
}

public static class CheckFD200Alternate
{
    public static object PrepareRoute() => CheckFD200Opening.Prepare();
    public static Task<object> RunRoute() => CheckFD200Opening.Run("route", starterSeed: -32);
    public static void Restore() => CheckFD200Opening.Restore();
}

public static class CheckFD210Starter
{
    public static object PrepareRoute() => CheckFD200Opening.Prepare();
    public static Task<object> RunRoute() => CheckFD200Opening.Run("route", starterSeed: -64, verifyLight: true);
    public static Task<object> RunResume() => CheckFD200Opening.Run("resume", starterSeed: -64, verifyLight: true);
    public static void Restore() => CheckFD200Opening.Restore();
}

public static class CheckFD240
{
    public static object PrepareRoute() => CheckFD200Opening.Prepare("FD240");
    public static Task<object> RunRoute() => CheckFD200Opening.Run("route", starterSeed: -64, fullRoute: true);
    public static Task<object> RunResume() => CheckFD200Opening.Run("resume", starterSeed: -64, fullRoute: true);
    public static void Restore() => CheckFD200Opening.Restore();
}

public static class CheckFD240Recovery
{
    public static object PrepareRoute() => CheckFD200Opening.Prepare("FD240Recovery");
    public static Task<object> RunRoute() => CheckFD200Opening.Run("route", starterSeed: -64, emptyTrip: true);
    public static Task<object> RunResume() => CheckFD200Opening.Run("resume", starterSeed: -64, emptyTrip: true);
    public static void Restore() => CheckFD200Opening.Restore();
}

public static class CheckSO180Opening
{
    public static object PrepareRoute() => CheckFD200Opening.Prepare("SO180");
    public static Task<object> StartOpening() => CheckFD200Opening.Run("route", starterSeed: -64, specialOrder: true);
    public static void Restore() => CheckFD200Opening.Restore();
}

public static class CheckFD200Opening
{
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.PileRoute.Environment";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static object Prepare(string prefix = "FD200")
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

        var folder = Path.GetFullPath($"Logs/ItemRoutes/{prefix}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, "ru");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        return new { folder };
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


    public static async Task<object> Run(string phase, int starterSeed, bool verifyLight = false,
        bool fullRoute = false, bool emptyTrip = false, bool specialOrder = false)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        var prefix = specialOrder ? "SO180" : emptyTrip ? "FD240Recovery" : fullRoute ? "FD240" : "FD200";
        if (!Application.isPlaying || folder == null ||
            !folder.StartsWith(Path.GetFullPath($"Logs/ItemRoutes/{prefix}-"), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Expected an isolated {prefix} slot.");

        var slot = Path.Combine(folder, "slot.json");
        var checks = new List<string>();
        var started = Time.frameCount;
        var startedAt = Time.realtimeSinceStartupAsDouble;
        var milestones = new Dictionary<string, double>();
        var settings = InputSystem.settings;
        var background = settings.backgroundBehavior;
        var editorInput = settings.editorInputBehaviorInPlayMode;
        var physical = InputSystem.devices.Where(device => device.enabled && device is (Keyboard or Mouse)).ToArray();
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        foreach (var device in physical) InputSystem.DisableDevice(device);
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        try
        {
            keyboard.MakeCurrent();
            mouse.MakeCurrent();
            var resuming = phase == "resume";
            if (resuming && fullRoute)
            {
                await ContinueFirstDays();
                return Report();
            }
            if (resuming && emptyTrip)
            {
                await RecoverAfterEmptyTrip();
                return Report();
            }
            if (!resuming)
            {
                var home = await WaitSettlement("Home");
                if (verifyLight)
                {
                    var homeView = ((SearchPlayer)Field(home, "player")).ViewCamera.transform;
                    if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
                    await Tap(Key.F);
                    var homeBeam = homeView.Find("Player Flashlight")?.GetComponent<Light>();
                    Check(homeBeam != null && homeBeam.enabled, "F works at home before any departure or purchase.");
                }
                var game = (GameState)Field(home, "state");
                if (fullRoute || specialOrder)
                    await CheckStartingHome(home, game);
                var current = Field(game, "current");
                var seeded = current.GetType().GetMethod("Copy", Members).Invoke(current, null);
                seeded.GetType().GetField("runId").SetValue(seeded,
                    new Guid(starterSeed - 1009, 0, 0, new byte[8]).ToString("N"));
                Check((bool)typeof(GameState).GetMethod("Publish", Members).Invoke(game, new[] { seeded }),
                    "Fresh slot uses the selected reproducible seed.");
                await OpenYard(home, "Starter");
            }

            var starter = await SearchReady();
            var openingRun = (GameState)Field(starter, "state");
            var hero = (SearchPlayer)Field(starter, "player");
            var bag = (Collider)Field(starter, "compactStarterBag");
            var floor = (BoxCollider)Field(starter, "compactStarterFloor");
            var shell = floor.GetComponentsInChildren<MeshRenderer>().Single(renderer => renderer.name == "Shell").bounds;
            Check(starter.gameObject.scene.name == "StarterYard" && openingRun.Expedition == 1 &&
                Read(slot).Value<int>("pileSeed") == starterSeed && shell.size.x is > .48f and < .55f &&
                shell.size.y is > .98f and < 1.02f && (bool)Field(starter, "compactStarter"),
                $"The first trip loads the open bin ({shell.size:F3} m) for seed {starterSeed}.");

            if (verifyLight)
            {
                var clothes = (MeshRenderer[])Field(starter, "yardDetails");
                var lineup = string.Concat(clothes.Select(r => r.enabled ? '1' : '0'));
                Check(lineup == "11001", $"{phase}: washing on the line for seed {starterSeed} is {lineup}.");
            }

            if (resuming)
            {
                var openingSave = Read(slot);
                Check(Field(starter, "mode").ToString() == "Continue" && !bag.gameObject.activeSelf &&
                    openingRun.Bag.TryGetPlacement("radio-b", out _) && openingSave["world"].Count(row => row.Value<bool>("consumed")) == 2,
                    "Cold continuation retains the new bin, packed radio and both consumed supplies.");
                await Tap(Key.Enter);
                if (verifyLight)
                {
                    var view = hero.ViewCamera.transform;
                    Check(view.Find("Player Flashlight") == null && hero.ViewCamera.clearFlags == CameraClearFlags.Skybox,
                        "Cold continuation opens the yard under the overcast sky with the flashlight off.");
                    await Tap(Key.F);
                    Check(view.Find("Player Flashlight")?.GetComponent<Light>().enabled == true,
                        "Built-in light is available after continuing the slot.");
                }
                hero.Place((Transform)Field(starter, "exit"));
                await Frames();
                await Tap(Key.E);
                await Tap(Key.Enter);
                var home = await WaitSettlement("Home");
                Check(openingRun.Home.Any(item => item.key == "radio-b") && openingRun.Balance == 0 && !Read(slot).Value<bool>("hasSold"),
                    "The radio reaches shelter with no sale or balance change.");
                await FocusHome((SearchPlayer)Field(home, "player"), "Thin Mattress", new Vector3(-1.9f, 0, -3.35f));
                await Tap(Key.E);
                Check(!Read(slot).Value<bool>("needsSleep"), "Sleeping opens the second departure.");
                await OpenYard(home, "Service");
                var large = await SearchReady();
                var largeSave = Read(slot);
                Check(large.gameObject.scene.name == "ContainerSearch" && openingRun.Expedition == 2 &&
                    largeSave.Value<bool>("hasParcel") && !largeSave.Value<bool>("hasSold") && largeSave.Value<int>("pileEvent") == 0 &&
                    largeSave.Value<int>("goodsCount") == 12, "The second trip generates the full unsold large-yard load without a random event.");
                if (verifyLight)
                {
                    var largeHero = (SearchPlayer)Field(large, "player");
                    Check(largeHero.ViewCamera.clearFlags == CameraClearFlags.Skybox &&
                        RenderSettings.skybox?.name == "Yard Overcast", "The large yard after sleep uses the same overcast sky.");
                }
                var keys = largeSave["world"].Select(row => row.Value<string>("key")).ToHashSet();
                var maskCells = ((SearchItem[])Field(large, "items"))
                    .Where(item => keys.Contains(item.Id) && item.Id is not ("crate-a" or "sack-a" or "parcel-a" or "cabinet-a") &&
                        !item.Id.StartsWith("supply-", StringComparison.Ordinal))
                    .Sum(item =>
                    {
                        var footprint = item.Placement(0, 0, 0);
                        return Enumerable.Range(0, footprint.Width).Sum(x =>
                            Enumerable.Range(0, footprint.Height).Count(y => footprint.Contains(x, y)));
                    });
                Check(maskCells > 12 * 8, $"Loot needs {maskCells} occupied cells and the waist bag holds 96.");
                var rules = LoadEventRules(openingRun);
                var seeds = Enumerable.Range(0, 128);
                Check(Enumerable.Range(1, 4).All(trip => seeds.All(seed => RollEvent(rules, seed, trip, 0) == 0)) &&
                    seeds.Any(seed => RollEvent(rules, seed, 5, 0) != 0) &&
                    seeds.All(seed => RollEvent(rules, seed, 5, 3) == 0),
                    "Event samples confirm the fifth-trip threshold and the starter yard exemption.");
                return Report();
            }

            if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
            var all = (SearchItem[])Field(starter, "items");
            var radio = all.Single(item => item.Id == "radio-b");
            var crackers = all.Single(item => item.Id == "supply-crackers");
            var water = all.Single(item => item.Id == "supply-water");
            var initial = Read(slot);
            Check(initial.Value<int>("goodsCount") == 4 && !initial.Value<bool>("exhaustedStart") &&
                new[] { radio, crackers, water }.All(item => item.gameObject.activeSelf &&
                    initial["world"].Single(row => row.Value<string>("key") == item.Id).Value<int>("foodRisk") == 0),
                "The ordinary departure generates the broken radio and both safe supplies.");
            var stand = new GameObject("FD-200 ground position");
            try
            {
                if (verifyLight)
                {
                    var foliage = Object.FindAnyObjectByType<YardLeaves>();
                    var mesh = foliage.GetComponent<MeshFilter>().sharedMesh;
                    var before = mesh.vertices;
                    stand.transform.SetPositionAndRotation(new Vector3(0, 0, -2.72f), Quaternion.Euler(-27, 0, 0));
                    hero.Place(stand.transform);
                    await Frames();
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, "courtyard-line-a.png"));
                    var startWind = Time.time;
                    await Wait.Until(() => Time.time - startWind > .73f, timeoutMs: 4000);
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, "courtyard-line-b.png"));
                    await Frames();
                    stand.transform.SetPositionAndRotation(new Vector3(-.48f, 0, -1.32f), Quaternion.Euler(12, 180, 0));
                    hero.Place(stand.transform);
                    await Frames();
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                    await Wait.Until(() => hero.transform.position.z < -3.95f, timeoutMs: 4000);
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    await Frames();
                    var foot = hero.transform.position;
                    var after = mesh.vertices;
                    int moved = 0;
                    for (int i = 0; i < before.Length; i += YardLeaves.VerticesPerLeaf)
                        if (Vector3.Distance(before[i], after[i]) > .012f) moved++;
                    Check(moved > 0 && foot.z > -4.48f, $"Walking to the fence displaced {moved} leaves at {foot:F3}.");
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, "courtyard-gate.png"));
                    await Frames();
                    await Tap(Key.Space);
                    await Wait.Until(() => hero.transform.position.y > .56f, timeoutMs: 3000);
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, "courtyard-jump.png"));
                    Check(hero.ViewCamera.transform.position.y > 2, $"Gate jump camera {hero.ViewCamera.transform.position:F3}.");
                    await Wait.Until(() => hero.transform.position.y < .12f, timeoutMs: 3000);
                    stand.transform.rotation = Quaternion.identity;
                }
                stand.transform.position = floor.bounds.center + Vector3.back * 1.05f;
                stand.transform.position = new Vector3(stand.transform.position.x, 0, stand.transform.position.z);
                hero.Place(stand.transform);
                await Frames();
                await AimAt(hero, shell.center + Vector3.up * .32f);
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "fd200-starter-bin.png"));
                await Frames();
                if (verifyLight)
                {
                    Check(hero.ViewCamera.clearFlags == CameraClearFlags.Skybox && RenderSettings.skybox?.name == "Yard Overcast" &&
                        hero.ViewCamera.transform.Find("Player Flashlight") == null,
                        "First arrival loads the gray sky and starts with the beam off.");
                    await Tap(Key.F);
                    Check(hero.ViewCamera.transform.Find("Player Flashlight")?.GetComponent<Light>().enabled == true &&
                        !openingRun.HasBag && openingRun.HeldItemId == null, "F lights the first bin before the player takes a bag or a find.");
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, "fd210-starter-light-on.png"));
                    await Frames();
                }
                await FocusFromGround(bag);
                await Tap(Key.E);
                Check(openingRun.HasBag && !bag.gameObject.activeSelf, "E equips the waist bag from ground level.");
                if (emptyTrip)
                {
                    var emptyHome = await ReturnHome(starter);
                    var evening = Read(slot);
                    Check(openingRun.Expedition == 1 && openingRun.Home.Count == 0 && openingRun.Balance == 0 &&
                          evening.Value<int>("food") == 0 && evening.Value<int>("water") == 0 &&
                          evening.Value<bool>("needsSleep") && !evening["supplies"].Any(),
                        "The first empty trip returns at zero cash, food, water and supplies on day one.");
                    await Sleep(emptyHome);
                    return Report();
                }
                foreach (var portion in new[] { crackers, water })
                {
                    await FocusFromGround(portion.GetComponent<Collider>());
                    await Tap(Key.U);
                    Check(!portion.gameObject.activeSelf, $"Collected and consumed {portion.Id} from ground level.");
                }
                await FocusFromGround(radio.GetComponent<Collider>());
                await Tap(Key.E);
                Check(openingRun.HeldItemId == radio.Id, "E takes the radio from the open bin.");
                if (fullRoute)
                {
                    Mark("firstFind");
                    await Tap(Key.Q);
                    Check((bool)Field(starter, "inspecting"), "The first radio can be inspected before buying a workbench.");
                    await Tap(Key.Q);
                }
                await Tap(Key.Tab);
                var grid = (RectTransform)Object.FindAnyObjectByType<SearchHud>().Bag.transform.Find("BagPanel/BagGrid");
                Canvas.ForceUpdateCanvases();
                await Click(1, RectTransformUtility.WorldToScreenPoint(null,
                    grid.TransformPoint(new Vector3(BagView.CellSize * .5f, -BagView.CellSize * .5f))));
                Check(openingRun.Bag.TryGetPlacement(radio.Id, out _), "The radio fits the waist bag and is saved.");
                await Tap(Key.Tab);
            }
            finally
            {
                Object.Destroy(stand);
            }
            if (fullRoute)
                await FinishFirstDays(starter, openingRun);
            return Report();

            async Task FocusFromGround(Collider target)
            {
                foreach (var approach in new[] { Vector3.back * .66f, new Vector3(-.40f, 0, -.54f),
                    new Vector3(.40f, 0, -.54f), Vector3.left * .59f, Vector3.right * .59f, Vector3.forward * .66f })
                {
                    var center = floor.bounds.center;
                    stand.transform.position = new Vector3(center.x, 0, center.z) + approach;
                    hero.Place(stand.transform);
                    await Frames();
                    if (!FindAim(hero.ViewCamera.transform.position, target).HasValue) continue;
                    await FocusCollider(hero, target, 3f);
                    Check(Mathf.Abs(hero.transform.position.y) < .08f,
                        $"{target.name} is reachable from the ground at {hero.transform.position:F2}.");
                    return;
                }
                Check(false, "No approach on the ground reaches " + target.name + DescribeAimFailure(hero, target));
            }

            async Task OpenYard(SettlementSession home, string yard)
            {
                var player = (SearchPlayer)Field(home, "player");
                await FocusHome(player, "Door", new Vector3(2.4f, 0, 3f));
                await Tap(Key.E);
                Check(Field(home, "mode").ToString() == "Routes", "The home door opens the route menu.");
                while ((int)Field(home, "menuSelection") > 0) await Tap(Key.UpArrow);
                await Tap(Key.Enter);
                Check(OffersYard(home, yard),
                    $"The trip confirmation offers {yard}.");
                await Tap(Key.Enter);
            }
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            foreach (var device in physical) InputSystem.EnableDevice(device);
            settings.backgroundBehavior = background;
            settings.editorInputBehaviorInPlayMode = editorInput;
        }

        async Task RecoverAfterEmptyTrip()
        {
            var home = await WaitSettlement("Home");
            var game = State(home);
            Check(Mode(home) == "Continue" && !Read(slot).Value<bool>("needsSleep") && game.Expedition == 1,
                "Cold continuation restores the morning after the empty trip and sleep.");
            await Tap(Key.Enter);
            var yard = await DepartService(home, game, 2);
            var recovery = Read(slot);
            var portions = recovery["world"].Where(row => row.Value<string>("key").StartsWith("supply-")).ToArray();
            Check(recovery.Value<bool>("recoverySupplies") && portions.Length == 2 &&
                  portions.All(row => row.Value<int>("foodRisk") == 0 && row.Value<int>("foodEffect") == 0) &&
                  portions.Any(row => row.Value<string>("key") == "supply-water"),
                "Day two generates safe food and water at zero money and supplies.");
            if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
            foreach (var portion in portions)
            {
                var id = portion.Value<string>("key");
                var item = ((SearchItem[])Field(yard, "items")).Single(find => find.Id == id && find.gameObject.activeSelf);
                await ReachInPile(yard, item, required: true);
                await Tap(Key.U);
                Check(!item.gameObject.activeSelf, "U consumes the recovery portion " + id + ".");
            }
            var restored = Read(slot);
            Check(restored.Value<int>("food") > 0 && restored.Value<int>("water") > 0 &&
                  game.Balance == 0 && !restored.Value<bool>("exhaustedStart"),
                "Both reserves recover, clearing exhaustion without spending money.");
        }

        async Task CheckStartingHome(SettlementSession home, GameState game)
        {
            Check(game.Expedition == 0 && game.Balance == 0 && game.Home.Count == 0 &&
                  Read(slot).Value<int>("debtNotice") == 0 && GameObject.Find("Bank Letter") == null,
                "The new slot starts at home with no money, stock, or debt disclosure.");
            await UseHome(home, "Workbench notice paper", new Vector3(.3f, 0, 2.7f), "WorkbenchOffer");
            var cashless = Read(slot);
            await Tap(Key.Enter);
            Check(Read(slot).Value<long>("cash") == cashless.Value<long>("cash") && !Read(slot).Value<bool>("hasWorkbench"),
                "The 300-ruble workbench offer refuses a purchase without cash.");
            await Tap(Key.Escape);
            await UseHome(home, "Water tap", new Vector3(-1.53f, 0, 2.85f), "HomeWalk");
            Check(Read(slot).Value<int>("homeWater") == 1 && game.Balance == 0 && !Read(slot).Value<bool>("hasWorkbench"),
                "E tightens the tap for free before the first sale or workbench.");
            await Tap(Key.E);
            Check(Read(slot).Value<int>("homeWater") == 2, "E opens the repaired water supply.");
        }

        async Task FinishFirstDays(SearchSession starter, GameState game)
        {
            var home = await ReturnHome(starter);
            Check(game.Home.Single().key == "radio-b" && Read(slot).Value<bool>("needsSleep"),
                "The radio reaches shelter on day one and the next yard needs sleep.");
            await OpenRoutes(home, contact: false);
            await Tap(Key.Enter);
            Check(Mode(home) == "Routes", "The door cannot start day two before sleep.");
            await Tap(Key.Escape);

            var trader = await VisitTrader(home);
            await UseHome(trader, "Counter Top", new Vector3(-.85f, 0, -.2f), "Trader");
            Mark("firstSaleDecision");
            await Tap(Key.Enter);
            Check(Mode(trader) == "Sale", "Enter chooses the sale offer for the first radio.");
            var offer = (SaleOffer)Field(trader, "offer");
            Check(offer.Item.key == "radio-b" && offer.Price > 0 && !Read(slot)["home"][0].Value<bool>("teaBonus"),
                "The first radio has a positive base quote without a tea bonus.");
            await Capture("first-quote");
            await Tap(Key.Enter);
            Check(game.Balance == offer.Price && Read(slot).Value<bool>("hasSold") && game.Home.Count == 0,
                $"The first unbonused sale pays {offer.Price} rubles.");
            await LeaveTrader(trader);
            home = await WaitSettlement("Home");

            var beforeWater = Read(slot).Value<int>("water");
            await BuySupply(home, game, "supply-water", 2);
            Check(Read(slot).Value<int>("water") > beforeWater, "The kiosk sells water from the first proceeds and it restores hydration.");
            await Sleep(home);

            HomeItem rinseItem = default;
            for (int day = 2; day <= 4; day++)
            {
                var yard = await DepartService(home, game, day);
                Check(!InPile("stone-idol") && Read(slot).Value<int>("debtNotice") == 0, $"Day {day} has neither the idol nor disclosed debt.");
                if (day == 2)
                {
                    var save = Read(slot);
                    Check(save.Value<int>("goodsCount") == 12 && save.Value<int>("pileEvent") == 0,
                        "The second day loads the larger ordinary pile with twelve goods and no random event.");
                    await Capture("second-yard");
                    var position = Hero(yard).transform.position;
                    await Tap(Key.E);
                    Check(Vector3.Distance(position, Hero(yard).transform.position) > .5f,
                        "E at the rim climbs into the second yard's container.");
                }

                var empty = day == 4;
                if (!empty)
                    await CollectLargeYard(yard, game);
                var stock = game.Home.ToArray();
                var balance = game.Balance;
                home = await ReturnHome(yard);
                if (empty)
                    Check(game.Home.SequenceEqual(stock) && game.Balance == balance && Read(slot).Value<bool>("needsSleep"),
                        "The empty fourth trip ends normally and adds no stock or money.");
                Check(GameObject.Find("Bank Letter") == null && Read(slot).Value<int>("debtNotice") == 0,
                    $"Return {day} leaves the debt and its letter hidden.");

                if (!empty)
                {
                    var dirty = game.Home.Where(item => item.expedition == day).FirstOrDefault(item =>
                        Read(slot)["home"].Any(row => row.Value<int>("expedition") == day &&
                            row.Value<string>("key") == item.key && row.Value<int>("dirt") > 0));
                    if (rinseItem.key == null)
                        rinseItem = dirty;
                    if (Read(slot).Value<int>("food") == 0) await BuySupply(home, game, "supply-can", 1);
                    if (Read(slot).Value<int>("water") == 0) await BuySupply(home, game, "supply-water", 2);
                    trader = await VisitTrader(home);
                    foreach (var item in game.Home.ToArray())
                    {
                        if (item.Equals(rinseItem)) continue;
                        var quote = game.Quote(item);
                        if (quote.Price == 0) continue;
                        var cash = game.Balance;
                        Check(game.Sell(quote) && game.Balance == cash + quote.Price,
                            $"Sell {item.key} for {quote.Price} rubles through the trader at the base quote.");
                    }
                    await LeaveTrader(trader);
                    home = await WaitSettlement("Home");

                    if (!Read(slot).Value<bool>("hasWorkbench") && game.Balance >= 300)
                    {
                        await UseHome(home, "Workbench notice paper", new Vector3(.3f, 0, 2.7f), "WorkbenchOffer");
                        var cash = game.Balance;
                        await Tap(Key.Enter);
                        Check(Read(slot).Value<bool>("hasWorkbench") && game.Balance == cash - 300 &&
                              GameObject.Find("HomeWorkbench") != null && GameObject.Find("Workbench notice") == null,
                            "Loot proceeds buy the installed workbench exactly once for 300 rubles.");
                        await UseHome(home, "Bench", new Vector3(.3f, 0, 2.7f), "Workstation");
                        await Tap(Key.Enter);
                        Check(Mode(home) == "Toolbox", "The purchased workbench opens the toolbox.");
                        await Tap(Key.Escape);
                        if (Mode(home) != "HomeWalk") await Tap(Key.Escape);
                    }
                }
                await Sleep(home);
            }
            Check(Read(slot).Value<bool>("hasWorkbench") && rinseItem.key != null,
                "The first four trips finance the workbench and leave a dirty find for washing.");
            await PartialRinse(home, game, rinseItem, resume: false);

            var fifth = await DepartService(home, game, 5);
            Check(InPile("stone-idol") && !Read(slot).Value<bool>("stoneIdolSeen") &&
                  Read(slot).Value<int>("debtNotice") == 0, "Day five offers the unobserved idol before the incident.");
            var unsold = Call(Field(game, "current"), "Copy");
            unsold.GetType().GetField("hasSold").SetValue(unsold, false);
            var idolRule = typeof(SearchItem).Assembly.GetType("TrashHunter.StoneIdol");
            Check(!(bool)idolRule.GetMethod("MayAppear", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new[] { unsold }), "The same day without a first sale cannot introduce the idol.");
            home = await ReturnHome(fifth);
            Check(Read(slot).Value<int>("debtNotice") == 1 && Read(slot).Value<bool>("needsSleep"),
                "The fifth return saves the unread incident and the evening together.");
            await UseHome(home, "Bank Letter", new Vector3(2f, 0, -2f), "DebtNotice");
            var notice = Object.FindAnyObjectByType<SearchHud>().Expedition;
            var body = (UnityEngine.UI.Text)Field(notice, "body");
            Check(body.text.Contains("свежая царапина") && body.text.Contains("оборудование компании") &&
                  body.text.Contains("600 ₽ до вылазки № 10"), "The letter connects the scratched car to the company's debt and states the first due date.");
            Canvas.ForceUpdateCanvases();
            Check(new[] { "heading", "body", "actions" }.All(name =>
            {
                var text = (UnityEngine.UI.Text)Field(notice, name);
                return text.preferredHeight <= text.rectTransform.rect.height + 1;
            }), "The incident heading, body, and controls fit.");
            await Capture("fifth-return-letter");
            await Tap(Key.Enter);
            Check(Mode(home) == "Debt" && Read(slot).Value<int>("debtNotice") == 2, "Acknowledging the letter opens the debt on day five.");
            await Tap(Key.Escape);
            await Sleep(home);

            var sixth = await DepartService(home, game, 6);
            Check(InPile("stone-idol") && !Read(slot).Value<bool>("stoneIdolSeen"), "Day six offers the missed idol again.");
            var idol = await PoseIdol(sixth, lookAside: true);
            var eye = idol.transform.Find("Eye socket");
            var lid = eye.Find("Upper eyelid hinge");
            Check(Quaternion.Angle(Quaternion.identity, lid.localRotation) < 1f && !Read(slot).Value<bool>("stoneIdolSeen"),
                "Looking off the idol leaves its eye closed.");
            await Capture("sixth-day-idol-closed");
            var lookStarted = Time.realtimeSinceStartupAsDouble;
            await AimAt(Hero(sixth), eye.position);
            await Wait.Until(() => Read(slot).Value<bool>("stoneIdolSeen") &&
                Quaternion.Angle(Quaternion.identity, lid.localRotation) > 40f,
                timeoutMs: 3000, because: "the aimed-at idol opens its eye and saves the observation");
            Mark("firstStrangeness");
            milestones.Add("lookToOpenEye", Math.Round(Time.realtimeSinceStartupAsDouble - lookStarted, 2));
            await Capture("sixth-day-idol");
            Check(game.Expedition == 6 && Read(slot).Value<int>("debtNotice") == 2 &&
                  !Read(slot).Value<bool>("teaBonusPending") && Read(slot)["home"].All(row => !row.Value<bool>("teaBonus")),
                "Observation and disclosed debt are saved on day six with no tea bonus.");
        }

        async Task ContinueFirstDays()
        {
            var yard = await SearchReady();
            var game = (GameState)Field(yard, "state");
            Check(Mode(yard) == "Continue" && game.Expedition == 6 && InPile("stone-idol") &&
                  Read(slot).Value<bool>("stoneIdolSeen") && Read(slot).Value<int>("debtNotice") == 2,
                "A fresh Play Mode reads the same sixth-day manifest, idol observation and disclosed debt from disk.");
            await Tap(Key.Enter);
            var idol = await PoseIdol(yard);
            var lid = idol.transform.Find("Eye socket/Upper eyelid hinge");
            Check(Quaternion.Angle(Quaternion.identity, lid.localRotation) > 40f, "The restored idol already has an open eye.");
            await Tap(Key.E);
            Check(game.HeldItemId == idol.Id, "E takes the idol from the ordinary pile.");
            await Tap(Key.Q);
            Check((bool)Field(yard, "inspecting"), "Q opens the handheld idol inspection.");
            await Capture("idol-in-hand");
            await Tap(Key.Q);
            await Pack(yard, game, idol, FindSpace(game, idol).Value);
            var home = await ReturnHome(yard);

            var metadata = JObject.Parse(File.ReadAllText(Path.Combine(folder, "rinse.json")));
            var dirty = game.Home.Single(item => item.expedition == metadata.Value<int>("day") && item.key == metadata.Value<string>("key"));
            Check(Read(slot).Value<bool>("hasWorkbench") && Read(slot).Value<int>("homeWater") == 2 &&
                  Read(slot).Value<int>("debtNotice") == 2 && game.Home.Any(item => item.key == idol.Id),
                "Workbench, open water, acknowledged letter and the packed idol survive the route.");
            await PartialRinse(home, game, dirty, resume: true);

            if (Read(slot).Value<int>("food") == 0) await BuySupply(home, game, "supply-can", 1);
            if (Read(slot).Value<int>("water") == 0) await BuySupply(home, game, "supply-water", 2);
            var trader = await VisitTrader(home);
            var statue = game.Home.Single(item => item.key == idol.Id);
            var quote = game.Quote(statue);
            var cash = game.Balance;
            Check(quote.Price == 0 && !game.Sell(quote) && game.Balance == cash && game.Home.Contains(statue),
                "The trader rejects a zero-price idol transaction and retains the item and balance.");
            await UseHome(trader, "Dealer", new Vector3(-1.48f, 0, -.2f), "Dialogue");
            await Tap(Key.Enter);
            Check(Mode(trader) == "SaleTable", "The sale topic opens the trader's sale table.");
            var table = Object.FindAnyObjectByType<SaleTableView>();
            var rows = (List<UnityEngine.UI.Button>)Field(table, "rows");
            var index = Array.IndexOf(game.Home.ToArray(), statue);
            Check(rows.Count == game.Home.Count && !rows[index].interactable &&
                  rows[index].transform.Find("Action").GetComponent<UnityEngine.UI.Text>().text.Length == 0,
                "The idol row on the sale table has neither an available action nor a price.");
            await Capture("idol-at-trader");
        }

        bool InPile(string key) => Read(slot)["world"].Any(row => row.Value<string>("key") == key);
        void Mark(string name) => milestones.Add(name, Math.Round(Time.realtimeSinceStartupAsDouble - startedAt, 2));
        string Mode(Component session) => Field(session, "mode").ToString();
        GameState State(Component session) => (GameState)Field(session, "state");
        SearchPlayer Hero(Component session) => (SearchPlayer)Field(session, "player");

        async Task UseHome(SettlementSession home, string name, Vector3 from, string expected)
        {
            if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
            await FocusHome(Hero(home), name, from);
            await Tap(Key.E);
            Check(Mode(home) == expected, $"E at {name} opens {expected}; actual: {Mode(home)}.");
        }

        async Task OpenRoutes(SettlementSession home, bool contact)
        {
            await UseHome(home, "Door", new Vector3(2.4f, 0, 3f), "Routes");
            var entries = (System.Collections.IList)Field(home, "routes");
            for (int i = 1; contact && i < entries.Count; i++) await Tap(Key.DownArrow);
        }

        async Task LeaveTrader(SettlementSession trader)
        {
            if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
            await FocusHome(Hero(trader), "Door", new Vector3(2.55f, 0, 3f));
            await Tap(Key.E);
        }

        async Task<SettlementSession> VisitTrader(SettlementSession home)
        {
            await OpenRoutes(home, contact: true);
            await Tap(Key.Enter);
            var save = Read(slot);
            Check(Mode(home) == "Departure", $"The last route offers the trader (food {save["food"]}, water {save["water"]}).");
            await Tap(Key.Enter);
            return await WaitSettlement("Trader");
        }

        async Task<SearchSession> DepartService(SettlementSession home, GameState game, int day)
        {
            await OpenRoutes(home, contact: false);
            await Tap(Key.Enter);
            Check(OffersYard(home, "Service"), $"The door offers the service yard for day {day}.");
            await Tap(Key.Enter);
            var yard = await SearchReady();
            Check(yard.gameObject.scene.name == "ContainerSearch" && game.Expedition == day,
                $"Day {day} starts in the ordinary large yard.");
            return yard;
        }

        async Task<SettlementSession> ReturnHome(SearchSession yard)
        {
            if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
            Hero(yard).Place((Transform)Field(yard, "exit"));
            await Frames();
            await Tap(Key.E);
            Check(Mode(yard) == "Return", $"The yard exit opens confirmation on day {State(yard).Expedition}.");
            await Tap(Key.Enter);
            return await WaitSettlement("Home");
        }

        async Task Sleep(SettlementSession home)
        {
            await UseHome(home, "Thin Mattress", new Vector3(-1.9f, 0, -3.35f), "HomeWalk");
            Check(!Read(slot).Value<bool>("needsSleep"), "Sleeping opens the next departure.");
        }

        async Task BuySupply(SettlementSession home, GameState game, string id, int index)
        {
            var cash = game.Balance;
            await UseHome(home, "Kiosk counter", new Vector3(2.55f, 0, 6.46f), "Shop");
            for (int i = 0; i < index; i++) await Tap(Key.DownArrow);
            await Tap(Key.Enter);
            await Tap(Key.Escape);
            var portions = Read(slot)["supplies"].ToList();
            var portion = portions.FindIndex(row => row.Value<string>("id") == id);
            Check(game.Balance == cash - 80 && portion >= 0 && (bool)Call(game, "ResolveSupply", portion, true, false),
                $"The kiosk charges 80 rubles and adds a usable {id} portion.");
        }

        async Task Capture(string name)
        {
            var path = Path.Combine(folder, name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            await Wait.Until(() => File.Exists(path), timeoutMs: 5000, because: "the Game view capture finishes");
        }

        BagPlacement? FindSpace(GameState game, SearchItem item)
        {
            for (int row = 0; row < game.Bag.Height; row++)
            for (int column = 0; column < game.Bag.Width; column++)
            {
                var placement = item.Placement(column, row, 0);
                if (game.Bag.Check(placement) == BagFit.Fits)
                    return placement;
            }
            return null;
        }

        async Task Pack(SearchSession yard, GameState game, SearchItem item, BagPlacement placement)
        {
            await Tap(Key.Tab);
            var grid = (RectTransform)Object.FindAnyObjectByType<SearchHud>().Bag.transform.Find("BagPanel/BagGrid");
            Canvas.ForceUpdateCanvases();
            var point = grid.TransformPoint(new Vector3(
                BagView.CellSize * (placement.Column + .5f), -BagView.CellSize * (placement.Row + .5f)));
            await Click(1, RectTransformUtility.WorldToScreenPoint(null, point));
            Check(game.Bag.TryGetPlacement(item.Id, out _),
                $"Bag grid packs {item.Id} at {placement.Column},{placement.Row}; held: {game.HeldItemId}.");
            await Tap(Key.Tab);
        }

        async Task CollectLargeYard(SearchSession yard, GameState game)
        {
            if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
            var finds = (SearchItem[])Field(yard, "items");
            var snapshot = Read(slot);
            var meal = finds.FirstOrDefault(item => item.gameObject.activeSelf &&
                item.Id is "supply-crackers" or "supply-can");
            if (meal != null && await ReachInPile(yard, meal))
            {
                await Tap(Key.U);
                Check(!meal.gameObject.activeSelf, $"The yard meal {meal.Id} is used through the normal prompt.");
            }
            var catalog = JObject.Parse(File.ReadAllText("Assets/TrashHunter/Resources/LootCatalog.json"));
            var prices = catalog["models"].ToDictionary(model => model.Value<string>("id"), model => model.Value<int>("baseValue"));
            var entries = catalog["items"].ToDictionary(entry => entry.Value<string>("id"));
            int BasePrice(string id) => entries.TryGetValue(id, out var entry)
                ? prices.GetValueOrDefault(entry.Value<string>("modelId") ?? "") : 0;
            var candidates = finds.Where(item => item.gameObject.activeSelf && !item.Id.StartsWith("supply-") &&
                    !item.Id.StartsWith("quest-") && item.Id is not ("crate-a" or "sack-a" or "parcel-a" or "cabinet-a" or "home-tag"))
                .OrderByDescending(item => snapshot["world"].Any(row => row.Value<string>("key") == item.Id && row.Value<int>("dirt") > 0))
                .ThenByDescending(item => BasePrice(item.Id)).ToArray();
            foreach (var item in candidates)
            {
                var space = FindSpace(game, item);
                if (space == null || !await ReachInPile(yard, item)) continue;
                await Tap(Key.E);
                if (game.HeldItemId != item.Id) continue;
                await Pack(yard, game, item, space.Value);
            }
            Check(game.Bag.Count > 0, "The large pile yields a packed selection through E and the grid.");
        }

        async Task<bool> ReachInPile(SearchSession yard, SearchItem item, bool required = false)
        {
            var player = Hero(yard);
            var floor = ((BoxCollider)Field(yard, "containerFloor")).bounds;
            var marker = new GameObject("FD-240 verification position");
            try
            {
                var collider = item.GetComponent<BoxCollider>();
                var center = collider.bounds.center;
                var view = player.ViewCamera.transform;
                var offsets = new[] { Vector3.back, Vector3.right, Vector3.left, Vector3.forward,
                    new Vector3(-.72f, 0, -.72f), new Vector3(.72f, 0, -.72f) };
                var approaches = offsets.Select(offset => center + offset * .7f);
                if (required)
                {
                    var landing = ((Transform)Field(yard, "inside")).position;
                    approaches = new[] { landing }.Concat(new[] { 1.1f, 1.7f, 2.2f }
                        .Select(depth => landing + new Vector3(-1.1f, 0, depth)))
                        .Concat(approaches).Concat(offsets.Select(offset => center + offset * 1.2f));
                }
                var reach = required ? (float)Field(yard, "itemReach") : 2.8f;
                var failures = new List<string>();
                foreach (var approach in approaches)
                {
                    var position = new Vector3(approach.x, floor.max.y + .025f, approach.z);
                    marker.transform.SetPositionAndRotation(position, Quaternion.identity);
                    player.Place(marker.transform);
                    Physics.SyncTransforms();
                    for (int attempt = 0; attempt < (required ? 3 : 1); attempt++)
                    {
                        var aim = FindAim(view.position, collider);
                        if (!aim.HasValue) break;
                        await AimAt(player, aim.Value);
                        if (Physics.Raycast(view.position, view.forward, out var hit, reach,
                            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider == collider)
                        {
                            if (required) Check(true, "The first ray reaches " + item.Id + DescribeAimFailure(player, collider));
                            return true;
                        }
                    }
                    if (required) failures.Add(DescribeAimFailure(player, collider));
                }
                if (required) Check(false, "No first ray reaches " + item.Id + " for U:" + string.Concat(failures));
                return false;
            }
            finally
            {
                Object.Destroy(marker);
            }
        }

        async Task<SearchItem> PoseIdol(SearchSession yard, bool lookAside = false)
        {
            if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
            var idol = ((SearchItem[])Field(yard, "items")).Single(item => item.Id == "stone-idol" && item.gameObject.activeSelf);
            var eye = idol.transform.Find("Eye socket");
            var player = Hero(yard);
            var view = player.ViewCamera.transform;
            var floor = (BoxCollider)Field(yard, "containerFloor");
            var marker = new GameObject("FD-240 idol approach");
            try
            {
                var place = eye.position + eye.forward * .97f;
                place.y = floor.bounds.max.y + .025f;
                var aim = lookAside ? eye.position - eye.right * .76f : eye.position;
                marker.transform.SetPositionAndRotation(place, Quaternion.LookRotation(aim - place -
                    (view.position - player.transform.position)));
                player.Place(marker.transform);
                Physics.SyncTransforms();
                await Frames();
                var collider = idol.GetComponent<BoxCollider>();
                var eyeRay = (eye.position - view.position).normalized;
                Check(Physics.Raycast(view.position, eyeRay, out var hit, 2.8f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider == collider,
                    $"The first ray reaches the idol: feet {player.transform.position:F2}, camera {view.position:F2}, bounds {collider.bounds}, hit {hit.collider?.name}.");
                if (lookAside) await Tap(Key.F);
            }
            finally
            {
                Object.Destroy(marker);
            }
            return idol;
        }

        async Task PartialRinse(SettlementSession home, GameState game, HomeItem item, bool resume)
        {
            await UseHome(home, "Storage Cabinet", new Vector3(-2.95f, 0, 2.25f), "HomeStock");
            var index = Array.IndexOf(game.Home.ToArray(), item);
            var selected = (int)Field(home, "selection");
            for (int i = selected; i < index; i++) await Tap(Key.DownArrow);
            for (int i = selected; i > index; i--) await Tap(Key.UpArrow);
            await Tap(Key.Enter);
            var water = (HomeWater)Field(home, "homeWater");
            var wash = Field(water, "wash");
            Check(Mode(home) == "HomeWalk" && wash != null &&
                  ((HomeItem)Field(water, "rinseItem")).Equals(item), $"The cabinet stages the dirty {item.key} at the sink.");
            object[] patches = ((Array)Field(wash, "patches")).Cast<object>().ToArray();
            ulong[] Mask() => patches.Select(patch => (ulong)Field(patch, "cells")).ToArray();
            var original = Mask();
            var metadata = Path.Combine(folder, "rinse.json");
            if (resume)
            {
                var before = JObject.Parse(File.ReadAllText(metadata));
                Check(original.SequenceEqual(before["mask"].ToObject<ulong[]>()),
                    "Cold continuation restores the original grime mask after a partial rinse.");
                return;
            }

            await UseHome(home, "Hose dock", new Vector3(-1.53f, 0, 2.85f), "HomeWalk");
            var player = Hero(home);
            var view = player.ViewCamera.transform;
            var basin = water.transform.parent.position;
            var marker = new GameObject("FD-240 sink approach");
            try
            {
                for (int turn = 0; turn < 12 && Mask().SequenceEqual(original); turn++)
                {
                    foreach (var side in new[] { 0f, .23f, -.24f })
                    {
                        var from = basin + new Vector3(side, 0, -.92f);
                        from.y = player.transform.position.y;
                        foreach (var patch in patches)
                        {
                            var surface = (Transform)Property(patch, "Surface");
                            var centers = (Vector3[])Field(patch, "centers");
                            var cells = (ulong)Field(patch, "cells");
                            for (int i = 0; i < centers.Length; i++)
                            {
                                if ((cells & (1UL << i)) == 0) continue;
                                var point = surface.TransformPoint(centers[i]);
                                marker.transform.SetPositionAndRotation(from,
                                    Quaternion.LookRotation(point - from - (view.position - player.transform.position)));
                                player.Place(marker.transform);
                                Physics.SyncTransforms();
                                var args = new object[] { new Ray(view.position, view.forward), 2.5f, default(RaycastHit) };
                                if (!ReferenceEquals(Call(wash, "HitVisible", args), surface) ||
                                    (((RaycastHit)args[2]).point - point).sqrMagnitude >= .000004f) continue;
                                await Click(1);
                                if (!Mask().SequenceEqual(original)) goto Rinsed;
                            }
                        }
                    }
                    InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 2, delta = new Vector2(155, 40) });
                    await Frames();
                    InputSystem.QueueStateEvent(mouse, new MouseState());
                    await Frames();
                }
            Rinsed:
                var after = Mask();
                Check(!after.SequenceEqual(original) && after.Any(cell => cell != 0),
                    $"The hose removes some grime from {item.key} while other cells remain dirty.");
                await Capture("partial-rinse");
                File.WriteAllText(metadata, JsonConvert.SerializeObject(new { day = item.expedition, key = item.key, mask = original }));
            }
            finally
            {
                Object.Destroy(marker);
            }
        }

        object Report() => fullRoute
            ? new { phase, folder, frames = Time.frameCount - started, passed = checks.Count, checks, milestones }
            : (object)new { phase, folder, frames = Time.frameCount - started, passed = checks.Count, checks };

        void Check(bool success, string message)
        {
            if (!success) throw new InvalidOperationException(string.Join("\n", checks.Append("FAILED: " + message)));
            checks.Add(message);
        }

        Task Tap(Key key) => MoveKeys(key, 3);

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

        async Task FocusHome(SearchPlayer hero, string name, Vector3? from = null)
        {
            if (from != null)
            {
                var marker = new GameObject("FD-200 test stand");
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

    private static bool OffersYard(SettlementSession home, string yard)
    {
        if (Field(home, "mode").ToString() != "Departure") return false;
        var route = Field(home, "departure");
        return Field(route, "Location").ToString() == "Search" && Field(route, "Yard").ToString() == yard;
    }

    private static object Field(object target, string name) => target.GetType().GetField(name, Members).GetValue(target);

    private static object Property(object target, string name) => target.GetType().GetProperty(name, Members).GetValue(target);

    private static object Call(object target, string name, params object[] parameters) =>
        target.GetType().GetMethod(name, Members).Invoke(target, parameters);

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
