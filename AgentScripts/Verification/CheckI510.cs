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
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class CheckI510
{
    private const string Output = "Logs/I-510";
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.I510.Environment";
    private const string HudRoot = "Assets/TrashHunter";
    private const string Dial = "dial-a";
    private const string Tag = "home-tag";
    private const string Radio = "radio-a";

    public static object Prepare(string scenario)
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode &&
            !Environment.GetCommandLineArgs().Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"),
            "Expected Edit Mode without a command-line override.");
        Require(scenario is "ru" or "en" or "bag", "Unknown scenario.");
        if (SessionState.GetString(RestoreKey, "") == "")
            SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
            {
                Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
                AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
            }));

        JObject state;
        if (scenario == "bag")
        {
            state = Read("AgentScripts/Fixtures/i110-pile-measurement.json");
            var item = state["world"].Single(i => (string)i["key"] == Dial);
            item["packed"] = true;
            item["column"] = 2;
            item["row"] = 0;
            state["held"] = Radio;
        }
        else
        {
            state = Read("AgentScripts/Fixtures/i190-trader-start.json");
            state["format"] = 7;
            state["learnedSkills"] = new JArray();
            ((JArray)state["home"]).Add(new JObject { ["key"] = Dial, ["expedition"] = 4 });
            ((JArray)state["home"]).Add(new JObject { ["key"] = Tag, ["expedition"] = 3 });
        }
        state["runId"] = Guid.NewGuid().ToString("N");
        var folder = Path.GetFullPath($"{Output}/{scenario}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        var payload = state.ToString(Formatting.None);
        using var sha = SHA256.Create();
        File.WriteAllText(Path.Combine(folder, "slot.json"), new JObject
        {
            ["payload"] = payload,
            ["checksum"] = Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(payload)))
        }.ToString(Formatting.None));
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, scenario == "en" ? "en" : "ru");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>($"{HudRoot}/Scenes/Startup.unity");
        return new { folder, scenario };
    }

    public static void Restore()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Stop Play Mode before restoring settings.");
        var saved = SessionState.GetString(RestoreKey, "");
        if (saved == "")
            return;
        var values = JsonConvert.DeserializeObject<string[]>(saved);
        Environment.SetEnvironmentVariable(SaveDir, values[0]);
        Environment.SetEnvironmentVariable(Locale, values[1]);
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(values[2])
            ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(values[2]);
        SessionState.EraseString(RestoreKey);
    }

    public static async Task<object> Run(string phase)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        Require(Application.isPlaying && folder != null &&
            folder.StartsWith(Path.GetFullPath(Output) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase),
            "Start Play Mode with an isolated slot.");
        var slot = Path.Combine(folder, "slot.json");
        var saved = File.ReadAllText(slot);
        var before = Read(slot);
        var startRevision = (long)before["revision"];
        var startCash = (long)before["cash"];
        var locale = Environment.GetEnvironmentVariable(Locale);
        var strings = JObject.Parse(Resources.Load<TextAsset>("Localization/" + locale).text)["entries"]
            .ToDictionary(e => (string)e["key"], e => (string)e["value"]);
        var checks = new List<string>();
        var settings = InputSystem.settings;
        var oldInput = settings.editorInputBehaviorInPlayMode;
        var oldBackground = settings.backgroundBehavior;
        var oldKeyboard = Keyboard.current;
        var oldMouse = Mouse.current;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;

        try
        {
            await WaitFor(() => Visible(strings["continue.title"]), "Continue");
            await Tap(Key.Enter);
            if (phase == "bag")
            {
                await WaitFor(() => SceneManager.GetActiveScene().name == "ContainerSearch", "first yard");
                await Tap(Key.Tab);
                var bag = Object.FindAnyObjectByType<BagView>();
                Check(bag != null, "Tab opens backpack.");
                var icons = bag.GetComponentsInChildren<Image>().Where(i => i.name == "Icon" && i.enabled).ToArray();
                var dial = icons.SingleOrDefault(i => i.sprite?.name == Dial);
                var hand = icons.SingleOrDefault(i => i.sprite?.name == Radio);
                Check(dial != null && hand != null && hand.transform.parent.name == "HandSlot", "Packed and held finds use their sprites.");
                Canvas.ForceUpdateCanvases();
                Check(Fits(dial.transform.parent.GetComponentInChildren<Text>()) &&
                    Fits(hand.transform.parent.GetComponentInChildren<Text>()), "Bag captions remain legible.");
                var point = Center((RectTransform)dial.transform.parent);
                await Pointer(point, true);
                await Pointer(point + new Vector2(26f, -15f), true);
                var cursor = bag.GetComponentsInChildren<Image>().SingleOrDefault(i =>
                    i.name == "Icon" && i.transform.parent.name == "PointerTile");
                Check(cursor != null && cursor.enabled && cursor.sprite?.name == Dial &&
                    Fits(cursor.transform.parent.GetComponentInChildren<Text>()), "Drag preview has its sprite and caption.");
                await Tap(Key.Escape);
                await Pointer(point, false);
                Check(File.ReadAllText(slot) == saved, "Cancelling a drag preserves the slot.");
                return Result();
            }

            var session = Object.FindAnyObjectByType<SettlementSession>();
            Check(session != null && SceneManager.GetActiveScene().name == "Trader", "Continue opens Trader.");
            var field = typeof(SettlementSession).GetField("state", BindingFlags.Instance | BindingFlags.NonPublic);
            var state = (GameState)field.GetValue(session);
            if (phase == "resume")
            {
                var report = JObject.Parse(File.ReadAllText(Path.Combine(folder, "expected.json")));
                var saleRevision = (long)report["revision"];
                // Stopping Play Mode invokes the settlement's ordinary save-on-quit.
                var hasExpectedRevision = startRevision == saleRevision ||
                    (startRevision == saleRevision + 1 &&
                        (long)Read(Path.Combine(folder, "slot.backup.json"))["revision"] == saleRevision);
                Check((long)report["cash"] == startCash && state.Balance == startCash && hasExpectedRevision &&
                    state.Home.Count == 1 && state.Home[0].key == Tag && (bool)before["hasSold"], "Reload preserves both sales, cash and the unsold story item.");
                Check(File.ReadAllText(slot) == saved, "Continue does not rewrite the loaded sale.");
                return Result();
            }

            var hud = Object.FindAnyObjectByType<SearchHud>();
            var table = hud.GetComponentInChildren<SaleTableView>(true);
            var dialogue = hud.GetComponentInChildren<TraderDialogueView>(true);
            var panel = table.transform.Find("Panel");
            var stock = panel.Find("Inventory/Content");
            var placed = panel.Find("Table/Content");
            var counter = Object.FindAnyObjectByType<CounterDisplay>();
            var models = typeof(CounterDisplay).GetField("tableModels", BindingFlags.Instance | BindingFlags.NonPublic);
            var confirm = panel.Find("Confirm").GetComponent<Button>();
            var cancel = panel.Find("Cancel").GetComponent<Button>();
            var price = state.Quote(state.Home.Single(i => i.key == Dial && i.expedition == 2)).Price;

            await Tap(Key.F);
            Check(dialogue.isActiveAndEnabled && EventSystem.current.currentSelectedGameObject.GetComponentInChildren<Text>().text == strings["dialogue.sale"],
                "F opens conversation and focuses Sell finds.");
            await Tap(Key.Enter);
            Check(table.isActiveAndEnabled && !dialogue.isActiveAndEnabled && Rows(stock).Length == 4 && Rows(placed).Length == 0 &&
                !confirm.interactable && Total(0) && File.ReadAllText(slot) == saved, "Sell finds opens inventory with an empty counter and disabled confirmation.");
            var ids = JObject.Parse(Resources.Load<TextAsset>("LootCatalog").text)["items"].Select(i => (string)i["id"]).ToArray();
            Check(ids.All(id => Resources.Load<Sprite>("LootIcons/" + id) != null) &&
                Rows(stock).All(b => Icon(b).sprite != null), $"All {ids.Length} catalog sprites load and stock rows display them.");
            var block = Find(stock, Tag);
            Check(!block.interactable && !string.IsNullOrWhiteSpace(block.transform.Find("Detail").GetComponent<Text>().text),
                "Story tag is disabled and displays a reason.");
            await Click(block);
            Check(Rows(placed).Length == 0 && File.ReadAllText(slot) == saved, "Clicking blocked tag cannot stage it.");
            Check(FitsPanel(panel), $"Visible sale labels fit at {Screen.width} × {Screen.height} in {locale}.");

            if (phase == "en")
                return Result();

            await Click(Find(stock, Dial));
            var second = Find(stock, Dial);
            EventSystem.current.SetSelectedGameObject(second.gameObject);
            await Tap(Key.Enter);
            Check(Rows(placed).Length == 2 && Total(2 * price) && confirm.interactable &&
                ((List<GameObject>)models.GetValue(counter)).Count(m => m.activeInHierarchy) == 2 && File.ReadAllText(slot) == saved,
                "Mouse and keyboard stage both copies independently and populate the counter.");
            await Click(Rows(placed)[0]);
            Check(Rows(placed).Length == 1 && Rows(stock).Count(b => Icon(b).sprite?.name == Dial) == 1 &&
                Total(price) && File.ReadAllText(slot) == saved, "Removing a staged copy restores its row and subtracts its quote.");
            await Click(cancel);
            Check(dialogue.isActiveAndEnabled && !table.isActiveAndEnabled && state.Home.Count == 4 && File.ReadAllText(slot) == saved,
                "Cancel restores dialogue, stock and cash without a write.");

            await Tap(Key.Enter);
            await Click(Find(stock, Dial));
            await Click(Find(stock, phase == "preview" ? Radio : Dial));
            if (phase == "preview")
                return Result();

            using (File.Open(Path.Combine(folder, "slot.pending"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
            {
                await Click(confirm);
                Check(table.isActiveAndEnabled && Rows(placed).Length == 2 && Total(2 * price) &&
                    panel.Find("Feedback").GetComponent<Text>().text == strings["trade.saveFailed"] &&
                    state.Home.Count == 4 && File.ReadAllText(slot) == saved, "Rejected write preserves both live stock and slot and keeps the deal available.");
                Check(Fits(panel.Find("Feedback").GetComponent<Text>()), "Failure feedback fits.");
            }

            await Click(confirm);
            var sold = Read(slot);
            Check(!table.isActiveAndEnabled && (long)sold["revision"] == startRevision + 1 &&
                (long)sold["cash"] == startCash + 2 * price && (bool)sold["hasSold"] &&
                state.Home.Select(i => i.key).SequenceEqual(new[] { Radio, Tag }), "Retry writes both sales and the exact sum in one revision.");
            var afterGroup = File.ReadAllText(slot);
            await Click(confirm);
            Check(File.ReadAllText(slot) == afterGroup, "A repeated click after success cannot repeat the sale.");

            await Tap(Key.F);
            await Tap(Key.Enter);
            var radioPrice = state.Quote(state.Home.Single(i => i.key == Radio)).Price;
            await Tap(Key.Enter);
            Check(Rows(placed).Length == 1 && Total(radioPrice) && File.ReadAllText(slot) == afterGroup,
                "Enter stages a single item without charging or saving.");
            await Tap(Key.DownArrow);
            Check(EventSystem.current.currentSelectedGameObject == confirm.gameObject, "Down reaches confirmation from the staged item.");
            await Tap(Key.Enter);
            var single = Read(slot);
            Check(!table.isActiveAndEnabled && (long)single["revision"] == startRevision + 2 &&
                (long)single["cash"] == startCash + 2 * price + radioPrice &&
                state.Home.Count == 1 && state.Home[0].key == Tag, "A single sale uses the same confirmation and preserves the story item.");
            File.WriteAllText(Path.Combine(folder, "expected.json"), new JObject
            {
                ["cash"] = single["cash"],
                ["revision"] = single["revision"]
            }.ToString(Formatting.None));
            return Result();

            Button Find(Transform parent, string id) => Rows(parent).First(b => Icon(b).sprite?.name == id);
            bool Total(long amount) => panel.Find("Total").GetComponent<Text>().text == string.Format(strings["sale.table.total"], amount);
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            settings.editorInputBehaviorInPlayMode = oldInput;
            settings.backgroundBehavior = oldBackground;
            oldKeyboard?.MakeCurrent();
            oldMouse?.MakeCurrent();
        }

        bool Visible(string value) => Object.FindAnyObjectByType<SearchHud>()?.GetComponentsInChildren<Text>()
            .Any(text => text.enabled && text.text.Contains(value)) == true;
        object Result() => new { phase, locale, checks, frame = Time.frameCount, width = Screen.width, height = Screen.height };
        void Check(bool success, string message)
        {
            Require(success, message + " Passed: " + string.Join(" | ", checks));
            checks.Add(message);
        }

        async Task Tap(Key key)
        {
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            await Frames();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames();
        }

        async Task Click(Button button)
        {
            var point = Center((RectTransform)button.transform);
            await Pointer(point, false);
            await Pointer(point, true);
            await Pointer(point, false);
        }

        async Task Pointer(Vector2 point, bool pressed)
        {
            mouse.MakeCurrent();
            var state = new MouseState { position = point };
            if (pressed)
                state = state.WithButton(MouseButton.Left);
            InputSystem.QueueStateEvent(mouse, state);
            await Frames();
        }
    }

    private static JObject Read(string file) => JObject.Parse((string)JObject.Parse(File.ReadAllText(file))["payload"]);
    private static Button[] Rows(Transform content) => content.GetComponentsInChildren<Button>();
    private static Image Icon(Button button) => button.transform.Find("Icon").GetComponent<Image>();
    private static Vector2 Center(RectTransform rect) => RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));

    private static bool FitsPanel(Transform panel)
    {
        Canvas.ForceUpdateCanvases();
        return panel.GetComponentsInChildren<Text>().Where(t => !t.resizeTextForBestFit).All(Fits);
    }

    private static bool Fits(Text text) => text.preferredWidth <= text.rectTransform.rect.width + 1 &&
        text.preferredHeight <= text.rectTransform.rect.height + 1;

    private static Task Frames()
    {
        var target = Time.frameCount + 4;
        return WaitFor(() => Time.frameCount >= target, "advancing frames");
    }

    private static async Task WaitFor(Func<bool> ready, string condition)
    {
        var deadline = EditorApplication.timeSinceStartup + 8;
        while (!ready())
        {
            Require(EditorApplication.timeSinceStartup < deadline, "Timed out waiting for " + condition);
            await Awaitable.NextFrameAsync();
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
