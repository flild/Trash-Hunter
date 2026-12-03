using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using TrashHunter;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using VContainer;
using VContainer.Unity;

const string prefix = "TrashHunter.VerifySaveEditor.";
const string profileKey = "TrashHunter.SaveEditor.ActiveProfile";
const BindingFlags members = BindingFlags.Instance | BindingFlags.NonPublic;
var main = Path.Combine(Application.persistentDataPath, "prototype-editor");
var phase = SessionState.GetInt(prefix + "phase", 0);

switch (phase)
{
    case 0:
        Require(!Application.isPlaying && Environment.GetEnvironmentVariable("TRASH_HUNTER_EDITOR_SAVE_DIR") == null &&
            !Environment.GetCommandLineArgs().Contains("-trash-hunter-save-dir"), "Editor must be stopped without a slot override.");
        SessionState.SetString(prefix + "main", Digest(main));
        SessionState.SetString(prefix + "original", SessionState.GetString(profileKey, ""));
        SessionState.SetString(prefix + "scene", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene) ?? "");
        Require(EditorApplication.ExecuteMenuItem("Tools/Trash Hunter/Save Editor"), "Could not open Save Editor.");
        SessionState.SetInt(prefix + "phase", 1);
        return "Opened Save Editor.";
    case 1:
        Require(Window().rootVisualElement.Q<Button>("play-fresh").enabledInHierarchy, "Fresh action is enabled.");
        SessionState.SetInt(prefix + "phase", 2);
        Require(EditorApplication.ExecuteMenuItem("Tools/Trash Hunter/Start From Scratch"), "Start From Scratch menu failed.");
        return "Requested a clean Play Mode from the menu.";
    case 2:
        var clean = CurrentState();
        var freshFolder = SessionState.GetString(profileKey, "");
        Require(clean.Expedition == 1 && clean.Balance == 0 && !clean.HasBag && clean.Home.Count == 0 && !ResumePending(clean),
            "The clean run starts at expedition one with no cash, bag, stock or Continue screen.");
        Require(!File.Exists(Path.Combine(freshFolder, "slot.json")) && Digest(main) == SessionState.GetString(prefix + "main", ""),
            "Start selected an empty profile and preserved the main autoslot.");
        Require(Window().rootVisualElement.Q<Button>("save") == null, "The editor prevents changes during Play Mode.");
        Require((bool)typeof(GameState).GetMethod("EquipBag", members).Invoke(clean, null), "Picking up the bag writes a test slot.");
        SessionState.SetString(prefix + "fresh", freshFolder);
        SessionState.SetInt(prefix + "phase", 3);
        return "Clean startup checked after advancing frames. Bag saved in the isolated slot.";
    case 3:
        Require(!Application.isPlaying, "Stop Play Mode before editing.");
        Require(Window().rootVisualElement.Q<Label>("summary") != null, "The window reloads after Play Mode.");
        SessionState.SetString(prefix + "freshDigest", Digest(SessionState.GetString(prefix + "fresh", "")));
        Click("copy");
        var copy = SessionState.GetString(profileKey, "");
        Require(copy != SessionState.GetString(prefix + "fresh", "") && Digest(copy) != Digest(main), "Copy gets its own profile.");
        var sourcePayload = Payload(SessionState.GetString(prefix + "fresh", ""));
        Require(JToken.DeepEquals(Payload(copy), sourcePayload), "Copy preserves all snapshot fields.");
        var root = Window().rootVisualElement;
        var cash = root.Q<LongField>("cash");
        cash.value = -1;
        Click("save");
        Require(JToken.DeepEquals(Payload(copy), sourcePayload) && root.Q<HelpBox>("status").messageType == HelpBoxMessageType.Error,
            "An invalid balance leaves the published file intact.");
        cash.value = 1234;
        root.Q<Toggle>("backpack").value = true;
        Click("save");
        var edited = Payload(copy);
        Require((long)edited["cash"] == 1234 && (bool)edited["hasBackpack"] &&
            (long)edited["revision"] == (long)sourcePayload["revision"] + 1, "Cash and backpack are saved as a new revision.");
        Require(JToken.DeepEquals(Payload(copy, "slot.backup.json"), sourcePayload), "Previous revision is retained as a backup.");
        root.Q<Foldout>("advanced").value = true;
        var json = root.Q<TextField>("payload");
        json.value = "{";
        Click("save");
        Require(JToken.DeepEquals(Payload(copy), edited), "Malformed JSON leaves the published file intact.");
        edited["cash"] = 4321;
        json.value = edited.ToString();
        Require(root.Q<LongField>("cash").value == 4321, "Quick fields reflect advanced edits.");
        Click("save");
        Require((long)Payload(copy)["cash"] == 4321 && !root.Q<Button>("save").enabledInHierarchy,
            "Advanced edits save and clear the draft.");
        SessionState.SetString(prefix + "copy", copy);
        SessionState.SetInt(prefix + "phase", 4);
        return "Copy, rejected edits, two valid writes, and backup verified.";
    case 4:
        var editor = Window().rootVisualElement;
        var payloadField = editor.Q<TextField>("payload");
        var scroll = payloadField.Q<ScrollView>();
        Require(payloadField.worldBound.yMax <= editor.worldBound.yMax && scroll.verticalScroller.highValue > 0,
            "The JSON editor fits in the window and can scroll to the rest of the snapshot.");
        SessionState.SetInt(prefix + "phase", 5);
        Click("play-selected");
        return "Requested Play Mode from the edited copy.";
    case 5:
        var resumed = CurrentState();
        Require(resumed.Balance == 4321 && resumed.HasBackpack && ResumePending(resumed),
            "The normal loader resumes the edited copy.");
        SessionState.SetInt(prefix + "phase", 6);
        return "Edited test profile reloaded in Play Mode.";
    case 6:
        Require(!Application.isPlaying, "Stop Play Mode before restoring the Editor state.");
        Require(Digest(main) == SessionState.GetString(prefix + "main", ""), "The main slot preserved both files.");
        Require(Digest(SessionState.GetString(prefix + "fresh", "")) == SessionState.GetString(prefix + "freshDigest", ""),
            "The source profile preserved both files.");
        Require((AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene) ?? "") == SessionState.GetString(prefix + "scene", ""),
            "The Editor's Play Mode start scene was restored.");
        var picker = Window().rootVisualElement.Q<PopupField<string>>("profile");
        var original = SessionState.GetString(prefix + "original", "");
        picker.value = string.IsNullOrEmpty(original) ? main : original;
        Require(SessionState.GetString(profileKey, "") == original, "Changing selection restores the original profile.");
        Window().Close();
        var report = Path.GetFullPath("Logs/SaveEditorVerification");
        Directory.CreateDirectory(report);
        Archive("fresh");
        Archive("copy");
        foreach (var key in new[] { "main", "original", "scene", "fresh", "freshDigest", "copy" })
            SessionState.EraseString(prefix + key);
        SessionState.EraseInt(prefix + "phase");
        return "Restored profile, start scene and Edit Mode. Original slot files matched byte for byte.";
    default:
        throw new InvalidOperationException("Unknown Save Editor verification phase.");
}

void Archive(string key)
{
    var source = Path.GetFullPath(SessionState.GetString(prefix + key, ""));
    var root = Path.GetFullPath("Logs/SaveEditor");
    Require(Path.GetDirectoryName(source) == root && Path.GetFileName(source).StartsWith("run-", StringComparison.Ordinal),
        "Only the generated verification profiles can be moved.");
    Directory.Move(source, Path.Combine(Path.GetFullPath("Logs/SaveEditorVerification"), Path.GetFileName(source)));
}

GameState CurrentState()
{
    Require(Application.isPlaying && Time.frameCount > 2 && SceneManager.GetActiveScene().name == "ContainerSearch",
        "Gameplay initialized and advanced in the search scene.");
    return UnityEngine.Object.FindObjectsByType<LifetimeScope>().Single(scope => scope.name == "Run Scope")
        .Container.Resolve<GameState>();
}

bool ResumePending(GameState state) => (bool)typeof(GameState).GetProperty("ResumePending", members).GetValue(state);

EditorWindow Window() => Resources.FindObjectsOfTypeAll<EditorWindow>().Single(window => window.GetType().Name == "SaveEditorWindow");

void Click(string name)
{
    var button = Window().rootVisualElement.Q<Button>(name);
    using var submit = NavigationSubmitEvent.GetPooled();
    submit.target = button;
    button.SendEvent(submit);
}

JObject Payload(string path, string name = "slot.json") =>
    JObject.Parse((string)JObject.Parse(File.ReadAllText(Path.Combine(path, name)))["payload"]);

string Digest(string directory) => string.Join("/", new[] { "slot.json", "slot.backup.json" }.Select(name =>
{
    var path = Path.Combine(directory, name);
    using var hash = SHA256.Create();
    return File.Exists(path) ? Convert.ToBase64String(hash.ComputeHash(File.ReadAllBytes(path))) : "absent";
}));

void Require(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}
