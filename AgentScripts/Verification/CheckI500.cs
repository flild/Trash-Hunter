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
    private const string Washer = "washer.title";

    public static object Prepare(string scenario)
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode &&
            !Environment.GetCommandLineArgs().Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"),
            "Expected Edit Mode without a command-line override.");
        Require(scenario is "lessons" or "story" or "story-en" or "empty" or "washer" or "washer-en" or "washer-poor", "Unknown scenario.");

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
        if (scenario is "story" or "story-en")
        {
            state["hasSold"] = true;
            state["cash"] = 100;
            state["story"] = 3;
            state["readTraderLessons"] = 3;
            ((JArray)state["home"]).Add(new JObject { ["key"] = "turntable-rp07", ["expedition"] = 3 });
        }
        else if (scenario is "washer" or "washer-en" or "washer-poor")
        {
            state["format"] = 8;
            state["cash"] = scenario == "washer-poor" ? 999 : 1200;
            state["home"] = JArray.FromObject(new[]
            {
                new { expedition = 1, key = "lamp-intact", brandId = "filipych", dirt = 1, work = 2 },
                new { expedition = 2, key = "lamp-intact", brandId = "filipych", dirt = 2, work = 0 },
                new { expedition = 3, key = "radio-a", brandId = "nasvyasi", dirt = 0, work = 0 },
                new { expedition = 4, key = "radio-a", brandId = "radioolly", dirt = 0, work = 0 },
                new { expedition = 4, key = "plug-a", brandId = "", dirt = 0, work = 0 }
            });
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
        Environment.SetEnvironmentVariable(Locale, scenario is "empty" or "story-en" or "washer-en" ? "en" : "ru");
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
            if (phase == "washer-resume")
            {
                await VerifyWasherResume();
                return new { phase, locale, checks, frame = Time.frameCount, width = Screen.width, height = Screen.height };
            }
            if (phase == "lessons")
            {
                Check(SceneManager.GetActiveScene().name == "Home", "Format 6 loads into Home.");
                await Tap(Key.T);
            }

            await WaitFor(() => SceneManager.GetActiveScene().name == "Trader" &&
                Object.FindAnyObjectByType<SettlementSession>(), "Trader");
            await Tap(Key.F);
            ReadConversation();
            Check(dialogue.isActiveAndEnabled &&
                !Object.FindAnyObjectByType<SearchHud>().GetComponentInChildren<ExpeditionView>(true).isActiveAndEnabled,
                "F opens conversation and hides stock.");
            Check(Label(Buttons()[0]) == strings[Sell] &&
                EventSystem.current.currentSelectedGameObject == Buttons()[0].gameObject, "Sale is first and focused.");
            Canvas.ForceUpdateCanvases();
            var label = Buttons()[0].GetComponentInChildren<Text>();
            Check(label.preferredWidth <= label.rectTransform.rect.width, "Localized sale label fits.");

            switch (phase)
            {
                case "lessons":
                    Check(ChoicesAre(Sell, Selling, Carrying, Request, Washer), "Both lessons start visible and the locked tag stays hidden.");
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
                    Check(ChoicesAre(Sell, Selling, Carrying, Request, Washer), "The failed lesson is still available.");
                    await Choose(Selling);
                    Check(AnswerContains("dialogue.trade.reply") && Revision() == ++revision && ReadFlags() == 1,
                        "Reading the sales lesson commits one revision with only its flag.");
                    await Tap(Key.Escape);
                    Check(ChoicesAre(Sell, Carrying, Request, Washer), "Back removes the sales lesson immediately.");
                    Check(EventSystem.current.currentSelectedGameObject == Buttons()[0].gameObject,
                        "Back focuses an available topic after the list shrinks.");
                    await Choose(Carrying);
                    Check(AnswerContains("dialogue.backpack.reply") && Revision() == ++revision && ReadFlags() == 3,
                        "Reading the carrying lesson commits its own flag.");
                    await Tap(Key.Escape);
                    Check(ChoicesAre(Sell, Request, Washer), "Only repeatable topics remain in the same conversation.");
                    await Tap(Key.Escape);
                    await Tap(Key.DownArrow);
                    await Tap(Key.F);
                    Check(ChoicesAre(Sell, Request, Washer), "Reopening does not bring either lesson back.");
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
                    Check(ChoicesAre(Sell, Request, Washer) && ReadFlags() == 3 && (int)Read(slot)["format"] == 8,
                        "Neither lesson returns after reloading the saved format 8 slot.");
                    await Choose(Request);
                    Check(AnswerContains("quest.condition") && Visible("dialogue.turntable.accept"),
                        "The first sale unlocks the existing RP-07 offer, even after reloading.");
                    break;
                case "story":
                    Check(ChoicesAre(Sell, Request, Washer, Tag), "Known tag facts expose the story topic alongside sale and RP-07.");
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
                    var trained = Read(slot);
                    Check(AnswerContains("skill.recognition.learned") && trained["learnedSkills"].Count() == 1 &&
                        (bool?)trained["hasAutoWasher"] != true, "The appraisal lesson saves once without unlocking brand color.");
                    var lessonText = reply.content.Find("Answer").GetComponent<Text>();
                    Canvas.ForceUpdateCanvases();
                    Check(lessonText.preferredHeight <= lessonText.rectTransform.rect.height + 1f,
                        "The full localized appraisal lesson fits the reply.");
                    await Tap(Key.Escape);
                    await Choose(Request);
                    Check(AnswerContains("skill.recognition.learned") && !Visible("skill.recognition.confirm"),
                        "The skill confirmation is absent on repeat.");
                    await Tap(Key.Escape);
                    await Tap(Key.Escape);
                    await Tap(Key.E);
                    await WaitFor(() => Visible("home.title"), "Home with the presented turntable");
                    var turntableIndex = Read(slot)["home"].TakeWhile(item => (string)item["key"] != "turntable-rp07").Count();
                    for (var index = 0; index < turntableIndex; index++)
                        await Tap(Key.DownArrow);
                    await Tap(Key.B);
                    FitInspection(locale == "en" ? "Technoshik" : "Техношик");
                    Check(InspectionDetail().text.EndsWith(strings["bench.specialist"]) &&
                        !InspectionDetail().text.Contains(strings["item.turntable-rp07.saleCondition"]),
                        "Inspection after the lesson still conceals the hidden turntable defect.");
                    break;
                case "empty":
                    var before = File.ReadAllText(slot);
                    await Choose(Sell);
                    Check(dialogue.isActiveAndEnabled && AnswerContains("home.empty") && !Visible("sale.title"),
                        "An empty English slot still offers Sell finds and explains why there is no quote.");
                    await Tap(Key.Escape);
                    Check(ChoicesAre(Sell, Selling, Carrying, Request, Washer) && File.ReadAllText(slot) == before,
                        "Back returns to all topics without editing the empty slot.");
                    break;
                case "washer-poor":
                    var insufficient = File.ReadAllText(slot);
                    await Choose(Washer);
                    Check(AnswerContains("trade.insufficient") && !Visible("washer.buy"),
                        "999 roubles cannot buy the washer.");
                    await Tap(Key.Enter);
                    Check(File.ReadAllText(slot) == insufficient, "The unaffordable purchase does not write.");
                    break;
                case "washer":
                    await VerifyWasherPurchase();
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

        void ReadConversation()
        {
            dialogue = Object.FindAnyObjectByType<SearchHud>().GetComponentInChildren<TraderDialogueView>(true);
            panel = dialogue.transform.Find("Panel");
            reply = panel.Find("Reply").GetComponent<ScrollRect>();
        }

        async Task VerifyWasherPurchase()
        {
            await Tap(Key.Escape);
            await Tap(Key.E);
            await WaitFor(() => Visible("home.title"), "Home before purchase");
            Check(!Visible("washer.open"), "Home has no washer entry before purchase.");
            await Tap(Key.B);
            FitInspection(locale == "en" ? "Filipych" : "Филипыч");
            await Tap(Key.Escape);
            await Tap(Key.T);
            await WaitFor(() => Visible("trader.title"), "Trader");
            await Tap(Key.F);
            ReadConversation();

            var revision = Revision();
            await Choose(Washer);
            Check(AnswerContains("washer.offer") && Visible("washer.buy") &&
                reply.content.Find("Answer").GetComponent<Text>().text.Contains("1000 ₽") && Revision() == revision,
                "The trader shows the 1000 rouble offer and waits for confirmation.");
            using (BlockWrite())
            {
                await Tap(Key.Enter);
                Check(AnswerContains("trade.saveFailed") && Revision() == revision &&
                    (long)Read(slot)["cash"] == 1200 && (bool?)Read(slot)["hasAutoWasher"] != true,
                    "A failed purchase leaves price, wallet and ownership unchanged.");
            }
            await Tap(Key.Enter);
            Check((bool)Read(slot)["hasAutoWasher"] && (long)Read(slot)["cash"] == 200 && Revision() == ++revision,
                "One confirmed purchase records ownership and deducts 1000 roubles in one revision.");
            await Tap(Key.F);
            Check(!Visible(Washer) && Revision() == revision, "The owned washer cannot be purchased again.");
            await Tap(Key.Escape);
            await Tap(Key.E);
            await WaitFor(() => Visible("washer.open"), "Washer entry at home");
            await Tap(Key.B);
            FitInspection(locale == "en" ? "<color=#CAB0FB>Filipych</color>" : "<color=#CAB0FB>Филипыч</color>");
            await Tap(Key.Escape);
            await Tap(Key.DownArrow);
            await Tap(Key.DownArrow);
            await Tap(Key.B);
            FitInspection(locale == "en" ? "<color=#9DD8FF>Nasvyasi</color>" : "<color=#9DD8FF>На связи</color>");
            await Tap(Key.Escape);
            await Tap(Key.DownArrow);
            await Tap(Key.B);
            FitInspection(locale == "en" ? "<color=#AADF9A>Radioolly</color>" : "<color=#AADF9A>Радиолли</color>");
            VerifyTierFiveAndUnreadable();
            await Tap(Key.Escape);
            await Tap(Key.DownArrow);
            await Tap(Key.B);
            FitInspection(strings["item.plug-a.condition"]);
            await Tap(Key.Escape);
            Check(!Visible("skill.recognition.learned"), "The purchase does not present the RP-07 lesson.");

            revision = Revision();
            await Tap(Key.M);
            Check(Visible(Washer) && !Visible("washer.load"), "The empty selection cannot start a cycle.");
            await Tap(Key.Space);
            await Tap(Key.DownArrow);
            await Tap(Key.Space);
            FitText("washer.load");
            using (BlockWrite())
            {
                await Tap(Key.Enter);
                Check(Visible("trade.saveFailed") && Revision() == revision && Read(slot)["home"].Count() == 5,
                    "A rejected load leaves both items in stock and selection available.");
            }
            await Tap(Key.Enter);
            var active = Read(slot);
            var delay = (long)active["washerReadyUtcTicks"] - (long)active["utcTicks"];
            Check(Visible("washer.running") && !Visible("washer.collect") && Revision() == ++revision &&
                active["washerLoad"].Count() == 2 && active["home"].Count() == 3 &&
                delay > TimeSpan.TicksPerSecond * 19 / 10 && delay <= TimeSpan.TicksPerSecond * 2,
                "One operation loads both dirty items and sets a two-second cycle.");
            await Tap(Key.Enter);
            Check(Revision() == revision, "Enter cannot collect a batch before the cycle is ready.");
            await WaitFor(() => Visible("washer.collect"), "ready batch");
            FitText("washer.collect");
        }

        async Task VerifyWasherResume()
        {
            await WaitFor(() => Visible("washer.open"), "paid washer after Continue");
            var revision = Revision();
            Check(Read(slot)["washerLoad"].Count() == 2 && Read(slot)["home"].Count() == 3, "The batch survives restarting Play Mode.");
            await Tap(Key.M);
            Check(Visible("washer.ready") && Visible("washer.collect"), "An elapsed cycle opens ready to collect.");
            using (BlockWrite())
            {
                await Tap(Key.Enter);
                Check(Visible("trade.saveFailed") && Revision() == revision &&
                    Read(slot)["washerLoad"].Count() == 2 && Read(slot)["home"].Count() == 3,
                    "A rejected collection retains the ready batch.");
            }
            await Tap(Key.Enter);
            var collected = Read(slot);
            var lamps = collected["home"].Where(item => (string)item["key"] == "lamp-intact").ToArray();
            Check(Visible("washer.collected") && Revision() == ++revision && lamps.Length == 2 &&
                lamps.All(item => (int)item["dirt"] == 0 && (string)item["brandId"] == "filipych") &&
                lamps.Any(item => (int)item["expedition"] == 1 && (int)item["work"] == 2) &&
                collected["washerLoad"].Count() == 0 && (long)collected["washerReadyUtcTicks"] == 0 &&
                (long)collected["cash"] == 200, "Collection returns both lamps clean and preserves their brands and diagnosis.");
            await Tap(Key.Enter);
            Check(Revision() == revision, "Repeating collection cannot duplicate the batch.");
            await Tap(Key.Escape);
            await Tap(Key.B);
            FitInspection(locale == "en" ? "<color=#9DD8FF>Nasvyasi</color>" : "<color=#9DD8FF>На связи</color>");
        }

        void VerifyTierFiveAndUnreadable()
        {
            const System.Reflection.BindingFlags All = System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Static;
            var session = Object.FindAnyObjectByType<SettlementSession>();
            var type = session.GetType();
            var state = type.GetField("state", All).GetValue(session);
            var localization = type.GetField("strings", All).GetValue(session);
            var catalogType = type.GetField("catalog", All).FieldType;
            var fixture = JObject.Parse(Resources.Load<TextAsset>("LootCatalog").text);
            var radioModel = fixture["models"].Single(item => (string)item["id"] == "sv17");
            ((JArray)radioModel["alternateBrandIds"]).Add("bozz");
            var catalog = catalogType.GetMethod("Parse", All).Invoke(null, new object[] { fixture.ToString(Formatting.None) });
            var radio = catalogType.GetProperty("Item", All).GetValue(catalog, new object[] { "radio-a" });
            var view = Object.FindAnyObjectByType<ItemInspectionView>();
            var show = view.GetType().GetMethod("ShowItem", All);
            show.Invoke(view, new[] { state, localization, radio, "bozz", "" });
            FitInspection(locale == "en" ? "<color=#F6C071>Bozz</color>" : "<color=#F6C071>Бозз</color>");
            radio.GetType().GetField("brandMarkingUnreadable", All).SetValue(radio, true);
            show.Invoke(view, new[] { state, localization, radio, "bozz", "" });
            FitInspection(strings["inspection.unreadableMarking"]);
        }

        FileStream BlockWrite() => File.Open(Path.Combine(folder, "slot.pending"),
            FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        void FitInspection(string firstLine)
        {
            Canvas.ForceUpdateCanvases();
            var detail = InspectionDetail();
            Check(detail.text.Split('\n')[0] == firstLine && detail.preferredHeight <= detail.rectTransform.rect.height + 1,
                "Inspection detail fits with the expected brand style: " + firstLine);
        }
        Text InspectionDetail() => Object.FindAnyObjectByType<SearchHud>().GetComponentsInChildren<Text>()
            .Single(text => text.name == "InspectionDetail");

        void FitText(string key)
        {
            Canvas.ForceUpdateCanvases();
            var text = Object.FindAnyObjectByType<SearchHud>().GetComponentsInChildren<Text>()
                .Single(label => label.text.Contains(strings[key]));
            Check(text.preferredWidth <= text.rectTransform.rect.width + 1 &&
                text.preferredHeight <= text.rectTransform.rect.height + 1, "Washer controls fit: " + key);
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
