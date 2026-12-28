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

public static class CheckSO150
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
        data["cash"] = 2000;
        data["food"] = 100;
        data["water"] = 100;
        data["supplies"] = new JArray();
        data["quests"] = new JArray(new JObject
        {
            ["id"] = "trader-turntable", ["step"] = "", ["acceptedExpedition"] = 1
        }, new JObject
        {
            ["id"] = "pawnshop-sv17", ["step"] = "", ["acceptedExpedition"] = 3, ["orderPayment"] = 450
        });
        data["debtRevenue"] = 450;
        data["repairShopUnlocked"] = true;
        data["contacts"] = new JArray("repairer");
        return data;
    }

    // Ordinary v52 service yard piles on day six. The hinge and straight rail share one pile.
    internal const int Hinge = 204, Power = 5, Intact = 16;
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.SO150.Environment";
    private const string RareOrder = "pawnshop-sv17-rare";
    private const string Order = "pawnshop-sv04";

    public static object PrepareRoute() => Prepare(Hinge);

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
        var folder = Path.GetFullPath(Path.Combine("Logs/SO150", Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(folder);
        var snapshot = Fixture(sample);
        snapshot["revision"] = 1;
        snapshot["utcTicks"] = DateTime.UtcNow.Ticks;
        snapshot["teaBonusPending"] = sample == Hinge;
        snapshot["home"] = new JArray(new JObject
        {
            ["key"] = "lamp-intact", ["brandId"] = "filipych", ["expedition"] = 4, ["work"] = 8
        }, new JObject
        {
            ["key"] = "lamp-intact", ["brandId"] = "filipych", ["expedition"] = 5, ["work"] = 1
        });
        var payload = snapshot.ToString(Formatting.None);
        using var hash = SHA256.Create();
        File.WriteAllText(Path.Combine(folder, "slot.json"), new JObject
        {
            ["payload"] = payload,
            ["checksum"] = Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(payload)))
        }.ToString(Formatting.None));
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, sample == Intact ? "en" : "ru");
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

    internal static async Task<object> Run(bool resume, bool power = false)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        if (!Application.isPlaying || folder == null || !folder.StartsWith(Path.GetFullPath("Logs/SO150/"), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Expected the isolated SO-150 slot.");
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
            var hinge = !power && !english;
            var id = power ? "lamp-power-open" : hinge ? "lamp-cracked" : "lamp-intact";
            long price = hinge ? 683 : 650;
            int sale = power ? 450 : 525;
            var expense = 1000 + (hinge ? 300 : power ? 200 : 0);
            bool Active() => state.Quests.TryGetProgress(Order, out var step) && step == "hand-in";
            bool Submit(HomeItem item, long amount) => (bool)Call(state, "SubmitOrder", Order, item, amount);
            JObject Saved() => Read(slot);
            FileStream BlockWrite() => new(Path.Combine(folder, "slot.pending"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            HomeItem Lamp() => state.Home.Single(i => i.key == id && i.expedition >= 6);
            bool Paid() => state.Quests.TryGetProgress(Order, out var step) && string.IsNullOrEmpty(step) &&
                state.Balance == 2000 - expense + price && Saved().Value<long>("debtRevenue") == 450 + price &&
                Saved()["quests"].Single(q => (string)q["id"] == Order).Value<long>("orderPayment") == price &&
                Saved()["quests"].Single(q => (string)q["id"] == "pawnshop-sv17").Value<long>("orderPayment") == 450 &&
                state.Home.Count == 2 && (bool)Property(state.Home[0], "IsScrapped") && (bool)Property(state.Home[1], "IsDirty");
            if (resume)
            {
                Check(Paid(), "Cold load restores completed order, balance, revenue and remaining scrap.");
                await Journal("order.paid");
                var closed = await ApproachCounter(room);
                Check(Caption(OrderButton(closed)).Contains("900 ₽") && state.Quests.IsAvailable(RareOrder) &&
                    !state.Quests.Accept(Order) && !Submit(state.Home[0], price),
                    "The rare radio is offered after loading both payments. The lamp stays closed.");
                return Result();
            }

            await Travel(RunLocation.Pawnshop);
            var table = await ApproachCounter(room);
            var offer = OrderButton(table);
            var terms = string.Format(Label(room, "order.terms.SV-04"), "SV-04", 650, 5);
            Check(terms.Contains(english ? "lamp" : "лампа") && Caption(offer).Contains(terms) &&
                Caption(offer).Contains(Label(room, "order.accept")) && Fits(offer.GetComponentInChildren<Text>()) &&
                !state.Quests.IsAvailable(RareOrder) && !state.Quests.Accept(RareOrder) &&
                state.Quests.IsAvailable(Order) && !state.Quests.TryGetProgress(Order, out _),
                "SV-04 requires manual acceptance after the SV-17 payment.");
            await Click(offer);
            Check(Active() && !state.Quests.Accept(Order) && Rows(table).All(row => !row.interactable) &&
                state.Home.All(item => !Submit(item, 650)), "Dirty and scrapped lamps cannot be submitted.");
            await Press(Key.Escape);
            await Travel(RunLocation.Home);
            await Travel(RunLocation.Trader);
            Check((bool)Call(state, "BuyCart") && state.Balance == 1000, "Purchased the cart for 1000.");
            await Travel(RunLocation.Home);
            Check((bool)Call(state, "SelectCarrier", Enum.Parse(Runtime("Carrier"), "Cart")), "Selected cart.");
            await Search(hinge ? new[] { id, "strip-b" } : new[] { id });
            Check((bool)Field(Lamp(), "teaBonus") == hinge, "The found lamp keeps its expedition tea flag.");
            if (hinge || power)
            {
                await Journal("order.prepare");
                await Travel(RunLocation.Pawnshop);
                table = await ApproachCounter(room);
                Check(!Rows(table)[state.Home.ToList().IndexOf(Lamp())].interactable && !Submit(Lamp(), price) &&
                    Active(), "The unrepaired lamp cannot be submitted.");
                await Press(Key.Escape);
                await Travel(RunLocation.Home);
            }
            if ((bool)Property(Lamp(), "IsDirty"))
                Check((bool)Call(state, "TreatHomeItem", Lamp(), Enum.Parse(Runtime("HomeWork"), "Dirty")),
                    "Washed the found lamp.");
            if (hinge)
            {
                Check((bool)Call(state, "BuyWorkbench", Field(Field(state, "current"), "player")) && state.Balance == 700 &&
                    (bool)Call(state, "TreatHomeItem", Lamp(), Enum.Parse(Runtime("HomeWork"), "Diagnosed")),
                    "Purchased the workbench for 300 and diagnosed the hinge.");
                var rail = state.Home.Single(i => i.key == "strip-b");
                var original = File.ReadAllText(slot);
                using (BlockWrite())
                    Check(!(bool)Call(state, "InstallLampMount", Lamp(), rail) && state.Home.Contains(rail) &&
                        !(bool)Property(Lamp(), "IsRepaired") && File.ReadAllText(slot) == original,
                        "Failed installation keeps the rail and unrepaired lamp.");
                Check((bool)Call(state, "InstallLampMount", Lamp(), rail) && (bool)Property(Lamp(), "IsRepaired") &&
                    !state.Home.Contains(rail) && state.Balance == 700, "Installation consumes one rail without a fee.");
            }
            if (power)
            {
                await Travel(RunLocation.RepairShop);
                Check(state.Trade.RepairPrice(Lamp()) == 200 && state.Trade.Repair(Lamp()) &&
                    (bool)Property(Lamp(), "IsRepaired") && !state.Trade.Repair(Lamp()) && state.Balance == 800,
                    "The electrician restores power and charges 200 once.");
                await Travel(RunLocation.Home);
            }
            await Journal("order.ready");
            await Travel(RunLocation.Pawnshop);
            table = await ApproachCounter(room);
            var chosen = Lamp();
            var order = OrderButton(table);
            await Click(Rows(table)[state.Home.ToList().IndexOf(chosen)]);
            Check(((Text)Field(table, "total")).text.Contains(sale + " ₽") &&
                Caption(order).Contains(string.Format(Label(room, "order.submit"), price)) &&
                Fits(order.GetComponentInChildren<Text>()) && !Submit(chosen, sale),
                $"Separate ordinary quote {sale} and order {price}. Ordinary price refused for hand-in.");
            var unpaid = File.ReadAllText(slot);
            await Click(order);
            Check(Caption(order).Contains(price + " ₽") && !Button(table, "confirm").interactable &&
                Fits(order.GetComponentInChildren<Text>()), "Order confirmation shows the exact price.");
            using (BlockWrite()) await Click(order);
            Check(Active() && !state.Quests.Accept(RareOrder) && Failed(table, room) && File.ReadAllText(slot) == unpaid &&
                state.Home.Contains(chosen) && state.Balance == 2000 - expense, "Failed payment leaves the lamp and money intact.");
            await Click(order);
            var paid = Saved();
            Check(Paid() && state.Quests.IsAvailable(RareOrder) && !Submit(chosen, price) && JToken.DeepEquals(paid, Saved()),
                $"Paid once: {price} less {expense} expenses = {price - expense} net. Full payment counts for debt.");
            var food = power ? 50 : 60;
            Check(paid.Value<int>("food") == food && paid.Value<int>("water") == food - 5,
                $"From 100/100, food/water after trips: {paid["food"]}/{paid["water"]}, expected {food}/{food - 5}.");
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
                    state.Bag.Width == BagInventory.CartColumns && state.Bag.Height == BagInventory.CartRows &&
                    keys.All(key => data["world"].Any(i => (string)i["key"] == key && string.IsNullOrEmpty((string)i["package"]))),
                    $"Ordinary outing {state.Expedition}, cart, seed {data["pileSeed"]}, sought items: {string.Join(", ", keys)}.");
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
                    body.text.Contains("SV-04") && body.text.Contains("650 ₽") && body.text.Contains(english ? "lamp" : "лампа") && body.text.Contains(string.Format(Label(room, key), price)) &&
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
            var marker = new GameObject("SO-150 counter pose");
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

public static class CheckSO150Power
{
    public static object PrepareRoute() => CheckSO150.Prepare(CheckSO150.Power);
    public static Task<object> RunRoute() => CheckSO150.Run(false, true);
    public static Task<object> RunResume() => CheckSO150.Run(true, true);
    public static void Restore() => CheckSO150.Restore();
}

public static class CheckSO150English
{
    public static object PrepareRoute() => CheckSO150.Prepare(CheckSO150.Intact);
    public static Task<object> RunRoute() => CheckSO150.Run(false, false);
    public static Task<object> RunResume() => CheckSO150.Run(true, false);
    public static void Restore() => CheckSO150.Restore();
}
