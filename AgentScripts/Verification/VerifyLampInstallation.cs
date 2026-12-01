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
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using VContainer;
using Object = UnityEngine.Object;

public static class VerifyLampInstallation
{
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.I400.Environment";
    private const string Startup = "Assets/TrashHunter/Scenes/Startup.unity";
    private const string Output = "Logs/I-400";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static object Prepare(string language)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || language is not ("ru" or "en"))
            throw new InvalidOperationException("Prepare an isolated fixture in Edit Mode.");
        if (SessionState.GetString(RestoreKey, "") == "")
            SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
            {
                Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
                AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
            }));

        var folder = Path.GetFullPath($"{Output}/{language}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        var snapshot = Snapshot("AgentScripts/Fixtures/i110-pile-measurement.json");
        snapshot["format"] = 6;
        snapshot["location"] = (int)RunLocation.Home;
        snapshot["expedition"] = 7;
        snapshot["hasBag"] = true;
        snapshot["quests"] = new JArray();
        snapshot["contacts"] = new JArray();
        snapshot["world"] = new JArray();
        snapshot["home"] = new JArray(Item(5, "strip-a"), Item(6, "strip-b"), Item(7, "strip-b"),
            Item(1, "lamp-cracked"), Item(2, "lamp-a", work: 2), Item(3, "lamp-cracked", work: 6),
            Item(4, "lamp-intact", dirt: 1));
        var payload = snapshot.ToString(Formatting.None);
        using var checksum = SHA256.Create();
        File.WriteAllText(Path.Combine(folder, "slot.json"), new JObject
        {
            ["payload"] = payload,
            ["checksum"] = Convert.ToBase64String(checksum.ComputeHash(Encoding.UTF8.GetBytes(payload)))
        }.ToString(Formatting.None));
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, language);
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Startup);
        return new { folder, language };

        static JObject Item(int trip, string key, int work = 0, int dirt = 0) =>
            new() { ["expedition"] = trip, ["key"] = key, ["work"] = work, ["dirt"] = dirt };
    }

    public static void Restore()
    {
        var saved = SessionState.GetString(RestoreKey, "");
        if (saved == "")
            return;
        var previous = JsonConvert.DeserializeObject<string[]>(saved);
        Environment.SetEnvironmentVariable(SaveDir, previous[0]);
        Environment.SetEnvironmentVariable(Locale, previous[1]);
        EditorSceneManager.playModeStartScene = previous.Length > 2 && !string.IsNullOrEmpty(previous[2])
            ? AssetDatabase.LoadAssetAtPath<SceneAsset>(previous[2]) : null;
        SessionState.EraseString(RestoreKey);
    }

    public static async Task<object> Run(string phase)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        if (!Application.isPlaying || folder == null ||
            !folder.StartsWith(Path.GetFullPath(Output) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Start Play Mode with an isolated I-400 slot.");

        var slot = Path.Combine(folder, "slot.json");
        var pending = Path.Combine(folder, "slot.pending");
        var checks = new List<string>();
        var ru = Environment.GetEnvironmentVariable(Locale) == "ru";
        SettlementSession session = null;
        await Wait.Until(() =>
        {
            session = Object.FindObjectsByType<SettlementSession>()
                .FirstOrDefault(candidate => Field(candidate, "scenes") is object coordinator &&
                    (bool)coordinator.GetType().GetProperty("HasControl", Members).GetValue(coordinator));
            return session != null;
        }, because: "settlement has control");
        var state = Object.FindAnyObjectByType<SearchSceneScope>().Container.Resolve<GameState>();
        var hud = Object.FindAnyObjectByType<SearchHud>();
        var camera = (Camera)Field(session, "viewCamera");
        var workbench = (Workbench)Field(session, "workbench");
        var cracked = (GameObject)Field(workbench, "crackedLamp");
        var repaired = (GameObject)Field(workbench, "repairedLamp");
        var rail = (BoxCollider)Field(workbench, "repairRail");
        var installed = repaired.GetComponentsInChildren<Renderer>(true).Single(renderer => renderer.name == "Replacement_Rail").gameObject;
        var settings = InputSystem.settings;
        var previousBackground = settings.backgroundBehavior;
        var previousEditorInput = settings.editorInputBehaviorInPlayMode;
        var previousKeyboard = Keyboard.current;
        var previousMouse = Mouse.current;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        try
        {
            await Tap(Key.Enter);
            Check(state.AtHome && state.RecoveryNotice == null, "Isolated home slot loaded.");
            var start = File.ReadAllText(slot);
            await Tap(Key.DownArrow);
            await Tap(Key.DownArrow);
            if (phase != "loaded")
                await Tap(Key.DownArrow);
            await Tap(Key.B);
            if (phase == "loaded")
            {
                Check(installed.activeInHierarchy && !cracked.activeInHierarchy && !rail.gameObject.activeInHierarchy,
                    "Continued game reopens the repaired lamp with the installed strip.");
                Check(!state.Home.Any(item => item.expedition == 7) && state.Home.Any(item => item.expedition == 6),
                    "The save keeps only the unspent straight strip.");
                Check(File.ReadAllText(slot) == start && StoredItem(4)["dirt"].Value<int>() == 1,
                    "Inspection leaves the save and the other lamp's dirt unchanged.");
                return Report();
            }

            Check(cracked.activeInHierarchy && !installed.activeInHierarchy && !rail.gameObject.activeInHierarchy,
                "The installed strip is absent from the damaged lamp.");
            await Tap(Key.D);
            var diagnosis = File.ReadAllText(slot);
            var revision = Snapshot(slot)["revision"].Value<int>();
            var price = state.Quote(Lamp()).Price;
            var count = state.Home.Count;
            bool Unchanged() => File.ReadAllText(slot) == diagnosis && state.Home.Count == count &&
                state.Quote(Lamp()).Price == price && StoredItem(1)["work"].Value<int>() == 2;
            var target = await SelectRail();
            var rest = rail.transform.localPosition;
            var railCenter = ScreenPoint(rail.transform.position);
            Check(rail.gameObject.activeInHierarchy && camera.pixelRect.Contains(railCenter) &&
                Field(session, "selectedRail") is HomeItem selected && selected.expedition == 7,
                "The second straight strip appears on the bench.");
            Fits(ru ? "Перетащить рейку" : "Drag the strip");

            var miss = camera.pixelRect.min + new Vector2(8f, 8f);
            await Pointer(miss, 1);
            await Pointer(target, 0);
            Check(Unchanged() && rail.transform.localPosition == rest, "A release without grabbing the strip cannot repair.");
            await Grab(target);
            Check(Unchanged() && Vector2.Distance(ScreenPoint(rail.transform.position), target) < 1f,
                "The held strip follows the mouse and alignment alone leaves the save unchanged.");
            Fits(ru ? "Рейка совмещена" : "Strip aligned");
            Fits(ru ? "Отпустите ЛКМ" : "Release LMB");
            await Pointer(miss, 0);
            Check(Unchanged() && rail.transform.localPosition == rest, "A miss returns the strip to its place.");
            Fits(ru ? "Рейка не попала" : "The strip missed");
            if (phase == "english")
                return Report();

            await Grab(target);
            await Tap(Key.Escape);
            await Pointer(target, 0);
            Check(Unchanged() && !rail.gameObject.activeInHierarchy, "Esc cancels an aligned drag without spending the strip.");
            await Tap(Key.B);
            target = await SelectRail();
            var install = state.GetType().GetMethod("InstallLampMount", Members);
            Check(!(bool)install.Invoke(state, new object[] { Lamp(), state.Home.Single(item => item.expedition == 5) }) &&
                !(bool)install.Invoke(state, new object[] { Lamp(), new HomeItem { expedition = 4, key = "strip-b" } }) &&
                Unchanged(), "Wrong part and missing expedition are rejected by the save operation.");

            Directory.CreateDirectory(pending);
            try
            {
                await Grab(target);
                await Pointer(target, 0);
                Check(Unchanged() && rail.transform.localPosition == rest && state.Error != null,
                    "A write failure keeps both objects and restores the strip for retry.");
                Fits("Работу не удалось сохранить.");
            }
            finally
            {
                Directory.Delete(pending);
            }

            var angle = cracked.transform.rotation;
            await Grab(target);
            await Pointer(target, 0);
            Check(installed.activeInHierarchy && !cracked.activeInHierarchy && !rail.gameObject.activeInHierarchy &&
                Quaternion.Angle(repaired.transform.rotation, angle) < 0.1f, "Successful release shows the installed strip in place.");
            Check(!state.Home.Any(item => item.expedition == 7) &&
                state.Home.Any(item => item.expedition == 6) && state.Home.Count == count - 1,
                "Only the selected straight strip is spent.");
            Check(Snapshot(slot)["revision"].Value<int>() == revision + 1 &&
                StoredItem(1)["work"].Value<int>() == 6 && StoredItem(4)["dirt"].Value<int>() == 1,
                "The slot records one repair revision and leaves the other lamp unchanged.");
            Check(state.Error == null && price == 18 && state.Quote(Lamp()).Price == 42,
                "The retry clears the error and raises the offer from 18 to 42.");
            var committed = File.ReadAllText(slot);
            await Pointer(target, 1);
            await Pointer(target, 0);
            await Tap(Key.R);
            await Tap(Key.Escape);
            await Tap(Key.B);
            Check(installed.activeInHierarchy && ((HomeItem)Field(session, "benchItem")).expedition == 1,
                "The same lamp stays selected and shows the installed strip after reopening.");
            Check(File.ReadAllText(slot) == committed && state.Home.Count == count - 1,
                "Reinspection and repeated input do not spend a strip or write a revision.");
            return Report();
        }
        finally
        {
            settings.backgroundBehavior = previousBackground;
            settings.editorInputBehaviorInPlayMode = previousEditorInput;
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
            previousMouse?.MakeCurrent();
            previousKeyboard?.MakeCurrent();
        }

        HomeItem Lamp() => state.Home.Single(item => item.expedition == 1);
        JObject StoredItem(int trip) => Snapshot(slot)["home"].OfType<JObject>().Single(item => item["expedition"].Value<int>() == trip);
        Vector2 ScreenPoint(Vector3 world) => camera.WorldToScreenPoint(world);
        object Report() => new { phase, locale = ru ? "ru" : "en", frames = Time.frameCount, screen = camera.pixelRect.ToString(), checks };
        async Task Grab(Vector2 destination)
        {
            await Pointer(ScreenPoint(rail.transform.position), 1);
            await Pointer(destination, 1);
        }
        async Task<Vector2> SelectRail()
        {
            var hit = typeof(Workbench).GetMethod("PointsAtDamagedMount", Members);
            for (var turn = 0; turn < 8; turn++)
            {
                foreach (var name in new[] { "Mount_Upper_Fragment", "Mount_Lower_Fragment", "Shade_Pivot.001" })
                {
                    var center = ScreenPoint(cracked.GetComponentsInChildren<Renderer>().Single(renderer => renderer.name == name).bounds.center);
                    for (var x = -12; x <= 12; x += 3)
                    for (var y = -12; y <= 12; y += 3)
                    {
                        var point = center + new Vector2(x, y);
                        if (!(bool)hit.Invoke(workbench, new object[] { camera, point }))
                            continue;
                        await Pointer(point, 1);
                        await Pointer(point, 0);
                        await Tap(Key.R);
                        await Tap(Key.DownArrow);
                        await Tap(Key.DownArrow);
                        await Tap(Key.Enter);
                        return point;
                    }
                }
                await Pointer(camera.pixelRect.center, 2, new Vector2(82f, 0f));
                await Pointer(camera.pixelRect.center, 0);
            }
            throw new InvalidOperationException("No visible mount fragment in a full rotation.");
        }
        void Fits(string value)
        {
            Canvas.ForceUpdateCanvases();
            var text = hud.GetComponentsInChildren<Text>()
                .FirstOrDefault(item => item.isActiveAndEnabled && item.text.Contains(value));
            Check(text != null, $"Localized text is visible: {value}");
            var corners = new Vector3[4];
            text.rectTransform.GetWorldCorners(corners);
            Check(text.preferredHeight <= text.rectTransform.rect.height + 1f &&
                text.preferredWidth <= text.rectTransform.rect.width + 1f &&
                corners.All(corner => corner.x >= -1f && corner.y >= -1f &&
                    corner.x <= Screen.width + 1f && corner.y <= Screen.height + 1f),
                $"Text fits ({text.preferredWidth:F0}x{text.preferredHeight:F0} in {text.rectTransform.rect.width:F0}x{text.rectTransform.rect.height:F0}): {value}");
        }
        void Check(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(string.Join("\n", checks.Append("FAILED: " + message)) +
                    "\n" + string.Join(" / ", hud.GetComponentsInChildren<Text>().Where(t => t.isActiveAndEnabled).Select(t => t.text)));
            checks.Add(message);
        }
        async Task Tap(Key key)
        {
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            await Frames();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames();
        }
        async Task Pointer(Vector2 point, ushort buttons, Vector2 delta = default)
        {
            mouse.MakeCurrent();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point, buttons = buttons, delta = delta });
            await Frames();
        }
    }

    private static JObject Snapshot(string path) => JObject.Parse((string)JObject.Parse(File.ReadAllText(path))["payload"]);
    private static object Field(object value, string name) => value.GetType().GetField(name, Members).GetValue(value);

    private static async Task Frames()
    {
        var target = Time.frameCount + 2;
        await Wait.Until(() => Time.frameCount >= target, because: "game frames advance");
    }
}
