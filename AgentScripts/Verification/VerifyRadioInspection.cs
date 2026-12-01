using System.IO;
using System.Reflection;
using TrashHunter;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using VContainer;

var folder = Environment.GetEnvironmentVariable("TRASH_HUNTER_EDITOR_SAVE_DIR");
if (!Application.isPlaying || !Path.IsPathRooted(folder ?? "") || !folder.Contains("U030"))
    throw new InvalidOperationException("Start Play Mode with an isolated U030 save directory.");
var scope = Object.FindAnyObjectByType<SearchSceneScope>();
var state = scope.Container.Resolve<GameState>();
var session = Object.FindAnyObjectByType<SearchSession>();
var hud = Object.FindAnyObjectByType<SearchHud>();
var inspection = hud.GetComponentInChildren<ItemInspectionView>(true);
const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
var hints = (UnityEngine.UI.Text)typeof(SearchHud).GetField("controls", fields).GetValue(hud);
var items = Object.FindObjectsByType<SearchItem>(FindObjectsInactive.Include).ToDictionary(item => item.Id);
var previousKeyboard = Keyboard.current;
var keyboard = InputSystem.AddDevice<Keyboard>();
var settings = InputSystem.settings;
var background = settings.backgroundBehavior;
var editorInput = settings.editorInputBehaviorInPlayMode;
settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
keyboard.MakeCurrent();
var checks = new List<string>();
var slot = Path.Combine(folder, "slot.json");
var english = Environment.GetEnvironmentVariable("TRASH_HUNTER_LOCALE") == "en";
try
{
    await Frames(3);
    if (hud.Expedition.gameObject.activeSelf)
        await Press(Key.Enter);
    Check(!hud.Expedition.gameObject.activeSelf, "Search is active and frames advance");
    if (!state.HasBag)
        Check((bool)typeof(GameState).GetMethod("EquipBag", fields).Invoke(state, null), "Fixture equipped the bag");
    await Inspect("radio-a");
    var radio = items["radio-a"];
    var knob = Part(radio, "Tuning_Knob_REMOVABLE");
    var rest = knob.localRotation;
    var audio = radio.GetComponentInChildren<AudioSource>();
    var original = File.ReadAllText(slot);
    Check(hints.text.Contains(english ? "Tune" : "Настроить") && hints.text.Contains("\nQ / Esc") &&
        hints.text.Contains("Tab") && hints.preferredHeight <= hints.rectTransform.rect.height,
        "Localized tuning hint fits in the HUD");
    for (var step = 0; step < 3; step++)
    {
        await Press(Key.RightArrow);
        Check(!audio.isPlaying, "No signal outside the station");
    }
    Check(Mathf.Abs(Quaternion.Angle(rest, knob.localRotation) - 45f) < 0.1f, "Pointer rotates separately by 45 degrees");
    var frame = Time.frameCount;
    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.RightArrow));
    await Wait.Until(() => audio.isPlaying || Time.frameCount >= frame + 12);
    Check(audio.isPlaying && audio.clip.length == .25f, "Entering the station starts a quarter-second signal");
    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
    await Frames(2);
    await Wait.Until(() => !audio.isPlaying);
    Check(original == File.ReadAllText(slot), "Tuning does not write to the autoslot");
    if (!english)
    {
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, "radio.png"));
        await Frames(5);
    }
    await Press(Key.Q);
    Check(!inspection.gameObject.activeSelf && knob == null, "Closing inspection restores the original representation");
    await Press(Key.Q);
    Check(Quaternion.Angle(Part(radio, "Tuning_Knob_REMOVABLE").localRotation, rest) < 0.1f,
        "Reopening inspection resets the tuning");
    await Press(Key.Q);
    typeof(SearchSession).GetMethod("ReleaseHand", fields).Invoke(session, new object[] { true });
    Check(state.HeldItemId == null, "Fixture released the intact radio");
    await Inspect("radio-b");
    var broken = items["radio-b"];
    Check(!Part(broken, "Tuning_Knob_REMOVABLE").gameObject.activeSelf &&
        Part(broken, "Tuning_Spindle").gameObject.activeInHierarchy, "Missing knob leaves the spindle visible");
    await Press(Key.RightArrow);
    Check(broken.GetComponentInChildren<AudioSource>() == null && !hints.text.Contains(english ? "Tune" : "Настроить"),
        "Tuning and its hint are absent on the broken radio");
    await Press(Key.Tab);
    Check(hud.Bag.gameObject.activeSelf && !inspection.gameObject.activeSelf, "Tab closes the radio inspection and opens the bag");
    return new { english, checks };
}
finally
{
    InputSystem.RemoveDevice(keyboard);
    if (previousKeyboard?.added == true) previousKeyboard.MakeCurrent();
    settings.backgroundBehavior = background;
    settings.editorInputBehaviorInPlayMode = editorInput;
}

async Task Inspect(string id)
{
    typeof(SearchSession).GetMethod("TakeInHand", fields).Invoke(session, new object[] { items[id] });
    Check(state.HeldItemId == id, $"Fixture took {id}");
    typeof(SearchSession).GetField("awaitingGrip", fields).SetValue(session, true);
    await Press(Key.Q);
    Check(inspection.gameObject.activeSelf, $"Q opens {id} in the running search scene");
}

async Task Press(Key key)
{
    InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
    await Frames(2);
    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
    await Frames(2);
}

async Task Frames(int count)
{
    var until = Time.frameCount + count;
    await Wait.Until(() => Time.frameCount >= until);
}

void Check(bool passed, string description)
{
    if (!passed) throw new InvalidOperationException(string.Join("\n", checks.Append("FAILED: " + description)));
    checks.Add(description);
}

Transform Part(SearchItem item, string name) => item.transform.Cast<Transform>().Last()
    .GetComponentsInChildren<Transform>(true).Single(part => part.name == name);