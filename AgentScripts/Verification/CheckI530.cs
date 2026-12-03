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
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class CheckI530
{
    private const string Output = "Logs/I-530";
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.I530.Environment";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static object Prepare(string language)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || language is not ("ru" or "en") ||
            Environment.GetCommandLineArgs().Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"))
            throw new InvalidOperationException("Prepare an isolated RU or EN fixture in Edit Mode.");

        if (SessionState.GetString(RestoreKey, "") == "")
            SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
            {
                Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
                AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
            }));

        var folder = Path.GetFullPath($"{Output}/{language}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        var snapshot = Snapshot("AgentScripts/Fixtures/i110-pile-measurement.json");
        snapshot["format"] = language == "ru" ? 6 : 7;
        snapshot["runId"] = Guid.NewGuid().ToString("N");
        snapshot["location"] = (int)RunLocation.Home;
        snapshot["expedition"] = 7;
        snapshot["hasBag"] = true;
        snapshot["quests"] = new JArray();
        snapshot["contacts"] = new JArray();
        snapshot["learnedSkills"] = new JArray();
        snapshot["world"] = new JArray();
        snapshot["home"] = new JArray(Item(1, "dial-a"), Item(2, "radio-b"), Item(3, "dial-b"),
            Item(4, "radio-b"), Item(5, "plug-a"));
        var payload = snapshot.ToString(Formatting.None);
        using var checksum = SHA256.Create();
        File.WriteAllText(Path.Combine(folder, "slot.json"), new JObject
        {
            ["payload"] = payload,
            ["checksum"] = Convert.ToBase64String(checksum.ComputeHash(Encoding.UTF8.GetBytes(payload)))
        }.ToString(Formatting.None));
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, language);
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        return new { folder, language };

        static JObject Item(int trip, string key) => new() { ["expedition"] = trip, ["key"] = key };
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

    public static async Task<object> Run(string phase)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        if (!Application.isPlaying || phase is not ("install" or "resume" or "preview") ||
            folder == null || !folder.StartsWith(Path.GetFullPath(Output) + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Start Play Mode with an isolated I-530 slot and specify a phase.");

        var slot = Path.Combine(folder, "slot.json");
        var english = Environment.GetEnvironmentVariable(Locale) == "en";
        var checks = new List<string>();
        SettlementSession session = null;
        await Wait.Until(() =>
        {
            session = Object.FindObjectsByType<SettlementSession>().FirstOrDefault(candidate =>
                Field(candidate, "scenes") is object coordinator &&
                (bool)coordinator.GetType().GetProperty("HasControl", Members).GetValue(coordinator));
            return session != null;
        }, because: "home session has control");
        var state = (GameState)Field(session, "state");
        var camera = (Camera)Field(session, "viewCamera");
        var bench = (Workbench)Field(session, "workbench");
        var hud = Object.FindAnyObjectByType<SearchHud>();
        var settings = InputSystem.settings;
        var oldInput = settings.editorInputBehaviorInPlayMode;
        var oldBackground = settings.backgroundBehavior;
        var oldKeyboard = Keyboard.current;
        var oldMouse = Mouse.current;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        try
        {
            await Frames();
            await Tap(Key.Enter);
            Check(state.AtHome && state.Home.Count == (phase == "resume" ? 4 : 5) && state.RecoveryNotice == null,
                "The isolated home slot loaded without backup recovery.");
            var before = File.ReadAllText(slot);
            var revision = (long)Snapshot(slot)["revision"];
            var cash = state.Balance;
            if (phase != "resume")
                await Tap(Key.DownArrow);
            await Tap(Key.B);
            Check(Displayed()?.name == "radio-b" && ((HomeItem)Field(session, "benchItem")).expedition == 2,
                "The bench opened the radio from trip 2.");

            if (phase == "resume")
            {
                Check(Knob().gameObject.activeInHierarchy && Dial() == null && (int)StockItem(2)["work"] == 6 &&
                    !state.Home.Any(item => item.expedition == 1) && state.Home.Any(item => item.key == "dial-b"),
                    "A fresh Play session restored the exact repaired radio, removed dial-a, and retained dial-b.");
                await CheckTuning();
                await Tap(Key.Escape);
                await Tap(Key.DownArrow);
                await Tap(Key.DownArrow);
                await Tap(Key.B);
                Check(((HomeItem)Field(session, "benchItem")).expedition == 4 &&
                    !Knob().gameObject.activeSelf && Displayed().GetComponentInChildren<AudioSource>() == null,
                    "A different radio-b keeps its original missing knob and has no tuning.");
                await Tap(Key.R);
                Check(HasText(english ? "trip 3" : "вылазка 3"), "The other radio can still use the remaining dial.");
                await Tap(Key.Escape);
                Check(File.ReadAllText(slot) == before, "Loading, tuning and looking at the remaining part do not change the slot.");
                await Tap(Key.Escape);
                await Tap(Key.T);
                await Wait.Until(() =>
                {
                    session = Object.FindObjectsByType<SettlementSession>().FirstOrDefault(candidate =>
                        candidate.gameObject.scene.name == "Trader" &&
                        Field(candidate, "scenes") is object coordinator &&
                        (bool)coordinator.GetType().GetProperty("HasControl", Members).GetValue(coordinator));
                    return session != null;
                }, because: "the trader session has control");
                var counter = (CounterDisplay)Field(session, "counter");
                await Tap(Key.Enter);
                Check(CounterKnob(counter).gameObject.activeInHierarchy,
                    "The repaired radio has its installed knob on the trader's counter.");
                await Tap(Key.Escape);
                await Tap(Key.DownArrow);
                await Tap(Key.DownArrow);
                await Tap(Key.Enter);
                Check(!CounterKnob(counter).gameObject.activeSelf,
                    "The damaged radio still has a bare shaft on the trader's counter.");
                return Report();
            }

            Check(!Knob().gameObject.activeSelf && Part("Tuning_Spindle").gameObject.activeInHierarchy,
                "The damaged radio shows a bare shaft.");
            Fits(english ? "The tuning knob is missing." : "Ручки настройки нет.");
            await Tap(Key.RightArrow);
            Check(Displayed().GetComponentInChildren<AudioSource>() == null, "Tuning is disabled before installation.");
            var quote = state.Trade.Quote((HomeItem)Field(session, "benchItem"));
            Fits(english ? "Choose an SV-17 knob" : "Выбрать ручку SV-17");
            await Tap(Key.R);
            Fits(english ? "Compatible SV-17 knobs" : "Совместимые ручки SV-17");
            Check(((List<HomeItem>)Field(session, "partCandidates")).Select(item => item.key)
                .SequenceEqual(new[] { "dial-a", "dial-b" }), "The list contains only both compatible knobs.");
            Fits(english ? "Place on bench" : "На верстак");
            if (phase == "preview")
            {
                await Tap(Key.Enter);
                Check(Dial()?.name == "dial-a", "The first dial is visible beside the radio.");
                Fits(english ? "Drag the knob onto the shaft" : "Перетащить ручку на ось");
                return Report();
            }
            await Tap(Key.DownArrow);
            await Tap(Key.Escape);
            Check(Dial() == null && File.ReadAllText(slot) == before, "Esc cancels part selection without writing.");
            await Tap(Key.R);
            await Tap(Key.DownArrow);
            await Tap(Key.Enter);
            Check(Dial()?.name == "dial-b" && File.ReadAllText(slot) == before, "Enter puts the second dial beside the radio without writing.");
            Fits(english ? "Drag the knob onto the shaft" : "Перетащить ручку на ось");
            await Tap(Key.Q);
            Check(Dial() == null, "Close inspection hides the loose dial.");
            await Tap(Key.Q);
            Check(Dial()?.name == "dial-b", "Back from inspection restores the chosen dial.");
            var start = GrabPoint();
            var mount = MountPoint();
            await Pointer(start, 1);
            await Pointer(mount, 1);
            Fits(english ? "Knob aligned" : "Ручка совмещена");
            await Tap(Key.Escape);
            await Pointer(mount, 0);
            Check(Dial() == null && !Knob().gameObject.activeSelf && File.ReadAllText(slot) == before,
                "Esc while aligned cancels the drag, even when LMB is released over the shaft.");

            await Tap(Key.R);
            if (english)
                await Tap(Key.DownArrow);
            await Tap(Key.Enter);
            var selectedKey = english ? "dial-b" : "dial-a";
            Check(Dial()?.name == selectedKey, $"The selected {selectedKey} appears beside the radio.");
            start = GrabPoint();
            mount = MountPoint();
            await Drag(camera.pixelRect.min + new Vector2(30, 30));
            Fits(english ? "missed the shaft" : "не попала на ось");
            Check(GrabPoint() == start && !Knob().gameObject.activeSelf && File.ReadAllText(slot) == before,
                "A miss returns the part to its original position without writing.");

            using (File.Open(Path.Combine(folder, "slot.pending"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
            {
                await Drag(mount);
                Fits(english ? "Could not save the work" : "Работу не удалось сохранить");
                Check(state.Error != null && state.Home.Count == 5 && File.ReadAllText(slot) == before &&
                    Dial()?.name == selectedKey && GrabPoint() == start && !Knob().gameObject.activeSelf,
                    "A blocked save preserves the slot, the original model and both parts, and allows a retry.");
            }

            await Drag(mount);
            var after = Snapshot(slot);
            Check(state.Error == null && (int)after["format"] == 7 && (long)after["revision"] == revision + 1 &&
                state.Balance == cash && (int)StockItem(2)["work"] == 6 && (int)StockItem(4)["work"] == 0 &&
                (string)StockItem(2)["key"] == "radio-b" && !state.Home.Any(item => item.key == selectedKey) &&
                state.Home.Count == 4, "Retry repairs the exact radio and consumes exactly the chosen dial in one write.");
            Check(Dial() == null && Knob().gameObject.activeInHierarchy &&
                state.Trade.Quote(quote.Item).Price > quote.Price, "The installed knob is visible and the repair is reflected in the quote.");
            Fits(english ? "Knob installed. Tuning works." : "Ручка установлена. Настройка работает.");
            var repaired = File.ReadAllText(slot);
            await Tap(Key.R);
            await Pointer(mount, 1);
            await Pointer(mount, 0);
            Check(Dial() == null && !HasText(english ? "Choose an SV-17 knob" : "Выбрать ручку SV-17"),
                "The repaired radio has no second installation action.");
            await CheckTuning();
            await Tap(Key.Escape);
            await Tap(Key.B);
            Check(Knob().gameObject.activeInHierarchy && ((HomeItem)Field(session, "benchItem")).expedition == 2 &&
                File.ReadAllText(slot) == repaired, "Reopening the bench keeps the same repaired radio without another write.");
            return Report();
        }
        finally
        {
            settings.editorInputBehaviorInPlayMode = oldInput;
            settings.backgroundBehavior = oldBackground;
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
            oldMouse?.MakeCurrent();
            oldKeyboard?.MakeCurrent();
        }

        GameObject Displayed() => (GameObject)Field(bench, "displayed");
        GameObject Dial() => (GameObject)Field(bench, "repairDial");
        Transform Part(string name) => Displayed().GetComponentsInChildren<Transform>(true).Single(part => part.name == name);
        Transform Knob() => Part("Tuning_Knob_REMOVABLE");
        Transform CounterKnob(CounterDisplay counter) => ((GameObject)Field(counter, "displayed"))
            .GetComponentsInChildren<Transform>(true).Single(part => part.name == "Tuning_Knob_REMOVABLE");
        Vector2 MountPoint() => camera.WorldToScreenPoint(Part("TuningKnobMount").position);
        Vector2 GrabPoint()
        {
            var bounds = Dial().GetComponentsInChildren<MeshRenderer>().Select(part => part.bounds)
                .Aggregate((combined, next) => { combined.Encapsulate(next); return combined; });
            return camera.WorldToScreenPoint(bounds.center);
        }

        async Task Drag(Vector2 destination)
        {
            await Pointer(GrabPoint(), 1);
            await Pointer(destination, 1);
            await Pointer(destination, 0);
        }

        async Task CheckTuning()
        {
            var saved = File.ReadAllText(slot);
            await Tap(Key.Q);
            Fits(english ? "Tune the radio" : "Настроить радио");
            var rest = Knob().localRotation;
            var audio = Displayed().GetComponentInChildren<AudioSource>();
            for (var step = 0; step < 3; step++)
                await Tap(Key.RightArrow);
            Check(!audio.isPlaying && Mathf.Abs(Quaternion.Angle(rest, Knob().localRotation) - 45f) < 0.1f,
                "Three tuning steps rotate the knob without a station signal.");
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.RightArrow));
            await Wait.Until(() => audio.isPlaying, timeoutMs: 2000, because: "the radio reaches its station");
            Check(Mathf.Abs(audio.clip.length - .25f) < 0.001f, "The repaired radio plays the existing station signal.");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames();
            await Tap(Key.Q);
            Check(File.ReadAllText(slot) == saved, "Tuning does not write to the slot.");
        }

        JObject StockItem(int trip) => Snapshot(slot)["home"].OfType<JObject>()
            .Single(item => (int)item["expedition"] == trip);
        Text FindText(string value) => hud.GetComponentsInChildren<Text>()
            .FirstOrDefault(item => item.isActiveAndEnabled && item.text.Contains(value, StringComparison.OrdinalIgnoreCase));
        bool HasText(string value) => FindText(value) != null;

        void Fits(string value)
        {
            Canvas.ForceUpdateCanvases();
            var text = FindText(value);
            Check(text != null && text.preferredWidth <= text.rectTransform.rect.width + 1f &&
                text.preferredHeight <= text.rectTransform.rect.height + 1f, $"Visible text fits: {value}");
        }

        void Check(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(string.Join("\n", checks.Append("FAILED: " + message)));
            checks.Add(message);
        }

        object Report()
        {
            File.WriteAllLines(Path.Combine(folder, phase + "-checks.txt"), checks);
            return new { phase, english, folder, frame = Time.frameCount, checks };
        }

        async Task Tap(Key key)
        {
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            await Frames();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames();
        }

        async Task Pointer(Vector2 point, ushort buttons)
        {
            mouse.MakeCurrent();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point, buttons = buttons });
            await Frames();
        }
    }

    private static JObject Snapshot(string path) => JObject.Parse((string)JObject.Parse(File.ReadAllText(path))["payload"]);
    private static object Field(object value, string name) => value.GetType().GetField(name, Members).GetValue(value);

    private static async Task Frames()
    {
        var target = Time.frameCount + 4;
        await Wait.Until(() => Time.frameCount >= target, because: "game frames advance");
    }
}
