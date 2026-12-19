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

public static class CheckShapedWaist
{
    public static object PrepareRoute() => CheckShapedInventory.Prepare(false);
    public static Task<object> RunRoute() => CheckShapedInventory.Run(false, "route");
    public static Task<object> RunResume() => CheckShapedInventory.Run(false, "resume");
    public static void Restore() => CheckShapedInventory.Restore();
}

public static class CheckShapedBackpack
{
    public static object PrepareRoute() => CheckShapedInventory.Prepare(true);
    public static Task<object> RunRoute() => CheckShapedInventory.Run(true, "route");
    public static Task<object> RunResume() => CheckShapedInventory.Run(true, "resume");
    public static void Restore() => CheckShapedInventory.Restore();
}

public static class CheckShapedCatalog
{
    public static object PrepareRoute() => CheckShapedInventory.Prepare(false, true);
    public static Task<object> RunRoute() => CheckShapedInventory.Run(false, "route", true);
    public static Task<object> RunResume() => CheckShapedInventory.Run(false, "resume", true);
    public static void Restore() => CheckShapedInventory.Restore();
}

internal static class CheckShapedInventory
{
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.ShapedInventory.Environment";
    private const string Hammer = "wooden-hammer-a";
    private const string Mug = "ceramic-mug-a";
    private const string Drill = "power-drill-a";
    private const string Spray = "spray-paint-red";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static object Prepare(bool backpack, bool catalog = false)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Environment.GetCommandLineArgs().Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"))
            throw new InvalidOperationException("Prepare an isolated fixture in Edit Mode.");
        if (SessionState.GetString(RestoreKey, "") == "")
            SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
            {
                Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
                AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
            }));

        // Reuse the known yard layout to isolate inventory interactions from pile sampling.
        // Construct a fresh checkpoint with explicit shaped coordinates.
        var data = Read("AgentScripts/Fixtures/gp010-ContainerSearch.json");
        data["runId"] = Guid.NewGuid().ToString("N");
        data["revision"] = 1;
        data["utcTicks"] = DateTime.UtcNow.Ticks;
        data["hasBackpack"] = backpack;
        data["heldQuarterTurns"] = 0;
        foreach (JObject item in data["world"])
        {
            var id = (string)item["key"];
            item["packed"] = catalog ? id is Drill or Mug or Spray : id is Hammer or Mug;
            item["column"] = catalog ? id == Mug ? 2 : id == Spray ? 4 : 0 : id == Mug ? 4 : 0;
            item["row"] = catalog && id == Mug ? 2 : 0;
            item["quarterTurns"] = 0;
        }
        var folder = Path.GetFullPath($"Logs/ItemRoutes/Shaped-{(backpack ? "backpack" : "waist")}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        var payload = data.ToString(Formatting.None);
        using var sha = SHA256.Create();
        File.WriteAllText(Path.Combine(folder, "slot.json"), new JObject
        {
            ["payload"] = payload,
            ["checksum"] = Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(payload)))
        }.ToString(Formatting.None));
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, "ru");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        return new { folder, backpack };
    }

    public static void Restore()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before restoring settings.");
        var saved = SessionState.GetString(RestoreKey, "");
        if (saved == "") return;
        var previous = JsonConvert.DeserializeObject<string[]>(saved);
        Environment.SetEnvironmentVariable(SaveDir, previous[0]);
        Environment.SetEnvironmentVariable(Locale, previous[1]);
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous[2]) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous[2]);
        SessionState.EraseString(RestoreKey);
    }

    public static async Task<object> Run(bool backpack, string phase, bool catalog = false)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        if (!Application.isPlaying || folder == null || !folder.StartsWith(Path.GetFullPath("Logs/ItemRoutes/Shaped-"), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Expected isolated shaped inventory run.");
        var slot = Path.Combine(folder, "slot.json");
        var checks = new List<string>();
        var settings = InputSystem.settings;
        var background = settings.backgroundBehavior;
        var input = settings.editorInputBehaviorInPlayMode;
        var oldKeyboard = Keyboard.current;
        var oldMouse = Mouse.current;
        var isolated = InputSystem.devices.Where(d => d.enabled && d is (Keyboard or Mouse)).ToArray();
        Keyboard keyboard = null;
        Mouse mouse = null;
        var started = Time.frameCount;
        try
        {
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            foreach (var device in isolated) InputSystem.DisableDevice(device);
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            keyboard.MakeCurrent(); mouse.MakeCurrent();
            SearchSession session = null;
            await Wait.Until(() => (session = Object.FindAnyObjectByType<SearchSession>()) != null && Field(session, "state") != null && HasControl(session));
            var state = (GameState)Field(session, "state");
            var bag = Object.FindAnyObjectByType<SearchHud>().Bag;
            var player = (SearchPlayer)Field(session, "player");
            var items = ((SearchItem[])Field(session, "items")).ToDictionary(i => i.Id);
            Check(state.Error == null && state.RecoveryNotice == null && state.HasBackpack == backpack && state.Bag.Count == (catalog ? 3 : 2),
                "Fresh current-format checkpoint loads normally.");
            await Tap(Key.Enter);
            await Tap(Key.Tab);
            Canvas.ForceUpdateCanvases();
            var grid = (RectTransform)bag.transform.Find("BagPanel/BagGrid");
            var preview = grid.Find("FitPreview");
            Check(bag.gameObject.activeInHierarchy && grid.rect.size == new Vector2(6, backpack ? 6 : 4) * BagView.CellSize &&
                state.Bag.Width == 6 && state.Bag.Height == (backpack ? 6 : 4), "Active grid and HUD have matching dimensions.");
            Check(grid.Cast<Transform>().Count(t => t.name == "FineCell" && t.gameObject.activeSelf) == state.Bag.Width * state.Bag.Height,
                "Every fine background cell is visible.");
            Check(grid.GetComponentsInChildren<Image>().Count(i => i.name == "OccupiedCell") == (catalog ? 16 : 10),
                "The HUD draws exactly the occupied cells.");

            if (catalog)
            {
                Check(At(Drill, 0, 0, 0) && At(Mug, 2, 2, 0), "The mug fits inside the new drill mask.");
                if (phase == "route")
                {
                    Check(At(Spray, 4, 0, 0), "The slender spray can starts upright.");
                    await Point(2, 0);
                    Check(Selection().Length == 0, "The drill's upper notch is selectable as empty space.");
                    await Point(2, 2);
                    Check(Selection().Length > 0, "The mug remains selectable inside the drill bounds.");
                    await Point(4, 0, 1);
                    await Tap(Key.R);
                    await Point(3, 0, 1);
                    Check(PreviewMatches(items[Spray].Placement(2, 0, 1)) && PreviewColors() == 0,
                        "Rotated spray fits the drill's two-cell upper notch.");
                    await Point(3, 0);
                    Check(At(Spray, 2, 0, 1) && (int)Entry(Read(slot), Spray)["quarterTurns"] == 1,
                        "The spray occupies the notch and persists its turn.");
                    await Point(2, 0);
                    Check(Selection().Length > 0, "The spray can be selected in the drill's upper notch.");
                }
                else
                {
                    Check(At(Spray, 2, 0, 1), "Fresh Play Mode restores all three nested shapes.");
                    await Tap(Key.Tab);
                    player.Place(GameObject.Find("Yard Exit").transform);
                    await Tap(Key.E); await Tap(Key.Enter);
                    await Wait.Until(() => Object.FindObjectsByType<SettlementSession>().Any(s => s.gameObject.scene.name == "Home" && HasControl(s)));
                    Check(state.AtHome && state.Home.Select(i => i.key).ToHashSet().SetEquals(new[] { Drill, Mug, Spray }),
                        "All three packed items reach home exactly once.");
                    Check((int)Read(slot)["format"] == CurrentFormat && Read(slot)["home"].Count() == 3, "Home stock persists in the current format.");
                }
                return new { phase, backpack, folder, frames = Time.frameCount - started, passed = checks.Count, checks };
            }

            if (phase == "route")
            {
                Check(At(Hammer, 0, 0, 0) && At(Mug, 4, 0, 0), "Initial shapes occupy the expected cells.");
                await Point(0, 1);
                Check(Selection().Length == 0, "Empty notch is transparent to selection.");
                await Drag(4, 0, 2, 1);
                Check(At(Hammer, 0, 0, 0) && At(Mug, 2, 1, 0), "Mug fits beside hammer handle inside bounding rectangle.");
                await Point(2, 1);
                Check(Selection().Length > 0, "Hover selects the mug through the hammer's empty cells.");
                var saved = File.ReadAllText(slot);
                await Point(1, 1, 1);
                await Point(2, 1, 1);
                Check(PreviewMatches(items[Hammer].Placement(1, 0, 0)) && PreviewColors() > 0,
                    "Occupied-cell preview shows the conflicting silhouette.");
                await Point(2, 1);
                Check(At(Hammer, 0, 0, 0) && File.ReadAllText(slot) == saved, "Occupied drop keeps original layout and save.");
                await Point(1, 1, 1);
                await Point(0, 0, 1);
                Check(PreviewMatches(items[Hammer].Placement(-1, -1, 0)) && PreviewColors() > 0,
                    "Edge preview shows the clipped invalid silhouette.");
                await Point(0, 0);
                Check(At(Hammer, 0, 0, 0) && File.ReadAllText(slot) == saved, "Outside drop keeps original layout and save.");
                await Drag(2, 1, 4, 0);
                Check(At(Mug, 4, 0, 0), "Mug can be rearranged independently.");
                await Point(1, 1, 2); await Point(1, 1);
                await Tap(Key.R);
                Check((Vector2Int)Field(session, "grabOffset") == new Vector2Int(2, 1), "Right-click move rotates about the selected cell.");
                await Point(2, 1, 2); await Point(2, 1);
                Check(At(Hammer, 0, 0, 0) && Field(session, "movingInBag") == null, "Right click cancels the tentative rotation.");
                await Point(1, 1, 1);
                var offset = new Vector2Int(1, 1);
                for (var turn = 1; turn <= 4; turn++)
                {
                    var previous = items[Hammer].Placement(0, 0, (turn - 1) % 4);
                    offset = new Vector2Int(previous.Height - 1 - offset.y, offset.x);
                    await Tap(Key.R);
                    Check((int)Field(session, "moveQuarterTurns") == turn % 4 && (Vector2Int)Field(session, "grabOffset") == offset,
                        $"Turn {turn * 90} keeps the grabbed cell.");
                    await Point(offset.x, offset.y, 1);
                    Check(PreviewMatches(items[Hammer].Placement(0, 0, turn % 4)) && PreviewColors() == 0,
                        $"Turn {turn * 90} displays exactly its occupied cells.");
                }
                await Point(1, 1);
                Check(At(Hammer, 0, 0, 0), "A full rotation restores original shape.");
                await Point(1, 0, 1);
                await Tap(Key.R);
                await Tap(Key.Escape);
                await Point(1, 0);
                Check(At(Hammer, 0, 0, 0) && Field(session, "movingInBag") == null, "Escape cancels rotated drag.");
                await Point(1, 1, 1);
                await Tap(Key.R);
                await Tap(Key.R);
                await Point(1, 2, 1);
                await Point(1, 2);
                Check(At(Hammer, 0, 0, 2), "180-degree drag commits its orientation.");
                await Drag(4, 0, 2, 0);
                Check(At(Mug, 2, 0, 0), "Mug fits beside the inverted handle.");
                await Point(1, 1, 1); await Point(1, 1);
                Check(state.HeldItemId == Hammer && state.HeldItemQuarterTurns == 2 && state.Bag.Count == 1,
                    "Click extracts the hammer and retains 180 degrees in hand.");
                Check((int)Read(slot)["heldQuarterTurns"] == 2, "Autoslot records held orientation.");
                var hand = (ItemTileView)Field(bag, "handSlot");
                var handPoint = RectTransformUtility.WorldToScreenPoint(null, hand.Rect.TransformPoint(hand.Rect.rect.center));
                InputSystem.QueueStateEvent(mouse, new MouseState { position = handPoint, buttons = 1 }); await Frames();
                await Point(0, 0, 1);
                Check(PreviewMatches(items[Hammer].Placement(0, 0, 2)), "Drag from hand shows the inverted silhouette.");
                await Point(0, 0);
                Check(state.HeldItemId == null && At(Hammer, 0, 0, 2) && state.Bag.Count == 2,
                    "Repacking from hand preserves orientation.");
                if (backpack)
                {
                    await Drag(2, 0, 4, 4);
                    Check(At(Mug, 4, 4, 0), "Backpack extra rows admit a rectangular item.");
                    await Drag(4, 4, 2, 0);
                }
                var snapshot = Read(slot);
                Check((int)snapshot["format"] == CurrentFormat && (int)Entry(snapshot, Hammer)["quarterTurns"] == 2 &&
                    (int)Entry(snapshot, Mug)["column"] == 2 && (int)Entry(snapshot, Mug)["row"] == 0 && snapshot["heldRotated"] == null,
                    "Format 9 persists fine coordinates and quarter turns.");
                await Point(0, 0);
            }
            else
            {
                Check(At(Hammer, 0, 0, 2) && At(Mug, 2, 0, 0) && !items[Hammer].gameObject.activeSelf && !items[Mug].gameObject.activeSelf,
                    "Restart restores the same packed instances and orientation.");
                await Tap(Key.Tab);
                player.Place(GameObject.Find("Yard Exit").transform);
                await Frames();
                await Tap(Key.Tab);
                await Point(2, 0);
                await Tap(Key.G);
                Check(!state.Bag.TryGetPlacement(Mug, out _) && state.HeldItemId == null && items[Mug].gameObject.activeInHierarchy && !bag.gameObject.activeSelf,
                    "G places the selected mug back into the world.");
                // Let the placed rigidbody settle before aiming at it again.
                await Wait.Until(() => items[Mug].GetComponent<Rigidbody>().IsSleeping() ||
                    items[Mug].GetComponent<Rigidbody>().linearVelocity.sqrMagnitude < .001f && items[Mug].transform.position.y < .3f);
                if (Cursor.lockState != CursorLockMode.Locked)
                {
                    InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 }); await Frames();
                    InputSystem.QueueStateEvent(mouse, new MouseState()); await Frames();
                }
                var view = player.ViewCamera.transform;
                var shape = items[Mug].GetComponent<Collider>();
                var target = shape.bounds.center;
                var desired = Quaternion.LookRotation(target - view.position).eulerAngles;
                var current = view.eulerAngles;
                var delta = new Vector2(Mathf.DeltaAngle(current.y, desired.y), -Mathf.DeltaAngle(current.x, desired.x)) / .11f;
                mouse.MakeCurrent();
                InputSystem.QueueDeltaStateEvent(mouse.delta, delta);
                await Frames();
                var ray = Physics.Raycast(view.position, view.forward, out var hit, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                Check(ray && hit.collider == shape, $"Aim for re-pickup: player={player.transform.position}, camera={view.position}, forward={view.forward}, target={shape.bounds}, first hit={(ray ? hit.collider.name : "none")}, queued mouse={delta}, cursor={Cursor.lockState}");
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 }); await Frames();
                Check(state.HeldItemId == Mug, "World pickup takes the same mug.");
                await Tap(Key.Tab);
                InputSystem.QueueStateEvent(mouse, new MouseState()); await Frames();
                await Point(2, 0, 1); await Point(2, 0);
                Check(At(Mug, 2, 0, 0) && state.HeldItemId == null, "Mug goes back into its original cells.");
                await Tap(Key.Tab);
                player.Place(GameObject.Find("Yard Exit").transform);
                await Tap(Key.E); await Tap(Key.Enter);
                await Wait.Until(() => Object.FindObjectsByType<SettlementSession>().Any(s => s.gameObject.scene.name == "Home" && HasControl(s)));
                Check(state.AtHome && state.Home.Select(i => i.key).ToHashSet().SetEquals(new[] { Hammer, Mug }), "Return home transfers both packed items exactly once.");
                Check((int)Read(slot)["format"] == CurrentFormat && !Read(slot)["world"].Any() && Read(slot)["home"].Count() == 2, "Home stock is persisted in the current format.");
            }
            return new { phase, backpack, folder, frames = Time.frameCount - started, passed = checks.Count, checks };

            bool At(string id, int x, int y, int turns) => state.Bag.TryGetPlacement(id, out var p) && p.Column == x && p.Row == y && p.QuarterTurns == turns;
            string Selection() => bag.transform.Find("BagPanel/BagSelection").GetComponent<Text>().text;
            IEnumerable<Image> VisiblePreview() => preview.GetComponentsInChildren<Image>().Where(i => i.name == "PreviewCell");
            int PreviewColors() => VisiblePreview().Count(i => i.color.r > .95f);
            bool PreviewMatches(BagPlacement p)
            {
                var expected = new HashSet<Vector2Int>();
                for (var y = 0; y < state.Bag.Height; y++)
                    for (var x = 0; x < state.Bag.Width; x++)
                        if (p.Contains(x, y)) expected.Add(new Vector2Int(x, y));
                var visible = VisiblePreview().Select(i => new Vector2Int(
                    Mathf.FloorToInt(i.rectTransform.anchoredPosition.x / BagView.CellSize),
                    Mathf.FloorToInt(-i.rectTransform.anchoredPosition.y / BagView.CellSize))).ToHashSet();
                return preview.gameObject.activeSelf && visible.SetEquals(expected);
            }
            async Task Point(int x, int y, ushort buttons = 0)
            {
                Canvas.ForceUpdateCanvases();
                var pointer = RectTransformUtility.WorldToScreenPoint(null, grid.TransformPoint(new Vector3((x + .5f) * BagView.CellSize, -(y + .5f) * BagView.CellSize)));
                InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer, buttons = buttons });
                await Frames();
            }
            async Task Drag(int x, int y, int toX, int toY)
            {
                await Point(x, y, 1); await Point(toX, toY, 1); await Point(toX, toY);
            }
        }
        finally
        {
            if (mouse?.added == true) InputSystem.RemoveDevice(mouse);
            if (keyboard?.added == true) InputSystem.RemoveDevice(keyboard);
            foreach (var device in isolated) if (device.added) InputSystem.EnableDevice(device);
            if (oldKeyboard?.added == true) oldKeyboard.MakeCurrent();
            if (oldMouse?.added == true) oldMouse.MakeCurrent();
            settings.backgroundBehavior = background;
            settings.editorInputBehaviorInPlayMode = input;
        }

        void Check(bool success, string message)
        {
            if (!success) throw new InvalidOperationException(message);
            checks.Add(message);
        }
        async Task Tap(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key)); await Frames();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); await Frames();
        }
    }

    private static int CurrentFormat => (int)typeof(GameState).Assembly.GetType("TrashHunter.RunSnapshot").GetField("CurrentFormat").GetRawConstantValue();
    private static JObject Read(string path) => JObject.Parse((string)JObject.Parse(File.ReadAllText(path))["payload"]);
    private static JToken Entry(JObject data, string id) => data["world"].Single(i => (string)i["key"] == id);
    private static object Field(object target, string name) => target.GetType().GetField(name, Members).GetValue(target);
    private static bool HasControl(Component session) => Field(session, "scenes") is object coordinator &&
        (bool)coordinator.GetType().GetProperty("HasControl", Members).GetValue(coordinator);
    private static async Task Frames(int count = 3)
    {
        var until = Time.frameCount + count;
        await Wait.Until(() => Time.frameCount >= until);
    }
}
