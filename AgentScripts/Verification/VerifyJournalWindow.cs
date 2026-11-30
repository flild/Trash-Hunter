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
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VContainer;
using VContainer.Unity;
using Object = UnityEngine.Object;

public static class VerifyJournalWindow
{
    private const string SlotVariable = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string LocaleVariable = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.I340.Editor";
    private const string LogRoot = "Logs/I-340";
    private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    public static object Prepare()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode &&
            !Environment.GetCommandLineArgs().Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale") &&
            SessionState.GetString(RestoreKey, "") == "", "Use Edit Mode without slot or locale overrides.");
        var startup = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        Require(startup != null, "Missing Startup scene.");

        var folder = Path.GetFullPath(Path.Combine(LogRoot, Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(folder);
        var payload = new JObject
        {
            ["format"] = 6, ["runId"] = Guid.NewGuid().ToString("N"), ["revision"] = 1,
            ["utcTicks"] = DateTime.UtcNow.Ticks, ["expedition"] = 3, ["location"] = (int)RunLocation.Trader,
            ["world"] = new JArray(), ["home"] = JArray.FromObject(new[]
            {
                new HomeItem { expedition = 1, key = "radio-a" },
                new HomeItem { expedition = 2, key = "home-tag" }
            }),
            ["hasBag"] = true, ["quests"] = new JArray(), ["contacts"] = new JArray()
        }.ToString(Formatting.None);
        using var hash = SHA256.Create();
        var checksum = Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(payload)));
        File.WriteAllText(Path.Combine(folder, "slot.json"), new JObject
        {
            ["payload"] = payload, ["checksum"] = checksum
        }.ToString());

        SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
        {
            Environment.GetEnvironmentVariable(SlotVariable),
            Environment.GetEnvironmentVariable(LocaleVariable),
            AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
        }));
        Environment.SetEnvironmentVariable(SlotVariable, folder);
        Environment.SetEnvironmentVariable(LocaleVariable, "ru");
        EditorSceneManager.playModeStartScene = startup;
        return new { folder };
    }

    public static void UseEnglish()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode && TestFolder() != null,
            "Stop Play Mode with the isolated slot first.");
        Environment.SetEnvironmentVariable(LocaleVariable, "en");
    }

    public static void Restore()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Stop verification Play Mode first.");
        var saved = SessionState.GetString(RestoreKey, "");
        if (saved == "")
            return;
        var previous = JsonConvert.DeserializeObject<string[]>(saved);
        Environment.SetEnvironmentVariable(SlotVariable, previous[0]);
        Environment.SetEnvironmentVariable(LocaleVariable, previous[1]);
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous[2]) ? null
            : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous[2]);
        SessionState.EraseString(RestoreKey);
    }

    public static async Task<object> Run(bool resumed)
    {
        var folder = TestFolder();
        Require(Application.isPlaying && folder != null, "Start Play Mode on the isolated I-340 slot.");
        var english = Environment.GetEnvironmentVariable(LocaleVariable) == "en";
        var locale = english ? "en" : "ru";
        var strings = JObject.Parse(Resources.Load<TextAsset>("Localization/" + locale).text)["entries"]
            .ToDictionary(entry => (string)entry["key"], entry => (string)entry["value"]);
        var slot = Path.Combine(folder, "slot.json");
        var run = Object.FindObjectsByType<LifetimeScope>().Single(scope => scope.name == "Run Scope");
        var state = run.Container.Resolve<GameState>();
        var coordinator = Object.FindObjectsByType<LifetimeScope>().Single(scope => scope.name == "Application Scope")
            .GetComponents<MonoBehaviour>().Single(component => component.GetType().Name == "SceneCoordinator");
        var control = coordinator.GetType().GetProperty("HasControl", Members);
        var checks = new List<string>();
        var settings = InputSystem.settings;
        var background = settings.backgroundBehavior;
        var input = settings.editorInputBehaviorInPlayMode;
        var previousKeyboard = Keyboard.current;
        var previousMouse = Mouse.current;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();

        try
        {
            keyboard.MakeCurrent();
            mouse.MakeCurrent();
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            await Ready("Trader");
            Check(Mode() == "Continue", "The slot opens with Continue.");
            await Tap(Key.Enter);
            CheckMode("Trader");

            if (resumed)
            {
                Check(!state.Home.Any(item => item.key == "home-tag"), "The restored stock has no sold tag.");
                var before = File.ReadAllText(slot);
                await Open();
                CheckBothSides();
                CheckRequest();
                Check(File.ReadAllText(slot) == before, "Opening the reloaded journal preserves the slot.");
            }
            else
            {
                var before = File.ReadAllText(slot);
                await Open();
                Check(Entry("Empty").text == strings["journal.empty"] &&
                    !Content().Find("Request").gameObject.activeSelf && !Content().Find("Story").gameObject.activeSelf,
                    "The unopened story and the unaccepted request are hidden.");
                await Tap(Key.E);
                await Tap(Key.F);
                await Tap(Key.Enter);
                Check(Mode() == "Journal" && File.ReadAllText(slot) == before,
                    "The journal suppresses travel, dialogue and selling.");
                await Tap(Key.J);
                CheckMode("Trader");

                await Tap(Key.Enter);
                CheckMode("Sale");
                await Tap(Key.Enter);
                CheckMode("Trader");
                await Tap(Key.F);
                var request = DialogueButton("Поручение о РП-07");
                await Click((RectTransform)request.transform);
                var dialogue = Hud().GetComponentInChildren<TraderDialogueView>();
                await Click((RectTransform)dialogue.transform.Find("Panel/Confirm"));
                Check(state.Quests.TryGetProgress("trader-turntable", out var step) && step == "show-turntable", "The request was accepted in conversation.");
                await Tap(Key.Escape);
                await Tap(Key.Escape);
                CheckMode("Trader");

                await Tap(Key.Q);
                CheckMode("Evidence");
                await Tap(Key.Escape);
                await Open();
                CheckRequest();
                Check(Entry("Story/SectionHeading").text == strings["journal.story"] &&
                    Entry("Story/Goal").text == strings["story.goal.readOtherSide"] &&
                    Entry("Story/Clues").text == strings["story.address"],
                    "The first side shows the address and the goal to read the back without revealing the stamp.");
                await Tap(Key.Escape);

                await Tap(Key.Q);
                await Tap(Key.R);
                await Tap(Key.Escape);
                await Open();
                CheckBothSides();
                await Tap(Key.J);
                await Tap(Key.Enter);
                CheckMode("Sale");
                await Tap(Key.Enter);
                CheckMode("Trader");
                Check(!state.Home.Any(item => item.key == "home-tag"), "The studied tag was sold through the normal counter.");
                await Open();
                CheckBothSides();
                await Tap(Key.J);

                await Tap(Key.E);
                await Ready("Home");
                CheckMode("Home");
                await Open();
                CheckRequest();
                CheckBothSides();
                Check(Object.FindObjectsByType<EventSystem>().Length == 1 &&
                    EventSystem.current.currentInputModule is InputSystemUIInputModule,
                    "Home has one active Input System EventSystem.");
                await CheckScrolling();
                await Click((RectTransform)Window().Find("Close"));
                CheckMode("Home");

                await Tap(Key.E);
                await Ready("ContainerSearch");
                CheckMode("Search");
                await Open();
                CheckRequest();
                CheckBothSides();
                Check(Cursor.lockState == CursorLockMode.None, "The search journal unlocks the mouse.");
                await Tap(Key.Escape);
                CheckMode("Search");
                Check(Cursor.lockState == CursorLockMode.Locked, "Closing the search journal restores mouse look.");
                await Tap(Key.Escape);
                CheckMode("Pause");
                await Open();
                CheckBothSides();
                await Tap(Key.J);

                var search = Object.FindAnyObjectByType<SearchSession>();
                var exit = (Transform)typeof(SearchSession).GetField("exit", Members).GetValue(search);
                var player = Object.FindAnyObjectByType<SearchPlayer>();
                typeof(SearchPlayer).GetMethod("Place", Members).Invoke(player, new object[] { exit });
                await Tap(Key.E);
                CheckMode("Return");
                await Tap(Key.Enter);
                await Ready("Home");
                await Tap(Key.T);
                await Ready("Trader");
                CheckMode("Trader");
                await Open();
                CheckBothSides();
            }

            return new { locale, passed = checks.Count, checks, folder, screen = new { Screen.width, Screen.height } };
        }
        finally
        {
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
            previousMouse?.MakeCurrent();
            previousKeyboard?.MakeCurrent();
            settings.backgroundBehavior = background;
            settings.editorInputBehaviorInPlayMode = input;
        }

        async Task Ready(string scene)
        {
            var deadline = Time.realtimeSinceStartupAsDouble + 12;
            await Wait.Until(() => SceneManager.GetActiveScene().name == scene && (bool)control.GetValue(coordinator) ||
                Time.realtimeSinceStartupAsDouble >= deadline);
            Require(SceneManager.GetActiveScene().name == scene && (bool)control.GetValue(coordinator),
                "Could not enter " + scene + " from " + SceneManager.GetActiveScene().name + ": " + state.Error);
            await Frames();
        }

        async Task Open()
        {
            var before = File.ReadAllText(slot);
            var keys = Hud().Expedition.GetComponentsInChildren<Text>().Any(label =>
                label.text.Contains(strings["journal.open"]));
            if (Mode() != "Search")
                Require(keys, "Journal shortcut is missing from the current menu.");
            await Tap(Key.J);
            Check(Mode() == "Journal" && Window().gameObject.activeInHierarchy &&
                !Hud().Expedition.gameObject.activeInHierarchy && File.ReadAllText(slot) == before,
                SceneManager.GetActiveScene().name + " opens the journal read-only.");
            Canvas.ForceUpdateCanvases();
            var scroll = Scroll();
            Check(scroll.viewport.rect.width > 0 && scroll.viewport.rect.height > 0 &&
                Window().GetComponentsInChildren<Text>().All(text =>
                    text.rectTransform.rect.width > 0 && text.rectTransform.rect.height + 1 >= text.preferredHeight),
                "Active labels fit their rectangles in " + SceneManager.GetActiveScene().name + ".");
            Require(Window().Find("ScrollHint").GetComponent<Text>().enabled ==
                (scroll.content.rect.height - scroll.viewport.rect.height > 0.5f),
                "The scroll hint must match the available viewport.");
            var actions = Hud().Expedition.GetComponentsInChildren<Text>(true).Single(text => text.name == "Actions");
            Require(actions.preferredWidth <= actions.rectTransform.rect.width + 1,
                "Shortcut row too wide in " + SceneManager.GetActiveScene().name + ".");
        }

        async Task CheckScrolling()
        {
            var scroll = Scroll();
            var rect = (RectTransform)scroll.transform;
            var top = rect.offsetMax;
            try
            {
                rect.offsetMax = top - Vector2.up * (scroll.viewport.rect.height - 110);
                Canvas.ForceUpdateCanvases();
                scroll.verticalNormalizedPosition = 1;
                await Tap(Key.PageDown);
                Check(scroll.verticalNormalizedPosition < 1 && Window().Find("ScrollHint").GetComponent<Text>().enabled,
                    "Page Down scrolls a clipped list, and the scroll hint is visible.");
                await Tap(Key.PageUp);
                Check(Mathf.Approximately(scroll.verticalNormalizedPosition, 1), "Page Up returns to the start.");
                var pointer = RectTransformUtility.WorldToScreenPoint(null, scroll.viewport.TransformPoint(scroll.viewport.rect.center));
                InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer });
                await Frames();
                InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer, scroll = new Vector2(0, -120) });
                await Frames();
                Check(scroll.verticalNormalizedPosition < 1, "The mouse wheel scrolls the journal at Home.");
            }
            finally
            {
                rect.offsetMax = top;
                Canvas.ForceUpdateCanvases();
            }
        }

        async Task Tap(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            await Frames();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames();
        }

        async Task Click(RectTransform target)
        {
            Canvas.ForceUpdateCanvases();
            var pointer = RectTransformUtility.WorldToScreenPoint(null, target.TransformPoint(target.rect.center));
            InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer });
            await Frames();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer }.WithButton(MouseButton.Left));
            await Frames();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer });
            await Frames();
        }

        void CheckBothSides() => Check(
            Entry("Story/Goal").text == strings["story.goal.askAboutTag"] &&
            Entry("Story/Clues").text == strings["story.address"] + "\n\n" + strings["story.batch"],
            "The reopened journal shows the current goal and both exact localized clues.");

        void CheckRequest() => Check(Content().Find("Request").gameObject.activeInHierarchy &&
            Entry("Request/SectionHeading").text == strings["journal.request"] &&
            Entry("Request/Title").text == strings["quest.title"] &&
            Entry("Request/Body").text == strings["quest.condition"], "The request is a separate localized section.");

        string Mode()
        {
            MonoBehaviour session = Object.FindAnyObjectByType<SettlementSession>();
            session ??= Object.FindAnyObjectByType<SearchSession>();
            return session.GetType().GetField("mode", Members).GetValue(session).ToString();
        }

        void CheckMode(string expected) => Check(Mode() == expected, "Returns input control to " + expected + ".");
        SearchHud Hud() => Object.FindAnyObjectByType<SearchHud>();
        Transform Window() => Hud().transform.Find("Journal/Panel");
        ScrollRect Scroll() => Window().Find("Entries").GetComponent<ScrollRect>();
        Transform Content() => Scroll().content;
        Text Entry(string name) => Content().Find(name).GetComponent<Text>();
        Button DialogueButton(string text) => Hud().GetComponentInChildren<TraderDialogueView>()
            .GetComponentsInChildren<Button>().Single(button => button.GetComponentInChildren<Text>().text == text);

        void Check(bool condition, string label)
        {
            Require(condition, label + " Previous: " + string.Join(" | ", checks.TakeLast(3)));
            checks.Add(label);
        }
    }

    private static async Task Frames()
    {
        var target = Time.frameCount + 3;
        await Wait.Until(() => Time.frameCount >= target, because: "advancing frames");
    }

    private static string TestFolder()
    {
        var folder = Environment.GetEnvironmentVariable(SlotVariable);
        return folder != null && folder.StartsWith(Path.GetFullPath(LogRoot) + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase) ? folder : null;
    }

    private static void Require(bool condition, string error)
    {
        if (!condition)
            throw new InvalidOperationException(error);
    }
}
