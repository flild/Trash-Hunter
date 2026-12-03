using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class CheckI490
{
    const string Output = "Logs/I-490";
    const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    const string Locale = "TRASH_HUNTER_LOCALE";
    const string Previous = "TrashHunter.I490.Environment";
    const string Radio = "radio-b";
    const string Lamp = "lamp-intact";
    const string OtherId = "dial-a";

    public static object PrepareFirst() => Prepare(false, "ru");
    public static object PrepareSecond() => Prepare(true, "ru");
    public static object PrepareEnglish() => Prepare(false, "en");

    static object Prepare(bool second, string locale)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Array.IndexOf(Environment.GetCommandLineArgs(), "-trash-hunter-save-dir") >= 0)
            throw new InvalidOperationException("Expected Edit Mode without a command-line save override.");
        if (SessionState.GetString(Previous, "") == "")
            SessionState.SetString(Previous, JsonConvert.SerializeObject(new[] {
                Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
                AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
            }));
        var folder = Path.GetFullPath($"{Output}/{(second ? "second" : "first")}-{locale}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        var source = second ? "Logs/I-480/en-95766c51c39d499a966e63ee7318076f/slot.json"
            : "AgentScripts/Fixtures/i110-pile-measurement.json";
        var state = Read(source);
        foreach (var item in state["world"])
            item["packed"] = false;
        var selectedId = second || locale == "en" ? Radio : Lamp;
        foreach (var id in new[] { selectedId, OtherId })
        {
            var item = Entry(state, id);
            item["packed"] = true;
            item["column"] = id == selectedId ? 0 : 2;
            if (id == Lamp)
                item["dirt"] = 2;
            item["row"] = 0;
            item["rotated"] = false;
        }
        if (locale == "en")
        {
            var spare = Entry(state, "radio-a");
            spare["packed"] = true;
            spare["column"] = 1;
            spare["row"] = 0;
            spare["rotated"] = false;
        }
        state["held"] = "";
        state["heldRotated"] = false;
        state["heldInWorld"] = false;
        var payload = state.ToString(Formatting.None);
        File.WriteAllText(Path.Combine(folder, "slot.json"), new JObject {
            ["payload"] = payload,
            ["checksum"] = Convert.ToBase64String(SHA256.Create().ComputeHash(Encoding.UTF8.GetBytes(payload)))
        }.ToString(Formatting.None));
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, locale);
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        return new { folder };
    }

    public static void Restore()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before restoring.");
        var saved = SessionState.GetString(Previous, "");
        if (saved == "") return;
        var values = JsonConvert.DeserializeObject<string[]>(saved);
        Environment.SetEnvironmentVariable(SaveDir, values[0]);
        Environment.SetEnvironmentVariable(Locale, values[1]);
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(values[2])
            ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(values[2]);
        SessionState.EraseString(Previous);
    }

    public static Task<object> Baseline() => Run("baseline");
    public static Task<object> Drop() => Run("drop");
    public static Task<object> ResumeAndExit() => Run("resume");
    public static Task<object> English() => Run("english");

    public static async Task<object> FrameFence()
    {
        var session = Object.FindAnyObjectByType<SearchSession>();
        var player = Object.FindAnyObjectByType<SearchPlayer>();
        var exit = Field<Transform>(session, "exit");
        var fence = exit.Find("YardExitFence");
        if (!fence || !fence.GetComponent<BoxCollider>().enabled)
            throw new InvalidOperationException("The exit fence with its collider is missing.");
        var controller = player.GetComponent<CharacterController>();
        controller.enabled = false;
        player.transform.SetPositionAndRotation(exit.position + Vector3.forward * 0.39f, Quaternion.Euler(0, 180f, 0));
        controller.enabled = true;
        typeof(SearchPlayer).GetField("pitch", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(player, 16f);
        Cursor.lockState = CursorLockMode.Locked;
        await Frames();
        return new { scene = SceneManager.GetActiveScene().name, frame = Time.frameCount,
            collider = fence.GetComponent<BoxCollider>().bounds.size.ToString(), resolution = new Vector2Int(Screen.width, Screen.height).ToString() };
    }

    static async Task<object> Run(string phase)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        if (!Application.isPlaying || folder == null ||
            !folder.StartsWith(Path.GetFullPath(Output) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Start with an isolated slot.");
        var primary = Path.Combine(folder, "slot.json");
        var strings = JObject.Parse(Resources.Load<TextAsset>("Localization/" + Environment.GetEnvironmentVariable(Locale)).text)["entries"]
            .ToDictionary(e => (string)e["key"], e => (string)e["value"]);
        var settings = InputSystem.settings;
        var inputMode = settings.editorInputBehaviorInPlayMode;
        var background = settings.backgroundBehavior;
        var oldKeyboard = Keyboard.current;
        var oldMouse = Mouse.current;
        var keys = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        var checks = new List<string>();
        Vector2 pointer = Vector2.zero;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        try
        {
            await Wait(() => Object.FindAnyObjectByType<SearchSession>() != null && Visible(strings["continue.title"]), "continue");
            await Tap(Key.Enter);
            var session = Object.FindAnyObjectByType<SearchSession>();
            var hud = Object.FindAnyObjectByType<SearchHud>();
            var player = Object.FindAnyObjectByType<SearchPlayer>();
            var exit = Field<Transform>(session, "exit");
            var ItemId = Environment.GetEnvironmentVariable(Locale) == "ru" && SceneManager.GetActiveScene().name == "ContainerSearch" ? Lamp : Radio;
            var item = Field<SearchItem[]>(session, "items").Single(i => i.Id == ItemId);
            var other = Field<SearchItem[]>(session, "items").Single(i => i.Id == OtherId);
            var scene = SceneManager.GetActiveScene().name;
            var expected = Read(primary);
            var originalIds = expected["world"].Select(i => (string)i["key"]).OrderBy(id => id).ToArray();
            var condition = (int?)Entry(expected, ItemId)["dirt"] ?? 0;
            Check(scene == ((bool?)expected["secondYard"] == true ? "SecondYard" : "ContainerSearch"), "Expected yard loaded");
            Check(Field<object>(session, "mode").ToString() == "Search", "Continue acknowledged");
            Stand(exit.position, 0f, 20f);

            if (phase == "baseline")
            {
                await Tap(Key.Tab);
                await Point(hud.Bag, 0);
                var before = File.ReadAllText(primary);
                await Tap(Key.G);
                Check(File.ReadAllText(primary) == before && !item.gameObject.activeSelf, "G leaves packed item unchanged");
                await Click(MouseButton.Left);
                Check(item.IsHeld, "Click takes item in hand");
                await Tap(Key.Tab);
                await Tap(Key.E);
                Check(Field<object>(session, "mode").ToString() == "Return" && Visible(strings["return.warningWithHand"]),
                    "Old return opens with item in hand");
                await Tap(Key.Escape);
                return new { scene, phase, checks };
            }

            if (phase == "drop" || phase == "english")
            {
                await Tap(Key.Tab);
                await Point(hud.Bag, 0);
                Check(Visible(strings["bag.placeOutside"]), "G hint visible");
                var hint = hud.Bag.GetComponentsInChildren<Text>().Single(t => t.text.Contains(strings["bag.placeOutside"]));
                Check(hint.preferredWidth <= hint.rectTransform.rect.width + 1 &&
                    hint.preferredHeight <= hint.rectTransform.rect.height + 1, "G hint fits");
                if (phase != "english")
                {
                    await Tap(Key.Tab);
                    Stand(exit.position, 180f, 20f);
                    await Tap(Key.Tab);
                    await Point(hud.Bag, 0);
                    var obstructed = File.ReadAllText(primary);
                    await Tap(Key.G);
                    Check(Visible(strings["search.blockedPlacement"]) && File.ReadAllText(primary) == obstructed &&
                        !item.gameObject.activeSelf && hud.Bag.gameObject.activeSelf,
                        "Fence obstruction leaves item packed and reports insufficient space");
                    await Tap(Key.Tab);
                    Stand(exit.position, 0f, 20f);
                    await Tap(Key.Tab);
                    await Point(hud.Bag, 0);
                    await Click(MouseButton.Right);
                    await Point(hud.Bag, 2);
                    Check(Visible(strings["bag.placeOutside"]), "G hint remains visible for move selection");
                }
                var before = File.ReadAllText(primary);
                var pending = Path.Combine(folder, "slot.pending");
                using (new FileStream(pending, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                {
                    await Tap(Key.G);
                    Check(File.ReadAllText(primary) == before && !item.gameObject.activeSelf &&
                        hud.Bag.gameObject.activeSelf, "Failed write preserves packed item and bag");
                }
                await Tap(Key.G);
                var saved = Read(primary);
                Check((int)saved["revision"] == (int)expected["revision"] + 1, "Drop saves exactly once");
                Check(item.gameObject.activeSelf && !item.IsHeld && item.GetComponent<BoxCollider>().enabled &&
                    !(bool)Entry(saved, ItemId)["packed"] && (bool)Entry(saved, OtherId)["packed"] &&
                    !hud.Bag.gameObject.activeSelf && string.IsNullOrEmpty((string)saved["held"]),
                    "Selected original item is placed while hovered other item stays packed");
                Check((int?)Entry(saved, ItemId)["dirt"] == condition && KeysMatch(saved), "Identity and condition preserved");
                if (phase == "english")
                {
                    await Tap(Key.Tab);
                    await Point(hud.Bag, 2);
                    await Click(MouseButton.Left);
                    await Tap(Key.Tab);
                    await Tap(Key.E);
                    Check(Visible(strings["search.exitHandsBusy"]), "English refusal visible");
                    await Tap(Key.Tab);
                    await Tap(Key.R);
                    await Point(hud.Bag, 1);
                    await Tap(Key.G);
                    var withHand = Read(primary);
                    Check(other.IsHeld && (string)withHand["held"] == OtherId && (bool)withHand["heldRotated"] &&
                        !(bool)Entry(withHand, "radio-a")["packed"] && KeysMatch(withHand),
                        "G works with an occupied hand and preserves the held item and rotation");
                    Stand(exit.position, 55f, 20f);
                    await Frames();
                    await Click(MouseButton.Right);
                    Check(!other.IsHeld && string.IsNullOrEmpty((string)Read(primary)["held"]) &&
                        KeysMatch(Read(primary)), "Ordinary throw frees hands after G");
                    await Tap(Key.E);
                    Check(Field<object>(session, "mode").ToString() == "Return", "Free hands after throw open return");
                }
                return new { scene, phase, checks };
            }

            Check(item.gameObject.activeSelf && !item.IsHeld && item.GetComponent<BoxCollider>().enabled &&
                !(bool)Entry(expected, ItemId)["packed"] && !other.gameObject.activeSelf &&
                (bool)Entry(expected, OtherId)["packed"] && string.IsNullOrEmpty((string)expected["held"]),
                "Dropped item restored physically with hand free and other item packed");
            Check(Field<SearchItem[]>(session, "items").Count(i => i.Id == ItemId && i.gameObject.activeSelf) == 1,
                "One live instance after fresh Play Mode");
            await Wait(() => item.GetComponent<Rigidbody>().linearVelocity.sqrMagnitude < 0.008f, "item settled");
            var direction = item.GetComponent<BoxCollider>().bounds.center - player.ViewCamera.transform.position;
            var yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            var pitch = Mathf.Atan2(-direction.y, new Vector2(direction.x, direction.z).magnitude) * Mathf.Rad2Deg;
            Stand(exit.position, yaw, pitch);
            await Frames();
            Check(Field<SearchItem>(session, "aimedItem") == item, "Original item is targetable on the ground");
            await SetButton(MouseButton.Left, true);
            Check(item.IsHeld && (string)Read(primary)["held"] == ItemId && KeysMatch(Read(primary)) &&
                (int?)Entry(Read(primary), ItemId)["dirt"] == condition,
                "World pickup preserves item ID and condition");
            Stand(exit.position, 180f, 0f);
            await Frames();
            var text = strings["search.goHome"];
            Check(Visible(text), "Fence exit hint visible");
            var beforeExit = File.ReadAllText(primary);
            await Tap(Key.E);
            Check(Visible(strings["search.exitHandsBusy"]) && Field<object>(session, "mode").ToString() == "Search",
                "Occupied hands show fence refusal without opening confirmation");
            var refusal = hud.GetComponentsInChildren<Text>().Single(t => t.enabled && t.text == strings["search.exitHandsBusy"]);
            Check(refusal.preferredWidth <= refusal.rectTransform.rect.width + 1 &&
                refusal.preferredHeight <= refusal.rectTransform.rect.height + 1, "Fence refusal fits");
            await Tap(Key.Enter);
            Check(File.ReadAllText(primary) == beforeExit && item.IsHeld && SceneManager.GetActiveScene().name == scene,
                "E and Enter leave hand, slot and yard unchanged");
            await Tap(Key.Tab);
            await SetButton(MouseButton.Left, false);
            await Point(hud.Bag, 0);
            await Click(MouseButton.Left);
            Check(!item.IsHeld && (bool)Entry(Read(primary), ItemId)["packed"], "Packing frees hands");
            await Tap(Key.Tab);
            await Tap(Key.E);
            Check(Field<object>(session, "mode").ToString() == "Return", "Free hands open return confirmation");
            await Tap(Key.Enter);
            await Wait(() => SceneManager.GetActiveScene().name == "Home", "return home");
            var returned = Read(primary);
            var expedition = (int)expected["expedition"];
            Check((int)returned["location"] == 1 && returned["home"].Count(i =>
                (string)i["key"] == ItemId && (int)i["expedition"] == expedition) == 1,
                "Returning home saves exactly one repicked item");
            Check((int)returned["home"].Single(i => (string)i["key"] == ItemId &&
                (int)i["expedition"] == expedition)["dirt"] == condition, "Returned item preserves condition");
            return new { scene, phase, checks };

            bool KeysMatch(JObject saved) => originalIds.SequenceEqual(saved["world"].Select(i => (string)i["key"]).OrderBy(id => id));
            void Stand(Vector3 position, float angle, float tilt)
            {
                var controller = player.GetComponent<CharacterController>();
                controller.enabled = false;
                player.transform.SetPositionAndRotation(position, Quaternion.Euler(0, angle, 0));
                controller.enabled = true;
                typeof(SearchPlayer).GetField("pitch", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(player, tilt);
                Physics.SyncTransforms();
            }
        }
        finally
        {
            InputSystem.RemoveDevice(keys);
            InputSystem.RemoveDevice(mouse);
            settings.editorInputBehaviorInPlayMode = inputMode;
            settings.backgroundBehavior = background;
            oldKeyboard?.MakeCurrent();
            oldMouse?.MakeCurrent();
        }

        void Check(bool success, string details)
        {
            if (!success) throw new InvalidOperationException(details + ". Passed: " + string.Join(" | ", checks));
            checks.Add(details);
        }
        async Task Tap(Key key)
        {
            keys.MakeCurrent();
            InputSystem.QueueStateEvent(keys, new KeyboardState(key));
            await Frames();
            InputSystem.QueueStateEvent(keys, new KeyboardState());
            await Frames();
        }
        async Task Click(MouseButton button)
        {
            await SetButton(button, true);
            await SetButton(button, false);
        }
        async Task SetButton(MouseButton button, bool pressed)
        {
            mouse.MakeCurrent();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer }.WithButton(button, pressed));
            await Frames();
        }
        async Task Point(BagView bag, int column)
        {
            var grid = (RectTransform)bag.transform.Find("BagPanel/BagGrid");
            Canvas.ForceUpdateCanvases();
            pointer = RectTransformUtility.WorldToScreenPoint(null, grid.TransformPoint(
                new Vector3((column + 0.5f) * BagView.CellSize, -0.5f * BagView.CellSize)));
            mouse.MakeCurrent();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer });
            await Frames();
            Check(bag.CellAt(mouse.position.ReadValue()) == new Vector2Int(column, 0), $"Pointer in cell {column}");
        }
    }

    static T Field<T>(object instance, string name) =>
        (T)instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(instance);
    static JObject Read(string file) => JObject.Parse((string)JObject.Parse(File.ReadAllText(file))["payload"]);
    static JToken Entry(JObject state, string id) => state["world"].Single(i => (string)i["key"] == id);
    static bool Visible(string value) =>
        Object.FindAnyObjectByType<SearchHud>()?.GetComponentsInChildren<Text>().Any(t => t.enabled && t.text.Contains(value)) == true;
    static async Task Frames()
    {
        for (var i = 0; i < 4; i++)
            await Awaitable.NextFrameAsync();
    }
    static async Task Wait(Func<bool> condition, string step)
    {
        var deadline = Time.realtimeSinceStartupAsDouble + 8;
        while (!condition())
        {
            if (Time.realtimeSinceStartupAsDouble >= deadline)
                throw new TimeoutException(step);
            await Awaitable.NextFrameAsync();
        }
    }
}