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
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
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

    public static object Prepare()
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
            Environment.GetEnvironmentVariable(SlotVariable), Environment.GetEnvironmentVariable(LocaleVariable)
        }));
        Environment.SetEnvironmentVariable(SlotVariable, folder);
        Environment.SetEnvironmentVariable(LocaleVariable, "ru");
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
        SessionState.EraseString(RestoreKey);
    }

    public static async Task<object> Run(bool resume)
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
            if (resume)
            {
                Check(state.Quests.TryGetProgress(Quest, out var step) && step == "show-turntable",
                    "A new Play session restores the quest step.");
                Check((int)JObject.Parse(Memory())["story"] == 7, "A new Play session restores the lead.");
            }
            else
            {
                await VerifyChoice(OpenTurntable, "Dialogue", next =>
                    next["quests"] = new JArray(new JObject
                    {
                        ["id"] = Quest, ["step"] = "show-turntable", ["acceptedExpedition"] = state.Expedition
                    }));
                await VerifyChoice(() => Tap(Key.G), "Lead", next => next["story"] = 7);
            }

            var before = Capture();
            Check(!Select(null) && !Select("missing") && !Select(Offer) && !Select(Tag) && Capture() == before,
                "Empty, unknown and already consumed selections keep memory and both slot files intact.");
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

        async Task OpenTurntable()
        {
            await Tap(Key.F);
            await Tap(Key.DownArrow);
            await Tap(Key.DownArrow);
            await Tap(Key.Enter);
        }

        async Task CloseChoice(string screen)
        {
            if (Mode() == screen)
                await Tap(Key.Escape);
            if (Mode() == "Dialogue")
                await Tap(Key.Escape);
        }

        async Task VerifyChoice(Func<Task> open, string screen, Action<JObject> applyExpected)
        {
            var before = Capture();
            await open();
            Check(Mode() == screen && Capture() == before, screen + " opens without writing.");
            await CloseChoice(screen);
            Check(Mode() == "Trader" && Capture() == before, screen + " cancellation preserves memory and slot files.");
            await open();
            using (var blockade = new FileStream(pending, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
            {
                await Tap(Key.Enter);
                Check(Mode() == screen && state.Error != null && Capture() == before,
                    screen + " failed write preserves memory and slot files.");
            }

            await Tap(Key.Enter);
            var saved = Payload(File.ReadAllText(primary));
            var expected = JObject.Parse(before.memory);
            expected["revision"] = (long)expected["revision"] + 1;
            expected["utcTicks"] = saved["utcTicks"];
            applyExpected(expected);
            Check(state.Error == null && JToken.DeepEquals(saved, expected) &&
                JToken.DeepEquals(saved, JObject.Parse(Memory())) && File.ReadAllText(backup) == before.primary,
                screen + " retry records only the expected change in exactly one revision.");
            var after = Capture();
            Check(screen != "Dialogue" || !dialoguePanel.Find("Confirm").gameObject.activeInHierarchy,
                screen + " removes confirmation after accepting the request.");
            await Tap(Key.Enter);
            Check(Capture() == after, screen + " repeated confirmation performs no write.");
            await CloseChoice(screen);
        }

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
