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
using Object = UnityEngine.Object;

public static class CheckGP050Cart
{
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.GP050.Environment";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static object PrepareRoute() => Prepare(true);
    public static object PrepareYards() => Prepare(false);
    public static object PrepareStarter() => Prepare(false, starterOnly: true);
    public static object PrepareStarterEnglish() => Prepare(false, starterOnly: true, locale: "en");

    private static object Prepare(bool purchase, bool starterOnly = false, string locale = "ru")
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
        var data = Read("AgentScripts/Fixtures/gp010-ContainerSearch.json");
        data["runId"] = Guid.NewGuid().ToString("N");
        data["revision"] = 1;
        data["utcTicks"] = DateTime.UtcNow.Ticks;
        data["location"] = purchase ? 2 : 1;
        data["world"] = new JArray();
        data["cash"] = 1450;
        data["story"] = 7;
        data["hasResidentialAccess"] = !starterOnly;
        if (!purchase)
        {
            data["hasCart"] = true;
            data["carrier"] = 3;
        }
        var folder = Path.GetFullPath($"Logs/ItemRoutes/GP050-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        var payload = data.ToString(Formatting.None);
        using var sha = SHA256.Create();
        File.WriteAllText(Path.Combine(folder, "slot.json"), new JObject
        {
            ["payload"] = payload,
            ["checksum"] = Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(payload)))
        }.ToString(Formatting.None));
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, locale);
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        return new { folder };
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

    public static Task<object> RunRoute() => Run("route");
    public static Task<object> RunResume() => Run("resume");
    public static Task<object> RunYards() => Run("route", true);
    public static Task<object> RunStarter() => Run("route", starterOnly: true);
    public static Task<object> RunStarterEnglish() => Run("route", starterOnly: true, englishOnly: true);
    public static Task<object> RunFD010() => Run("route", starterOnly: true, fdCart: true);

    private static async Task<object> Run(string phase, bool yardsOnly = false, bool starterOnly = false, bool englishOnly = false, bool fdCart = false)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        if (!Application.isPlaying || folder == null || !folder.StartsWith(Path.GetFullPath("Logs/ItemRoutes/GP050-"), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Expected isolated GP050 route.");
        var slot = Path.Combine(folder, "slot.json");
        var currentFormat = (int)typeof(GameState).Assembly.GetType("TrashHunter.RunSnapshot").GetField("CurrentFormat").GetRawConstantValue();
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

            GameState state;
            if (starterOnly)
            {
                var home = await Settlement("Home");
                state = (GameState)Field(home, "state");
                await Tap(Key.Enter);
                Check(!Object.FindAnyObjectByType<SearchHud>().GetComponentsInChildren<UnityEngine.UI.Text>().Any(t =>
                    t.text.Contains(englishOnly ? "I used to be a millionaire" : "Когда-то я был миллионером")),
                    "Existing slot has no opening monologue.");
                Canvas.ForceUpdateCanvases();
                var actions = (UnityEngine.UI.Text)Field(Object.FindAnyObjectByType<SearchHud>().Expedition, "actions");
                Check(actions.preferredHeight <= actions.rectTransform.rect.height + 1f,
                    $"Four yard directions and carrier controls fit: {actions.preferredHeight}/{actions.rectTransform.rect.height}, width={actions.rectTransform.rect.width}, text={actions.text}.");
                if (englishOnly)
                {
                    Check(actions.text.Contains("Small yard (free)") && actions.text.Contains("Residential yard (5000 ₽)"),
                        "English home shows the free recovery direction and current residential price.");
                    var entries = JObject.Parse(Resources.Load<TextAsset>("Localization/en").text)["entries"]
                        .ToDictionary(entry => (string)entry["key"], entry => (string)entry["value"]);
                    var body = (UnityEngine.UI.Text)Field(Object.FindAnyObjectByType<SearchHud>().Expedition, "body");
                    var textSettings = body.GetGenerationSettings(new Vector2(body.rectTransform.rect.width, 0));
                    var height = new TextGenerator().GetPreferredHeight(entries["intro.monologue"] + "\n\n" + entries["intro.findFood"], textSettings) / body.pixelsPerUnit;
                    Check(height <= body.rectTransform.rect.height + 1f,
                        $"English opening copy fits the same body rect: {height}/{body.rectTransform.rect.height}.");
                    return new { phase, folder, frames = Time.frameCount - started, passed = checks.Count, checks };
                }
                await Tap(Key.G);
                var starter = await SearchReady();
                await CheckYardCart(starter, "StarterYard");
                if (fdCart)
                    return new { phase, folder, frames = Time.frameCount - started, passed = checks.Count, checks };
                await ReturnEmpty(starter);
                Check(state.AtHome && state.Balance == 1450 && state.Bag.Width == 10,
                    "Existing cart returns home without an admission charge.");
                return new { phase, folder, frames = Time.frameCount - started, passed = checks.Count, checks };
            }
            if (yardsOnly)
            {
                var home = await Settlement("Home");
                state = (GameState)Field(home, "state");
                await Tap(Key.Enter);
                await Tap(Key.V);
                var workshop = await SearchReady();
                await CheckYardCart(workshop, "SecondYard");
                await ReturnEmpty(workshop);
                await Tap(Key.N);
                var residential = await SearchReady();
                await CheckYardCart(residential, "ResidentialYard");
                return new { phase, folder, frames = Time.frameCount - started, passed = checks.Count, checks };
            }
            if (phase == "route")
            {
                var trader = await Settlement("Trader");
                state = (GameState)Field(trader, "state");
                await Tap(Key.Enter);
                void UseTrader(string target) => typeof(SettlementSession).GetMethod("UpdateTraderTarget", Members)
                    .Invoke(trader, new[] { Field(trader, target), true });
                UseTrader("traderCounterTop");
                Check(state.Balance == 1450 && !state.HasBackpack && state.Bag.Height == 4, "Existing current-format fixture loads with its waist bag.");
                await Tap(Key.C);
                var before = File.ReadAllText(slot);
                var pending = Path.Combine(folder, "slot.pending");
                Directory.CreateDirectory(pending);
                try
                {
                    await Tap(Key.Enter);
                    Check(state.Balance == 1450 && !(bool)Property(state, "HasCart") && File.ReadAllText(slot) == before,
                        "Failed cart purchase keeps ownership and cash.");
                }
                finally { Directory.Delete(pending); }
                await Tap(Key.Enter);
                Check((bool)Property(state, "HasCart") && state.Balance == 450, "Trader sells the cart for exactly 1000 rubles.");
                UseTrader("traderCounterTop");
                await Tap(Key.K); await Tap(Key.Enter);
                Check(state.HasBackpack && state.Balance == 0, "Backpack remains separately purchasable for 450 rubles.");
                UseTrader("traderExit"); await Settlement("Home");
                Check(state.Bag.Width == 6 && state.Bag.Height == 6, "Previous backpack behaviour remains active on first purchase.");
                await Tap(Key.C);
                Check(state.Bag.Width == 10 && state.Bag.Height == 8, "C selects the cart from home.");
                await Tap(Key.C);
                Check(state.Bag.Width == 6 && state.Bag.Height == 4, "C selects the waist bag again.");
                await Tap(Key.C); await Tap(Key.C);
                Check(Read(slot).Value<int>("carrier") == 3, "Cart choice is persisted before departure.");
                await Tap(Key.E);
            }
            var session = await SearchReady();
            state = (GameState)Field(session, "state");
            var player = (SearchPlayer)Field(session, "player");
            var cart = (Component)Field(session, "cart");
            var items = ((SearchItem[])Field(session, "items")).ToDictionary(i => i.Id);
            var bag = Object.FindAnyObjectByType<SearchHud>().Bag;
            var cabinet = items["cabinet-a"];
            Check(cart != null && state.Bag.Width == 10 && state.Bag.Height == 8 && state.Error == null,
                "Selected cart exists physically in the yard with the 10 by 8 grid.");
            if (phase == "resume") await Tap(Key.Enter);

            if (phase == "route")
            {
                var body = cart.GetComponent<BoxCollider>();
                var rotation = cart.transform.rotation;
                var collisions = Physics.OverlapBox(cart.transform.TransformPoint(body.center), body.size * .5f - Vector3.one * .03f,
                    rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Where(c => c != body).ToArray();
                Check(collisions.Length == 0, $"Cart starts in free space: {cart.transform.position}; overlaps {string.Join(",", collisions.Select(c => c.name))}.");
                PlacePlayer(player, cart.transform.TransformPoint(new Vector3(0, 0, -1.35f)), rotation);
                await Frames();
                await Tap(Key.E);
                Check((bool)Property(cart, "Pushing"), $"Handle can be gripped: player {player.transform.position}, handle {Property(cart, "Handle")}.");
                var initial = cart.transform.position;
                foreach (var direction in new[] { Key.W, Key.S, Key.D, Key.A })
                {
                    await Hold(direction, 15);
                    if (Vector3.Distance(initial, cart.transform.position) > .12f) break;
                }
                Check(Vector3.Distance(initial, cart.transform.position) > .12f,
                    $"WASD moves the gripped cart from {initial} to {cart.transform.position}; player {player.transform.position}.");
                await Tap(Key.E);
                Check(!(bool)Property(cart, "Pushing"), "E releases the handle.");
                initial = cart.transform.position;
                player.Place((Transform)Field(session, "inside"));
                await Frames(); await Tap(Key.Tab);
                Check(!bag.gameObject.activeSelf && cart.transform.position == initial, "On foot inside the container the cart stays parked and its grid cannot be opened remotely.");
                PlacePlayer(player, cart.transform.TransformPoint(new Vector3(0, 0, -1.35f)), rotation);
                await Frames(); await Tap(Key.Tab);
                Check(bag.gameObject.activeSelf, "The parked cart grid opens nearby.");
                var grid = (RectTransform)bag.transform.Find("BagPanel/BagGrid");
                Canvas.ForceUpdateCanvases();
                Check(grid.rect.size == new Vector2(10, 8) * BagView.CellSize &&
                    grid.Cast<Transform>().Count(t => t.name == "FineCell" && t.gameObject.activeSelf) == 80, "All 80 grid cells are present.");
                var panel = (RectTransform)bag.transform.Find("BagPanel");
                var corners = new Vector3[4];
                panel.GetWorldCorners(corners);
                Check(corners.All(c => { var screen = RectTransformUtility.WorldToScreenPoint(null, c); return screen.x >= -1 && screen.x <= Screen.width + 1 && screen.y >= -1 && screen.y <= Screen.height + 1; }),
                    "The expanded inventory panel fits the game view.");
                await Tap(Key.Tab);

                // Stage a loose find at the parked cart. Use actual input for pickup and packing.
                var small = items.Values.Where(i => i.gameObject.activeSelf && i.Placement(0, 0, 0).Width is > 0 and <= 4 &&
                    i.Placement(0, 0, 0).Height is > 0 and <= 4 && i.Id is not ("sack-a" or "parcel-a") &&
                    (int)Property(Property(i, "Definition"), "Price") > 0)
                    .OrderByDescending(i => i.Placement(0, 0, 0).Width * i.Placement(0, 0, 0).Height).First();
                await StageAndPick(small);
                await Tap(Key.Tab);
                await ClickCell(0, 0);
                Check(state.Bag.Count == 1 && state.Bag.TryGetPlacement(small.Id, out _) && state.HeldItemId == null, "Pack a partial load through the grid.");
                await Frames();
                Check(cart.transform.Find("Packed cargo/" + small.Id)?.GetComponentsInChildren<MeshRenderer>().Length > 0 && !small.gameObject.activeSelf,
                    "Packed cargo has visible geometry and the source item is stored.");
                await Tap(Key.Tab);
                var saved = Read(slot);
                Check(saved["cart"].Value<bool>("placed") && saved["world"].Count(i => i.Value<bool>("packed")) == 1,
                    "Partial load and physical cart pose are persisted together.");
                var cameraFeet = cart.transform.TransformPoint(new Vector3(0, 0, -1.65f));
                var cartView = Quaternion.LookRotation(cart.transform.position + Vector3.up * .48f - (cameraFeet + Vector3.up * 1.56f));
                PlacePlayer(player, cameraFeet, cartView);
                await Frames();
            }
            else
            {
                var saved = Read(slot);
                var pose = saved["cart"]["position"];
                var expected = new Vector3(pose.Value<float>("x"), pose.Value<float>("y"), pose.Value<float>("z"));
                Check(Vector3.Distance(cart.transform.position, expected) < .01f && state.Bag.Count == 1 && !(bool)Property(cart, "Pushing"),
                    "Cold resume restores partial load, parked position and a released grip.");
                var packed = items.Values.Single(item => state.Bag.TryGetPlacement(item.Id, out _));
                Check(cart.transform.Find("Packed cargo/" + packed.Id)?.GetComponentsInChildren<MeshRenderer>().Length > 0,
                    "Cold resume restores visible cargo from the saved item.");
                FindLoadingPose(packed, out var feet, out var look, out _);
                PlacePlayer(player, feet, look);
                await Frames(); await Tap(Key.Tab);
                await PointCell(0, 0); await Tap(Key.G);
                Check(state.Bag.Count == 0 && packed.gameObject.activeInHierarchy && state.HeldItemId == null, "G unloads the same partial cargo into the world.");

                await StageAndPick(cabinet);
                await Tap(Key.Tab);
                await Tap(Key.R); await ClickCell(0, 0);
                Check(state.HeldItemId == cabinet.Id && state.Bag.Count == 0, "A cabinet turned sideways (8 by 10) is rejected by the grid.");
                await Tap(Key.R); await ClickCell(0, 0);
                Check(state.Bag.TryGetPlacement(cabinet.Id, out var loaded) && loaded.Width == 10 && loaded.Height == 8 && loaded.QuarterTurns == 2,
                    "Turned cabinet fills all 80 cells.");
                await ClickCell(0, 0);
                Check(state.HeldItemId == cabinet.Id && state.Bag.Count == 0, "Cabinet can be removed from the cart into the hand.");
                await ClickCell(0, 0);
                Check(state.Bag.TryGetPlacement(cabinet.Id, out _) && state.HeldItemId == null, "Cabinet can be packed again.");
                await Frames();
                Check(cart.transform.Find("Packed cargo/cabinet-a")?.GetComponentsInChildren<MeshRenderer>().Length > 0,
                    "The actual cabinet mesh is visible on the platform.");
                await Tap(Key.Tab);
                FindLoadingPose(cabinet, out var cabinetFeet, out var cabinetLook, out _);
                PlacePlayer(player, cabinetFeet, cabinetLook);
                await Frames(); await Tap(Key.Tab); await PointCell(0, 0); await Tap(Key.G);
                Check(state.Bag.Count == 0 && cabinet.gameObject.activeInHierarchy && state.HeldItemId == null,
                    "The full cabinet can be unloaded into the world.");
                await StageAndPick(cabinet);
                await Tap(Key.Tab); await ClickCell(0, 0); await Tap(Key.Tab);
                Check(state.Bag.TryGetPlacement(cabinet.Id, out _), "The same cabinet is reloaded for transport.");

                var exit = (Transform)Field(session, "exit");
                // Start from the exit side of the loaded cart for transportation.
                var toward = Vector3.ProjectOnPlane(exit.position - cart.transform.position, Vector3.up);
                if (toward.magnitude > 2.0f)
                {
                    player.Place(exit); await Frames(); await Tap(Key.E);
                    Check(state.Location == RunLocation.Search && Field(session, "mode").ToString() == "Search", "Exit will not accept a distant cart.");
                }
                // Return-facing stance, near the handle; move the loaded cart using virtual input.
                var rotation = cart.transform.rotation;
                PlacePlayer(player, cart.transform.TransformPoint(new Vector3(0, 0, -1.35f)), rotation);
                await Frames(); await Tap(Key.E);
                var beforeMove = cart.transform.position;
                for (var step = 0; step < 12 && !(bool)cart.GetType().GetMethod("WithinReach", Members).Invoke(cart, new object[] { exit.position }); step++)
                {
                    var local = cart.transform.InverseTransformDirection(exit.position - cart.transform.position);
                    var key = Mathf.Abs(local.z) > .9f ? (local.z > 0 ? Key.W : Key.S) : (local.x > 0 ? Key.D : Key.A);
                    await Hold(key, 30);
                }
                Check(Vector3.Distance(beforeMove, cart.transform.position) > .06f, $"Loaded cart moves with the player: {beforeMove} to {cart.transform.position}.");
                await Tap(Key.E);
                player.Place(exit); await Frames();
                Check((bool)cart.GetType().GetMethod("WithinReach", Members).Invoke(cart, new object[] { exit.position }),
                    $"Cart is at the exit: {cart.transform.position}, exit {exit.position}.");
                await Tap(Key.E); await Tap(Key.Enter);
                await Settlement("Home");
                Check(state.Home.Count == 1 && state.Home[0].key == cabinet.Id, "Only the selected cabinet arrived home; the unloaded item was left behind.");
                Check(Read(slot)["world"].Count() == 0 && Read(slot)["home"].Count() == 1 && Read(slot).Value<int>("format") == currentFormat,
                    "Return publishes one cabinet in the unchanged save format.");
                await Tap(Key.C); await Tap(Key.E);
                var waist = await SearchReady();
                Check(Field(waist, "cart") == null && state.Bag.Width == 6 && state.Bag.Height == 4, "A new trip can use the original waist bag after buying the cart.");
                player = (SearchPlayer)Field(waist, "player");
                player.Place((Transform)Field(waist, "exit")); await Frames(); await Tap(Key.E); await Tap(Key.Enter);
                await Settlement("Home"); await Tap(Key.C); await Tap(Key.E);
                var backpack = await SearchReady();
                Check(Field(backpack, "cart") == null && state.Bag.Width == 6 && state.Bag.Height == 6, "A new trip can use the backpack after buying the cart.");
            }
            return new { phase, folder, frames = Time.frameCount - started, passed = checks.Count, checks };

            async Task StageAndPick(SearchItem item)
            {
                FindLoadingPose(item, out var feet, out var look, out var position);
                PlacePlayer(player, feet, look);
                item.GetType().GetMethod("Place", Members).Invoke(item, new object[] { position, look });
                Physics.SyncTransforms();
                var shape = (Collider)Property(item, "Shape");
                var aim = Quaternion.LookRotation(shape.bounds.center - player.ViewCamera.transform.position);
                PlacePlayer(player, feet, aim);
                await Frames();
                var view = player.ViewCamera.transform;
                var hit = Physics.Raycast(view.position, view.forward, out var ray, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                Check(hit && ray.collider == shape, $"Aim at {item.Id}: player={feet}, camera={view.position}, target={shape.bounds}, first hit={(hit ? ray.collider.name : "none")}.");
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 }); await Frames();
                Check(state.HeldItemId == item.Id, $"Real mouse pickup of {item.Id}.");
            }

            void FindLoadingPose(SearchItem item, out Vector3 feet, out Quaternion look, out Vector3 position)
            {
                // Staging is within loading distance. Choose a clear direction using the actual item bounds.
                var half = item.HalfSize;
                var distance = .85f + new Vector2(half.x, half.z).magnitude;
                for (var side = 0; side < 8; side++)
                {
                    var direction = Quaternion.Euler(0, side * 45, 0) * Vector3.forward;
                    var candidate = cart.transform.position + direction * 1.65f;
                    for (var turn = 0; turn < 8; turn++)
                    {
                        var rotation = Quaternion.Euler(0, turn * 45, 0);
                        var view = candidate + Vector3.up * 1.56f;
                        var target = view + rotation * new Vector3(.24f, -.12f, distance);
                        if (Physics.OverlapCapsule(candidate + Vector3.up * .32f, candidate + Vector3.up * 1.35f, .28f,
                            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Length > 0 ||
                            Physics.Raycast(view, (target - view).normalized, (target - view).magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                            Physics.OverlapBox(target, half, rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Length > 0)
                            continue;
                        feet = candidate; look = rotation; position = target; return;
                    }
                }
                throw new InvalidOperationException("No clear loading staging pose near cart at " + cart.transform.position + " for " + item.Id);
            }

            async Task PointCell(int x, int y, ushort buttons = 0)
            {
                Canvas.ForceUpdateCanvases();
                var grid = (RectTransform)bag.transform.Find("BagPanel/BagGrid");
                var point = RectTransformUtility.WorldToScreenPoint(null, grid.TransformPoint(new Vector3((x + .5f) * BagView.CellSize, -(y + .5f) * BagView.CellSize)));
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point, buttons = buttons }); await Frames();
            }
            async Task ClickCell(int x, int y)
            {
                await PointCell(x, y); await PointCell(x, y, 1); await PointCell(x, y);
            }

            async Task ReturnEmpty(SearchSession current)
            {
                var hero = (SearchPlayer)Field(current, "player");
                var exit = (Transform)Field(current, "exit");
                hero.Place(exit); await Frames(); await Tap(Key.E); await Tap(Key.Enter);
                await Settlement("Home");
            }

            async Task CheckYardCart(SearchSession current, string yard)
            {
                var hero = (SearchPlayer)Field(current, "player");
                var vehicle = (Component)Field(current, "cart");
                Check(current.gameObject.scene.name == yard && vehicle != null && state.Bag.Width == 10,
                    $"Cart is available in {yard}.");
                var body = vehicle.GetComponent<BoxCollider>();
                var collisions = Physics.OverlapBox(vehicle.transform.TransformPoint(body.center), body.size * .5f - Vector3.one * .03f,
                    vehicle.transform.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Where(c => c != body).ToArray();
                Check(collisions.Length == 0, $"{yard} cart starts in free space: {vehicle.transform.position}; overlaps {string.Join(",", collisions.Select(c => c.name))}.");
                PlacePlayer(hero, vehicle.transform.TransformPoint(new Vector3(0, 0, -1.35f)), vehicle.transform.rotation);
                await Frames();
                if (fdCart)
                {
                    var find = ((SearchItem[])Field(current, "items")).First(item => item.gameObject.activeSelf &&
                        item.Id is "supply-crackers" or "supply-can");
                    var view = hero.ViewCamera.transform;
                    find.Place(view.position + view.forward * 1.1f, Quaternion.identity);
                    find.GetComponent<Rigidbody>().isKinematic = true;
                    Physics.SyncTransforms();
                    await Frames();
                    var ray = Physics.Raycast(view.position, view.forward, out var first, 3f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    Check(ray && first.collider == find.GetComponent<Collider>() &&
                        ReferenceEquals(Field(current, "aimedItem"), find),
                        $"Find wins over nearby handle: player={hero.transform.position}, camera={view.position}, target={find.GetComponent<Collider>().bounds}, hit={(ray ? first.collider.name : "none")}");
                    var hud = Object.FindAnyObjectByType<SearchHud>();
                    var prompt = (UnityEngine.UI.Text)Field(hud, "prompt");
                    var controls = (UnityEngine.UI.Text)Field(hud, "controls");
                    var signs = prompt.text.Contains("Следы порчи упаковки") ? "Следы порчи упаковки" : "Упаковка цела";
                    Canvas.ForceUpdateCanvases();
                    Check(prompt.text.Contains("E  Взять") && prompt.text.Contains(signs) && prompt.text.Contains("Удерживать E — Употребить") &&
                        prompt.preferredWidth <= prompt.rectTransform.rect.width + 1f &&
                        prompt.preferredHeight <= prompt.rectTransform.rect.height + 1f,
                        $"Aimed food prompt fits and shows the external signs: {prompt.text}");
                    await Tap(Key.E);
                    Check(state.HeldItemId == find.Id && !(bool)Property(vehicle, "Pushing"), "E takes the find instead of nearby cart");
                    Canvas.ForceUpdateCanvases();
                    Check(prompt.text.Contains("E  Отпустить") && prompt.text.Contains(signs) && prompt.text.Contains("Удерживать E — Употребить") &&
                        prompt.preferredWidth <= prompt.rectTransform.rect.width + 1f &&
                        prompt.preferredHeight <= prompt.rectTransform.rect.height + 1f &&
                        controls.preferredHeight <= controls.rectTransform.rect.height + 1f,
                        $"Held food prompt and controls fit with signs and drop action: {prompt.text}");
                    await Tap(Key.E);
                    Check(state.HeldItemId == null && !(bool)Property(vehicle, "Pushing"), "E releases the find without gripping cart");
                    find.Place(view.position + view.right * 2f, Quaternion.identity);
                    await Frames();
                    Check(Object.FindAnyObjectByType<SearchHud>().GetComponentsInChildren<UnityEngine.UI.Text>()
                        .Any(t => t.enabled && t.text.Contains("E  Взяться за ручку")), "HUD offers cart grip through E");
                }
                await Tap(Key.E);
                Check((bool)Property(vehicle, "Pushing"), $"Handle can be gripped in {yard}.");
                var initial = vehicle.transform.position;
                var probes = new List<string>();
                foreach (var direction in new[] { Key.W, Key.S, Key.D, Key.A })
                {
                    var playerBefore = hero.transform.position;
                    var cartBefore = vehicle.transform.position;
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(direction)); await Frames(15);
                    var view = hero.ViewCamera.transform;
                    var ray = Physics.Raycast(view.position, view.forward, out var first, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    var expectedDirection = direction switch { Key.W => hero.transform.forward, Key.S => -hero.transform.forward,
                        Key.D => hero.transform.right, _ => -hero.transform.right };
                    var sweep = Physics.BoxCastAll(vehicle.transform.TransformPoint(body.center), body.size * .5f - Vector3.one * .025f,
                        expectedDirection, vehicle.transform.rotation, .25f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                        .Where(h => h.collider != body).Select(h => h.collider.name + "@" + h.distance.ToString("F3"));
                    var ground = Physics.RaycastAll(vehicle.transform.position + expectedDirection * .25f + Vector3.up * .55f, Vector3.down, 1.2f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Where(h => h.collider != body).Select(h => h.collider.name + "@" + h.point.y.ToString("F3"));
                    probes.Add($"{direction} pressed={keyboard[direction].isPressed}, player={playerBefore}->{hero.transform.position}, cart={cartBefore}->{vehicle.transform.position}, camera={view.position}/{view.forward}, first={(ray ? first.collider.name : "none")}, target={body.bounds}, sweep={string.Join(",", sweep)}, ground={string.Join(",", ground)}");
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState()); await Frames();
                    if (Vector3.Distance(initial, vehicle.transform.position) > .12f) break;
                }
                Check(Vector3.Distance(initial, vehicle.transform.position) > .12f, $"Cart moves in {yard}: {initial} to {vehicle.transform.position}. {string.Join("; ", probes)}");
                await Tap(Key.E);
                if (fdCart)
                {
                    Check(!(bool)Property(vehicle, "Pushing"), "E releases cart after movement");
                    return;
                }
                // Bring it near the exit before leaving for the next yard.
                var gate = (Transform)Field(current, "exit");
                PlacePlayer(hero, vehicle.transform.TransformPoint(new Vector3(0, 0, -1.35f)), vehicle.transform.rotation);
                await Frames(); await Tap(Key.E);
                for (var step = 0; step < 20 && !(bool)vehicle.GetType().GetMethod("WithinReach", Members).Invoke(vehicle, new object[] { gate.position }); step++)
                {
                    var local = vehicle.transform.InverseTransformDirection(gate.position - vehicle.transform.position);
                    var key = Mathf.Abs(local.z) > .9f ? (local.z > 0 ? Key.W : Key.S) : (local.x > 0 ? Key.D : Key.A);
                    await Hold(key, 30);
                }
                await Tap(Key.E);
                Check((bool)vehicle.GetType().GetMethod("WithinReach", Members).Invoke(vehicle, new object[] { gate.position }),
                    $"Cart can reach {yard} exit: {vehicle.transform.position}, exit {gate.position}.");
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
            await Hold(key, 3);
            var settlement = Object.FindAnyObjectByType<SettlementSession>();
            if (settlement != null && Field(settlement,"mode").ToString() == "Departure")
                await Hold(Key.Enter, 3);
        }
        async Task Hold(Key key, int frames)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key)); await Frames(frames);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); await Frames();
        }
    }

    private static void PlacePlayer(SearchPlayer player, Vector3 position, Quaternion rotation)
    {
        var marker = new GameObject("Verification pose").transform;
        marker.SetPositionAndRotation(position, rotation);
        player.Place(marker);
        Object.Destroy(marker.gameObject);
        Physics.SyncTransforms();
    }
    private static JObject Read(string path) => JObject.Parse((string)JObject.Parse(File.ReadAllText(path))["payload"]);
    private static object Field(object target, string name) => target.GetType().GetField(name, Members).GetValue(target);
    private static object Property(object target, string name) => target.GetType().GetProperty(name, Members).GetValue(target);
    private static bool HasControl(Component session) => Field(session, "scenes") is object coordinator && (bool)Property(coordinator, "HasControl");
    private static async Task<SearchSession> SearchReady()
    {
        SearchSession session = null;
        await Wait.Until(() => (session = Object.FindAnyObjectByType<SearchSession>()) != null && Field(session, "state") != null && HasControl(session));
        return session;
    }
    private static async Task<SettlementSession> Settlement(string scene)
    {
        SettlementSession session = null;
        await Wait.Until(() => (session = Object.FindObjectsByType<SettlementSession>().FirstOrDefault(s => s.gameObject.scene.name == scene)) != null && Field(session, "state") != null && HasControl(session));
        return session;
    }
    private static async Task Frames(int count = 3)
    {
        var target = Time.frameCount + count;
        await Wait.Until(() => Time.frameCount >= target);
    }
}

public static class CheckGP050Yards
{
    public static object PrepareRoute() => CheckGP050Cart.PrepareYards();
    public static Task<object> RunRoute() => CheckGP050Cart.RunYards();
    public static void Restore() => CheckGP050Cart.Restore();
}

public static class CheckGP060Cart
{
    public static object PrepareRoute() => CheckGP050Cart.PrepareStarter();
    public static Task<object> RunRoute() => CheckGP050Cart.RunStarter();
    public static void Restore() => CheckGP050Cart.Restore();
}

public static class CheckFD010Cart
{
    public static object PrepareRoute() => CheckGP050Cart.PrepareStarter();
    public static Task<object> RunRoute() => CheckGP050Cart.RunFD010();
    public static void Restore() => CheckGP050Cart.Restore();
}

public static class CheckGP060HomeEnglish
{
    public static object PrepareRoute() => CheckGP050Cart.PrepareStarterEnglish();
    public static Task<object> RunRoute() => CheckGP050Cart.RunStarterEnglish();
    public static void Restore() => CheckGP050Cart.Restore();
}
