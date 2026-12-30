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
using UnityEngine.UI;

public static class CheckSO130
{
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.SO130.Environment";
    private const string Order = "check-rp07";
    private const string Turntable = "turntable-rp07";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static object PrepareRoute() => Prepare("ru");

    internal static object Prepare(string locale)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || Environment.GetCommandLineArgs()
            .Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"))
            throw new InvalidOperationException("An isolated Edit Mode slot is required.");

        SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
        {
            Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
            AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
        }));
        var folder = Path.GetFullPath(Path.Combine("Logs/SO130", Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(folder);
        var snapshot = Payload(File.ReadAllText("AgentScripts/Fixtures/gp070-departure.json"));
        snapshot["runId"] = Guid.NewGuid().ToString("N");
        snapshot["revision"] = 1;
        snapshot["utcTicks"] = DateTime.UtcNow.Ticks;
        snapshot["location"] = (int)RunLocation.Pawnshop;
        snapshot["cash"] = 1000;
        snapshot["needsSleep"] = true;
        snapshot["pawnshopTripPaid"] = true;
        snapshot["quests"] = new JArray(new JObject
        {
            ["id"] = "trader-turntable", ["step"] = "", ["acceptedExpedition"] = 1
        });
        snapshot["contacts"] = new JArray("repairer");
        var dirtyLamp = Stock("lamp-intact", "filipych");
        dirtyLamp["dirt"] = 1;
        snapshot["home"] = new JArray(Player(1), Player(2, locale == "ru"), Player(3, broken: true),
            dirtyLamp, Stock("radio-a", "radioolly"));
        var catalog = JObject.Parse(File.ReadAllText("Assets/TrashHunter/Resources/QuestCatalog.json"));
        // Keep this single-order fixture independent of the live pawnshop catalog.
        var quests = (JArray)catalog["quests"];
        foreach (var order in quests.Where(q => (int)q["steps"][0]["action"] == 5).ToArray())
            order.Remove();
        quests.Add(new JObject
        {
            ["id"] = Order, ["reward"] = 300,
            ["steps"] = new JArray(new JObject
            {
                ["id"] = "hand-in", ["action"] = 5, ["items"] = new JArray(Turntable)
            })
        });
        SessionState.SetString("TrashHunter.QuestCatalog." + folder, catalog.ToString(Formatting.None));
        var payload = snapshot.ToString(Formatting.None);
        using var hash = SHA256.Create();
        File.WriteAllText(Path.Combine(folder, "slot.json"), new JObject
        {
            ["payload"] = payload,
            ["checksum"] = Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(payload)))
        }.ToString(Formatting.None));
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, locale);
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        return new { folder };
    }

    public static void Restore()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before restoring settings.");
        var saved = SessionState.GetString(RestoreKey, "");
        if (saved.Length == 0) return;
        SessionState.EraseString("TrashHunter.QuestCatalog." + Environment.GetEnvironmentVariable(SaveDir));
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
        if (!Application.isPlaying) throw new InvalidOperationException("Play Mode is required.");
        var folder = Environment.GetEnvironmentVariable(SaveDir);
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
            var room = await Ready("Pawnshop");
            var state = (GameState)Field(room, "state");
            await Frames();
            Check(Time.frameCount > frame && Mode(room) == "Continue", "Isolated slot loaded and frames advance.");
            await Press(Key.Enter);
            long price = english ? 300 : 320;
            bool Active() => state.Quests.TryGetProgress(Order, out var step) && step == "hand-in";
            bool Submit(HomeItem item, long amount) => (bool)Call(state, "SubmitOrder", Order, item, amount);
            JObject Saved() => Payload(File.ReadAllText(slot));
            FileStream BlockWrite() => new(Path.Combine(folder, "slot.pending"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            SaleTableView table;
            if (resume && !english)
            {
                Check(!Active() && state.Quests.TryGetProgress(Order, out var step) && string.IsNullOrEmpty(step) &&
                    state.Balance == 1630 && Saved().Value<long>("debtRevenue") == 630 && state.Home.Count == 3,
                    "Cold load restores completed order, balance, stock and revenue.");
                await Journal("order.paid", price);
                table = await ApproachCounter(room);
                Check(Field(table, "orderButton") == null && !state.Quests.Accept(Order) &&
                    !Submit(state.Home[0], price), "Paid order is gone and cannot be accepted or paid again.");
                return Result();
            }

            if (!resume)
            {
                Check(state.Quests.IsAvailable(Order) && !Active() && !Submit(state.Home[0], 300),
                    "An available order cannot be submitted without acceptance.");
                var snapshot = Field(state, "current");
                var stock = state.Home;
                snapshot.GetType().GetField("home").SetValue(snapshot, Array.Empty<HomeItem>());
                table = await ApproachCounter(room);
                var offer = OrderButton(table);
                Check(Rows(table).Count == 0 && offer.interactable && Caption(offer).Contains(Label(room, "order.accept")) &&
                    Caption(offer).Contains("300 ₽") && Caption(offer).Contains("5%") && Fits(offer.GetComponentInChildren<Text>()),
                    "Empty stock still shows the offer, price and tea bonus at first opening.");
                await Press(Key.Escape);
                snapshot.GetType().GetField("home").SetValue(snapshot, stock);
                await Settle();
                var broker = ((Transform)Field(room, "pawnshopCounter")).GetComponentInChildren<BrokerReaction>();
                Check(!Active() && Mode(room) == "PawnshopWalk" && broker.GetComponent<Animator>().GetFloat("Attention") == 0 &&
                    Mathf.Abs(((Camera)Field(room, "viewCamera")).transform.position.z + .35f) < .02f,
                    "Closing the counter restores walking and watch inspection without accepting the order.");
                table = await ApproachCounter(room);
                var wrist = broker.GetComponentsInChildren<Transform>().Single(x => x.name == "hand_r");
                var lowered = wrist.position;
                offer = OrderButton(table);
                var before = File.ReadAllText(slot);
                using (BlockWrite()) await Click(offer);
                Check(!Active() && File.ReadAllText(slot) == before && Failed(table, room),
                    "Failed acceptance leaves the offer available.");
                await Click(offer);
                Check(Active() && !state.Quests.Accept(Order) && !Failed(table, room) &&
                    Caption(offer).Contains(Label(room, "order.ready")) && Fits(offer.GetComponentInChildren<Text>()),
                    "Manual acceptance persists once, ready item is recognized.");
                Check(!Rows(table)[2].interactable && !Rows(table)[3].interactable &&
                    !Submit(stock[2], 300) && !Submit(stock[3], 300) && !Submit(stock[4], 300) &&
                    !Submit(stock[1], price + 1), "Broken, dirty, wrong model and forged price refused.");
                await Click(Rows(table)[4]);
                Check(!offer.interactable && Caption(offer).Contains(Label(room, "order.wrong")),
                    "Wrong model can only be sold normally.");
                await Click(Rows(table)[0]);
                var display = Field(room, "counter");
                var models = (List<GameObject>)Field(display, "tableModels");
                await Settle();
                var head = broker.GetComponentsInChildren<Transform>().Single(x => x.name == "Head");
                var camera = (Camera)Field(room, "viewCamera");
                Check(models.Count == 2 && models.All(m => m.activeInHierarchy) &&
                    broker.GetComponent<Animator>().GetFloat("Attention") == 2 && wrist.position.y > lowered.y + .09f &&
                    Vector3.Angle(head.forward, camera.transform.position - head.position) > 15,
                    "The broker raises the lens and looks down at the two items on the tray.");
                Check(!offer.interactable && Caption(offer).Contains(Label(room, "order.single")),
                    "A mixed lot cannot be handed in.");
                await Click(Rows(table)[4]);
                Check(Caption(offer).Contains(string.Format(Label(room, "order.submit"), 300)) &&
                    ((Text)Field(table, "total")).text.Contains("310 ₽"),
                    "Order and ordinary sale are distinct.");
                await Click(Button(table, "confirm"));
                Check(Active() && state.Balance == 1310 && state.Home.Count == 4 &&
                    !state.Home.Contains(stock[0]) && !Submit(stock[0], 300) && Saved().Value<long>("debtRevenue") == 310,
                    "Normal sale removes only the chosen matching item, order stays active.");
                Call(room, "Travel", RunLocation.Home);
                room = await Ready("Home");
                Check(!Submit(state.Home[0], price) && (bool)Call(state, "Sleep") && Active() &&
                    !Saved().Value<bool>("needsSleep"), "Sleep preserves the order. No remote submission.");
                var atHome = Field(state, "current");
                var inventory = state.Home;
                var homeField = atHome.GetType().GetField("home");
                try
                {
                    homeField.SetValue(atHome, Array.Empty<HomeItem>());
                    await Journal("order.find");
                    homeField.SetValue(atHome, new[] { inventory[1] });
                    await Journal("order.prepare");
                }
                finally { homeField.SetValue(atHome, inventory); }
                await Journal("order.ready");
                Call(room, "Travel", RunLocation.Pawnshop);
                room = await Ready("Pawnshop");
                if (english)
                {
                    table = await ApproachCounter(room);
                    await Click(Rows(table)[0]);
                    await Click(OrderButton(table));
                    await Settle();
                    return Result();
                }
            }

            Check(Active() && state.Home.Count == 4 && state.Balance == 1310,
                resume ? "Cold load restores accepted order." : "Order is active on the next visit.");
            table = await ApproachCounter(room);
            var order = OrderButton(table);
            var chosen = state.Home[0];
            var original = File.ReadAllText(slot);
            await Click(Rows(table)[0]);
            await Click(order);
            Check(Caption(order).Contains(price + " ₽") && Fits(order.GetComponentInChildren<Text>()) &&
                !Button(table, "confirm").interactable && ((Text)Field(table, "total")).text.Contains(price + " ₽"),
                "Separate confirmation shows the exact order price and disables ordinary sale.");
            await Press(Key.Escape);
            Check(Button(table, "confirm").interactable && File.ReadAllText(slot) == original &&
                Active() && state.Home.Contains(chosen), "Cancel returns to the ordinary quote without a write.");
            await Click(order);
            await Click(Rows(table)[0]);
            Check(!order.interactable && !Button(table, "confirm").interactable && Active() &&
                File.ReadAllText(slot) == original, "Changing the selection cancels confirmation.");
            await Click(Rows(table)[0]);
            await Click(order);
            using (BlockWrite()) await Click(order);
            Check(Active() && Failed(table, room) && File.ReadAllText(slot) == original &&
                state.Home.Contains(chosen) && state.Balance == 1310, "Failed payment preserves the deal for retry.");
            await Click(order);
            var paid = Saved();
            Check(Mode(room) == "PawnshopWalk" && !Active() && state.Home.Count == 3 &&
                !state.Home.Contains(chosen) && state.Balance == 1310 + price &&
                paid.Value<long>("cash") == state.Balance && paid.Value<long>("debtRevenue") == 310 + price &&
                paid.Value<long>("revision") == Payload(original).Value<long>("revision") + 1 &&
                paid["quests"].Single(q => q.Value<string>("id") == Order).Value<long>("orderPayment") == price,
                $"One revision removes the selected item, closes the order and credits {price} to cash and revenue.");
            Check(!Submit(chosen, price) && !state.Quests.Accept(Order) && JToken.DeepEquals(paid, Saved()),
                "Replayed hand-in cannot pay again.");
            await Journal("order.paid", price);
            return Result();

            async Task Journal(string key, long payment = 0)
            {
                Call(room, "ShowJournal");
                await Frames();
                Canvas.ForceUpdateCanvases();
                var journal = Property(Field(room, "hud"), "Journal");
                var body = (Text)Field(journal, "requestBody");
                Check(body.isActiveAndEnabled && body.text.Contains(Label(room, "quest.result")) &&
                    body.text.Contains("300 ₽") && body.text.Contains("07") && body.text.Contains(english ? "partially" : "частично") &&
                    body.text.Contains(string.Format(Label(room, key), payment)) && Fits(body),
                    $"Journal keeps the referral, terms and {key} ({body.rectTransform.rect.size}, preferred {body.preferredHeight}).");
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

        async Task Settle()
        {
            var until = Time.time + 1f;
            await Wait.Until(() => Time.time >= until, pollMs: 0);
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
            var marker = new GameObject("SO-130 counter pose");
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
            var broker = counter.GetComponentInChildren<BrokerReaction>();
            var animator = broker.GetComponent<Animator>();
            var head = broker.GetComponentsInChildren<Transform>().Single(x => x.name == "Head");
            var before = camera.transform.position;
            mouse.MakeCurrent();
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
            await Frames();
            InputSystem.QueueStateEvent(mouse, new MouseState());
            await Settle();
            var view = counter.GetComponentsInChildren<Transform>().Single(x => x.name == "Counter View");
            Check(Vector3.Distance(camera.transform.position, view.position) < .001f &&
                Vector3.Distance(before, view.position) > .3f && Quaternion.Angle(camera.transform.rotation, view.rotation) < .01f &&
                animator.GetFloat("Attention") == 1 && Vector3.Angle(head.forward, view.position - head.position) < 8,
                "Clicking the window frames the shelf and lowers the lens to face the visitor.");
            var table = (SaleTableView)Property(Field(shop, "hud"), "SaleTable");
            Canvas.ForceUpdateCanvases();
            var requirements = (Text)Field(table, "emptyTable");
            Check(Mode(shop) == "SaleTable" && table.gameObject.activeInHierarchy &&
                requirements.text.Contains("SV-04") && requirements.rectTransform.rect.width > 0 &&
                requirements.rectTransform.rect.height >= requirements.preferredHeight - 1f,
                "Clicking the pawnshop window opens the sale table and its requirements fit the panel.");
            return table;
        }
    }

    private static async Task<SettlementSession> Ready(string scene)
    {
        SettlementSession room = null;
        await Wait.Until(() =>
        {
            room = UnityEngine.Object.FindAnyObjectByType<SettlementSession>();
            return room != null && room.gameObject.scene.name == scene &&
                Field(room, "scenes") is { } coordinator && (bool)Property(coordinator, "HasControl");
        }, timeoutMs: 6000, pollMs: 0, because: scene + " has control");
        return room;
    }

    private static Task Frames()
    {
        var next = Time.frameCount + 3;
        return Wait.Until(() => Time.frameCount >= next, pollMs: 0);
    }

    private static JObject Player(int expedition, bool tea = false, bool broken = false)
    {
        var item = Stock(Turntable, "technoshik");
        item["expedition"] = expedition;
        item["work"] = broken ? 0 : 6;
        item["teaBonus"] = tea;
        return item;
    }

    private static bool Fits(Text text) => text.rectTransform.rect.width > 0 &&
        text.rectTransform.rect.height >= text.preferredHeight - 1f;
    private static bool Failed(SaleTableView table, SettlementSession room) =>
        ((Text)Field(table, "feedback")).text == Label(room, "trade.saveFailed");
    private static Button OrderButton(SaleTableView table) => Button(table, "orderButton");
    private static string Caption(Button button) => button.GetComponentInChildren<Text>().text;
    private static JObject Stock(string key, string brand = null) =>
        new() { ["key"] = key, ["brandId"] = brand, ["expedition"] = 4 };

    private static JObject Payload(string envelope) => JObject.Parse((string)JObject.Parse(envelope)["payload"]);
    private static string Mode(SettlementSession room) => Field(room, "mode").ToString();
    private static string Label(SettlementSession room, string key) => (string)Call(Field(room, "strings"), "Get", key, null);
    private static List<Button> Rows(SaleTableView table) => (List<Button>)Field(table, "rows");
    private static Button Button(SaleTableView table, string key) => (Button)Field(table, key);
    private static object Field(object target, string name) => target.GetType().GetField(name, Members).GetValue(target);
    private static object Property(object target, string name) => target.GetType().GetProperty(name, Members).GetValue(target);
    private static object Call(object target, string name, params object[] args) =>
        target.GetType().GetMethod(name, Members).Invoke(target, args);
}

public static class CheckSO130English
{
    public static object PrepareRoute() => CheckSO130.Prepare("en");
    public static Task<object> RunRoute() => CheckSO130.RunRoute();
    public static Task<object> RunResume() => CheckSO130.RunResume();
    public static void Restore() => CheckSO130.Restore();
}
