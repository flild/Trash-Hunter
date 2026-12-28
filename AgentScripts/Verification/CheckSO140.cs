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
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class CheckSO140
{
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private static Type Runtime(string name) => typeof(GameState).Assembly.GetType("TrashHunter." + name, true);
    private static object Field(object value, string name) => value.GetType().GetField(name, Members).GetValue(value);
    private static object Call(object value, string name, params object[] args) =>
        (value as Type ?? value.GetType()).GetMethod(name, Members).Invoke(value is Type ? null : value, args);
    private static JObject Read(string path) => JObject.Parse((string)JObject.Parse(File.ReadAllText(path))["payload"]);

    private static JObject Fixture(int seed)
    {
        var data = Read("AgentScripts/Fixtures/gp070-departure.json");
        data["runId"] = new Guid(unchecked(seed * 19349663), 0, 0, new byte[8]).ToString("N");
        data["cash"] = 1000;
        data["food"] = 100;
        data["water"] = 100;
        data["supplies"] = new JArray();
        data["quests"] = new JArray(new JObject
        {
            ["id"] = "trader-turntable", ["step"] = "", ["acceptedExpedition"] = 1
        });
        data["contacts"] = new JArray("repairer");
        return data;
    }

    // Reproduce the sample selection if the ordinary pile generator changes.
    public static object FindSamples()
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
            var samples = new Dictionary<string, string>();
            var skipped = new List<string>();
            for (var n = 1; n <= 2048 && samples.Count < 3; n++)
            {
                var snapshot = JsonUtility.FromJson(Fixture(n).ToString(Formatting.None), Runtime("RunSnapshot"));
                typeof(GameState).GetField("current", Members).SetValue(state, snapshot);
                for (int day = 6; day <= 7; day++)
                {
                    snapshot.GetType().GetField("expedition").SetValue(snapshot, day - 1);
                    var next = Call(state, "PrepareDeparture", day - 1, pile, spawn, yard);
                    if (next == null)
                    {
                        skipped.Add($"{n}/{day}: {state.Error}");
                        break;
                    }
                    if (!(bool)Call(state, "Validate", next))
                        throw new InvalidOperationException($"Invalid departure {n}/{day}: {JsonUtility.ToJson(next)}");
                    if (Convert.ToInt32(Field(next, "pileEvent")) != 0) break;
                    var items = ((Array)Field(next, "world")).Cast<object>().ToDictionary(i => (string)Field(i, "key"));
                    bool Loose(string key) => items.TryGetValue(key, out var item) && string.IsNullOrEmpty((string)Field(item, "package"));
                    string Info(string key) => $"{n}, day {day}, seed {Field(next, "pileSeed")}, {key}, {Field(items[key], "brandId")}";
                    if (day == 6 && Loose("radio-b") && (Loose("dial-a") || Loose("dial-b")))
                        samples.TryAdd("repair", Info("radio-b") + (Loose("dial-a") ? " dial-a" : " dial-b"));
                    if (day == 6 && Loose("radio-c") && !(bool)Field(items["radio-c"], "rareSeries"))
                        samples.TryAdd("ordinary", Info("radio-c"));
                    if (day == 7 && Loose("radio-a") && (bool)Field(items["radio-a"], "rareSeries"))
                        samples.TryAdd("rare", Info("radio-a"));
                    if (items.Keys.Any(id => id is "radio-a" or "radio-b" or "radio-c")) break;
                }
            }
            return new { samples, skipped };
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.SO140.Environment";
    private const string Order = "pawnshop-sv17";

    public static object PrepareRoute() => Prepare(903);

    internal static object Prepare(int sample)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || Environment.GetCommandLineArgs()
            .Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"))
            throw new InvalidOperationException("An isolated Edit Mode slot is required.");

        SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
        {
            Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
            AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
        }));
        var folder = Path.GetFullPath(Path.Combine("Logs/SO140", Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(folder);
        var snapshot = Fixture(sample);
        snapshot["revision"] = 1;
        snapshot["utcTicks"] = DateTime.UtcNow.Ticks;
        snapshot["teaBonusPending"] = sample == 15;
        snapshot["home"] = new JArray(new JObject
        {
            ["key"] = "radio-a", ["brandId"] = "nasvyasi", ["expedition"] = 4, ["work"] = 8
        });
        var payload = snapshot.ToString(Formatting.None);
        using var hash = SHA256.Create();
        File.WriteAllText(Path.Combine(folder, "slot.json"), new JObject
        {
            ["payload"] = payload,
            ["checksum"] = Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(payload)))
        }.ToString(Formatting.None));
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, sample == 13 ? "en" : "ru");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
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

    public static Task<object> RunRoute() => Run(false);
    public static Task<object> RunResume() => Run(true);

    internal static async Task<object> Run(bool resume, bool repair = false)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        if (!Application.isPlaying || folder == null || !folder.StartsWith(Path.GetFullPath("Logs/SO140/"), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Expected the isolated SO-140 slot.");
        var slot = Path.Combine(folder, "slot.json");
        var english = Environment.GetEnvironmentVariable(Locale) == "en";
        var checks = new List<string>();
        var frame = Time.frameCount;
        var settings = InputSystem.settings;
        var background = settings.backgroundBehavior;
        var editorInput = settings.editorInputBehaviorInPlayMode;
        var hardware = InputSystem.devices.Where(device => device.enabled && (device is Keyboard or Mouse)).ToArray();
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        foreach (var device in hardware) InputSystem.DisableDevice(device);
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        keyboard.MakeCurrent();
        mouse.MakeCurrent();
        try
        {
            var room = await Ready<SettlementSession>(resume ? "Pawnshop" : "Home");
            var state = (GameState)Field(room, "state");
            await Frames();
            Check(Time.frameCount > frame && Mode(room) == "Continue", "Isolated slot loaded and frames advance.");
            await Press(Key.Enter);
            var rare = !repair && !english;
            var id = repair ? "radio-b" : english ? "radio-c" : "radio-a";
            long price = repair ? 473 : 450;
            var expense = repair ? 300 : rare ? 33 : 0;
            bool Active() => state.Quests.TryGetProgress(Order, out var step) && step == "hand-in";
            bool Submit(HomeItem item, long amount) => (bool)Call(state, "SubmitOrder", Order, item, amount);
            JObject Saved() => Read(slot);
            FileStream BlockWrite() => new(Path.Combine(folder, "slot.pending"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            HomeItem Radio() => state.Home.Single(i => i.key == id && i.expedition >= 6);
            bool Paid() => state.Quests.TryGetProgress(Order, out var step) && string.IsNullOrEmpty(step) &&
                state.Balance == 1000 - expense + price && Saved().Value<long>("debtRevenue") == price &&
                Saved()["quests"].Single(q => (string)q["id"] == Order).Value<long>("orderPayment") == price &&
                state.Home.Count == 1 && (bool)Property(state.Home[0], "IsScrapped");
            if (resume)
            {
                Check(Paid(), "Cold load restores completed order, balance, revenue and remaining scrap.");
                await Journal("order.paid");
                var closed = await ApproachCounter(room);
                Check(Caption(OrderButton(closed)).Contains("SV-04") && state.Quests.IsAvailable("pawnshop-sv04") &&
                    !state.Quests.Accept(Order) && !Submit(state.Home[0], price),
                    "The lamp is offered after loading the radio payment. The radio cannot be paid twice.");
                return Result();
            }

            await Travel(RunLocation.Pawnshop);
            var table = await ApproachCounter(room);
            var offer = OrderButton(table);
            var terms = string.Format(Label(room, "order.terms.SV-17"), "SV-17", 450, 5);
            Check(terms.Contains(english ? "knob" : "ручкой") && Caption(offer).Contains(terms) &&
                Caption(offer).Contains(Label(room, "order.accept")) && Fits(offer.GetComponentInChildren<Text>()) &&
                !state.Quests.IsAvailable("pawnshop-sv04") && !state.Quests.Accept("pawnshop-sv04") &&
                !state.Quests.IsAvailable("check-rp07"), "First offer shows radio terms and price in the production catalog.");
            await Click(offer);
            Check(Active() && !Rows(table).Single().interactable && !Submit(state.Home.Single(), 450) &&
                Caption(offer).Contains(Label(room, "order.find")), "Accepted once. Scrap cannot be sold or submitted.");
            await Press(Key.Escape);
            await Travel(RunLocation.Home);
            await Journal("order.find");
            if (rare)
            {
                await Search();
                Check((bool)Call(state, "Sleep") && Active(), "An empty search and sleep leave the order open.");
                await Journal("order.find");
            }
            await Search(repair ? new[] { id, "dial-b" } : new[] { id });
            Check((bool)Field(Radio(), "rareSeries") == rare && (bool)Field(Radio(), "teaBonus") == repair,
                "The found radio keeps its series and the expedition tea flag.");
            if (repair)
            {
                await Journal("order.prepare");
                await Travel(RunLocation.Pawnshop);
                table = await ApproachCounter(room);
                var before = File.ReadAllText(slot);
                Check(!Rows(table)[state.Home.ToList().IndexOf(Radio())].interactable && !Submit(Radio(), price) &&
                    !Submit(Radio(), 450) && Active() && File.ReadAllText(slot) == before,
                    "Missing knob blocks the actual row and both hand-in amounts without a write.");
                await Press(Key.Escape);
                await Travel(RunLocation.Home);
                Check((bool)Call(state, "BuyWorkbench", Field(Field(state, "current"), "player")) && state.Balance == 700,
                    "Purchased the workbench for 300.");
                var dial = state.Home.Single(i => i.key == "dial-b");
                var broken = Radio();
                var original = File.ReadAllText(slot);
                using (BlockWrite())
                    Check(!(bool)Call(state, "InstallRadioDial", broken, dial) && state.Home.Contains(dial) &&
                        !(bool)Property(Radio(), "IsRepaired") && File.ReadAllText(slot) == original,
                        "Failed installation keeps the loose knob and unrepaired radio.");
                Check((bool)Call(state, "InstallRadioDial", broken, dial) && (bool)Property(Radio(), "IsRepaired") &&
                    !state.Home.Contains(dial) && state.Balance == 700 && state.Quote(Radio()).Price == 273,
                    "Fitting the found dial consumes it once without a fee. Tea survives repair.");
            }
            await Journal("order.ready");
            await Travel(RunLocation.Pawnshop);
            table = await ApproachCounter(room);
            if (rare)
            {
                Check(OrderButton(table).GetComponentInChildren<Text>().text.Contains(Label(room, "order.ready")),
                    "An unchecked series is accepted without requiring appraisal.");
                await Press(Key.Escape);
                await Travel(RunLocation.Home);
                await Travel(RunLocation.Appraiser);
                Check((bool)Call(state, "CheckSeries", Radio()) && state.Balance == 967 &&
                    (bool)Property(Radio(), "ConfirmedRare"), "The appraiser confirms the found rare series for 33.");
                await Travel(RunLocation.Home);
                await Travel(RunLocation.Pawnshop);
                table = await ApproachCounter(room);
            }

            var chosen = Radio();
            var order = OrderButton(table);
            await Click(Rows(table)[state.Home.ToList().IndexOf(chosen)]);
            int sale = rare ? 606 : 325;
            Check(((Text)Field(table, "total")).text.Contains(sale + " ₽") &&
                Caption(order).Contains(string.Format(Label(room, "order.submit"), price)) &&
                Fits(order.GetComponentInChildren<Text>()) && !Submit(chosen, sale),
                $"Separate ordinary quote {sale} and order {price}. Ordinary price refused for hand-in.");
            var unpaid = File.ReadAllText(slot);
            await Click(order);
            Check(Caption(order).Contains(price + " ₽") && !Button(table, "confirm").interactable &&
                Fits(order.GetComponentInChildren<Text>()), "Order confirmation shows the exact price.");
            using (BlockWrite()) await Click(order);
            Check(Active() && !state.Quests.Accept("pawnshop-sv04") && Failed(table, room) && File.ReadAllText(slot) == unpaid &&
                state.Home.Contains(chosen) && state.Balance == 1000 - expense, "Failed payment leaves the radio and money intact.");
            await Click(order);
            var paid = Saved();
            Check(Paid() && state.Quests.IsAvailable("pawnshop-sv04") && !Submit(chosen, price) && JToken.DeepEquals(paid, Saved()),
                $"Paid once: {price} less {expense} expenses = {price - expense} net. Full payment counts for debt.");
            var food = rare ? 30 : 70;
            var water = rare ? 20 : 65;
            Check(paid.Value<int>("food") == food && paid.Value<int>("water") == water,
                $"From 100/100, food/water after trips: {food}/{water}.");
            await Journal("order.paid");
            return Result();

            async Task Travel(RunLocation destination)
            {
                Call(room, "Travel", destination);
                room = await Ready<SettlementSession>(destination.ToString());
            }

            async Task Search(params string[] keys)
            {
                Call(Field(room, "scenes"), "Depart", false);
                var yard = await Ready<SearchSession>("ContainerSearch");
                var data = Saved();
                Check(data.Value<int>("pileGeneratorVersion") == 52 && data.Value<int>("pileEvent") == 0 &&
                    (keys.Length > 0 || !data["world"].Any(i => (string)i["key"] is "radio-a" or "radio-b" or "radio-c")),
                    $"Ordinary outing {state.Expedition}, seed {data["pileSeed"]}, sought items: {string.Join(", ", keys)}.");
                var column = 0;
                foreach (var key in keys)
                {
                    var view = ((SearchItem[])Field(yard, "items")).Single(i => i.Id == key);
                    var placement = view.Placement(column, 0, 0);
                    Check(view.gameObject.activeInHierarchy && view.GetComponent<BoxCollider>().enabled &&
                        (bool)Call(state, "Take", key) && (bool)Call(state, "Pack", placement) &&
                        state.Bag.TryGetPlacement(key, out _), $"Took and packed {key} ({placement.Width}x{placement.Height}).");
                    column += placement.Width;
                    Call(yard, "ApplySnapshot");
                }
                Check((bool)Call(Field(yard, "scenes"), "SaveAndTravel",
                    (Func<bool>)(() => (bool)Call(state, "ReturnHome", state.Expedition))), "Return trip saved.");
                room = await Ready<SettlementSession>("Home");
                Check(Active() && keys.All(key => state.Home.Any(item => item.key == key && item.expedition == state.Expedition)),
                    "Order stays active and cargo reaches home.");
            }

            async Task Journal(string key)
            {
                Call(room, "ShowJournal");
                await Frames();
                Canvas.ForceUpdateCanvases();
                var body = (Text)Field(Property(Field(room, "hud"), "Journal"), "requestBody");
                Check(body.isActiveAndEnabled && body.text.Contains("SV-17") && body.text.Contains("450 ₽") &&
                    body.text.Contains(english ? "knob" : "ручкой") && body.text.Contains(string.Format(Label(room, key), price)) &&
                    Fits(body), $"Journal shows the terms and {key} within bounds.");
                await Press(Key.J);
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

        object Result() => new { phase = resume ? "resume" : "route", passed = checks.Count, checks, frames = Time.frameCount - frame, folder };

        void Check(bool success, string description)
        {
            if (!success) throw new InvalidOperationException(string.Join("\n", checks.Append("FAILED: " + description)));
            checks.Add(description);
        }

        async Task Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            await Frames();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames();
        }

        async Task Click(Button button)
        {
            if (!button.isActiveAndEnabled || !button.interactable)
                throw new InvalidOperationException("Unavailable: " + Caption(button));
            EventSystem.current.SetSelectedGameObject(button.gameObject);
            await Press(Key.Enter);
        }

        async Task<SaleTableView> ApproachCounter(SettlementSession shop)
        {
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
                await Frames();
                InputSystem.QueueStateEvent(mouse, new MouseState());
                await Frames();
            }
            var player = (SearchPlayer)Field(shop, "player");
            var counter = (Transform)Field(shop, "pawnshopCounter");
            var camera = (Camera)Field(shop, "viewCamera");
            var marker = new GameObject("SO-140 counter pose");
            var position = new Vector3(0, .025f, -.35f);
            var eyes = position + camera.transform.position - player.transform.position;
            marker.transform.SetPositionAndRotation(position,
                Quaternion.LookRotation(counter.TransformPoint(new Vector3(0, 1.64f, .13f)) - eyes));
            player.Place(marker.transform);
            UnityEngine.Object.Destroy(marker);
            await Frames();
            var hits = Physics.Raycast(camera.transform.position, camera.transform.forward, out var hit, 2.5f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider.transform.IsChildOf(counter);
            if (!hits)
                throw new InvalidOperationException($"Counter aim: player {player.transform.position:F3}, camera {camera.transform.position:F3}, " +
                    $"forward {camera.transform.forward:F3}, input E {keyboard.eKey.isPressed}, target {counter.GetComponentInChildren<Collider>().bounds}, hit {hit.collider?.name} at {hit.distance:F3}.");
            await Press(Key.E);
            var table = (SaleTableView)Property(Field(shop, "hud"), "SaleTable");
            Canvas.ForceUpdateCanvases();
            var requirements = (Text)Field(table, "emptyTable");
            Check(Mode(shop) == "SaleTable" && table.gameObject.activeInHierarchy &&
                requirements.text.Contains("SV-04") && requirements.rectTransform.rect.width > 0 &&
                requirements.rectTransform.rect.height >= requirements.preferredHeight - 1f,
                "E at the pawnshop counter opens the sale table and its requirements fit the panel.");
            return table;
        }
    }

    private static async Task<T> Ready<T>(string scene) where T : Component
    {
        T room = null;
        await Wait.Until(() =>
        {
            room = UnityEngine.Object.FindAnyObjectByType<T>();
            return room != null && room.gameObject.scene.name == scene &&
                Field(room, "scenes") is { } coordinator && (bool)Property(coordinator, "HasControl");
        }, timeoutMs: 12000, pollMs: 0, because: scene + " has control");
        return room;
    }

    private static Task Frames()
    {
        var next = Time.frameCount + 3;
        return Wait.Until(() => Time.frameCount >= next, pollMs: 0);
    }

    private static bool Fits(Text text) => text.rectTransform.rect.width > 0 &&
        text.rectTransform.rect.height >= text.preferredHeight - 1f;
    private static bool Failed(SaleTableView table, SettlementSession room) =>
        ((Text)Field(table, "feedback")).text == Label(room, "trade.saveFailed");
    private static Button OrderButton(SaleTableView table) => Button(table, "orderButton");
    private static string Caption(Button button) => button.GetComponentInChildren<Text>().text;
    private static string Mode(SettlementSession room) => Field(room, "mode").ToString();
    private static string Label(SettlementSession room, string key) => (string)Call(Field(room, "strings"), "Get", key, null);
    private static List<Button> Rows(SaleTableView table) => (List<Button>)Field(table, "rows");
    private static Button Button(SaleTableView table, string key) => (Button)Field(table, key);
    private static object Property(object target, string name) => target.GetType().GetProperty(name, Members).GetValue(target);
}

public static class CheckSO140Repair
{
    public static object PrepareRoute() => CheckSO140.Prepare(15);
    public static Task<object> RunRoute() => CheckSO140.Run(false, true);
    public static Task<object> RunResume() => CheckSO140.Run(true, true);
    public static void Restore() => CheckSO140.Restore();
}

public static class CheckSO140English
{
    public static object PrepareRoute() => CheckSO140.Prepare(13);
    public static Task<object> RunRoute() => CheckSO140.RunRoute();
    public static Task<object> RunResume() => CheckSO140.RunResume();
    public static void Restore() => CheckSO140.Restore();
}
