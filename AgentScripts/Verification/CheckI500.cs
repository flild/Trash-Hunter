using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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

public static class CheckI500
{
    private const string Output = "Logs/I-500";
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.I500.Environment";
    private const string Sell = "dialogue.sale";
    private const string Selling = "dialogue.trade.question";
    private const string Carrying = "dialogue.backpack.question";
    private const string Request = "dialogue.trader.turntable";
    private const string Tag = "dialogue.trader.homeTag";

    public static object Prepare(string scenario)
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode &&
            !Environment.GetCommandLineArgs().Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"),
            "Expected Edit Mode without a command-line override.");
        Require(scenario is "lessons" or "story" or "empty", "Unknown scenario.");

        if (SessionState.GetString(RestoreKey, "") == "")
            SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
            {
                Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
                AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
            }));

        var state = Read("AgentScripts/Fixtures/i190-trader-start.json");
        state["format"] = scenario == "lessons" ? 6 : 7;
        state["location"] = scenario == "lessons" ? 1 : 2;
        state["runId"] = Guid.NewGuid().ToString("N");
        if (scenario != "lessons")
            state["learnedSkills"] = new JArray();
        if (scenario == "story")
        {
            state["hasSold"] = true;
            state["cash"] = 100;
            state["story"] = 3;
            state["readTraderLessons"] = 3;
            ((JArray)state["home"]).Add(new JObject { ["key"] = "turntable-rp07", ["expedition"] = 3 });
        }
        else if (scenario == "empty")
            state["home"] = new JArray();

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
        Environment.SetEnvironmentVariable(Locale, scenario == "empty" ? "en" : "ru");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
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
        var locale = Environment.GetEnvironmentVariable(Locale);
        var strings = JObject.Parse(Resources.Load<TextAsset>("Localization/" + locale).text)["entries"]
            .ToDictionary(e => (string)e["key"], e => (string)e["value"]);
        var checks = new List<string>();
        var settings = InputSystem.settings;
        var inputMode = settings.editorInputBehaviorInPlayMode;
        var background = settings.backgroundBehavior;
        var oldKeyboard = Keyboard.current;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        TraderDialogueView dialogue = null;
        Transform panel = null;
        ScrollRect reply = null;

        try
        {
            await WaitFor(() => Visible("continue.title"), "Continue");
            Check(!Object.FindAnyObjectByType<TraderDialogueView>(), "Continue does not show dialogue.");
            await Tap(Key.Enter);
            if (phase == "lessons")
            {
                Check(SceneManager.GetActiveScene().name == "Home", "Format 6 loads into Home.");
                await Tap(Key.T);
            }

            await WaitFor(() => SceneManager.GetActiveScene().name == "Trader" &&
                Object.FindAnyObjectByType<SettlementSession>(), "Trader");
            await Tap(Key.F);
            var hud = Object.FindAnyObjectByType<SearchHud>();
            dialogue = hud.GetComponentInChildren<TraderDialogueView>(true);
            panel = dialogue.transform.Find("Panel");
            reply = panel.Find("Reply").GetComponent<ScrollRect>();
            Check(dialogue.isActiveAndEnabled && !hud.GetComponentInChildren<ExpeditionView>(true).isActiveAndEnabled,
                "F opens conversation and hides stock.");
            Check(Label(Buttons()[0]) == strings[Sell] &&
                EventSystem.current.currentSelectedGameObject == Buttons()[0].gameObject, "Sale is first and focused.");
            Canvas.ForceUpdateCanvases();
            var label = Buttons()[0].GetComponentInChildren<Text>();
            Check(label.preferredWidth <= label.rectTransform.rect.width, "Localized sale label fits.");

            switch (phase)
            {
                case "lessons":
                    Check(ChoicesAre(Sell, Selling, Carrying, Request), "Both lessons start visible and the locked tag stays hidden.");
                    await Choose(Request);
                    Check(AnswerContains("dialogue.turntable.beforeSale"), "RP-07 still requires a first sale.");
                    await Tap(Key.Escape);
                    var revision = Revision();
                    using (File.Open(Path.Combine(folder, "slot.pending"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
                    {
                        await Choose(Selling);
                        Check(AnswerContains("dialogue.lesson.saveFailed") && Revision() == revision,
                            "A rejected write displays the retry text and preserves the slot.");
                        var answer = reply.content.Find("Answer").GetComponent<Text>();
                        Canvas.ForceUpdateCanvases();
                        Check(answer.rectTransform.rect.height + 1 >= answer.preferredHeight,
                            "The longer reply with the retry text fits the scroll content.");
                    }
                    await Tap(Key.Escape);
                    Check(ChoicesAre(Sell, Selling, Carrying, Request), "The failed lesson is still available.");
                    await Choose(Selling);
                    Check(AnswerContains("dialogue.trade.reply") && Revision() == ++revision && ReadFlags() == 1,
                        "Reading the sales lesson commits one revision with only its flag.");
                    await Tap(Key.Escape);
                    Check(ChoicesAre(Sell, Carrying, Request), "Back removes the sales lesson immediately.");
                    Check(EventSystem.current.currentSelectedGameObject == Buttons()[0].gameObject,
                        "Back focuses an available topic after the list shrinks.");
                    await Choose(Carrying);
                    Check(AnswerContains("dialogue.backpack.reply") && Revision() == ++revision && ReadFlags() == 3,
                        "Reading the carrying lesson commits its own flag.");
                    await Tap(Key.Escape);
                    Check(ChoicesAre(Sell, Request), "Only repeatable topics remain in the same conversation.");
                    await Tap(Key.Escape);
                    await Tap(Key.DownArrow);
                    await Tap(Key.F);
                    Check(ChoicesAre(Sell, Request), "Reopening does not bring either lesson back.");
                    await Choose(Sell);
                    Check(!dialogue.isActiveAndEnabled && Visible("sale.title") && Visible("item.dial-a.name") &&
                        Revision() == revision, "Enter quotes the selected item without also confirming the sale.");
                    await Tap(Key.Escape);
                    Check(Revision() == revision && Read(slot)["home"].Count() == 2, "Cancel keeps both items and the slot.");
                    await Tap(Key.F);
                    await Choose(Sell);
                    await Tap(Key.Enter);
                    var after = Read(slot);
                    Check((long)after["revision"] == revision + 1 && (long)after["cash"] > 0 &&
                        after["home"].Count() == 1 && !(after["home"].Any(i => (string)i["key"] == "dial-a")),
                        "A second Enter sells the quoted item once.");
                    break;
                case "resume":
                    Check(ChoicesAre(Sell, Request) && ReadFlags() == 3 && (int)Read(slot)["format"] == 7,
                        "Neither lesson returns after reloading the saved format 7 slot.");
                    await Choose(Request);
                    Check(AnswerContains("quest.condition") && Visible("dialogue.turntable.accept"),
                        "The first sale unlocks the existing RP-07 offer, even after reloading.");
                    break;
                case "story":
                    Check(ChoicesAre(Sell, Request, Tag), "Known tag facts expose the story topic alongside sale and RP-07.");
                    await Choose(Tag);
                    Check(Visible("dialogue.homeTag.ask"), "The tag reply offers the existing confirmation.");
                    await Tap(Key.Enter);
                    Check((int)Read(slot)["story"] == 7 && AnswerContains("story.directions"), "Confirming the tag saves the lead.");
                    await Tap(Key.Escape);
                    await Choose(Tag);
                    Check(AnswerContains("story.directions") && !Visible("dialogue.homeTag.ask"), "The confirmed lead can be read again.");
                    await Tap(Key.Escape);
                    await Choose(Request);
                    await Tap(Key.Enter);
                    Check(Visible("dialogue.turntable.present"), "Accepting RP-07 offers presentation of the stock item.");
                    await Tap(Key.Enter);
                    Check(Visible("skill.recognition.confirm"), "Presenting RP-07 still enables recognition training.");
                    await Tap(Key.Enter);
                    Check(AnswerContains("skill.recognition.learned") && Read(slot)["learnedSkills"].Count() == 1,
                        "Confirming training saves the skill once.");
                    await Tap(Key.Escape);
                    await Choose(Request);
                    Check(AnswerContains("skill.recognition.learned") && !Visible("skill.recognition.confirm"),
                        "The skill confirmation is absent on repeat.");
                    break;
                case "empty":
                    var before = File.ReadAllText(slot);
                    await Choose(Sell);
                    Check(dialogue.isActiveAndEnabled && AnswerContains("home.empty") && !Visible("sale.title"),
                        "An empty English slot still offers Sell finds and explains why there is no quote.");
                    await Tap(Key.Escape);
                    Check(ChoicesAre(Sell, Selling, Carrying, Request) && File.ReadAllText(slot) == before,
                        "Back returns to all topics without editing the empty slot.");
                    break;
                default:
                    throw new ArgumentException("Unknown verification phase.", nameof(phase));
            }

            return new { phase, locale, checks, frame = Time.frameCount, width = Screen.width, height = Screen.height };
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            settings.editorInputBehaviorInPlayMode = inputMode;
            settings.backgroundBehavior = background;
            oldKeyboard?.MakeCurrent();
        }

        bool Visible(string key) => Object.FindAnyObjectByType<SearchHud>()?.GetComponentsInChildren<Text>()
            .Any(text => text.enabled && text.text.Contains(strings[key])) == true;
        Button[] Buttons() => panel.Find("Topics").GetComponentsInChildren<Button>();
        bool ChoicesAre(params string[] keys) => Buttons().Select(Label).SequenceEqual(keys.Select(key => strings[key]));
        bool AnswerContains(string key) => reply.isActiveAndEnabled &&
            reply.content.Find("Answer").GetComponent<Text>().text.Contains(strings[key]);
        long Revision() => (long)Read(slot)["revision"];
        int ReadFlags() => (int?)Read(slot)["readTraderLessons"] ?? 0;
        void Check(bool success, string message)
        {
            Require(success, message + " Passed: " + string.Join(" | ", checks));
            checks.Add(message);
        }

        async Task Choose(string key)
        {
            var buttons = Buttons();
            var index = Array.FindIndex(buttons, button => Label(button) == strings[key]);
            var focused = Array.FindIndex(buttons, button => button.gameObject == EventSystem.current.currentSelectedGameObject);
            Require(index >= 0 && focused >= 0, "Expected a visible topic and keyboard focus for " + key);
            var direction = index > focused ? Key.DownArrow : Key.UpArrow;
            for (var remaining = Math.Abs(index - focused); remaining > 0; remaining--)
                await Tap(direction);
            Require(EventSystem.current.currentSelectedGameObject == buttons[index].gameObject, "Could not focus " + key);
            await Tap(Key.Enter);
        }

        async Task Tap(Key key)
        {
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            await Frames();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames();
        }
    }

    private static JObject Read(string file) => JObject.Parse((string)JObject.Parse(File.ReadAllText(file))["payload"]);
    private static string Label(Button button) => button.GetComponentInChildren<Text>().text;

    private static async Task Frames()
    {
        var target = Time.frameCount + 4;
        await WaitFor(() => Time.frameCount >= target, "advancing frames");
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
