using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Newtonsoft.Json;
using TrashHunter;
using Unity.Pipeline.Scripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class VerifyTraderDialogue
{
    private const string SlotVariable = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string LocaleVariable = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.I270.Environment";

    public static object Prepare(string locale)
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode && locale is "ru" or "en" &&
            Array.IndexOf(Environment.GetCommandLineArgs(), "-trash-hunter-save-dir") < 0 &&
            Array.IndexOf(Environment.GetCommandLineArgs(), "-trash-hunter-locale") < 0,
            "Prepare the isolated slot in Edit Mode with no command-line override.");

        var startup = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        Require(startup != null, "Startup must be present.");
        if (SessionState.GetString(RestoreKey, "") == "")
            SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
            {
                Environment.GetEnvironmentVariable(SlotVariable),
                Environment.GetEnvironmentVariable(LocaleVariable),
                AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
            }));

        var folder = Path.GetFullPath($"Logs/I-270/{locale}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        File.Copy("AgentScripts/Fixtures/i190-trader-start.json", Path.Combine(folder, "slot.json"));
        Environment.SetEnvironmentVariable(SlotVariable, folder);
        Environment.SetEnvironmentVariable(LocaleVariable, locale);
        EditorSceneManager.playModeStartScene = startup;
        return new { folder, locale };
    }

    public static void Restore()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Stop the verification Play Mode first.");
        var previous = SessionState.GetString(RestoreKey, "");
        if (previous == "")
            return;

        var values = JsonConvert.DeserializeObject<string[]>(previous);
        Environment.SetEnvironmentVariable(SlotVariable, values[0]);
        Environment.SetEnvironmentVariable(LocaleVariable, values[1]);
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(values[2]) ? null
            : AssetDatabase.LoadAssetAtPath<SceneAsset>(values[2]);
        SessionState.EraseString(RestoreKey);
    }

    public static async Task<object> Run(string display)
    {
        var folder = Environment.GetEnvironmentVariable(SlotVariable);
        var russian = Environment.GetEnvironmentVariable(LocaleVariable) == "ru";
        Require(Application.isPlaying && folder != null &&
            folder.StartsWith(Path.GetFullPath("Logs/I-270") + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase), "Start Play Mode on the isolated slot.");
        await Wait.Until(() => Object.FindAnyObjectByType<SettlementSession>() != null, because: "Trader scene");
        await Frames();

        var settlement = Object.FindAnyObjectByType<SettlementSession>();
        var hud = Object.FindAnyObjectByType<SearchHud>();
        var view = hud.GetComponentInChildren<TraderDialogueView>(true);
        var window = view.transform.Find("Panel");
        var choices = window.Find("Topics");
        var footer = window.Find("BackOrEnd").GetComponent<Button>();
        var scroll = window.Find("Reply").GetComponent<ScrollRect>();
        var answer = scroll.content.Find("Answer").GetComponent<Text>();
        var question = scroll.content.Find("Question").GetComponent<Text>();
        var events = EventSystem.current;
        var checks = new List<string>();
        var primary = Path.Combine(folder, "slot.json");
        var backup = Path.Combine(folder, "slot.backup.json");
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
            Check(Object.FindObjectsByType<EventSystem>().Length == 1 &&
                events.currentInputModule is InputSystemUIInputModule && hud.GetComponent<GraphicRaycaster>() != null,
                "Trader has one EventSystem with an Input System module and a HUD raycaster.");
            Check(Mode() == "Continue" && !view.gameObject.activeInHierarchy, "Dialogue is hidden on Continue.");
            await Tap(Key.Enter);
            var before = CaptureSlot();
            Check(Mode() == "Trader" && StockAction().Contains(russian ? "Поговорить" : "Talk"),
                "Stock shows the localized F entry before the first sale.");

            await Tap(Key.F);
            var buttons = choices.GetComponentsInChildren<Button>().ToArray();
            Check(Mode() == "Dialogue" && !hud.Expedition.gameObject.activeInHierarchy && buttons.Length == 3 &&
                events.currentSelectedGameObject == buttons[0].gameObject,
                "F opens the topics with keyboard focus on the first.");
            Canvas.ForceUpdateCanvases();
            var hint = window.Find("NavigationHint").GetComponent<Text>();
            Check(hint.text.Contains(russian ? "Открыть" : "Open") &&
                hint.preferredWidth <= hint.rectTransform.rect.width, "The localized keyboard hint fits.");
            await Tap(Key.DownArrow);
            Check(events.currentSelectedGameObject == buttons[1].gameObject, "Down selects the second topic.");
            await Tap(Key.Enter);
            Check(scroll.isActiveAndEnabled && events.currentSelectedGameObject == footer.gameObject &&
                question.text == (russian ? "Как унести больше вещей?" : "How can I carry more?") &&
                answer.text.Contains("3 × 3"), "Enter opens the correct localized reply and focuses Back.");
            await Tap(Key.Escape);
            Check(!scroll.isActiveAndEnabled && events.currentSelectedGameObject == buttons[1].gameObject,
                "Escape returns to topics and restores the selected topic.");
            await Tap(Key.E);
            Check(Mode() == "Dialogue" && settlement != null, "The modal suppresses the stock travel key.");

            await Click(buttons[0].GetComponent<RectTransform>());
            Check(scroll.isActiveAndEnabled &&
                question.text == (russian ? "Как продать находку?" : "How do I sell a find?") &&
                answer.text.Length > 350 &&
                answer.text.EndsWith(russian ? "как есть." : "as it is.", StringComparison.Ordinal),
                "Mouse selects the long reply in the chosen locale.");
            Canvas.ForceUpdateCanvases();
            var viewportSize = scroll.viewport.rect.size;
            var bodySize = answer.rectTransform.rect.size;
            var preferredHeight = answer.preferredHeight;
            Check(viewportSize.x > 0 && viewportSize.y > 0 && bodySize.x > 0 &&
                bodySize.y + 1 >= preferredHeight && scroll.content.rect.height <= viewportSize.y + 1 &&
                answer.cachedTextGenerator.lineCount > 4 && !answer.canvasRenderer.cull,
                "The long reply wraps, and the entire body fits inside the visible viewport.");
            Check(footer.GetComponentInChildren<Text>().preferredWidth < footer.GetComponentInChildren<Text>().rectTransform.rect.width,
                "The Back label fits inside its button.");

            var replyRect = scroll.GetComponent<RectTransform>();
            var originalBottom = replyRect.offsetMin;
            try
            {
                replyRect.offsetMin = new Vector2(originalBottom.x,
                    ((RectTransform)replyRect.parent).rect.height + replyRect.offsetMax.y - 80);
                Canvas.ForceUpdateCanvases();
                await Frames();
                Check(scroll.content.rect.height > scroll.viewport.rect.height, "The reduced viewport requires scrolling.");
                await Tap(Key.PageDown);
                Check(scroll.verticalNormalizedPosition < 0.75f, "Page Down scrolls an overflowing reply.");
                await Tap(Key.PageUp);
                Check(scroll.verticalNormalizedPosition > 0.99f, "Page Up returns to the start of the reply.");
            }
            finally
            {
                replyRect.offsetMin = originalBottom;
            }
            Canvas.ForceUpdateCanvases();
            await Click(footer.GetComponent<RectTransform>());
            Check(!scroll.isActiveAndEnabled && events.currentSelectedGameObject == buttons[0].gameObject,
                "Clicking Back returns to topics and restores focus.");
            await Click(footer.GetComponent<RectTransform>());
            Check(Mode() == "Trader" && hud.Expedition.gameObject.activeInHierarchy &&
                !view.gameObject.activeInHierarchy && events.currentSelectedGameObject == null,
                "Clicking End restores stock, hides the window, and clears its keyboard focus.");

            await Tap(Key.F);
            Check(choices.GetComponentsInChildren<Button>().Length == 3, "Reopening does not duplicate topics.");
            await Tap(Key.DownArrow);
            await Tap(Key.DownArrow);
            await Tap(Key.DownArrow);
            await Tap(Key.Enter);
            Check(Mode() == "Trader", "Keyboard End does not send Enter through to the counter.");
            await Tap(Key.Enter);
            Check(Mode() == "Sale", "A separate Enter after closing reaches the stock counter.");
            await Tap(Key.Escape);
            await Tap(Key.F);
            await Tap(Key.Escape);
            Check(Mode() == "Trader" && CaptureSlot() == before, "Escape closes topics and the route does not write the slot.");

            if (display is "reply" or "topics")
            {
                await Tap(Key.F);
                if (display == "reply")
                    await Tap(Key.Enter);
            }
            return new
            {
                passed = checks.Count, checks, display, width = Screen.width, height = Screen.height,
                replyHeight = bodySize.y, viewportHeight = viewportSize.y, preferredHeight
            };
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

        string Mode() => typeof(SettlementSession).GetField("mode", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(settlement).ToString();

        string StockAction() => hud.Expedition.GetComponentsInChildren<Text>().Single(text => text.name == "Actions").text;

        (string primary, string backup) CaptureSlot() =>
            (File.ReadAllText(primary), File.Exists(backup) ? File.ReadAllText(backup) : null);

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
            var position = RectTransformUtility.WorldToScreenPoint(null, target.TransformPoint(target.rect.center));
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
            await Frames();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position }.WithButton(MouseButton.Left));
            await Frames();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
            await Frames();
        }

        void Check(bool condition, string message)
        {
            Require(condition, message);
            checks.Add(message);
        }
    }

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
