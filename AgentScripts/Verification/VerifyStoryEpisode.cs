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
using UnityEngine.UIElements;
using VContainer;
using GameButton = UnityEngine.UI.Button;
using GameText = UnityEngine.UI.Text;
using Object = UnityEngine.Object;

public static class VerifyStoryEpisode
{
    private const string DialoguePath = "Assets/TrashHunter/Resources/TraderDialogue.json";
    private const string StoryPath = "Assets/TrashHunter/Resources/ChapterStory.json";
    private const string Menu = "Tools/Trash Hunter/Story Episode";
    private const string RestoreKey = "TrashHunter.I310.Environment";
    private const string SlotVariable = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string LocaleVariable = "TRASH_HUNTER_LOCALE";
    private const string TopicId = "i310-verify-topic";
    private const int AdditionalTopics = 7;

    public static async Task<object> Prepare()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode &&
            Array.IndexOf(Environment.GetCommandLineArgs(), "-trash-hunter-save-dir") < 0,
            "Prepare in Edit Mode without a command-line slot override.");
        Require(SessionState.GetString(RestoreKey, "") == "", "Restore the previous check first.");
        Require(Window()?.hasUnsavedChanges != true, "Close or save the episode window before the check.");

        var original = File.ReadAllText(DialoguePath);
        var originalStory = File.ReadAllText(StoryPath);
        var originalData = JObject.Parse(original);
        var originalTopics = (JArray)originalData["topics"];
        var tagIndex = originalTopics.ToList().FindIndex(topic => (string)topic["id"] == "trader-home-tag");
        Require(tagIndex >= 0 && originalTopics.Count == 2 &&
            originalTopics[tagIndex]["condition"]["requiresFacts"].Values<string>().Contains("tag-batch"),
            "The check needs the original two topics and their unmodified house-tag requirements.");

        var folder = Path.GetFullPath($"Logs/I-310/{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        File.Copy(DialoguePath, Path.Combine(folder, "TraderDialogue.original.json"));
        var checks = new List<string>();
        EditorWindow window = null;
        string authored = null;
        try
        {
            window = await OpenWindow();
            var root = window.rootVisualElement;
            root.Q<PopupField<int>>("topic").value = tagIndex;
            var requiresBatch = root.Q<Toggle>("requiresFacts-tag-batch");
            Require(requiresBatch.value, "The window reads the existing condition.");
            requiresBatch.value = false;
            Check(window.hasUnsavedChanges && File.ReadAllText(DialoguePath) == original,
                "Changing the condition updates the draft only.");

            for (var i = 1; i <= AdditionalTopics; i++)
            {
                Click(root, "new-topic");
                if (i == 1)
                {
                    Click(root, "save");
                    Check(root.Q<HelpBox>("status").messageType == HelpBoxMessageType.Error &&
                        window.hasUnsavedChanges && File.ReadAllText(DialoguePath) == original,
                        "Saving an incomplete topic keeps its draft and the original catalog.");
                }
                var last = i == AdditionalTopics;
                root.Q<TextField>("id").value = last ? TopicId : $"i310-verify-overflow-{i}";
                root.Q<TextField>("textKey").value = last ? "story.batch" : "story.recorder";
                root.Q<TextField>("replyKey").value = "story.batch";
                root.Q<TextField>("confirmKey").value = "dialogue.homeTag.ask";
                root.Q<TextField>("failureKey").value = "dialogue.homeTag.saveFailed";
                root.Q<Toggle>("requiresFacts-house-address").value = true;
                root.Q<DropdownField>("grantsFact").value = last ? "tag-batch" : "recorder-batch";
            }

            File.AppendAllText(DialoguePath, "\n");
            try
            {
                Click(root, "save");
                Check(root.Q<HelpBox>("status").text.Contains("изменился на диске") &&
                    window.hasUnsavedChanges && File.ReadAllText(DialoguePath) == original + "\n",
                    "A concurrent file edit is preserved and the window keeps its draft.");
            }
            finally
            {
                RestoreCatalog(folder);
            }

            Click(root, "save");
            var saved = File.ReadAllText(DialoguePath);
            if (saved != original)
                authored = saved;
            Check(!window.hasUnsavedChanges && root.Q<HelpBox>("status").messageType == HelpBoxMessageType.Info,
                "Save writes and imports the topic catalog.");
            var topics = (JArray)JObject.Parse(saved)["topics"];
            Check(topics.Count == originalTopics.Count + AdditionalTopics &&
                JToken.DeepEquals(topics[0], originalTopics[0]) &&
                JToken.DeepEquals(topics[tagIndex]["condition"]["requiresFacts"], new JArray("house-address")) &&
                File.ReadAllText(StoryPath) == originalStory,
                "Only the requested topic changes were saved and the story fact file is byte-identical.");

            window.Close();
            window = await OpenWindow();
            root = window.rootVisualElement;
            root.Q<PopupField<int>>("topic").value = tagIndex;
            Check(!root.Q<Toggle>("requiresFacts-tag-batch").value &&
                root.Q<Toggle>("requiresFacts-house-address").value,
                "A new window reloads the edited condition.");
            root.Q<PopupField<int>>("topic").value = topics.Count - 1;
            Check(root.Q<TextField>("id").value == TopicId &&
                root.Q<DropdownField>("grantsFact").value == "tag-batch" &&
                root.Q<Toggle>("requiresFacts-house-address").value && !window.hasUnsavedChanges,
                "A new window reloads the added topic, its condition, and the fact reference.");

            WriteSlot(folder);
            SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
            {
                folder, authored, Environment.GetEnvironmentVariable(SlotVariable),
                Environment.GetEnvironmentVariable(LocaleVariable),
                AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
            }));
            Environment.SetEnvironmentVariable(SlotVariable, folder);
            Environment.SetEnvironmentVariable(LocaleVariable, "ru");
            EditorSceneManager.playModeStartScene =
                AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
            return new { passed = checks.Count, checks, folder };
        }
        catch
        {
            if (window != null && window.hasUnsavedChanges)
                window.DiscardChanges();
            window?.Close();
            if (authored != null && File.ReadAllText(DialoguePath) == authored)
                RestoreCatalog(folder);
            throw;
        }

        void Check(bool condition, string message)
        {
            Require(condition, message);
            checks.Add(message);
        }
    }

    public static async Task<object> Run()
    {
        var restore = Settings();
        Require(Application.isPlaying && restore != null && restore[0] == Environment.GetEnvironmentVariable(SlotVariable),
            "Prepare the isolated editor check before entering Play Mode.");
        var slot = Path.Combine(restore[0], "slot.json");
        await Wait.Until(() => Object.FindAnyObjectByType<SettlementSession>() != null, because: "trader scene");
        await Frames();

        var settlement = Object.FindAnyObjectByType<SettlementSession>();
        var state = settlement.GetComponentInParent<SearchSceneScope>().Container.Resolve<GameState>();
        var panel = Object.FindAnyObjectByType<TraderDialogueView>(FindObjectsInactive.Include).transform.Find("Panel");
        var viewport = (RectTransform)panel.Find("Topics");
        var scroll = viewport.GetComponent<UnityEngine.UI.ScrollRect>();
        var checks = new List<string>();
        var settings = InputSystem.settings;
        var background = settings.backgroundBehavior;
        var inputBehavior = settings.editorInputBehaviorInPlayMode;
        var previousKeyboard = Keyboard.current;
        var previousMouse = Mouse.current;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        keyboard.MakeCurrent();
        mouse.MakeCurrent();
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;

        try
        {
            Check(state.Location == RunLocation.Trader && (int)Payload(File.ReadAllText(slot))["story"] == 1,
                "The isolated format-6 slot starts at the trader with only the address.");
            await Tap(Key.Enter);
            var before = File.ReadAllText(slot);
            var snapshot = JObject.Parse(JsonUtility.ToJson(typeof(GameState)
                .GetProperty("Snapshot", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(state)));
            await Tap(Key.F);
            var buttons = viewport.GetComponentsInChildren<GameButton>();
            Check(buttons.Length == 4 + AdditionalTopics && Label(buttons[3]).Contains("домашней метке"),
                "The edited tag topic and the added topics appear with only the address.");
            Check(scroll.content.rect.height > viewport.rect.height && scroll.verticalNormalizedPosition > 0.99f,
                "The topic viewport starts at the top of an overflowing list.");

            var pointer = Center(viewport);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer });
            await Frames();
            for (var i = 0; i < AdditionalTopics && scroll.verticalNormalizedPosition > 0.01f; i++)
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer, scroll = new Vector2(0, -120) });
                await Frames();
            }
            Check(scroll.verticalNormalizedPosition <= 0.01f, "The mouse wheel reaches the bottom of the topic list.");
            pointer = Center((RectTransform)buttons[^1].transform);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer }
                .WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left));
            await Frames();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer });
            await Frames();
            Check(Confirm().activeInHierarchy && File.ReadAllText(slot) == before,
                "The last topic can be opened with the mouse after scrolling.");
            await Tap(Key.Escape);

            await SelectTopic(buttons[3]);
            Check(Confirm().activeInHierarchy && File.ReadAllText(slot) == before,
                "The edited tag condition opens its confirmation without a write.");
            await Tap(Key.Escape);
            await SelectTopic(buttons[^1]);
            var heading = panel.Find("Reply/Viewport/Content/Question").GetComponent<GameText>();
            Check(Confirm().activeInHierarchy && heading.text == Label(buttons[^1]) &&
                heading.text.Contains("17-Б") && File.ReadAllText(slot) == before,
                "The added topic opens its configured Russian reply and confirmation.");
            await Tap(Key.Enter);
            Check(ExactSave(snapshot, 3) && !Confirm().activeInHierarchy,
                "Confirming the added topic records only its linked fact and one revision.");
            await Tap(Key.Escape);

            await SelectTopic(buttons[3]);
            var withBatch = Payload(File.ReadAllText(slot));
            await Tap(Key.Enter);
            Check(ExactSave(withBatch, 7) && !Confirm().activeInHierarchy,
                "The original topic confirms the lead after the added topic.");
            return new { passed = checks.Count, checks, viewportHeight = viewport.rect.height };
        }
        finally
        {
            settings.backgroundBehavior = background;
            settings.editorInputBehaviorInPlayMode = inputBehavior;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            if (previousKeyboard?.added == true)
                previousKeyboard.MakeCurrent();
            if (previousMouse?.added == true)
                previousMouse.MakeCurrent();
        }

        async Task SelectTopic(GameButton target)
        {
            var buttons = viewport.GetComponentsInChildren<GameButton>();
            var current = Array.FindIndex(buttons, button => button.gameObject == EventSystem.current.currentSelectedGameObject);
            var wanted = Array.IndexOf(buttons, target);
            Require(current >= 0 && wanted >= 0, "Both topics must be in the active list.");
            for (var i = current; i != wanted; i += Math.Sign(wanted - current))
                await Tap(wanted > current ? Key.DownArrow : Key.UpArrow);
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, target.transform);
            Check(EventSystem.current.currentSelectedGameObject == target.gameObject &&
                bounds.min.y >= viewport.rect.yMin - 1 && bounds.max.y <= viewport.rect.yMax + 1,
                $"Keyboard focus reveals topic {wanted + 1} inside the viewport.");
            await Tap(Key.Enter);
        }

        async Task Tap(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            await Frames();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames();
        }

        GameObject Confirm() => panel.Find("Confirm").gameObject;

        bool ExactSave(JObject previous, int facts)
        {
            var next = Payload(File.ReadAllText(slot));
            var expected = (JObject)previous.DeepClone();
            expected["story"] = facts;
            expected["revision"] = (long)previous["revision"] + 1;
            expected["utcTicks"] = next["utcTicks"];
            return JToken.DeepEquals(expected, next);
        }

        void Check(bool condition, string message)
        {
            Require(condition, message);
            checks.Add(message);
        }
    }

    public static object Restore()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Exit the isolated Play session first.");
        var values = Settings();
        if (values == null)
            return new { restored = false };

        Environment.SetEnvironmentVariable(SlotVariable, values[2]);
        Environment.SetEnvironmentVariable(LocaleVariable, values[3]);
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(values[4]) ? null :
            AssetDatabase.LoadAssetAtPath<SceneAsset>(values[4]);
        Require(File.ReadAllText(DialoguePath) == values[1], "The test catalog has independent changes. Inspect before restoring.");
        if (Window() is { hasUnsavedChanges: false } window)
            window.Close();
        RestoreCatalog(values[0]);
        SessionState.EraseString(RestoreKey);
        return new { restored = true };
    }

    private static string[] Settings() => JsonConvert.DeserializeObject<string[]>(SessionState.GetString(RestoreKey, "null"));

    private static void RestoreCatalog(string folder)
    {
        File.Copy(Path.Combine(folder, "TraderDialogue.original.json"), DialoguePath, overwrite: true);
        AssetDatabase.ImportAsset(DialoguePath, ImportAssetOptions.ForceSynchronousImport);
    }

    private static void WriteSlot(string folder)
    {
        var payload = new JObject
        {
            ["format"] = 6, ["runId"] = Guid.NewGuid().ToString("N"), ["revision"] = 1,
            ["utcTicks"] = DateTime.UtcNow.Ticks, ["location"] = (int)RunLocation.Trader,
            ["expedition"] = 2, ["hasBag"] = true, ["world"] = new JArray(),
            ["home"] = new JArray(), ["cash"] = 42, ["hasSold"] = true, ["story"] = 1,
            ["quests"] = new JArray(), ["contacts"] = new JArray()
        }.ToString(Formatting.None);
        using var hash = SHA256.Create();
        var envelope = new JObject
        {
            ["payload"] = payload,
            ["checksum"] = Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(payload)))
        };
        File.WriteAllText(Path.Combine(folder, "slot.json"), envelope.ToString(Formatting.None));
    }

    private static async Task<EditorWindow> OpenWindow()
    {
        Require(EditorApplication.ExecuteMenuItem(Menu), "Could not open the episode editor from its menu.");
        await Wait.Until(() => Window()?.rootVisualElement.Q<Button>("save") != null, because: "episode form");
        return Window();
    }

    private static EditorWindow Window() => Resources.FindObjectsOfTypeAll<EditorWindow>()
        .SingleOrDefault(window => window.GetType().Name == "StoryEpisodeWindow");

    private static void Click(VisualElement root, string name)
    {
        var button = root.Q<Button>(name);
        using var submit = NavigationSubmitEvent.GetPooled();
        submit.target = button;
        button.SendEvent(submit);
    }

    private static JObject Payload(string envelope) => JObject.Parse((string)JObject.Parse(envelope)["payload"]);

    private static string Label(GameButton button) => button.GetComponentInChildren<GameText>().text;

    private static Vector2 Center(RectTransform rect) =>
        RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));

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
