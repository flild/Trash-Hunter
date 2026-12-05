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
using Object = UnityEngine.Object;

public static class CheckI520
{
    private const string Output = "Logs/I-520";
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.I520.Environment";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static object Prepare(string language)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || language is not ("ru" or "en") ||
            Environment.GetCommandLineArgs().Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"))
            throw new InvalidOperationException("Prepare an isolated RU or EN fixture in Edit Mode.");

        if (SessionState.GetString(RestoreKey, "") == "")
            SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
            {
                Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
                AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
            }));

        var folder = Path.GetFullPath($"{Output}/{language}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        var snapshot = Snapshot("AgentScripts/Fixtures/i110-pile-measurement.json");
        snapshot["format"] = 7;
        snapshot["runId"] = Guid.NewGuid().ToString("N");
        snapshot["location"] = (int)RunLocation.Home;
        snapshot["expedition"] = 7;
        snapshot["hasBag"] = true;
        snapshot["quests"] = new JArray();
        snapshot["contacts"] = new JArray();
        snapshot["learnedSkills"] = new JArray();
        snapshot["world"] = new JArray();
        snapshot["home"] = new JArray(Item(1, "radio-b"), Item(2, "plug-a"), Item(3, "lamp-intact", 1),
            Item(4, "lamp-cracked"), Item(5, "strip-b"));
        var payload = snapshot.ToString(Formatting.None);
        using var checksum = SHA256.Create();
        File.WriteAllText(Path.Combine(folder, "slot.json"), new JObject
        {
            ["payload"] = payload,
            ["checksum"] = Convert.ToBase64String(checksum.ComputeHash(Encoding.UTF8.GetBytes(payload)))
        }.ToString(Formatting.None));
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, language);
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        return new { folder, language };

        static JObject Item(int trip, string key, int dirt = 0) =>
            new() { ["expedition"] = trip, ["key"] = key, ["dirt"] = dirt };
    }

    public static void Restore()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before restoring settings.");
        var saved = SessionState.GetString(RestoreKey, "");
        if (saved == "")
            return;

        var previous = JsonConvert.DeserializeObject<string[]>(saved);
        Environment.SetEnvironmentVariable(SaveDir, previous[0]);
        Environment.SetEnvironmentVariable(Locale, previous[1]);
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous[2])
            ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous[2]);
        SessionState.EraseString(RestoreKey);
    }

    public static async Task<object> Run()
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        if (!Application.isPlaying || folder == null ||
            !folder.StartsWith(Path.GetFullPath(Output) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Start Play Mode with an isolated I-520 slot.");

        var slot = Path.Combine(folder, "slot.json");
        var checks = new List<string>();
        var english = Environment.GetEnvironmentVariable(Locale) == "en";
        SettlementSession session = null;
        await Wait.Until(() =>
        {
            session = Object.FindObjectsByType<SettlementSession>().FirstOrDefault(candidate =>
                Field(candidate, "scenes") is object coordinator &&
                (bool)coordinator.GetType().GetProperty("HasControl", Members).GetValue(coordinator));
            return session != null;
        }, because: "home session has control");
        var state = (GameState)Field(session, "state");
        var camera = (Camera)Field(session, "viewCamera");
        var bench = (Workbench)Field(session, "workbench");
        var surface = (Collider)Field(bench, "surface");
        var hud = Object.FindAnyObjectByType<SearchHud>();
        var settings = InputSystem.settings;
        var oldInput = settings.editorInputBehaviorInPlayMode;
        var oldBackground = settings.backgroundBehavior;
        var oldKeyboard = Keyboard.current;
        var oldMouse = Mouse.current;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        try
        {
            await Frames();
            await Tap(Key.Enter);
            Check(state.AtHome && state.Home.Count == 5 && state.RecoveryNotice == null, "Isolated home slot loaded.");
            var before = File.ReadAllText(slot);
            var storagePose = camera.transform.localPosition;
            var storageRotation = camera.transform.localRotation;
            Fits(english ? "Place on bench" : "На стол");
            var benchPoint = (Vector2)camera.WorldToScreenPoint(surface.bounds.center);
            await Pointer(benchPoint, 1);
            await Pointer(benchPoint, 0);
            var radio = Displayed();
            Check(radio != null && radio.name == "radio-b" && radio.GetComponentsInChildren<Transform>(true)
                .Any(part => part.name == "Tuning_Knob_REMOVABLE" && !part.gameObject.activeSelf),
                "The world bench displays the radio without its tuning knob.");
            Check(BrandInk(radio, "radioolly") != null, "The radio without its knob keeps its brand on the bench.");
            CheckMarking(english ? "Radioolly" : "Радиолли", "SV-17");
            var itemCatalog = Field(session, "catalog");
            var radioEntry = itemCatalog.GetType().GetProperty("Item", Members).GetValue(itemCatalog, new object[] { "radio-b" });
            var unreadable = radioEntry.GetType().GetField("brandMarkingUnreadable", Members);
            try
            {
                unreadable.SetValue(radioEntry, true);
                await Inspect(radio, english ? "Pocket radio" : "радиоприёмник", Key.Escape);
                CheckMarking(english ? "Marking illegible" : "Маркировка не читается", "SV-17");
                Check(BrandInk(radio, "radioolly") == null, "An illegible mark keeps its plate and hides the readable ink.");
            }
            finally
            {
                unreadable.SetValue(radioEntry, false);
            }
            await Tap(Key.Escape);
            Check(!radio.activeInHierarchy && camera.transform.localPosition == storagePose &&
                Quaternion.Angle(camera.transform.localRotation, storageRotation) < 0.01f &&
                File.ReadAllText(slot) == before, "Returning to stock restores camera and model and leaves the slot unchanged.");

            if (!english)
            {
                await Tap(Key.DownArrow);
                await Tap(Key.B);
                var plug = Displayed();
                Check(plug != null && plug.name == "plug-a", "B opens an ordinary find with no bench test.");
                CheckMarking("Штыри ровные");
                await Inspect(plug, "Вилка");
                await Tap(Key.Escape);
                Check(File.ReadAllText(slot) == before, "Both inspection inputs leave the selected items and slot unchanged.");

                await Tap(Key.DownArrow);
                await Tap(Key.B);
                var lamp = Displayed();
                var dirtyInk = BrandInk(lamp, "filipych");
                Check(dirtyInk != null && dirtyInk.transform.GetComponentInParent<ItemBrandMount>().transform.parent.name.StartsWith("Shade_Enamel"),
                    "The dirty lamp carries its mark on the moving shade.");
                var dirtyColor = MarkColor(dirtyInk);
                var patches = Patches(lamp);
                Check(patches.Length == 2, "The dirty lamp starts with two mud patches.");
                await Inspect(lamp, "Складная лампа", startsCloser: false);
                Check(patches.SequenceEqual(Patches(lamp)) && File.ReadAllText(slot) == before,
                    "Returning from inspection preserves the manual wash and its in-memory patches.");
                var washRevision = Revision();
                for (var i = 0; i < 50 && Patches(lamp).Length > 0; i++)
                {
                    var point = VisibleDirt(lamp);
                    await Pointer(point, 1);
                    await Pointer(point, 0);
                }
                Check(BrandInk(lamp, "filipych") == dirtyInk && MarkColor(dirtyInk) != dirtyColor &&
                    MarkColor(dirtyInk) == dirtyInk.sharedMaterial.GetColor("_BaseColor"),
                    "Washing restores the original ink finish on the same brand mark.");
                Check(Patches(lamp).Length == 0 && (int)Item("lamp-intact")["dirt"] == 0 && Revision() == washRevision + 1,
                    "The usual LMB wash removes the dirt and records one revision.");
                var washed = File.ReadAllText(slot);
                await Inspect(lamp, "Складная лампа", startsCloser: false);
                Check(Patches(lamp).Length == 0 && File.ReadAllText(slot) == washed,
                    "The washed lamp can still be inspected and stays clean.");

                await Tap(Key.Escape);
                await Tap(Key.DownArrow);
                await Tap(Key.B);
                await Tap(Key.D);
                var cracked = Displayed();
                Check(BrandInk(cracked, "filipych") != null, "The cracked shade retains its factory mark.");
                var mount = await FindMount(cracked);
                await Pointer(mount, 1);
                await Pointer(mount, 0);
                await Tap(Key.R);
                await Tap(Key.Enter);
                var rail = (Collider)Field(bench, "repairRail");
                Check(rail.gameObject.activeInHierarchy, "The ordinary mount search and strip choice show the compatible strip.");
                var beforeRepair = File.ReadAllText(slot);
                await Tap(Key.Q);
                Check(!rail.gameObject.activeInHierarchy, "The chosen strip stays off-screen during lamp inspection.");
                await Tap(Key.Escape);
                Check(rail.gameObject.activeInHierarchy && File.ReadAllText(slot) == beforeRepair,
                    "Returning from inspection restores the chosen strip without writing.");
                var repairRevision = Revision();
                await Pointer(camera.WorldToScreenPoint(rail.transform.position), 1);
                await Pointer(mount, 1);
                await Pointer(mount, 0);
                Check(!cracked.activeInHierarchy && Displayed().GetComponentsInChildren<Renderer>()
                    .Any(part => part.name == "Replacement_Rail") && !state.Home.Any(item => item.key == "strip-b") &&
                    (int)Item("lamp-cracked")["work"] == 6 && Revision() == repairRevision + 1,
                    "Dragging and releasing the strip installs it and spends one part in one revision.");
                Check(BrandInk(Displayed(), "filipych") != null, "The repaired shade shows the same factory brand.");
                await Tap(Key.Escape);

                var catalog = JObject.Parse(Resources.Load<TextAsset>("LootCatalog").text);
                var prices = catalog["models"].ToDictionary(model => (string)model["id"], model => (int)model["baseValue"]);
                var keys = catalog["items"].Where(item => prices[(string)item["modelId"]] > item.Value<int>("conditionDiscount"))
                    .Select(item => (string)item["id"]).ToArray();
                var show = typeof(Workbench).GetMethod("Show", Members);
                foreach (var key in keys)
                {
                    show.Invoke(bench, new object[] { new HomeItem { key = key, expedition = 1 }, false });
                    var model = Displayed();
                    CheckModel(model);
                }
                typeof(Workbench).GetMethod("Close", Members).Invoke(bench, null);
                Check(true, $"All {keys.Length} storable catalog keys select active render geometry, including the legacy lamp.");

                await Tap(Key.UpArrow);
                await Tap(Key.UpArrow);
                await Tap(Key.UpArrow);
                await Tap(Key.B);
                await Tap(Key.Q);
                for (var step = 0; step < 5; step++)
                    await Scroll(1f);
            }

            File.WriteAllLines(Path.Combine(folder, "checks.txt"), checks);
            return new { folder, frames = Time.frameCount, screen = camera.pixelRect.ToString(), checks };
        }
        finally
        {
            settings.editorInputBehaviorInPlayMode = oldInput;
            settings.backgroundBehavior = oldBackground;
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
            oldMouse?.MakeCurrent();
            oldKeyboard?.MakeCurrent();
        }

        MeshRenderer BrandInk(GameObject model, string brand) => model.GetComponentsInChildren<MeshRenderer>()
            .SingleOrDefault(part => part.name == $"Brand_{brand}_Ink");

        Color MarkColor(Renderer part)
        {
            var properties = new MaterialPropertyBlock();
            part.GetPropertyBlock(properties);
            return properties.GetColor("_BaseColor");
        }

        async Task Inspect(GameObject view, string title, Key exit = Key.Q, bool startsCloser = true)
        {
            CheckModel(view);
            Fits(english ? "Q  Inspect" : "Q  Осмотреть");
            var model = view.transform;
            var restPosition = model.localPosition;
            var restRotation = model.localRotation;
            var restScale = model.localScale;
            var restHeight = ProjectedHeight(view);
            await Tap(Key.Q);
            Fits(english ? "RMB  Roll" : "ПКМ  Крен");
            Fits(title);
            var startHeight = ProjectedHeight(view);
            if (startsCloser)
                Check(startHeight > restHeight, $"{view.name}: close-up enlarges the model.");
            await Scroll(1f);
            Check(ProjectedHeight(view) > startHeight * 1.1f, $"{view.name}: wheel zooms in.");
            await Scroll(-1f);
            Check(Mathf.Abs(ProjectedHeight(view) - startHeight) <= startHeight * 0.01f, $"{view.name}: wheel zooms out.");
            if (!startsCloser)
            {
                for (var step = 0; step < 5; step++)
                    await Scroll(1f);
                Check(ProjectedHeight(view) > restHeight, $"{view.name}: maximum zoom exceeds the bench view.");
            }

            var rotation = model.rotation;
            await Pointer(camera.pixelRect.center, 2, new Vector2(90, 0));
            Check(Around(model.rotation, rotation, camera.transform.up), $"{view.name}: horizontal mouse movement yaws.");
            rotation = model.rotation;
            await Pointer(camera.pixelRect.center, 2, new Vector2(0, 100));
            Check(Around(model.rotation, rotation, camera.transform.right), $"{view.name}: vertical mouse movement pitches.");
            rotation = model.rotation;
            await Keys(Key.LeftShift);
            await Pointer(camera.pixelRect.center, 2, new Vector2(110, 0));
            Check(Around(model.rotation, rotation, camera.transform.forward), $"{view.name}: Shift and drag rolls.");
            await Keys();
            await Pointer(camera.pixelRect.center, 0);
            await Tap(exit);
            Check(model.localPosition == restPosition && model.localScale == restScale &&
                Quaternion.Angle(model.localRotation, restRotation) < 0.01f, $"{view.name}: {exit} returns to the bench pose.");
        }

        float ProjectedHeight(GameObject view)
        {
            var bounds = view.GetComponentsInChildren<MeshRenderer>().Select(part => part.bounds)
                .Aggregate((combined, next) => { combined.Encapsulate(next); return combined; });
            return camera.WorldToScreenPoint(bounds.center + camera.transform.up * bounds.extents.magnitude).y -
                camera.WorldToScreenPoint(bounds.center - camera.transform.up * bounds.extents.magnitude).y;
        }

        async Task<Vector2> FindMount(GameObject lamp)
        {
            var hit = typeof(Workbench).GetMethod("PointsAtDamagedMount", Members);
            for (var turn = 0; turn < 8; turn++)
            {
                foreach (var renderer in lamp.GetComponentsInChildren<Renderer>().Where(part =>
                    part.name is "Mount_Upper_Fragment" or "Mount_Lower_Fragment" or "Shade_Pivot.001"))
                {
                    var center = (Vector2)camera.WorldToScreenPoint(renderer.bounds.center);
                    for (var x = -12; x <= 12; x += 3)
                    for (var y = -12; y <= 12; y += 3)
                    {
                        var point = center + new Vector2(x, y);
                        if ((bool)hit.Invoke(bench, new object[] { camera, point }))
                            return point;
                    }
                }
                await Pointer(camera.pixelRect.center, 2, new Vector2(82f, 0f));
                await Pointer(camera.pixelRect.center, 0);
            }
            throw new InvalidOperationException("No visible mount fragment in a full rotation.");
        }

        Vector2 VisibleDirt(GameObject lamp)
        {
            var colliders = lamp.GetComponentsInChildren<MeshCollider>();
            foreach (var patch in Patches(lamp))
            {
                var vertices = patch.sharedMesh.vertices;
                var triangles = patch.sharedMesh.triangles;
                for (var i = 0; i < triangles.Length; i += 6)
                {
                    var first = triangles[i];
                    var center = patch.transform.TransformPoint((vertices[first] + vertices[first + 2]) * 0.5f);
                    var point = (Vector2)camera.WorldToScreenPoint(center);
                    var ray = camera.ScreenPointToRay(point);
                    var hit = colliders.Select(collider => collider.Raycast(ray, out var touch, camera.farClipPlane) ? touch : default)
                        .Where(touch => touch.collider != null).OrderBy(touch => touch.distance).FirstOrDefault();
                    if (camera.pixelRect.Contains(point) && hit.collider != null &&
                        hit.collider.transform.parent == patch.transform.parent && Vector3.Distance(center, hit.point) < 0.011f)
                        return point;
                }
            }
            throw new InvalidOperationException("No visible light dirt to wash.");
        }

        void CheckModel(GameObject view)
        {
            if (view == null || !view.GetComponentsInChildren<MeshRenderer>().Any(part => part.enabled))
                throw new InvalidOperationException("A storable item has no visible workbench model.");
        }
        GameObject Displayed() => (GameObject)Field(bench, "displayed");
        int Revision() => (int)Snapshot(slot)["revision"];
        JObject Item(string key) => Snapshot(slot)["home"].OfType<JObject>().Single(item => (string)item["key"] == key);

        void CheckMarking(string firstLine, string modelCode = null)
        {
            Canvas.ForceUpdateCanvases();
            var detail = hud.GetComponentsInChildren<Text>()
                .Single(text => text.isActiveAndEnabled && text.name == "InspectionDetail");
            var lines = detail.text.Split('\n');
            Check(lines[0] == firstLine && (modelCode == null ? lines.Length == 1 : lines.Length > 1 && lines[1] == modelCode) &&
                detail.preferredHeight <= detail.rectTransform.rect.height + 1f,
                $"Fitted inspection detail begins with {firstLine}.");
        }

        void Fits(string value)
        {
            Canvas.ForceUpdateCanvases();
            var text = hud.GetComponentsInChildren<Text>()
                .FirstOrDefault(item => item.isActiveAndEnabled && item.text.Contains(value, StringComparison.OrdinalIgnoreCase));
            Check(text != null && text.preferredWidth <= text.rectTransform.rect.width + 1f &&
                text.preferredHeight <= text.rectTransform.rect.height + 1f, $"Visible text fits: {value}");
        }

        void Check(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(string.Join("\n", checks.Append("FAILED: " + message)));
            checks.Add(message);
        }

        async Task Tap(Key key)
        {
            await Keys(key);
            await Keys();
        }

        async Task Keys(params Key[] keys)
        {
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            await Frames();
        }

        async Task Pointer(Vector2 point, ushort buttons, Vector2 delta = default, float scroll = 0f)
        {
            mouse.MakeCurrent();
            InputSystem.QueueStateEvent(mouse, new MouseState
            {
                position = point, buttons = buttons, delta = delta, scroll = new Vector2(0f, scroll)
            });
            await Frames();
        }

        Task Scroll(float direction) => Pointer(camera.pixelRect.center, 0, scroll: direction);
    }

    private static bool Around(Quaternion after, Quaternion before, Vector3 axis)
    {
        (after * Quaternion.Inverse(before)).ToAngleAxis(out var angle, out var measured);
        return angle is > 30f and < 330f && Mathf.Abs(Vector3.Dot(measured, axis)) > 0.99f;
    }

    private static MeshFilter[] Patches(GameObject lamp) => lamp.GetComponentsInChildren<MeshFilter>()
        .Where(filter => filter.name == "Mud patch" && filter.sharedMesh.GetIndexCount(0) > 0).ToArray();

    private static JObject Snapshot(string path) => JObject.Parse((string)JObject.Parse(File.ReadAllText(path))["payload"]);
    private static object Field(object value, string name) => value.GetType().GetField(name, Members).GetValue(value);

    private static async Task Frames()
    {
        var target = Time.frameCount + 4;
        await Wait.Until(() => Time.frameCount >= target, because: "game frames advance");
    }
}
