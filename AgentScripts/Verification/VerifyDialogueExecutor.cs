using System;
using System.Collections.Generic;
using System.IO;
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
using VContainer;
using Object = UnityEngine.Object;

public static class VerifyDialogueExecutor
{
    private const string SlotVariable = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string LocaleVariable = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.I260.Environment";
    private const string Quest = "trader-turntable";
    private const string Offer = "trader-turntable-offer";
    private const string Tag = "trader-home-tag";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.NonPublic;

    public static object Prepare() => PrepareLocale("ru");

    public static object PrepareLocale(string locale)
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode &&
            Array.IndexOf(Environment.GetCommandLineArgs(), "-trash-hunter-save-dir") < 0,
            "Prepare in Edit Mode with no command-line slot override.");
        Require(SessionState.GetString(RestoreKey, "") == "", "Restore the previous check before preparing.");

        var folder = Path.GetFullPath($"Logs/I-260/{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        var payload = new JObject
        {
            ["format"] = 6, ["runId"] = Guid.NewGuid().ToString("N"), ["revision"] = 1,
            ["utcTicks"] = DateTime.UtcNow.Ticks, ["location"] = (int)RunLocation.Trader,
            ["expedition"] = 2, ["hasBag"] = true, ["world"] = new JArray(),
            ["home"] = new JArray(), ["cash"] = 42, ["hasSold"] = true, ["story"] = 3,
            ["quests"] = new JArray(), ["contacts"] = new JArray()
        }.ToString(Formatting.None);
        using var hash = SHA256.Create();
        File.WriteAllText(Path.Combine(folder, "slot.json"), new JObject
        {
            ["payload"] = payload,
            ["checksum"] = Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(payload)))
        }.ToString(Formatting.None));
        SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
        {
            Environment.GetEnvironmentVariable(SlotVariable), Environment.GetEnvironmentVariable(LocaleVariable),
            AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
        }));
        Environment.SetEnvironmentVariable(SlotVariable, folder);
        Environment.SetEnvironmentVariable(LocaleVariable, locale);
        EditorSceneManager.playModeStartScene =
            AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        return new { folder };
    }

    public static void Restore()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Stop the check's Play Mode first.");
        var previous = SessionState.GetString(RestoreKey, "");
        if (previous == "")
            return;
        var values = JsonConvert.DeserializeObject<string[]>(previous);
        Environment.SetEnvironmentVariable(SlotVariable, values[0]);
        Environment.SetEnvironmentVariable(LocaleVariable, values[1]);
        EditorSceneManager.playModeStartScene = values.Length < 3 || string.IsNullOrEmpty(values[2])
            ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(values[2]);
        SessionState.EraseString(RestoreKey);
    }

    public static Task<object> Run(bool resume) => RunOrdered(resume, tagFirst: false);

    public static async Task<object> RunOrdered(bool resume, bool tagFirst)
    {
        var folder = Environment.GetEnvironmentVariable(SlotVariable);
        Require(Application.isPlaying && folder != null &&
            folder.StartsWith(Path.GetFullPath("Logs/I-260") + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase), "Start Play Mode on the isolated dialogue slot.");
        await Wait.Until(() => Object.FindAnyObjectByType<SettlementSession>() != null, because: "trader scene");
        await Frames();

        var settlement = Object.FindAnyObjectByType<SettlementSession>();
        var state = settlement.GetComponentInParent<SearchSceneScope>().Container.Resolve<GameState>();
        var dialoguePanel = Object.FindAnyObjectByType<TraderDialogueView>(FindObjectsInactive.Include).transform.Find("Panel");
        var locale = Environment.GetEnvironmentVariable(LocaleVariable);
        var yard = locale == "en" ? "workshop yard" : "двор мастерских";
        var dialogue = typeof(SettlementSession).GetField("dialogue", Members).GetValue(settlement);
        var snapshot = typeof(GameState).GetProperty("Snapshot", Members);
        var primary = Path.Combine(folder, "slot.json");
        var backup = Path.Combine(folder, "slot.backup.json");
        var pending = Path.Combine(folder, "slot.pending");
        var checks = new List<string>();
        var settings = InputSystem.settings;
        var background = settings.backgroundBehavior;
        var inputBehavior = settings.editorInputBehaviorInPlayMode;
        var previousKeyboard = Keyboard.current;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        keyboard.MakeCurrent();
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;

        try
        {
            Check(state.Location == RunLocation.Trader && Mode() == "Continue" && state.Balance == 42,
                "The isolated slot loads at the trader.");
            await Tap(Key.Enter);
            Check(Mode() == "Trader", "Continue returns to the trader's stock.");
            var initial = Capture();
            await Tap(Key.G);
            Check(Mode() == "Trader" && Capture() == initial, "G leaves the stock and slot intact.");
            await Tap(Key.F);
            Check(Mode() == "Dialogue" && Capture() == initial, "F opens the conversation without writing.");
            var buttons = dialoguePanel.Find("Topics").GetComponentsInChildren<UnityEngine.UI.Button>();
            Check(buttons.Length == 4 && buttons[3].GetComponentInChildren<Text>().text ==
                (locale == "en" ? "The house tag" : "О домашней метке"), "The fourth topic is the house tag.");
            var corners = new Vector3[4];
            ((RectTransform)buttons[3].transform).GetWorldCorners(corners);
            var tagBottom = corners[0].y;
            ((RectTransform)dialoguePanel.Find("FooterRule")).GetWorldCorners(corners);
            Check(tagBottom >= corners[1].y, "The fourth topic is fully above the footer.");
            if (resume)
            {
                Check(state.Quests.TryGetProgress(Quest, out var step) && step == "show-turntable",
                    "A new Play session restores the quest step.");
                Check((int)JObject.Parse(Memory())["story"] == 7, "A new Play session restores the lead.");
                await OpenTopic(tag: true);
                Check(Answer().Contains(yard) && !Confirm().activeInHierarchy && Capture() == initial,
                    "The directions can be reread after loading without a write.");
                await Tap(Key.Escape);
            }
            else
            {
                await VerifyChoice(tagFirst);
                await VerifyChoice(!tagFirst);
                Check(Mode() == "Dialogue" && buttons[3].gameObject.activeInHierarchy,
                    "Both choices return to the same conversation.");
            }

            var before = Capture();
            Check(!Select(null) && !Select("missing") && !Select(Offer) && !Select(Tag) && Capture() == before,
                "Empty, unknown and already consumed selections keep memory and both slot files intact.");
            await Tap(Key.Escape);
            Check(Mode() == "Trader", "Escape closes the conversation from the topic list.");
            if (resume)
            {
                await Tap(Key.E);
                await Wait.Until(() => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Home",
                    because: "return to the shelter");
                await Frames();
                await Tap(Key.V);
                await Wait.Until(() => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "SecondYard",
                    because: "travel to the workshop yard on the saved lead");
                Check((bool)Payload(File.ReadAllText(primary))["secondYard"],
                    "The restored lead permits departure to the second yard.");
            }
            return new { passed = checks.Count, checks };
        }
        finally
        {
            settings.backgroundBehavior = background;
            settings.editorInputBehaviorInPlayMode = inputBehavior;
            InputSystem.RemoveDevice(keyboard);
            if (previousKeyboard?.added == true)
                previousKeyboard.MakeCurrent();
        }

        async Task OpenTopic(bool tag)
        {
            var buttons = dialoguePanel.Find("Topics").GetComponentsInChildren<UnityEngine.UI.Button>();
            var events = UnityEngine.EventSystems.EventSystem.current;
            var target = tag ? 3 : 2;
            var current = Array.FindIndex(buttons, button => button.gameObject == events.currentSelectedGameObject);
            Require(current >= 0, "Keyboard focus was lost in the topic list.");
            for (var i = current; i != target; i += Math.Sign(target - current))
                await Tap(current < target ? Key.DownArrow : Key.UpArrow);
            Require(events.currentSelectedGameObject == buttons[target].gameObject, "Keyboard focus did not reach the topic.");
            await Tap(Key.Enter);
        }

        async Task VerifyChoice(bool tag)
        {
            var topic = tag ? "House tag" : "RP-07 request";
            var before = Capture();
            await OpenTopic(tag);
            Check(Confirm().activeInHierarchy && Capture() == before, topic + " opens without writing.");
            var label = Confirm().GetComponentInChildren<Text>();
            var width = label.rectTransform.rect.width;
            Check(width > 0 && label.preferredWidth <= width + 1f, topic + " confirmation label fits.");
            if (tag)
                Check(Answer().Contains("17-Б") && !Answer().Contains(yard) && state.Home.Count == 0,
                    "The question uses the recorded batch without needing the physical tag or revealing the lead.");
            await Tap(Key.Escape);
            Check(Mode() == "Dialogue" && !Confirm().activeInHierarchy && Capture() == before,
                topic + " cancellation returns to topics and preserves both slot files.");
            await OpenTopic(tag);
            using (var blockade = new FileStream(pending, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
            {
                await Tap(Key.Enter);
                Check(Confirm().activeInHierarchy && state.Error != null && Capture() == before &&
                    (!tag || Answer().Contains(locale == "en" ? "Could not save" : "Не удалось сохранить")),
                    topic + " failed write preserves state and leaves a retry available.");
            }

            await Tap(Key.Enter);
            var saved = Payload(File.ReadAllText(primary));
            var expected = JObject.Parse(before.memory);
            expected["revision"] = (long)expected["revision"] + 1;
            expected["utcTicks"] = saved["utcTicks"];
            if (tag)
                expected["story"] = 7;
            else
                expected["quests"] = new JArray(new JObject
                {
                    ["id"] = Quest, ["step"] = "show-turntable", ["acceptedExpedition"] = state.Expedition
                });
            Check(state.Error == null && JToken.DeepEquals(saved, expected) &&
                JToken.DeepEquals(saved, JObject.Parse(Memory())) && File.ReadAllText(backup) == before.primary,
                topic + " retry records only the expected change in exactly one revision.");
            var after = Capture();
            Check(!Confirm().activeInHierarchy && (!tag || Answer().Contains(yard)),
                topic + " shows the result without confirmation.");
            await Tap(Key.Enter);
            Check(Capture() == after && Mode() == "Dialogue", topic + " repeated Enter performs no write.");
        }

        GameObject Confirm() => dialoguePanel.Find("Confirm").gameObject;
        string Answer() => dialoguePanel.Find("Reply/Viewport/Content/Answer").GetComponent<Text>().text;

        string Mode() => typeof(SettlementSession).GetField("mode", Members).GetValue(settlement).ToString();
        string Memory() => JsonUtility.ToJson(snapshot.GetValue(state));
        (string memory, string primary, string backup) Capture() =>
            (Memory(), File.ReadAllText(primary), File.Exists(backup) ? File.ReadAllText(backup) : null);
        bool Select(string id) => (bool)dialogue.GetType().GetMethod("TrySelect", Members).Invoke(dialogue, new object[] { id });

        async Task Tap(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            await Frames();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames();
        }

        void Check(bool condition, string message)
        {
            Require(condition, message);
            checks.Add(message);
        }
    }

    private static JObject Payload(string envelope) => JObject.Parse((string)JObject.Parse(envelope)["payload"]);

    private static async Task Frames()
    {
        var next = Time.frameCount + 3;
        await Wait.Until(() => Time.frameCount >= next, because: "advancing frames");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
