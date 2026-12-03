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
using VContainer;
using Object = UnityEngine.Object;

public static class VerifyTierInspection
{
    private const string Root = "Logs/I-430";
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string OldFlag = "TRASH_HUNTER_RECOGNITION";
    private const string RestoreKey = "TrashHunter.I430.Environment";
    private const string Lamp = "lamp-intact";
    private const string Tag = "home-tag";
    private const string Skill = "tier-recognition";
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static object Prepare(string phase)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Prepare fixtures in Edit Mode.");

        if (SessionState.GetString(RestoreKey, "") == "")
            SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
            {
                Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
                Environment.GetEnvironmentVariable(OldFlag), AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
            }));

        var fixture = phase == "resumed-ru" ? "learned-ru" : phase;
        var folder = Path.GetFullPath(Path.Combine(Root, fixture));
        Directory.CreateDirectory(folder);
        var destination = Path.Combine(folder, "slot.json");

        if (phase == "training")
        {
            const string Source = "Logs/I-410/ru-82734a01ecbc43798ac5d4c6341b7a85/slot.json";
            File.Copy(Source, destination);
            File.Copy(Source, Path.Combine(folder, "before.json"));
        }
        else if (phase != "resumed-ru")
        {
            var beforeTraining = Read(Path.Combine(Root, "training", "before.json"));
            var afterTraining = Read(Path.Combine(Root, "training", "slot.json"));
            var search = Read("AgentScripts/Fixtures/i110-pile-measurement.json");
            search["runId"] = beforeTraining["runId"].DeepClone();
            search["held"] = Lamp;
            search["heldInWorld"] = true;
            if (!phase.StartsWith("novice-", StringComparison.Ordinal))
            {
                search["format"] = afterTraining["format"].DeepClone();
                search["learnedSkills"] = afterTraining["learnedSkills"].DeepClone();
            }
            if (phase == "evidence-ru")
            {
                var tag = ((JArray)search["world"]).Single(row => (string)row["key"] == Lamp).DeepClone();
                tag["key"] = Tag;
                ((JArray)search["world"]).Add(tag);
                search["held"] = Tag;
                search["pileGeneratorVersion"] = 3;
                search["hasSold"] = true;
            }
            Write(destination, search);
        }

        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, phase.EndsWith("-en", StringComparison.Ordinal) ? "en" : "ru");
        Environment.SetEnvironmentVariable(OldFlag, phase.StartsWith("novice-", StringComparison.Ordinal) ? "1" : null);
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        return new { phase, folder };
    }

    public static void Restore()
    {
        var saved = SessionState.GetString(RestoreKey, "");
        if (saved == "")
            return;

        var previous = JsonConvert.DeserializeObject<string[]>(saved);
        Environment.SetEnvironmentVariable(SaveDir, previous[0]);
        Environment.SetEnvironmentVariable(Locale, previous[1]);
        Environment.SetEnvironmentVariable(OldFlag, previous[2]);
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous[3])
            ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous[3]);
        SessionState.EraseString(RestoreKey);
    }

    public static async Task<object> Run(string phase)
    {
        var directory = Environment.GetEnvironmentVariable(SaveDir);
        var locale = Environment.GetEnvironmentVariable(Locale);
        if (!Application.isPlaying || directory == null ||
            !directory.StartsWith(Path.GetFullPath(Root) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Start Play Mode with an isolated I-430 slot.");

        var slot = Path.Combine(directory, "slot.json");
        var checks = new List<string>();
        var training = phase == "training";
        await Wait.Until(() => training ? Object.FindAnyObjectByType<SettlementSession>() != null :
            Object.FindAnyObjectByType<SearchSession>() != null, because: "the resumed scene loaded");
        await Frames();

        var state = Object.FindAnyObjectByType<SearchSceneScope>().Container.Resolve<GameState>();
        var hud = Object.FindAnyObjectByType<SearchHud>();
        var loaded = Read(slot);
        var settings = InputSystem.settings;
        var previousBackground = settings.backgroundBehavior;
        var previousInput = settings.editorInputBehaviorInPlayMode;
        var previousKeyboard = Keyboard.current;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;

        try
        {
            Check(state.Error == null && state.RecoveryNotice == null && (bool)Property(state, "ResumePending"),
                "Startup loads the expected primary autoslot and offers Continue.");
            await Tap(Key.Enter);
            Check(!(bool)Property(state, "ResumePending"), "Enter continues the autoslot.");

            if (training)
            {
                Check(state.Location == RunLocation.Trader && !Recognizes(state) &&
                    state.Quests.TryGetProgress("trader-turntable", out var step) && step == "",
                    "The completed RP-07 request is available at the trader with an empty skill list.");
                var lamp = state.Home.Single(item => item.key == Lamp && item.expedition == 1);
                var oldPrice = state.Quote(lamp).Price;
                await Tap(Key.F);
                var dialogue = hud.GetComponentInChildren<TraderDialogueView>(true);
                Check(dialogue.gameObject.activeSelf, "F opens the trader dialogue.");
                Submit(dialogue.GetComponentsInChildren<Button>().Single(button =>
                    button.GetComponentInChildren<Text>().text == "Поручение о РП-07"));
                Submit(dialogue.GetComponentsInChildren<Button>().Single(button => button.name == "Confirm"));
                var trained = Read(slot);
                var newPrice = state.Quote(lamp).Price;
                Check(Recognizes(state) && trained["learnedSkills"].Values<string>().SequenceEqual(new[] { Skill }) &&
                    (int)trained["revision"] == (int)loaded["revision"] + 1,
                    "The actual training confirmation commits the skill in one revision.");
                Check(oldPrice == 42 && newPrice == oldPrice && JToken.DeepEquals(loaded["home"], trained["home"]),
                    "The same expedition-1 SV-04 and stock are unchanged; the quote is still 42 RUB.");
                return new { phase, locale, checks, oldPrice, newPrice };
            }

            var evidence = phase == "evidence-ru";
            var learned = !phase.StartsWith("novice-", StringComparison.Ordinal);
            var key = evidence ? Tag : Lamp;
            var session = Object.FindAnyObjectByType<SearchSession>();
            var held = (SearchItem)Field(session, "held");
            var inspection = hud.GetComponentInChildren<ItemInspectionView>(true);
            var title = inspection.transform.Find("InspectionTitle").GetComponent<Text>();
            var detail = inspection.transform.Find("InspectionDetail").GetComponent<Text>();
            var slotBytes = File.ReadAllText(slot);
            Check(Recognizes(state) == learned && state.HeldItemId == key && held.IsHeld &&
                state.Expedition == 1 && (string)loaded["held"] == key &&
                (string)loaded["runId"] == (string)Read(Path.Combine(Root, "training", "before.json"))["runId"],
                "The restored hand matches the run, expedition and item key of the controlled sample.");
            if (!evidence)
            {
                var baseline = Read(Path.Combine(Root, "novice-ru", "initial.json"));
                Check(JToken.DeepEquals(loaded["world"], baseline["world"]) || phase == "resumed-ru" &&
                    WorldContents(loaded).SequenceEqual(WorldContents(baseline)),
                    "The search snapshot preserves the item identities and loot composition.");
            }
            Check(!inspection.gameObject.activeSelf, "The inspection title stays hidden outside inspection.");
            await Tap(Key.Tab);
            Check(hud.Bag.gameObject.activeSelf && !inspection.gameObject.activeSelf &&
                !hud.Bag.GetComponentsInChildren<Text>().Any(text => text.text.Contains("Тир") || text.text.Contains("Tier")),
                "The bag shows no tier before the separate inspection.");
            await Tap(Key.Q);
            var expected = evidence ? "Домашняя метка  ·  Тир 1" : locale == "en" ?
                learned ? "Folding lamp  ·  Tier 3" : "Folding lamp" :
                learned ? "Складная лампа  ·  Тир 3" : "Складная лампа";
            Canvas.ForceUpdateCanvases();
            Check(inspection.gameObject.activeSelf && title.text == expected &&
                title.preferredWidth <= title.rectTransform.rect.width + 1 &&
                title.preferredHeight <= title.rectTransform.rect.height + 1,
                "The localized inspection title and its full text fit the existing panel.");
            if (evidence)
            {
                var front = detail.text;
                await Tap(Key.R);
                Check(title.text == expected && detail.text != front && (int)Read(slot)["story"] == 3,
                    "Both tag faces record their clues and keep the learned tier in the title.");
            }
            else
            {
                Check(detail.text == (locale == "en" ? "The hinge tab is intact. The diffuser sits flush." :
                    "Ушко крепления целое. Рассеиватель прилегает к корпусу.") &&
                    File.ReadAllText(slot) == slotBytes, "The visible condition is unchanged and inspection performs no write.");
            }
            var observedTitle = title.text;
            await Tap(Key.Tab);
            Check(!inspection.gameObject.activeSelf && hud.Bag.gameObject.activeSelf,
                "Returning to the bag removes the inspection title.");
            return new { phase, locale, checks, title = observedTitle, screen = $"{Screen.width}x{Screen.height}" };
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            if (previousKeyboard?.added == true)
                previousKeyboard.MakeCurrent();
            settings.backgroundBehavior = previousBackground;
            settings.editorInputBehaviorInPlayMode = previousInput;
        }

        async Task Tap(Key key)
        {
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            await Frames();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames();
        }

        void Check(bool result, string message)
        {
            if (!result)
                throw new InvalidOperationException(string.Join("\n", checks.Append("FAILED: " + message)));
            checks.Add(message);
        }
    }

    private static JObject Read(string path) => JObject.Parse((string)JObject.Parse(File.ReadAllText(path))["payload"]);

    private static void Write(string path, JObject snapshot)
    {
        var payload = snapshot.ToString(Formatting.None);
        using var checksum = SHA256.Create();
        File.WriteAllText(path, new JObject
        {
            ["payload"] = payload,
            ["checksum"] = Convert.ToBase64String(checksum.ComputeHash(Encoding.UTF8.GetBytes(payload)))
        }.ToString(Formatting.None));
        File.Copy(path, Path.Combine(Path.GetDirectoryName(path), "initial.json"));
    }

    private static IEnumerable<string> WorldContents(JObject snapshot) =>
        snapshot["world"].Select(row => $"{row["key"]}/{(int?)row["dirt"] ?? 0}/{row["package"]}/{row["opened"]}/{row["packed"]}");

    private static object Property(object target, string name) => target.GetType().GetProperty(name, Instance).GetValue(target);
    private static object Field(object target, string name) => target.GetType().GetField(name, Instance).GetValue(target);
    private static bool Recognizes(GameState state) =>
        (bool)typeof(GameState).GetMethod("HasLearnedSkill", Instance).Invoke(state, new object[] { Skill });

    private static void Submit(Button target)
    {
        EventSystem.current.SetSelectedGameObject(target.gameObject);
        ExecuteEvents.Execute(target.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
    }

    private static async Task Frames()
    {
        var frame = Time.frameCount + 4;
        await Wait.Until(() => Time.frameCount >= frame);
    }
}
