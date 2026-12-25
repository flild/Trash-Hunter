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
using UnityEngine.UI;
using VContainer;
using Object = UnityEngine.Object;

public static class VerifyWorkbench
{
    private const string Output = "Logs/GP140";
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.GP140.Environment";
    private const string LavaLamp = "lava-lamp-a";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static object PrepareRoute() => Prepare("ru");
    public static object PrepareEnglish() => Prepare("en");
    public static object PrepareSalvage() => Prepare("ru", salvage: true);
    public static object PrepareSalvageSearch() => Prepare("ru", salvage: true, search: true);
    public static object PrepareLavaLamp() => Prepare("ru", lavaLamp: true);

    private static object Prepare(string language, bool salvage = false, bool search = false, bool lavaLamp = false)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || language is not ("ru" or "en") ||
            Environment.GetCommandLineArgs().Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"))
            throw new InvalidOperationException("Prepare an isolated current-format fixture in Edit Mode.");

        if (SessionState.GetString(RestoreKey, "") == "")
            SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
            {
                Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
                AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
            }));

        var folder = Path.GetFullPath($"{Output}/{language}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        var source = JObject.Parse((string)JObject.Parse(File.ReadAllText("AgentScripts/Fixtures/gp070-departure.json"))["payload"]);
        source["runId"] = Guid.NewGuid().ToString("N");
        source["revision"] = 1;
        source["format"] = (int)typeof(GameState).Assembly.GetType("TrashHunter.RunSnapshot")
            .GetField("CurrentFormat", BindingFlags.Public | BindingFlags.Static).GetRawConstantValue();
        source["utcTicks"] = DateTime.UtcNow.Ticks;
        source["hasSold"] = true;
        source["cash"] = 1000;
        source["location"] = (int)RunLocation.Home;
        source["expedition"] = 12;
        source["quests"] = new JArray(new JObject
        {
            ["id"] = "trader-turntable", ["step"] = "", ["acceptedExpedition"] = 1
        });
        source["contacts"] = new JArray("repairer");
        source["home"] = new JArray(
            StockJson(1, "lamp-cracked", "filipych"), StockJson(2, "lamp-power-open", "filipych"), StockJson(3, "lamp-intact", "filipych"),
            StockJson(4, "strip-a"), StockJson(5, "strip-b"), StockJson(6, "turntable-rp07", "technoshik"),
            StockJson(7, "batch-recorder", "nasvyasi"),
            StockJson(8, "radio-b", "radioolly"), StockJson(9, "radio-b", "radioolly"),
            StockJson(10, "dial-a"), StockJson(11, "dial-b"),
            new JObject { ["expedition"] = 12, ["key"] = "lamp-intact", ["brandId"] = "filipych", ["dirt"] = 1 });
        if (salvage)
            source["home"] = new JArray(
                StockJson(1, "lamp-cracked", "filipych"), StockJson(2, "lamp-power-open", "filipych"),
                StockJson(2, "strip-b"), StockJson(3, "radio-a", "radioolly"), StockJson(3, "dial-a"),
                StockJson(4, "radio-b", "radioolly"), StockJson(5, "batch-recorder", "nasvyasi"), StockJson(6, "strip-a"),
                new JObject { ["expedition"] = 2, ["key"] = "lamp-intact", ["brandId"] = "filipych", ["installed"] = true,
                    ["placed"] = true, ["use"] = 3, ["homePosition"] = new JObject { ["x"] = 1.9f, ["y"] = 0f, ["z"] = -1.6f } });
        if (search)
        {
            source["expedition"] = 5;
            source["hasSold"] = false;
            source["quests"] = new JArray();
            source["contacts"] = new JArray();
            source["home"] = new JArray(StockJson(1, "radio-a", "radioolly"));
        }
        if (lavaLamp)
        {
            // Reuse recorded prop poses, with the current manifest and a clear spot for the lamp.
            var yard = Snapshot("AgentScripts/Fixtures/gp010-ContainerSearch.json");
            var keys = new HashSet<string> { "cabinet-a", "crate-a", "sack-a", "plug-a", "motor-b", "radio-a", "tin-a", LavaLamp };
            var world = new JArray(yard["world"].Where(row => keys.Contains((string)row["key"])));
            foreach (var row in world.Where(row => (string)row["package"] == "sack-a"))
                row["originalPackage"] = "sack-a";
            var lamp = world.Single(row => (string)row["key"] == LavaLamp);
            lamp["position"] = new JObject { ["x"] = -.55f, ["y"] = .23f, ["z"] = -.25f };
            lamp["rotation"] = new JObject { ["x"] = 0f, ["y"] = 0f, ["z"] = 0f, ["w"] = 1f };
            world.Add(new JObject
            {
                ["key"] = "supply-crackers",
                ["position"] = new JObject { ["x"] = 0f, ["y"] = .12f, ["z"] = 2f },
                ["rotation"] = lamp["rotation"].DeepClone()
            });
            source["location"] = (int)RunLocation.Search;
            source["world"] = world;
            source["pileGeneratorVersion"] = (int)typeof(GameState).Assembly.GetType("TrashHunter.SearchPile")
                .GetField("GeneratorVersion").GetRawConstantValue();
            source["pileStage"] = "fd220-test";
            source["goodsCount"] = 5;
            source["player"] = new JObject
            {
                ["position"] = new JObject { ["x"] = 0f, ["y"] = .035f, ["z"] = -1.22f }
            };
            source["hasWorkbench"] = true;
            source["homeRoom"] = 2; // The home power line starts switched off.
            source["home"] = new JArray();
        }
        var payload = source.ToString(Formatting.None);
        using var sha = SHA256.Create();
        File.WriteAllText(Path.Combine(folder, "slot.json"), new JObject
        {
            ["payload"] = payload,
            ["checksum"] = Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(payload)))
        }.ToString(Formatting.None));
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, language);
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        return new { folder, language, format = source.Value<int>("format") };
    }

    public static void Restore()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before restoring settings.");
        var saved = SessionState.GetString(RestoreKey, "");
        if (saved == "") return;
        var previous = JsonConvert.DeserializeObject<string[]>(saved);
        Environment.SetEnvironmentVariable(SaveDir, previous[0]);
        Environment.SetEnvironmentVariable(Locale, previous[1]);
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous[2])
            ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous[2]);
        SessionState.EraseString(RestoreKey);
    }

    public static Task<object> RunRoute() => Run("route");
    public static Task<object> RunInspection() => Run("route", fdInspection: true);
    public static Task<object> RunResume() => Run("resume");
    public static Task<object> RunSalvageRoute() => Run("route", salvage: true);
    public static Task<object> RunSalvageResume() => Run("resume", salvage: true);
    public static Task<object> RunSalvageSearch() => Run("route", salvage: true, search: true);
    public static Task<object> RunLavaLamp(string phase) => Run(phase, lavaLamp: true);

    private static async Task<object> Run(string phase, bool salvage = false, bool search = false, bool fdInspection = false,
        bool lavaLamp = false)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        if (!Application.isPlaying || folder == null ||
            !folder.StartsWith(Path.GetFullPath(Output) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Start Play Mode with the isolated GP-140 slot.");

        var slot = Path.Combine(folder, "slot.json");
        var pending = Path.Combine(folder, "slot.pending");
        var en = Environment.GetEnvironmentVariable(Locale) == "en";
        var checks = new List<string>();
        var settings = InputSystem.settings;
        var oldBackground = settings.backgroundBehavior;
        var oldInput = settings.editorInputBehaviorInPlayMode;
        var oldKeyboard = Keyboard.current;
        var oldMouse = Mouse.current;
        var isolated = InputSystem.devices.Where(device => device.enabled && device is Keyboard or Mouse).ToArray();
        Keyboard keyboard = null;
        Mouse mouse = null;
        SettlementSession home = null;
        GameState state = null;
        Camera camera = null;
        Workbench bench = null;
        SearchHud hud = null;
        try
        {
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            foreach (var device in isolated) InputSystem.DisableDevice(device);
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            keyboard.MakeCurrent();
            mouse.MakeCurrent();

            if (lavaLamp)
            {
                await VerifyLavaLamp();
                return new { phase, passed = checks.Count, checks };
            }
            home = await WaitSettlement("Home");
            state = (GameState)Field(home, "state");
            bench = (Workbench)Field(home, "workbench");
            camera = (Camera)Field(home, "viewCamera");
            hud = Object.FindAnyObjectByType<SearchHud>();
            if (salvage)
            {
                if (search) await SalvageSearch();
                else await SalvageRoute();
                return new { phase, language = "ru", passed = checks.Count, checks };
            }
            if (phase == "resume")
            {
                if ((bool)state.GetType().GetProperty("ResumePending", Members).GetValue(state))
                    await Tap(Key.Enter);
                var resumedPower = Find(state, 2, "lamp-power-open");
                var resumedHinge = Find(state, 1, "lamp-cracked");
                Check(state.Location == RunLocation.Home && IsRepaired(resumedPower) &&
                    state.Quote(resumedPower).Price == 360 && IsRepaired(resumedHinge) &&
                    state.Quote(resumedHinge).Price == 420 && !state.Home.Any(item => item.key == "strip-b") &&
                    state.Error == null, "Cold continuation restores both repaired lamps, consumed stock and post-repair prices.");
                foreach (var item in new[] { resumedPower, resumedHinge })
                {
                    var lamp = Object.FindObjectsByType<HomeAppliance>(FindObjectsInactive.Include)
                        .Single(view => ((HomeItem?)Field(view, "current"))?.Equals(item) == true);
                    Check((bool)Field(item, "placed") && Convert.ToInt32(Field(item, "use")) == 3 &&
                        lamp.GetComponentInChildren<Light>(true).enabled, $"Cold continuation restores illuminated {item.key}.");
                }
                Check(IsRepaired(Find(state, 8, "radio-b")) && IsRepaired(Find(state, 9, "radio-b")) &&
                    !state.Home.Any(item => item.key is "dial-a" or "dial-b"), "Both installed radio dials persist without duplicate parts.");
                Check(IsRepaired(Find(state, 7, "batch-recorder")) && (Snapshot(slot).Value<int>("story") & 24) == 24,
                    "The specialist repair and read cassette evidence persist.");
                Check(!state.Home.Any(item => item.expedition == 12 && item.key == "lamp-intact"), "The washed lamp sale persists.");
                return new { phase, language = en ? "en" : "ru", passed = checks.Count, checks };
            }
            await Tap(Key.Enter);
            Check(state.Location == RunLocation.Home && state.Home.Count == 12 && state.Error == null,
                "The current-format isolated slot loads twelve distinct fixtures.");

            if (fdInspection)
            {
                var initialSave = File.ReadAllText(slot);
                foreach (var item in new[] { HomeRecord(8, "radio-b"), HomeRecord(10, "dial-a") })
                {
                    await Select(item);
                    await Tap(Key.B);
                    var displayed = (GameObject)Field(bench, "displayed");
                    Check(displayed != null, "Workbench displays " + item.key);
                    var position = displayed.transform.localPosition;
                    var rotation = displayed.transform.localRotation;
                    var scale = displayed.transform.localScale;
                    await Tap(Key.Q);
                    Check(Field(home, "mode").ToString() == "BenchInspect", "Q opens bench inspection");
                    var initialScale = displayed.transform.localScale.magnitude;
                    for (int i = 0; i < 14; i++)
                    {
                        InputSystem.QueueDeltaStateEvent(mouse.scroll, new Vector2(0, 120));
                        await Frames();
                    }
                    Check(displayed.transform.localScale.magnitude > initialScale * 1.7f, "Bench wheel gives close detail " + item.key);
                    ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(slot), "bench-" + item.key + "-close.png"));
                    await Frames();
                    var before = displayed.transform.rotation;
                    InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 2, delta = new Vector2(100, 25) });
                    await Frames();
                    InputSystem.QueueStateEvent(mouse, new MouseState());
                    await Frames();
                    Check(Quaternion.Angle(displayed.transform.rotation, before) > 10f, "Bench rotates " + item.key);
                    for (int i = 0; i < 20; i++)
                    {
                        InputSystem.QueueDeltaStateEvent(mouse.scroll, new Vector2(0, -120));
                        await Frames();
                    }
                    Check(displayed.transform.localScale.magnitude < initialScale, "Bench wheel zooms out " + item.key);
                    await Tap(Key.Q);
                    Check(Field(home, "mode").ToString() == "Bench" &&
                        Vector3.Distance(displayed.transform.localPosition, position) < .001f &&
                        Quaternion.Angle(displayed.transform.localRotation, rotation) < .1f &&
                        Vector3.Distance(displayed.transform.localScale, scale) < .001f,
                        "Bench restores work pose and scale " + item.key);
                    await Tap(Key.Escape);
                }
                Check(File.ReadAllText(slot) == initialSave, "Bench inspection does not modify stock or saves");
                await Tap(Key.T);
                await Tap(Key.Enter);
                home = await WaitSettlement("Trader");
                state = (GameState)Field(home, "state");
                await Select(Find(state, 7, "batch-recorder"));
                await Tap(Key.Q);
                Check(Field(home, "mode").ToString() == "Evidence", "Q opens stock evidence inspection");
                var counter = (CounterDisplay)Field(home, "counter");
                var evidenceView = (GameObject)Field(counter, "displayed");
                var evidenceStart = evidenceView.transform.localScale.magnitude;
                var evidenceSave = File.ReadAllText(slot);
                for (int i = 0; i < 10; i++)
                {
                    InputSystem.QueueDeltaStateEvent(mouse.scroll, new Vector2(0, 120));
                    await Frames();
                }
                Check(evidenceView.transform.localScale.magnitude > evidenceStart * 1.7f, "Stock evidence wheel zooms in");
                var evidenceRotation = evidenceView.transform.rotation;
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 2, delta = new Vector2(100, 25) });
                await Frames();
                InputSystem.QueueStateEvent(mouse, new MouseState());
                await Frames();
                Check(Quaternion.Angle(evidenceView.transform.rotation, evidenceRotation) > 10f, "Stock evidence rotates with RMB");
                for (int i = 0; i < 20; i++)
                {
                    InputSystem.QueueDeltaStateEvent(mouse.scroll, new Vector2(0, -120));
                    await Frames();
                }
                Check(evidenceView.transform.localScale.magnitude < evidenceStart, "Stock evidence wheel zooms out");
                await Tap(Key.Q);
                Check(Field(home, "mode").ToString() == "Trader" && !evidenceView.activeSelf &&
                    Field(counter, "inspection") == null && File.ReadAllText(slot) == evidenceSave,
                    "Closing evidence restores the counter without extra writes");
                return new { phase, language = "ru", passed = checks.Count, checks };
            }

            var hinge = HomeRecord(1, "lamp-cracked");
            var power = HomeRecord(2, "lamp-power-open");
            var intact = HomeRecord(3, "lamp-intact");
            var stripA = HomeRecord(4, "strip-a");
            var stripB = HomeRecord(5, "strip-b");
            var turntable = HomeRecord(6, "turntable-rp07");
            var recorder = HomeRecord(7, "batch-recorder");
            await Select(hinge);
            await Tap(Key.I);
            await AimPlacement(home, new Vector3(-2.1f, 0, -1.6f));
            Check((bool)Field(Object.FindAnyObjectByType<HomePlacement>(), "canPlace"), "The damaged lamp fits before repair.");
            await Click();
            hinge = Find(state, 1, "lamp-cracked");
            var originalPosition = (Vector3)Field(hinge, "homePosition");
            Check((bool)Field(hinge, "placed") && !IsRepaired(hinge), "The exact damaged lamp may be placed while still broken.");
            await Tap(Key.Tab);
            var brokenView = GameObject.Find("lamp-cracked home 1");
            var brokenLight = brokenView.GetComponentInChildren<Light>(true);
            await AimUse(home, brokenView.GetComponentInChildren<BoxCollider>(true).bounds.center);
            var brokenSave = File.ReadAllText(slot);
            await Tap(Key.E);
            Check(!brokenLight.enabled && File.ReadAllText(slot) == brokenSave, "Operating the damaged lamp leaves it dark and unchanged.");
            await Tap(Key.Tab);
            var initial = File.ReadAllText(slot);
            Check(state.Quote(hinge).Price == 180 && state.Quote(power).Price == 220 &&
                state.Quote(intact).Price == 420, "Initial offers distinguish the two damaged lamps from a working SV-04.");

            await Select(hinge);
            await Tap(Key.B);
            Check(Model(bench) == "SV-04 Cracked", "The damaged SV-04 keeps its cracked hinge presentation.");
            await Tap(Key.R);
            Check(File.ReadAllText(slot) == initial, "An undiagnosed hinge cannot start repair.");
            await Tap(Key.E);
            Check(HasText(hud, en ? "cannot support the shade" : "не держит плафон") &&
                HasText(hud, en ? "Point out the cracked mount" : "Указать треснувшее крепление"),
                "Diagnosis identifies the broken hinge and starts the physical mount search.");
            var diagnosed = File.ReadAllText(slot);
            var revision = Snapshot(slot).Value<long>("revision");
            Check(!InstallLampMount(state, hinge, stripA) && !InstallLampMount(state, hinge, new HomeItem { expedition = 99, key = "strip-b" }) &&
                File.ReadAllText(slot) == diagnosed && state.Home.Contains(stripB),
                "Wrong or missing strips are rejected without changing the save or stock.");

            var target = await FindMount(bench, camera);
            await Pointer(target, 0);
            await Tap(Key.E);
            await Tap(Key.E);
            await Tap(Key.E);
            Check(Field(home, "mode").ToString() == "BenchParts" && Field(bench, "repairGuide") == null &&
                File.ReadAllText(slot) == diagnosed && HasText(hud, en ? "straight metal strip" : "Нужна ровная металлическая рейка"),
                $"E opens the parts list after finding the mount; the bent strip is rejected without a guide or a write. Mode={Field(home, "mode")}, prompt={((Text)Field(hud, "prompt")).text}, controls={((Text)Field(hud, "controls")).text}");
            await Tap(Key.DownArrow);
            await Tap(Key.E);
            await Tap(Key.E);
            Check(Model(bench) == "SV-04 Cracked" && File.ReadAllText(slot) == diagnosed,
                "Selecting a strip does not write a repair before the drag is committed.");
            var rail = (BoxCollider)Field(bench, "repairRail");
            var railGuide = (Transform)Field(bench, "repairGuide");
            var guideRailMesh = railGuide.GetComponentsInChildren<MeshFilter>().Single(piece => piece.name == "Replacement_Rail guide");
            var repairedModel = (GameObject)Field(bench, "repairedLamp");
            var installedRail = repairedModel.GetComponentsInChildren<MeshFilter>(true).Single(piece => piece.name == "Replacement_Rail");
            var crackedModel = (GameObject)Field(bench, "displayed");
            Check(guideRailMesh.sharedMesh == installedRail.sharedMesh &&
                Vector3.Distance(crackedModel.transform.InverseTransformPoint(guideRailMesh.transform.position),
                    repairedModel.transform.InverseTransformPoint(installedRail.transform.position)) < .001f &&
                Quaternion.Angle(Quaternion.Inverse(crackedModel.transform.rotation) * guideRailMesh.transform.rotation,
                    Quaternion.Inverse(repairedModel.transform.rotation) * installedRail.transform.rotation) < .1f,
                "The SV-04 guide uses the installed rail mesh in the exact installed position and orientation.");
            ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(slot), "fd060-rail-guide.png"));
            await Frames();
            target = camera.WorldToScreenPoint(railGuide.position);
            var start = camera.WorldToScreenPoint(rail.transform.position);
            var rest = rail.transform.position;
            await Pointer(start, 0);
            await Tap(Key.E);
            await Pointer(new Vector2(camera.pixelRect.xMax - 12, camera.pixelRect.yMin + 12), 0);
            await Tap(Key.E);
            Check(File.ReadAllText(slot) == diagnosed && state.Home.Contains(stripB) &&
                Vector3.Distance(rest, rail.transform.position) < .001f &&
                ((Transform)Field(bench, "repairGuide")).gameObject.activeSelf &&
                HasText(hud, en ? "strip missed the mount" : "Рейка не попала"),
                "E-release away from the mount reports a miss, restores the rail and preserves stock and guide.");
            await Pointer(start, 0);
            await Tap(Key.E);
            await Pointer(target, 0);
            var aligned = File.ReadAllText(slot);
            Check(aligned == diagnosed && state.Home.Contains(stripB) && !IsRepaired(state.Home[0]) &&
                (bool)Field(home, "partFits") && Vector3.Distance(rest, rail.transform.position) > .05f,
                "E picks up the rail and moving the pointer moves its model and aligns it without a write.");
            await Tap(Key.Escape);
            await Pointer(target, 0);
            Check(File.ReadAllText(slot) == diagnosed && state.Home.Contains(stripB) && !rail.gameObject.activeSelf &&
                Field(bench, "repairGuide") == null && Field(home, "mode").ToString() == "Bench",
                "Escape clears the guide and cancels an aligned installation without spending the strip.");
            await Tap(Key.E);
            await Tap(Key.DownArrow);
            await Tap(Key.E);
            target = camera.WorldToScreenPoint(((Transform)Field(bench, "repairGuide")).position);
            start = camera.WorldToScreenPoint(rail.transform.position);
            using (File.Open(pending, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
            {
                await Drag(start, target);
                Check(File.ReadAllText(slot) == diagnosed && state.Home.Contains(stripB) && !IsRepaired(state.Home[0]) &&
                    state.Error != null && !Model(bench).Contains("Repaired"),
                    "A blocked save rolls back both sides of the repair and preserves a retry.");
            }
            await Drag(start, target);
            hinge = Find(state, 1, "lamp-cracked");
            Check(state.Error == null && state.Quote(hinge).Price == 420 && !state.Home.Contains(stripB) &&
                state.Home.Contains(stripA) && Snapshot(slot).Value<long>("revision") == revision + 1 &&
                ((JObject)Snapshot(slot)["home"].Single(row => (int)row["expedition"] == 1)).Value<int>("work") == 6,
                "One successful release repairs only trip 1, consumes strip-b once, and commits one revision.");
            Check(Model(bench) == "SV-04 Repaired" && Field(bench, "repairGuide") == null && !rail.gameObject.activeSelf,
                "The repaired hinge model visibly contains its replacement strip, with no loose part or guide.");
            var repairedSave = File.ReadAllText(slot);
            await Tap(Key.R);
            await Tap(Key.Enter);
            Check(File.ReadAllText(slot) == repairedSave && !state.Home.Contains(stripB),
                "A repaired lamp cannot consume another part or write another repair.");

            await Tap(Key.Escape);
            var repairedView = GameObject.Find("lamp-cracked home 1");
            Check((bool)Field(Find(state, 1, "lamp-cracked"), "placed") &&
                (Vector3)Field(Find(state, 1, "lamp-cracked"), "homePosition") == originalPosition &&
                repairedView.GetComponentsInChildren<Renderer>(true).Any(part => part.name == "Replacement_Rail" && part.gameObject.activeInHierarchy),
                "Repairing an already placed lamp updates its model without changing its saved placement.");
            await Select(power);
            await Tap(Key.B);
            Check(Model(bench) == "SV-04 Intact" && state.Quote(power).Price == 220 && File.ReadAllText(slot) == repairedSave,
                "The second SV-04 looks intact, and its power fault is not a cracked-mount case.");
            await Tap(Key.R);
            Check(File.ReadAllText(slot) == repairedSave, "The specialist repair is unavailable at the home workbench.");
            await Tap(Key.D);
            Check(Field(home, "mode").ToString() == "BenchDiagnosis" && File.ReadAllText(slot) == repairedSave,
                "Starting a power test does not reveal the fault or write the slot.");
            await ClickPart("Rocker_Switch");
            Check(PowerStep() == "Cover" && File.ReadAllText(slot) == repairedSave, "Testing the switch produces no light; the cause remains unconfirmed.");
            await Tap(Key.Digit2);
            await ClickPart("Base_Lower");
            Check(PowerStep() == "Cover" && File.ReadAllText(slot) == repairedSave, "A tester cannot open the lower cover.");
            await Tap(Key.Digit1);
            await ClickPart("Base_Lower");
            Check(PowerStep() == "FirstContact" && !FindPart("Base_Lower").gameObject.activeSelf &&
                File.ReadAllText(slot) == repairedSave, "The screwdriver removes the real cover without prematurely confirming a fault.");
            await Tap(Key.Escape);
            Check(Field(home, "mode").ToString() == "Bench" && FindPart("Base_Lower").gameObject.activeSelf &&
                File.ReadAllText(slot) == repairedSave, "Cancellation reassembles the lamp and preserves its stock record.");
            await Tap(Key.D);
            await ClickPart("Rocker_Switch");
            await Tap(Key.Digit1);
            await ClickPart("Base_Lower");
            await ClickPart("Power contact A");
            Check(PowerStep() == "FirstContact", "A screwdriver cannot test an electrical contact.");
            await Tap(Key.Digit2);
            await ClickPart("Power contact A");
            await ClickPart("Power contact A");
            Check(PowerStep() == "SecondContact" && File.ReadAllText(slot) == repairedSave, "Repeating the same contact does not finish the test.");
            await ClickPart("Power contact B");
            Check(HasText(hud, en ? "Open contact:" : "Обрыв контакта:") &&
                !HasText(hud, en ? "straight metal strip" : "ровной рейки"), "Testing both terminals identifies the open contact without requesting a strip.");
            var powerDiagnosed = File.ReadAllText(slot);
            Check(!InstallLampMount(state, power, stripA) && File.ReadAllText(slot) == powerDiagnosed && state.Home.Contains(stripA),
                "A hinge strip cannot repair or be consumed by the power fault.");

            await Tap(Key.Escape);
            await Select(hinge);
            await Tap(Key.I);
            var layout = Object.FindAnyObjectByType<HomePlacement>();
            Check((bool)Invoke(layout, "Supports", "lamp-power-open") && (bool)Invoke(layout, "Supports", "lamp-cracked"),
                "SV-04 variants resolve to the existing folding-lamp home source.");
            await Tap(Key.Escape);
            await Tap(Key.I);
            await AimPlacement(home, new Vector3(-2.1f, 0, -1.6f));
            Check((bool)Field(layout, "canPlace"), "The SV-04 preview fits in the home room.");
            var beforePlacement = File.ReadAllText(slot);
            using (File.Open(pending, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
            {
                await Click();
                Check(File.ReadAllText(slot) == beforePlacement && state.Home.Any(item => item.Equals(hinge) && (bool)Field(item, "placed") && (Vector3)Field(item, "homePosition") == originalPosition),
                    "A failed placement save keeps the repaired lamp at its previous position.");
            }
            await Click();
            hinge = Find(state, 1, "lamp-cracked");
            Check((bool)Field(hinge, "placed") && (bool)Field(hinge, "installed") && IsRepaired(hinge), "A successful placement preserves the selected repaired lamp instance.");

            await Tap(Key.Tab);
            var lampView = GameObject.Find("lamp-cracked home 1");
            if (lampView == null)
                lampView = Object.FindObjectsByType<HomeAppliance>(FindObjectsInactive.Include)
                    .Single(item => ((HomeItem?)Field(item, "current"))?.expedition == 1).gameObject;
            var light = lampView.GetComponentInChildren<Light>(true);
            Check(light != null && !light.enabled && lampView.GetComponentsInChildren<Renderer>(true).Any(part => part.name == "Replacement_Rail" && part.gameObject.activeInHierarchy), "The placed repaired SV-04 shows the replacement rail and starts switched off.");
            await AimUse(home, lampView.GetComponentInChildren<BoxCollider>(true).bounds.center);
            await Tap(Key.E);
            Check(Convert.ToInt32(Field(Find(state, 1, "lamp-cracked"), "use")) == 3 && light.enabled,
                "Home use switches on the physically repaired lamp and its light.");
            var litSave = File.ReadAllText(slot);
            await Tap(Key.Tab);
            Check(File.ReadAllText(slot) == litSave && Convert.ToInt32(Field(Find(state, 1, "lamp-cracked"), "use")) == 3,
                "Closing home walk leaves the repaired lamp switched on.");

            await RepairRadio(8, "dial-a");
            await RepairRadio(9, "dial-b");
            var dirty = Find(state, 12, "lamp-intact");
            Check(state.Quote(dirty).Price == 380, "A separate dirty lamp has a reduced price.");
            await Select(dirty);
            await Tap(Key.B);
            await Tap(Key.D);
            Check(Convert.ToInt32(Field(Find(state, 12, "lamp-intact"), "work")) == 2 &&
                (bool)typeof(HomeItem).GetProperty("IsDirty", Members).GetValue(Find(state, 12, "lamp-intact")),
                "Diagnosis preserves the separate dirty lamp's dirt.");
            await WashDirtyLamp();
            Check(state.Quote(dirty).Price == 420 && state.Quote(hinge).Price == 420 &&
                !(bool)typeof(HomeItem).GetProperty("IsDirty", Members).GetValue(Find(state, 12, "lamp-intact")),
                "Manual washing restores only the targeted lamp's price.");
            await Tap(Key.Escape);

            await Select(turntable);
            await Tap(Key.B);
            await Tap(Key.D);
            await Tap(Key.R);
            Check(Model(bench) == "RP-07" && HasText(hud, en ? "specialist" : "мастер") &&
                state.Trade.RepairPrice(turntable) == 0, "The turntable remains specialist-only at home.");
            await Tap(Key.Escape);
            await Select(recorder);
            await Tap(Key.B);
            await Tap(Key.D);
            await Tap(Key.R);
            Check(Model(bench) == "batch-recorder" && !IsRepaired(recorder) && state.Trade.RepairPrice(recorder) == 0,
                "The story recorder remains visible and specialist-only at home.");
            await Tap(Key.Escape);

            await Tap(Key.T);
            await Tap(Key.Enter);
            home = await WaitSettlement("Trader");
            state = (GameState)Field(home, "state");
            hinge = Find(state, 1, "lamp-cracked");
            power = Find(state, 2, "lamp-power-open");
            intact = Find(state, 3, "lamp-intact");
            turntable = Find(state, 6, "turntable-rp07");
            recorder = Find(state, 7, "batch-recorder");
            Check(state.Trade.RepairPrice(power) == 200, "The saved repairer contact exposes the power-repair quote at Trader.");
            var slotBeforeContact = File.ReadAllText(slot);
            var snapshot = Field(state, "current");
            var cash = state.Balance;
            Check(state.Trade.RepairPrice(power) == 200 && state.Balance == cash,
                "The repairer quotes 200 ₽ without charging on inspection.");
            var offer = state.Trade.Quote(power);
            Check(!(bool)Invoke(state, "CompleteRepair", power, 120) && state.Trade.Quote(power).Price == offer.Price && state.Balance == cash,
                "A stale or incorrect fee cannot complete the repair.");
            var noFunds = Invoke(snapshot, "Copy");
            FieldInfo(noFunds, "cash").SetValue(noFunds, 190L);
            Check((bool)Invoke(state, "Publish", noFunds) && !state.Trade.Repair(power) && state.Balance == 190 &&
                !IsRepaired(Find(state, 2, "lamp-power-open")), "Insufficient cash leaves the exact lamp unrepaired.");
            var withFunds = Invoke(snapshot, "Copy");
            FieldInfo(withFunds, "cash").SetValue(withFunds, cash);
            Check((bool)Invoke(state, "Publish", withFunds), "The original cash fixture is restored before the specialist transaction.");
            power = Find(state, 2, "lamp-power-open");
            await Select(power);
            await Tap(Key.Enter);
            await Tap(Key.M);
            Check(Field(home, "mode").ToString() == "Repair" && ((ExpeditionView)Field(home, "view")).GetComponentsInChildren<Text>().Any(text => text.text.Contains("200 ₽")),
                "The specialist offers the actual power repair in the trade UI.");
            await Tap(Key.Enter);
            Check(state.Balance == cash - 200 && IsRepaired(Find(state, 2, "lamp-power-open")) && state.Trade.Quote(power).Price == 360,
                "The specialist spends 200 ₽ once and restores the power contact on the same lamp.");
            var specialistSave = File.ReadAllText(slot);
            Check(!state.Trade.Repair(power) && File.ReadAllText(slot) == specialistSave && state.Balance == cash - 200,
                "A second repair cannot spend another 200 ₽.");
            Check(state.Trade.RepairPrice(hinge) == 0 && state.Trade.RepairPrice(intact) == 0,
                "The master does not charge for the repaired or working lamps.");
            Check(slotBeforeContact != specialistSave, "The final specialist result is saved independently of its quote.");
            await Tap(Key.Escape);
            await Select(recorder);
            await Tap(Key.Enter);
            Check(state.Trade.RepairPrice(recorder) == 200 && Invoke(state.Trade, "SaleBlock", recorder) != null, "The story recorder cannot be sold before its recording is known.");
            var recorderCash = state.Balance;
            await Tap(Key.M);
            await Tap(Key.Enter);
            Check(IsRepaired(Find(state, 7, "batch-recorder")) && state.Balance == recorderCash - 200,
                "The master repairs the original story cassette recorder once for 200 ₽.");
            await Tap(Key.Escape);
            await Select(recorder);
            await Tap(Key.Q);
            Check((Snapshot(slot).Value<int>("story") & 8) != 0 && (Snapshot(slot).Value<int>("story") & 16) == 0,
                "Inspecting the repaired recorder reads its batch marking before playback.");
            await Tap(Key.Enter);
            Check((Snapshot(slot).Value<int>("story") & 24) == 24, "Playing the repaired recorder records the story evidence.");
            await Tap(Key.Escape);
            dirty = Find(state, 12, "lamp-intact");
            var beforeSale = state.Balance;
            await Select(dirty);
            await Tap(Key.Enter);
            await Tap(Key.Enter);
            Check(state.Balance == beforeSale + 420 && !state.Home.Contains(dirty) &&
                state.Home.Contains(Find(state, 3, "lamp-intact")), "Selling the washed lamp pays 420 ₽ and preserves the other same-model lamp.");
            await Tap(Key.E);
            home = await WaitSettlement("Home");
            state = (GameState)Field(home, "state");
            camera = (Camera)Field(home, "viewCamera");
            power = Find(state, 2, "lamp-power-open");
            await Select(power);
            await Tap(Key.I);
            await AimPlacement(home, new Vector3(1.9f, 0, -1.6f));
            Check((bool)Field(Object.FindAnyObjectByType<HomePlacement>(), "canPlace"), "The repaired power-fault lamp fits in the room.");
            await Click();
            await Tap(Key.Tab);
            var powerView = GameObject.Find("lamp-power-open home 2");
            await AimUse(home, powerView.GetComponentInChildren<BoxCollider>(true).bounds.center);
            await Tap(Key.E);
            Check(IsRepaired(Find(state, 2, "lamp-power-open")) && Convert.ToInt32(Field(Find(state, 2, "lamp-power-open"), "use")) == 3 &&
                powerView.GetComponentInChildren<Light>(true).enabled, "The actual specialist-repaired lamp switches on at home.");
            await Tap(Key.Tab);
            return new { phase, language = en ? "en" : "ru", passed = checks.Count, checks };
        }
        finally
        {
            settings.backgroundBehavior = oldBackground;
            settings.editorInputBehaviorInPlayMode = oldInput;
            if (mouse != null) InputSystem.RemoveDevice(mouse);
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            foreach (var device in isolated)
                if (device != null && !device.enabled) InputSystem.EnableDevice(device);
            oldMouse?.MakeCurrent();
            oldKeyboard?.MakeCurrent();
        }

        void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(string.Join("\n", checks.Append("FAILED: " + message)));
            checks.Add(message);
        }

        HomeItem HomeRecord(int expedition, string key) => new() { expedition = expedition, key = key };

        async Task Tap(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            await Frames();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames();
        }

        async Task Click()
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = camera.pixelRect.center, buttons = 1 });
            await Frames();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = camera.pixelRect.center });
            await Frames();
        }

        async Task Pointer(Vector2 point, int buttons)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point, buttons = (ushort)buttons });
            await Frames();
        }

        async Task Drag(Vector2 from, Vector2 to)
        {
            await Pointer(from, 1);
            await Pointer(to, 1);
            await Pointer(to, 0);
        }

        async Task Select(HomeItem item)
        {
            var session = Object.FindAnyObjectByType<SettlementSession>();
            var target = state.Home.ToList().IndexOf(item);
            if (target < 0) throw new InvalidOperationException($"Missing {item.key} from trip {item.expedition}.");
            var selection = (int)Field(session, "selection");
            while (selection < target) { await Tap(Key.DownArrow); selection++; }
            while (selection > target) { await Tap(Key.UpArrow); selection--; }
            Check((int)Field(session, "selection") == target, $"Selected {item.key} from trip {item.expedition}.");
        }

        string PowerStep() => typeof(Workbench).GetProperty("PowerStep", Members).GetValue(bench).ToString();

        Transform FindPart(string name) => ((GameObject)Field(bench, "displayed")).GetComponentsInChildren<Transform>(true)
            .First(part => part.name == name);

        async Task ClickPart(string name)
        {
            var diagnosis = Field(bench, "powerDiagnosis");
            var surfaces = Field(diagnosis, "surfaces");
            for (var turn = 0; turn < 16; turn++)
            {
                var part = FindPart(name);
                var center = (Vector2)camera.WorldToScreenPoint(part.GetComponent<Renderer>().bounds.center);
                Physics.SyncTransforms();
                for (var x = -12; x <= 12; x += 3)
                for (var y = -12; y <= 12; y += 3)
                {
                    var pointer = center + new Vector2(x, y);
                    if (!camera.pixelRect.Contains(pointer)) continue;
                    if ((Transform)Invoke(surfaces, "Hit", camera.ScreenPointToRay(pointer), camera.farClipPlane, Vector3.zero) != part) continue;
                    await Pointer(pointer, 1);
                    await Pointer(pointer, 0);
                    return;
                }
                Invoke(bench, "MoveInspection", turn % 4 == 3 ? new Vector2(164, 0) : new Vector2(0, 164), false, 0f);
                await Frames();
            }
            throw new InvalidOperationException($"No visible diagnostic surface: {name}, step {PowerStep()}.");
        }

        async Task RepairRadio(int expedition, string partKey)
        {
            var radio = Find(state, expedition, "radio-b");
            var part = state.Home.Single(item => item.key == partKey && (!salvage || !string.IsNullOrEmpty((string)Field(item, "partSource"))));
            var price = state.Quote(radio).Price;
            await Select(radio);
            await Tap(Key.B);
            await Tap(Key.E);
            var candidates = (List<HomeItem>)Field(home, "partCandidates");
            var currentPart = (int)Field(home, "partSelection");
            var desired = candidates.IndexOf(part);
            while (currentPart < desired) { await Tap(Key.DownArrow); currentPart++; }
            while (currentPart > desired) { await Tap(Key.UpArrow); currentPart--; }
            await Tap(Key.E);
            var loose = (GameObject)Field(bench, "repairDial");
            var guide = (Transform)Field(bench, "repairGuide");
            var dial = (MeshRenderer)Field(bench, "installedDial");
            var guideDial = guide.GetComponentsInChildren<MeshFilter>().Single(piece => piece.sharedMesh == dial.GetComponent<MeshFilter>().sharedMesh);
            Check(Vector3.Distance(guide.position, ((Transform)Field(bench, "dialMount")).position) < .001f &&
                Vector3.Distance(guideDial.transform.position, dial.transform.position) < .001f &&
                Quaternion.Angle(guideDial.transform.rotation, dial.transform.rotation) < .1f &&
                HasText(hud, en ? "E to pick up" : "E над деталью"),
                $"Selected {partKey} shows a visible guide at the exact mounted rotation.");
            var bounds = (Bounds)typeof(Workbench).GetMethod("VisibleBounds", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { loose });
            var from = camera.WorldToScreenPoint(bounds.center);
            var to = camera.WorldToScreenPoint(((Transform)Field(bench, "dialMount")).position);
            var previous = File.ReadAllText(slot);
            if (partKey == "dial-a" && !salvage)
            {
                ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(slot), "fd060-dial-guide.png"));
                await Frames();
                await Pointer(from, 0);
                await Tap(Key.E);
                await Tap(Key.E);
                Check(File.ReadAllText(slot) == previous && state.Home.Contains(part) && guide.gameObject.activeSelf &&
                    HasText(hud, en ? "missed the shaft" : "Ручка не попала на ось"),
                    "E outside the mount reports a miss and returns the knob for another attempt.");
            }
            if (partKey == "dial-b" && !salvage)
            {
                await Pointer(from, 1);
                await Pointer(to, 1);
                Check(File.ReadAllText(slot) == previous && state.Home.Contains(part),
                    "LMB physically drags the second knob without spending it before release.");
                await Pointer(to, 0);
            }
            else
            {
                await Pointer(from, 0);
                await Tap(Key.E);
                await Pointer(to, 0);
                Check(File.ReadAllText(slot) == previous && state.Home.Contains(part), $"Aligning {partKey} does not spend the part before release.");
                var alignedColor = ((Material)Field(bench, "repairGuideMaterial")).GetColor("_BaseColor");
                Check(alignedColor.g > alignedColor.b && Field(home, "mode").ToString() == "Bench",
                    $"The {partKey} guide marks the aligned position while retaining the part.");
                await Tap(Key.E);
            }
            radio = Find(state, expedition, "radio-b");
            Check(IsRepaired(radio) && !state.Home.Contains(part) && state.Quote(radio).Price > price &&
                (bool)typeof(Workbench).GetProperty("CanTuneRadio", Members).GetValue(bench) &&
                Field(bench, "repairGuide") == null,
                $"Physically installed {partKey} on trip {expedition}; the radio tunes, consumes only its part and clears the guide.");
            var tuning = Field(bench, "radioTuning");
            var knob = (Transform)Field(tuning, "knob");
            var rotation = knob.localRotation;
            var setting = (int)Field(tuning, "setting");
            await Tap(Key.RightArrow);
            Check((int)Field(tuning, "setting") == setting + 1 && Quaternion.Angle(rotation, knob.localRotation) > 10f,
                $"The installed {partKey} responds to station tuning input.");
            await Tap(Key.Escape);
        }

        async Task SalvageRoute()
        {
            if ((bool)state.GetType().GetProperty("ResumePending", Members).GetValue(state)) await Tap(Key.Enter);
            var donor = Find(state, 2, "lamp-power-open");
            var extraDonor = Find(state, 2, "lamp-intact");
            var radioDonor = Find(state, 3, "radio-a");
            var receiver = Find(state, 1, "lamp-cracked");
            var radio = Find(state, 4, "radio-b");
            var recorder = Find(state, 5, "batch-recorder");
            if (phase == "route")
            {
                Check(state.Home.Count == 9 && state.Balance == 1000, "Initial isolated stock and cash are correct.");
                Check(!(bool)Invoke(state, "CanExtractPart", receiver) && !(bool)Invoke(state, "CanExtractPart", radio) &&
                    !(bool)Invoke(state, "ExtractPart", recorder), "Broken/missing parts and story evidence cannot be extracted.");
                await Select(donor); await Tap(Key.B); await Tap(Key.E);
                Check(Field(home, "mode").ToString() == "BenchExtract" && HasText(hud, "Извлечение превратит прибор в лом") &&
                    HasText(hud, "Снять целую деталь"), $"E opens physical extraction with readable Russian warning and controls. HUD: {((Text)Field(hud, "prompt")).text} / {((Text)Field(hud, "controls")).text}");
                var previous = File.ReadAllText(slot);
                await Pointer(new Vector2(1, 1), 1); await Pointer(new Vector2(1, 1), 0);
                Check(File.ReadAllText(slot) == previous && state.Home.Count == 9 && HasText(hud, "Укажите целую рейку или ручку"),
                    "Missing the component displays the localized hint and does not change stock.");
                await Tap(Key.Escape);
                Check(File.ReadAllText(slot) == previous, "Cancellation leaves the donor untouched.");
                await Tap(Key.E);
                var point = await ExtractAim(donor, "Mount_Intact_Eye");
                using (File.Open(pending, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
                {
                    await Pointer(point, 1); await Pointer(point, 0);
                    Check(File.ReadAllText(slot) == previous && state.Home.Count == 9 && !Scrapped(Find(state, 2, "lamp-power-open")), "Blocked extraction rolls back both records.");
                }
                await Pointer(point, 0); await Tap(Key.E);
                donor = Find(state, 2, "lamp-power-open");
                Check(Scrapped(donor) && state.Quote(donor).Price == 30 && !FindPart("Mount_Intact_Eye").gameObject.activeSelf &&
                    HasText(hud, "Деталь помещена в инструментальный ящик") && HasText(hud, "Корпус на лом"),
                    "Physical mount extraction leaves the actual donor as visible scrap worth 3.");
                var rail = Extracted("strip-b", "lamp-power-open");
                Check(state.Home.Count == 10 && state.Home.Count(item => item.expedition == 2 && item.key == "strip-b") == 2 &&
                    !rail.Equals(state.Home.Single(item => item.key == "strip-b" && string.IsNullOrEmpty((string)Field(item, "partSource")))), "An extracted mount and a found strip from the same trip have distinct identities.");
                var after = File.ReadAllText(slot);
                Check(!(bool)Invoke(state, "ExtractPart", donor) && File.ReadAllText(slot) == after, "The scrap cannot generate another part.");
                await Tap(Key.Escape);
                await Select(radioDonor); await Tap(Key.B); await Tap(Key.E);
                point = await ExtractAim(radioDonor, "Tuning_Knob_REMOVABLE");
                await Pointer(point, 0); await Tap(Key.E);
                radioDonor = Find(state, 3, "radio-a");
                Check(Scrapped(radioDonor) && state.Quote(radioDonor).Price == 20 && !FindPart("Tuning_Knob_REMOVABLE").gameObject.activeSelf,
                    "E extracts the pointed dial, leaving the actual donor as scrap worth 2.");
                Check(state.Home.Count == 11 && state.Home.Count(item => item.expedition == 3 && item.key == "dial-a") == 2, "Found and extracted dials coexist without collision.");
                await Tap(Key.Escape);
                Check(GameObject.Find("lamp-intact home 2").GetComponentInChildren<Light>(true).enabled, "The additional donor is a working lamp on display.");
                await Select(extraDonor); await Tap(Key.B); await Tap(Key.E);
                point = await ExtractAim(extraDonor, "Mount_Intact_Eye");
                await Pointer(point, 1); await Pointer(point, 0);
                extraDonor = Find(state, 2, "lamp-intact");
                Check(Scrapped(extraDonor) && !(bool)Field(extraDonor, "placed") && Convert.ToInt32(Field(extraDonor, "use")) == 0 &&
                    GameObject.Find("lamp-intact home 2") == null && state.Home.Count(item => item.expedition == 2 && item.key == "strip-b") == 3,
                    "Stripping an installed lamp removes its display and power and creates a third uniquely identified strip.");
                await Tap(Key.Escape); await Tap(Key.Y);
                Check(Field(home, "mode").ToString() == "Toolbox" && ((List<HomeItem>)Field(home, "partCandidates")).Count == 6 &&
                    HasText(hud, "Инструментальный ящик") && HasText(hud, " из SV-04"),
                    "The toolbox lists the individual spare parts.");
                await Tap(Key.Escape);
                Check(state.Balance == 1000, "Extraction does not change the balance.");
                return;
            }
            Check(Scrapped(donor) && Scrapped(radioDonor) && Scrapped(extraDonor) && state.Home.Count == 12 && state.Balance == 1000,
                "Cold continuation restores three stripped donors and every extracted component.");
            var extractedRail = Extracted("strip-b", "lamp-power-open");
            var extractedDial = Extracted("dial-a", "radio-a");
            await Select(receiver); await Tap(Key.B); await Tap(Key.D);
            var initial = File.ReadAllText(slot);
            Check(!InstallLampMount(state, receiver, extractedDial) && !(bool)Invoke(state, "InstallRadioDial", radio, extractedRail) &&
                File.ReadAllText(slot) == initial, "Incompatible parts are rejected without spending either.");
            var target = await FindMount(bench, camera);
            await Pointer(target, 0); await Tap(Key.E); await Tap(Key.E);
            var candidates = (List<HomeItem>)Field(home, "partCandidates");
            while ((int)Field(home, "partSelection") < candidates.IndexOf(extractedRail)) await Tap(Key.DownArrow);
            await Tap(Key.E);
            var railGuide = (Transform)Field(bench, "repairGuide");
            var extractedRailCollider = (BoxCollider)Field(bench, "repairRail");
            target = camera.WorldToScreenPoint(railGuide.position);
            var railStart = camera.WorldToScreenPoint(extractedRailCollider.transform.position);
            var railRest = extractedRailCollider.transform.position;
            Check(railGuide != null && railGuide.GetComponentsInChildren<MeshFilter>().Length > 0 &&
                HasText(hud, "E над деталью"), "Cold continuation presents the exact SV-04 installation guide for the extracted strip.");
            await Pointer(railStart, 0); await Tap(Key.E); await Pointer(target, 0);
            Check((bool)Field(home, "partFits") && Vector3.Distance(railRest, extractedRailCollider.transform.position) > .05f &&
                File.ReadAllText(slot) == initial && state.Home.Contains(extractedRail),
                "E physically carries the extracted strip to the guide without spending it before release.");
            await Tap(Key.E);
            receiver = Find(state, 1, "lamp-cracked");
            Check(IsRepaired(receiver) && state.Quote(receiver).Price == 420 && !state.Home.Contains(extractedRail) &&
                state.Home.Any(item => item.key == "strip-b") && Field(bench, "repairGuide") == null && !extractedRailCollider.gameObject.activeSelf,
                "E installs only the extracted rail and clears the guide while retaining the found strip.");
            await Tap(Key.Escape);
            await RepairRadio(4, "dial-a");
            Check(!state.Home.Contains(extractedDial) && state.Home.Count(item => item.key == "dial-a") == 1, "Radio consumes the extracted dial only.");
            await Select(receiver); await Tap(Key.I); await AimPlacement(home, new Vector3(-2.1f, 0, -1.6f)); await Click();
            await Tap(Key.Tab);
            var lampView = GameObject.Find("lamp-cracked home 1");
            await AimUse(home, lampView.GetComponentInChildren<BoxCollider>(true).bounds.center); await Tap(Key.E);
            Check(lampView.GetComponentInChildren<Light>(true).enabled, "The restored lamp actually illuminates the home.");
            await Tap(Key.Tab); await Tap(Key.T); await Tap(Key.Enter);
            home = await WaitSettlement("Trader"); state = (GameState)Field(home, "state");
            Check(state.Trade.RepairPrice(donor) == 0 && Invoke(state.Trade, "SaleBlock", recorder) != null, "Scrap cannot be repaired; story sale protection persists.");
            var surplus = Extracted("strip-b", "lamp-intact");
            var cash = state.Balance;
            var proceeds = state.Quote(surplus).Price + state.Quote(donor).Price + state.Quote(radioDonor).Price + state.Quote(extraDonor).Price;
            foreach (var item in new[] { surplus, donor, radioDonor, extraDonor })
            {
                await Select(item); await Tap(Key.Enter); await Tap(Key.Enter);
                Check(!state.Home.Contains(item), $"Sold exact {item.key}.");
            }
            Check(state.Balance == cash + proceeds && state.Home.Contains(receiver) && state.Home.Contains(radio) &&
                state.Home.Any(item => item.key == "strip-b" && string.IsNullOrEmpty((string)Field(item, "partSource"))),
                "Final cash matches four offers, including a distinct extracted part; both restored devices and the found strip remain.");
        }

        async Task SalvageSearch()
        {
            if ((bool)state.GetType().GetProperty("ResumePending", Members).GetValue(state)) await Tap(Key.Enter);
            Check(state.Home.Count == 1 && state.Expedition == 5 && state.Balance == 1000, "Search fixture has only an intact radio donor.");
            await Tap(Key.G); await Tap(Key.Enter);
            var yard = await Wait.Until(() => Object.FindObjectsByType<SearchSession>().FirstOrDefault(candidate =>
                Field(candidate, "scenes") is object coordinator && (bool)coordinator.GetType().GetProperty("HasControl", Members).GetValue(coordinator)),
                candidate => candidate != null, timeoutMs: 30000, because: "starter yard has control");
            Check(yard.gameObject.scene.name == "StarterYard" && state.Expedition == 6 && state.TryGetPose("radio-b", out _), "Normal departure generates a new broken radio.");
            var hero = (SearchPlayer)Field(yard, "player");
            camera = hero.ViewCamera;
            if (Cursor.lockState != CursorLockMode.Locked) await Click();
            hero.Place((Transform)Field(yard, "outside"));
            await Frames(); await Tap(Key.E);
            var target = ((SearchItem[])Field(yard, "items")).Single(item => item.Id == "radio-b").GetComponent<BoxCollider>();
            var origin = camera.transform.position;
            var aim = (from x in new[] { 0f, -.34f, .34f }
                       from y in new[] { .31f, 0f, -.31f }
                       from z in new[] { 0f, -.34f, .34f }
                       let point = target.transform.TransformPoint(target.center + Vector3.Scale(target.size, new Vector3(x, y, z)))
                       where Physics.Raycast(origin, point - origin, out var hit, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider == target
                       select (Vector3?)point).FirstOrDefault();
            Check(aim.HasValue, $"Radio is reachable: player={hero.transform.position:F3}, camera={origin:F3}, target={target.bounds}.");
            await AimAt(hero, aim.Value);
            Check(Physics.Raycast(camera.transform.position, camera.transform.forward, out var ray, 3f) && ray.collider == target,
                $"First raycast hits the newly generated receiver (hit={ray.collider?.name}).");
            await Pointer(camera.pixelRect.center, 1);
            Check(state.HeldItemId == "radio-b", "Picked up the generated radio using actual input.");
            await Tap(Key.Q); await Tap(Key.Tab); await Pointer(camera.pixelRect.center, 0);
            var grid = (RectTransform)Object.FindAnyObjectByType<SearchHud>().Bag.transform.Find("BagPanel/BagGrid");
            Canvas.ForceUpdateCanvases();
            var cell = RectTransformUtility.WorldToScreenPoint(null, grid.TransformPoint(new Vector3(BagView.CellSize * .5f, -BagView.CellSize * .5f)));
            await Pointer(cell, 1); await Pointer(cell, 0);
            Check(state.Bag.TryGetPlacement("radio-b", out _), "Packed the radio into the actual bag grid.");
            await Tap(Key.Tab); hero.Place((Transform)Field(yard, "exit")); await Frames();
            await Tap(Key.E); await Tap(Key.Enter);
            home = await WaitSettlement("Home"); state = (GameState)Field(home, "state");
            camera = (Camera)Field(home, "viewCamera"); bench = (Workbench)Field(home, "workbench");
            var receiver = Find(state, 6, "radio-b");
            Check(state.Home.Count == 2 && state.Home.Contains(receiver) && !IsRepaired(receiver), "Returned home with the specific broken search find.");
            var donor = Find(state, 1, "radio-a");
            await Select(donor); await Tap(Key.B); await Tap(Key.E);
            var pointOnDial = await ExtractAim(donor, "Tuning_Knob_REMOVABLE");
            await Pointer(pointOnDial, 1); await Pointer(pointOnDial, 0); await Tap(Key.Escape);
            Check(Scrapped(Find(state, 1, "radio-a")), "Donor becomes scrap after physical dial extraction.");
            await RepairRadio(6, "dial-a");
            Check(IsRepaired(Find(state, 6, "radio-b")) && state.Home.Count == 2, "The find is repaired with exactly one extracted component.");
            await Tap(Key.T); await Tap(Key.Enter);
            home = await WaitSettlement("Trader"); state = (GameState)Field(home, "state");
            receiver = Find(state, 6, "radio-b");
            long cash = state.Balance; var price = state.Quote(receiver).Price;
            await Select(receiver); await Tap(Key.Enter); await Tap(Key.Enter);
            Check(state.Balance == cash + price && !state.Home.Contains(receiver) && state.Home.Count == 1 && Scrapped(state.Home[0]),
                $"Sold the repaired search find for {price} and retained the donor scrap.");
        }

        async Task VerifyLavaLamp()
        {
            if (phase == "route")
            {
                var yard = await Wait.Until(() => Object.FindObjectsByType<SearchSession>().FirstOrDefault(candidate =>
                    candidate.gameObject.scene.name == "ContainerSearch" && Field(candidate, "scenes") is object coordinator &&
                    (bool)coordinator.GetType().GetProperty("HasControl", Members).GetValue(coordinator)),
                    candidate => candidate != null, timeoutMs: 30000, because: "the saved first yard has control");
                state = (GameState)Field(yard, "state");
                Check(state.Error == null && state.TryGetPose(LavaLamp, out _),
                    $"The isolated current yard loads the recorded lamp: {state.Error}.");
                if ((bool)state.GetType().GetProperty("ResumePending", Members).GetValue(state)) await Tap(Key.Enter);
                var hero = (SearchPlayer)Field(yard, "player");
                camera = hero.ViewCamera;
                if (Cursor.lockState != CursorLockMode.Locked) await Click();
                var item = ((SearchItem[])Field(yard, "items")).Single(candidate => candidate.Id == LavaLamp);
                var shape = item.GetComponent<BoxCollider>();
                var settled = Time.fixedTime + 1f;
                await Wait.Until(() => Time.fixedTime >= settled);
                await AimAtCollider(hero, shape, 3f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                await Frames();
                var action = Field(yard, "pendingHandAction");
                var pressed = keyboard.eKey.isPressed;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Frames();
                Check(state.HeldItemId == LavaLamp, $"Short E picks up the broken lamp (pressed={pressed}, action={action}, mode={Field(yard, "mode")}, cursor={Cursor.lockState}, error={state.Error}).");
                await Tap(Key.Q);
                Check((bool)Field(yard, "inspecting"), "Q opens close inspection in the yard.");
                await CheckLavaEffect(item.gameObject, false, "yard inspection");
                await Tap(Key.Q);
                await Tap(Key.Tab);
                Check(state.Bag.Check(item.Placement(0, 0, 0)) == BagFit.Outside &&
                    state.Bag.Check(item.Placement(0, 0, 1)) == BagFit.Fits, "The shaped lamp fits the waist bag after turning it sideways.");
                await Tap(Key.R);
                var grid = (RectTransform)Object.FindAnyObjectByType<SearchHud>().Bag.transform.Find("BagPanel/BagGrid");
                Canvas.ForceUpdateCanvases();
                var cell = RectTransformUtility.WorldToScreenPoint(null, grid.TransformPoint(new Vector3(BagView.CellSize * .5f, -BagView.CellSize * .5f)));
                await Pointer(cell, 1);
                await Pointer(cell, 0);
                Check(state.Bag.TryGetPlacement(LavaLamp, out var packed) && packed.QuarterTurns == 1 &&
                    packed.Width == 9 && packed.Height == 3, $"The actual bag grid stores the rotated lamp (error={state.Error}).");
                await Tap(Key.Tab);
                hero.Place((Transform)Field(yard, "exit"));
                await Frames();
                await Tap(Key.E);
                await Tap(Key.Enter);
            }

            home = await WaitSettlement("Home");
            state = (GameState)Field(home, "state");
            if ((bool)state.GetType().GetProperty("ResumePending", Members).GetValue(state)) await Tap(Key.Enter);
            camera = (Camera)Field(home, "viewCamera");
            bench = (Workbench)Field(home, "workbench");
            var lamp = state.Home.Single();
            Check(lamp.key == LavaLamp && lamp.expedition == 12 && (string)Field(lamp, "brandId") == "lampochkin" &&
                IsRepaired(lamp) == (phase == "resume"), "Home opens with the exact lamp and expected repair state.");
            await UseHomeFixture("Bench", new Vector3(.3f, 0f, 2.7f), "Workstation");
            await Tap(Key.DownArrow);
            await Tap(Key.Enter);
            await CheckLavaEffect((GameObject)Field(bench, "displayed"), phase == "resume", "home bench");
            await Tap(Key.Q);
            Check(Field(home, "mode").ToString() == "BenchInspect", "Bench offers close inspection of the same model.");
            await Tap(Key.Q);
            await Tap(Key.Escape);
            if (phase == "route")
            {
                await UseHomeFixture("Storage Cabinet", new Vector3(-2.95f, 0f, 2.25f), "HomeStock");
                await Tap(Key.I);
                var room = Object.FindAnyObjectByType<HomePlacement>();
                var hero = (SearchPlayer)Field(home, "player");
                var pose = new GameObject("FD-220 placement viewpoint");
                pose.transform.position = new Vector3(0f, .035f, -1f);
                hero.Place(pose.transform);
                Object.Destroy(pose);
                await Frames();
                await AimAt(hero, new Vector3(0f, 0f, -2.4f));
                Check((bool)Field(room, "canPlace"), "The broken lamp fits on the empty floor support.");
                await Tap(Key.R);
                await Click();
                lamp = state.Home.Single();
                Check((bool)Field(lamp, "placed") && (int)Field(lamp, "homeQuarterTurns") == 1,
                    "Placing the lamp uses the ordinary model, rotation and save path.");
                await Tap(Key.Escape);
            }
            var placed = GameObject.Find(LavaLamp + " home 12");
            Check((bool)Field(lamp, "placed") && placed != null &&
                Mathf.Abs(placed.GetComponentInChildren<BoxCollider>().bounds.min.y - placed.transform.position.y) < .005f,
                "Placed instance sits on its support and restores at the same height.");
            var placedModel = (GameObject)Field(placed.GetComponent<HomeAppliance>(), "model");
            Check((Snapshot(slot).Value<int>("homeRoom") & 2) != 0, "The household power line remains off.");
            await CheckLavaEffect(placedModel, phase == "resume", "placed lamp with household power off");
            await UseHomeFixture("Door", new Vector3(2.4f, 0f, 3f), "Routes");
            var destinations = (System.Collections.IList)Field(home, "routes");
            for (int i = 1; i < destinations.Count; i++) await Tap(Key.DownArrow);
            await Tap(Key.Enter);
            Check(Field(home, "mode").ToString() == "Departure", "Home door offers the trip to the trader.");
            await Tap(Key.Enter);
            home = await WaitSettlement("Trader");
            var counter = Field(home, "counter");
            long cash = state.Balance;
            await Tap(Key.Enter);
            await CheckLavaEffect((GameObject)Field(counter, "displayed"), phase == "resume", "trader counter");
            if (phase == "route")
            {
                int fee = state.Trade.RepairPrice(lamp);
                int oldPrice = state.Quote(lamp).Price;
                Check(fee > 0, "The specialist offers to install the missing cap.");
                await Tap(Key.M);
                await Tap(Key.Enter);
                lamp = state.Home.Single();
                Check(IsRepaired(lamp) && state.Balance == cash - fee && state.Quote(lamp).Price > oldPrice,
                    $"Specialist charges {fee}, fits the cap and raises the quote.");
                await CheckLavaEffect((GameObject)Field(counter, "displayed"), true, "counter immediately after repair");
                await Tap(Key.Escape);
                await Tap(Key.E);
                home = await WaitSettlement("Home");
                var repairedPlacement = GameObject.Find(LavaLamp + " home 12");
                Check(repairedPlacement != null, "The repaired lamp stays in its original placement.");
                await CheckLavaEffect((GameObject)Field(repairedPlacement.GetComponent<HomeAppliance>(), "model"),
                    true, "same home placement immediately after repair");
            }
            else
            {
                var displayed = (GameObject)Field(counter, "displayed");
                var price = state.Quote(lamp).Price;
                await Tap(Key.Enter);
                Check(state.Home.Count == 0 && state.Balance == cash + price && !displayed.activeInHierarchy &&
                    !Snapshot(slot)["home"].Any(), "Sale pays the quoted price once, hides the model and clears the saved stock.");
                await Tap(Key.E);
                await WaitSettlement("Home");
                Check(GameObject.Find(LavaLamp + " home 12") == null, "Selling the placed lamp frees its support at home.");
            }

            async Task UseHomeFixture(string name, Vector3 position, string expected)
            {
                var hero = (SearchPlayer)Field(home, "player");
                var marker = new GameObject("FD-220 fixture viewpoint");
                marker.transform.position = position;
                hero.Place(marker.transform);
                Object.Destroy(marker);
                await Frames();
                if (Cursor.lockState != CursorLockMode.Locked) await Click();
                await AimAtCollider(hero, GameObject.Find(name).GetComponent<Collider>(), 2.5f);
                await Tap(Key.E);
                Check(Field(home, "mode").ToString() == expected, $"E at {name} opens {expected}.");
            }
        }

        async Task AimAtCollider(SearchPlayer hero, Collider collider, float reach)
        {
            var eye = hero.ViewCamera.transform;
            var bounds = collider.bounds;
            var aim = (from x in new[] { 0f, -.34f, .34f }
                       from y in new[] { 0f, -.34f, .34f }
                       from z in new[] { 0f, -.34f, .34f }
                       let point = bounds.center + Vector3.Scale(bounds.size, new Vector3(x, y, z))
                       where Physics.Raycast(eye.position, point - eye.position, out var ray, reach,
                           Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && ray.collider == collider
                       select (Vector3?)point).FirstOrDefault();
            Check(aim.HasValue, $"Reachable {collider.name}: player={hero.transform.position:F3}, camera={eye.position:F3}, target={bounds}.");
            await AimAt(hero, aim.Value);
            Check(Physics.Raycast(eye.position, eye.forward, out var hit, reach, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) && hit.collider == collider, $"First ray hits {hit.collider?.name} for {collider.name}.");
        }

        async Task CheckLavaEffect(GameObject model, bool running, string location)
        {
            Check(model != null && model.activeInHierarchy, $"Lava lamp model is displayed at {location}.");
            var parts = model.GetComponentsInChildren<Transform>(true);
            var cap = parts.Single(part => part.name == "LavaCap");
            var stop = parts.Single(part => part.name == "LavaStopper");
            var blob = parts.Single(part => part.name == "LavaWaxLower");
            var light = cap.GetComponentInChildren<Light>(true);
            var wax = cap.GetComponent<LavaLampEffect>();
            var start = blob.localPosition;
            var until = Time.frameCount + 15;
            await Wait.Until(() => Time.frameCount >= until);
            Check(cap.gameObject.activeInHierarchy == running && stop.gameObject.activeInHierarchy != running &&
                light.isActiveAndEnabled == running && wax.isActiveAndEnabled == running &&
                (Vector3.Distance(start, blob.localPosition) > .00001f) == running,
                $"Cap, light and wax agree with repair state at {location}.");
        }

        bool Scrapped(HomeItem item) => (bool)typeof(HomeItem).GetProperty("IsScrapped", Members).GetValue(item);
        HomeItem Extracted(string key, string source) => state.Home.Single(item => item.key == key && (string)Field(item, "partSource") == source);

        async Task<Vector2> ExtractAim(HomeItem item, string name)
        {
            for (var turn = 0; turn < 16; turn++)
            {
                var part = FindPart(name);
                foreach (var renderer in part.GetComponentsInChildren<Renderer>(true))
                {
                    var center = (Vector2)camera.WorldToScreenPoint(renderer.bounds.center);
                    for (int x = -12; x <= 12; x += 2)
                    for (int y = -12; y <= 12; y += 2)
                    {
                        var point = center + new Vector2(x, y);
                        if ((bool)Invoke(bench, "PointsAtExtractablePart", camera, point, item)) return point;
                    }
                }
                Invoke(bench, "RotateLamp", 42f);
                await Frames();
            }
            throw new InvalidOperationException($"No visible extractable mesh '{name}'.");
        }

        async Task WashDirtyLamp()
        {
            for (var attempt = 0; attempt < 64; attempt++)
            {
                var wash = Field(bench, "lampWash");
                if (wash == null) return;
                var surfaces = Field(wash, "surfaces");
                var clicked = false;
                foreach (var patch in (Array)Field(wash, "patches"))
                {
                    var cells = (ulong)Field(patch, "cells");
                    var centers = (Vector3[])Field(patch, "centers");
                    var surface = (Transform)patch.GetType().GetProperty("Surface", Members).GetValue(patch);
                    for (var i = 0; i < centers.Length; i++)
                    {
                        if ((cells & (1UL << i)) == 0) continue;
                        var world = surface.TransformPoint(centers[i]);
                        var point = camera.WorldToScreenPoint(world);
                        if (point.z <= 0 || !camera.pixelRect.Contains(point)) continue;
                        if ((Transform)Invoke(surfaces, "Hit", camera.ScreenPointToRay(point), camera.farClipPlane, Vector3.zero) != surface) continue;
                        await Pointer(point, 1);
                        await Pointer(point, 0);
                        clicked = true;
                        break;
                    }
                    if (clicked) break;
                }
                if (!clicked)
                {
                    Invoke(bench, "RotateLamp", 82f);
                    await Frames();
                }
            }
            throw new InvalidOperationException("Manual washing did not finish in 64 physical strokes/turns.");
        }

        async Task<Vector2> FindMount(Workbench targetBench, Camera targetCamera)
        {
            var lamp = (GameObject)Field(targetBench, "crackedLamp");
            var hit = typeof(Workbench).GetMethod("PointsAtDamagedMount", Members);
            for (var turn = 0; turn < 8; turn++)
            {
                foreach (var renderer in lamp.GetComponentsInChildren<Renderer>().Where(part =>
                    part.name is "Mount_Upper_Fragment" or "Mount_Lower_Fragment" or "Shade_Pivot.001"))
                {
                    var center = (Vector2)targetCamera.WorldToScreenPoint(renderer.bounds.center);
                    for (var x = -12; x <= 12; x += 3)
                    for (var y = -12; y <= 12; y += 3)
                    {
                        var point = center + new Vector2(x, y);
                        if ((bool)hit.Invoke(targetBench, new object[] { targetCamera, point })) return point;
                    }
                }
                await Pointer(targetCamera.pixelRect.center, 2);
            }
            throw new InvalidOperationException("Could not find the cracked mounting eye.");
        }

        async Task AimPlacement(SettlementSession session, Vector3 target)
        {
            var player = (SearchPlayer)Field(session, "player");
            var marker = new GameObject("GP-140 placement aim");
            marker.transform.SetPositionAndRotation(new Vector3(0, 0, -1), Quaternion.identity);
            player.Place(marker.transform);
            Object.Destroy(marker);
            await Frames();
            await AimAt(player, target);
            var layout = Object.FindAnyObjectByType<HomePlacement>();
            Check(Field(layout, "preview") is HomeAppliance preview && preview != null, "The placement preview was created.");
            var aim = layout.GetType().GetMethod("Aim", Members);
            aim.Invoke(layout, new object[] { player.ViewCamera, false });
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

        async Task AimUse(SettlementSession session, Vector3 target)
        {
            var player = (SearchPlayer)Field(session, "player");
            var marker = new GameObject("GP-140 appliance aim");
            marker.transform.position = new Vector3(target.x, player.transform.position.y, target.z - 1f);
            player.Place(marker.transform);
            Object.Destroy(marker);
            await Frames();
            await AimAt(player, target);
        }

        async Task<SettlementSession> WaitSettlement(string scene) => await Wait.Until(() =>
            Object.FindObjectsByType<SettlementSession>().FirstOrDefault(candidate => candidate.gameObject.scene.name == scene &&
                Field(candidate, "scenes") is object coordinator &&
                (bool)coordinator.GetType().GetProperty("HasControl", Members).GetValue(coordinator)),
            candidate => candidate != null, timeoutMs: 30000, because: $"{scene} session has control; {RuntimeState()}");

        string RuntimeState()
        {
            var bootstrap = typeof(GameState).Assembly.GetType("TrashHunter.RunBootstrap");
            var scenes = bootstrap?.GetProperty("Scenes", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null);
            var runtimeState = scenes == null ? null : Field(scenes, "state") as GameState;
            var sessions = string.Join(",", Object.FindObjectsByType<SettlementSession>(FindObjectsInactive.Include)
                .Select(candidate => candidate.gameObject.scene.name));
            return $"active={SceneManager.GetActiveScene().name}, location={runtimeState?.Location}, " +
                $"error={runtimeState?.Error}, recovery={runtimeState?.RecoveryNotice}, sessions={sessions}";
        }

    }

    private static JObject StockJson(int expedition, string key, string brand = "") =>
        new() { ["expedition"] = expedition, ["key"] = key, ["brandId"] = brand };
    private static HomeItem Find(GameState state, int expedition, string key) =>
        state.Home.Single(item => item.expedition == expedition && item.key == key);
    private static bool IsRepaired(HomeItem item) => (bool)typeof(HomeItem)
        .GetProperty("IsRepaired", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
        .GetValue(item);
    private static bool InstallLampMount(GameState state, HomeItem lamp, HomeItem rail) =>
        (bool)Invoke(state, "InstallLampMount", lamp, rail);
    private static string Model(Workbench bench) => ((GameObject)Field(bench, "displayed")).name;
    private static object Field(object instance, string name) => instance.GetType().GetField(name, Members).GetValue(instance);
    private static FieldInfo FieldInfo(object instance, string name) => instance.GetType().GetField(name, Members);
    private static object Invoke(object instance, string name, params object[] arguments) =>
        instance.GetType().GetMethod(name, Members).Invoke(instance, arguments);
    private static JObject Snapshot(string slot) => JObject.Parse((string)JObject.Parse(File.ReadAllText(slot))["payload"]);
    private static bool HasText(SearchHud hud, string value) =>
        hud.GetComponentsInChildren<Text>().Any(text => text.enabled && text.text.Contains(value, StringComparison.OrdinalIgnoreCase));

    private static async Task Frames()
    {
        var target = Time.frameCount + 3;
        await Wait.Until(() => Time.frameCount >= target, because: "advancing isolated input frames");
    }
}

public static class CheckFD040Workbench
{
    public static object PrepareRoute() => VerifyWorkbench.PrepareRoute();
    public static Task<object> RunRoute() => VerifyWorkbench.RunInspection();
    public static void Restore() => VerifyWorkbench.Restore();
}

public static class CheckFD220Lava
{
    public static object PrepareRoute() => VerifyWorkbench.PrepareLavaLamp();
    public static Task<object> RunRoute() => VerifyWorkbench.RunLavaLamp("route");
    public static Task<object> RunResume() => VerifyWorkbench.RunLavaLamp("resume");
    public static void Restore() => VerifyWorkbench.Restore();
}

public static class CheckFD060Workbench
{
    public static object PrepareRoute() => VerifyWorkbench.PrepareRoute();
    public static Task<object> RunRoute() => VerifyWorkbench.RunRoute();
    public static Task<object> RunResume() => VerifyWorkbench.RunResume();
    public static void Restore() => VerifyWorkbench.Restore();
}

public static class CheckFD060WorkbenchEnglish
{
    public static object PrepareRoute() => VerifyWorkbench.PrepareEnglish();
    public static Task<object> RunRoute() => VerifyWorkbench.RunRoute();
    public static void Restore() => VerifyWorkbench.Restore();
}

public static class CheckFD060Salvage
{
    public static object PrepareRoute() => VerifyWorkbench.PrepareSalvage();
    public static Task<object> RunRoute() => VerifyWorkbench.RunSalvageRoute();
    public static Task<object> RunResume() => VerifyWorkbench.RunSalvageResume();
    public static void Restore() => VerifyWorkbench.Restore();
}

public static class CheckGP140Workbench
{
    public static object PrepareRoute() => VerifyWorkbench.PrepareRoute();
    public static Task<object> RunRoute() => VerifyWorkbench.RunRoute();
    public static Task<object> RunResume() => VerifyWorkbench.RunResume();
    public static void Restore() => VerifyWorkbench.Restore();
}

public static class CheckGP150Salvage
{
    public static object PrepareRoute() => VerifyWorkbench.PrepareSalvage();
    public static Task<object> RunRoute() => VerifyWorkbench.RunSalvageRoute();
    public static Task<object> RunResume() => VerifyWorkbench.RunSalvageResume();
    public static void Restore() => VerifyWorkbench.Restore();
}

public static class CheckGP150Search
{
    public static object PrepareRoute() => VerifyWorkbench.PrepareSalvageSearch();
    public static Task<object> RunRoute() => VerifyWorkbench.RunSalvageSearch();
    public static void Restore() => VerifyWorkbench.Restore();
}
