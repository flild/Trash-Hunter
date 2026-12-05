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

public static class CheckITM010
{
    private const string Id = "flashlight-a";
    private const string Output = "Logs/ITM-010";
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.ITM010.Environment";
    private const string Exposure = "AgentScripts/Fixtures/i190-trader-start.json";
    private const string PriorYard = "AgentScripts/Fixtures/i110-pile-measurement.json";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static object Prepare(string phase)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || phase is not ("route" or "light" or "legacy" or "en") ||
            Environment.GetCommandLineArgs().Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"))
            throw new InvalidOperationException("Prepare an isolated fixture in Edit Mode.");

        if (SessionState.GetString(RestoreKey, "") == "")
            SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
            {
                Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
                AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
            }));

        var folder = Path.GetFullPath($"{Output}/{phase}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        var slot = Path.Combine(folder, "slot.json");
        if (phase == "legacy")
            File.Copy(PriorYard, slot);
        else
        {
            var data = Read(Exposure);
            data["format"] = 8;
            data["runId"] = "0000000a000000000000000000000001";
            data["expedition"] = phase == "light" ? 1 : 2;
            data["location"] = (int)(phase == "en" ? RunLocation.Trader : RunLocation.Home);
            data["cash"] = 20;
            data["hasSold"] = true;
            data["home"] = phase == "en" ? new JArray(new JObject
            {
                ["key"] = Id, ["expedition"] = 1, ["brandId"] = "lampochkin", ["work"] = 1
            }) : new JArray();
            data["quests"] = new JArray(new JObject { ["id"] = "trader-turntable", ["acceptedExpedition"] = 1 });
            data["contacts"] = new JArray("repairer");
            var payload = data.ToString(Formatting.None);
            using var sha = SHA256.Create();
            File.WriteAllText(slot, new JObject
            {
                ["payload"] = payload,
                ["checksum"] = Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(payload)))
            }.ToString(Formatting.None));
        }
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, phase == "en" ? "en" : "ru");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        return new { folder, phase };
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

    public static async Task<object> Run(string phase)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        if (!Application.isPlaying || folder == null || phase is not ("route" or "resume" or "light" or "legacy" or "en") ||
            !folder.StartsWith(Path.GetFullPath(Output) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Use an isolated ITM-010 slot in Play Mode.");

        var slot = Path.Combine(folder, "slot.json");
        var checks = new List<string>();
        var settings = InputSystem.settings;
        var background = settings.backgroundBehavior;
        var input = settings.editorInputBehaviorInPlayMode;
        var oldKeyboard = Keyboard.current;
        var oldMouse = Mouse.current;
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        keyboard.MakeCurrent();
        mouse.MakeCurrent();
        var started = Time.frameCount;

        try
        {
            if (phase == "legacy")
            {
                var oldSearch = await SearchReady();
                var oldState = State(oldSearch);
                Check(oldState.Expedition == 1 && oldState.Error == null && oldState.RecoveryNotice == null,
                    "The saved version-2 search opens through Startup.");
                Check(!FindFlashlight(oldSearch).gameObject.activeSelf && !oldState.TryGetPose(Id, out _),
                    "The old version-2 layout retains its original find IDs.");
                await Tap(Key.Enter);
                Check(!Object.FindAnyObjectByType<SearchHud>().Expedition.gameObject.activeSelf, "Continue closes the old search overlay.");
                return Report();
            }

            var sceneName = phase is "resume" or "en" ? "Trader" : "Home";
            var session = await SettlementReady(sceneName);
            var state = (GameState)Field(session, "state");
            await Tap(Key.Enter);
            Check(state.Error == null && state.RecoveryNotice == null, "Startup loads the isolated slot normally.");

            if (phase == "en")
            {
                await Tap(Key.Enter);
                TextIncludes("Handheld flashlight", "The battery cover is missing.");
                await Tap(Key.M);
                TextIncludes("Repairer · Handheld flashlight", "The repairer will fit a replacement battery cover.");
                await Tap(Key.Escape);
                Check(state.Balance == 20 && !Flag(state.Home.Single(), "IsRepaired"), "English offer and repair preview fit and make no transaction.");
                return Report();
            }

            if (phase == "resume")
            {
                Check(state.Balance == 13 && state.Home.Single() is { key: Id, expedition: 3 } restored &&
                    (string)Field(restored, "brandId") == "lampochkin" && Flag(restored, "IsRepaired") && !Flag(restored, "IsDirty") && state.Quote(restored).Price == 26,
                    "A fresh Play session restores the same clean, repaired and branded flashlight at 26 rubles.");
                await Tap(Key.Enter);
                View(Counter(session), false, false, true);
                await Tap(Key.Escape);
                await Tap(Key.E);
                session = await SettlementReady("Home");
                await Tap(Key.B);
                View(Bench(session), false, false, true);
                TextIncludes("Крышка отсека установлена.");
                await Capture("flashlight-repaired-bench");
                await Tap(Key.Q);
                await CloseUp();
                await Capture("flashlight-repaired-detail");
                await Tap(Key.Q);
                await Tap(Key.Escape);
                await Tap(Key.T);
                session = await SettlementReady("Trader");
                await Tap(Key.Enter);
                View(Counter(session), false, false, true);
                await Tap(Key.Enter);
                Check(state.Home.Count == 0 && state.Balance == 39 && (int)Read(slot)["cash"] == 39 &&
                    !Read(slot)["home"].Any(), "Sale pays 26 rubles exactly once and persists the empty stock.");
                return Report();
            }

            Check(state.AtHome && state.Home.Count == 0 && state.Balance == 20, "The starting checkpoint has empty stock and repair funds.");
            await Tap(Key.E);
            var search = await SearchReady();
            var view = FindFlashlight(search);
            var player = (SearchPlayer)Field(search, "player");
            var hud = Object.FindAnyObjectByType<SearchHud>();
            var snapshot = Read(slot);
            var world = snapshot["world"];
            var flashlight = world.Single(item => (string)item["key"] == Id);
            var heavy = phase == "route";
            Check((int)snapshot["pileGeneratorVersion"] == 4 && world.Count() == 29 &&
                world.Select(item => (string)item["key"]).Distinct().Count() == 29,
                "The first yard generates 29 distinct IDs in version 4, including the story tag.");
            Check((int)flashlight["dirt"] == (heavy ? 2 : 1) && (string)flashlight["brandId"] == "lampochkin" &&
                view.GetComponent<BoxCollider>().enabled && !view.GetComponent<Rigidbody>().isKinematic,
                "The flashlight is a branded physical find with the expected dirt grade.");
            View(view.gameObject, true, heavy, false);
            var entrance = player.transform.position;
            await Tap(Key.E);
            Check(Vector3.Distance(entrance, player.transform.position) > .5f, "Normal E enters the pile.");
            var inside = player.transform.position;
            await MoveKeys(Key.A, 14);
            Check(Vector3.Distance(inside, player.transform.position) > .15f, "The player can move away from the entry landing.");
            if (!heavy)
                return Report();

            CheckSeeds(search);
            var shape = view.GetComponent<BoxCollider>();
            var aim = FindAim(player.ViewCamera.transform.position, shape);
            Check(aim.HasValue, "The generated flashlight can be reached from inside the container.");
            await AimAt(player, aim.Value);
            Check((SearchItem)Field(search, "aimedItem") == view, "The search ray identifies the flashlight.");
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
            await Frames();
            Check(state.HeldItemId == Id && view.IsHeld, "LMB picks up the physical flashlight.");
            await Tap(Key.Q);
            TextIncludes("Лампочкин", "Нет крышки батарейного отсека.");
            var orientation = view.transform.rotation;
            InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(58, -16));
            await Frames();
            Check(Quaternion.Angle(orientation, view.transform.rotation) > 5, "Mouse input rotates the held flashlight in inspection.");
            await Capture("flashlight-search-inspection");
            await Tap(Key.Q);
            await Tap(Key.Tab);
            InputSystem.QueueStateEvent(mouse, new MouseState());
            await Frames();
            var grid = (RectTransform)hud.Bag.transform.Find("BagPanel/BagGrid");
            Canvas.ForceUpdateCanvases();
            var pointer = RectTransformUtility.WorldToScreenPoint(null,
                grid.TransformPoint(new Vector3(BagView.CellSize * .5f, -BagView.CellSize * .5f)));
            await Click(1, pointer);
            Check(state.HeldItemId == null && state.Bag.TryGetPlacement(Id, out var placement) &&
                placement.Column == 0 && placement.Row == 0 && placement.Width == 2 && placement.Height == 1,
                "The flashlight occupies two cells in the waist bag.");
            await Tap(Key.Tab);
            player.Place(GameObject.Find("Yard Exit").transform);
            await Tap(Key.E);
            await Tap(Key.Enter);
            session = await SettlementReady("Home");
            Check(state.Home.Single() is { key: Id, expedition: 3 } dirty &&
                (string)Field(dirty, "brandId") == "lampochkin" && Flag(dirty, "IsDirty") && state.Quote(dirty).Price == 9, "The packed item goes home with heavy dirt, its brand and a 9-ruble quote.");
            await Tap(Key.B);
            View(Bench(session), true, true, false);
            await Capture("flashlight-dirty-bench");
            await Tap(Key.Q);
            TextIncludes("Лампочкин", "Нет крышки батарейного отсека.");
            await CloseUp();
            await Capture("flashlight-dirty-detail");
            await Tap(Key.Q);
            await Tap(Key.W);
            View(Bench(session), false, false, false);
            Check(!Flag(state.Home.Single(), "IsDirty") && state.Quote(state.Home.Single()).Price == 15,
                "W washes both dirt layers, keeps the cover missing and raises the quote to 15 rubles.");
            await Tap(Key.Escape);
            await Tap(Key.T);
            session = await SettlementReady("Trader");
            await Tap(Key.Enter);
            View(Counter(session), false, false, false);
            await Tap(Key.M);
            TextIncludes("Мастер · Ручной фонарь", "Мастер подгонит и установит крышку");
            await Tap(Key.Enter);
            View(Counter(session), false, false, true);
            TextIncludes("Крышка отсека установлена.");
            Check(Flag(state.Home.Single(), "IsRepaired") && state.Balance == 13 && state.Quote(state.Home.Single()).Price == 26,
                "Specialist work costs 7 rubles, installs the cover, and raises the quote to 26 rubles.");
            Check((int)Read(slot)["cash"] == 13 && (string)Read(slot)["home"].Single()["brandId"] == "lampochkin",
                "The completed repair and exact brand are recorded in the slot.");
            return Report();
        }
        finally
        {
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
            if (oldMouse?.added == true) oldMouse.MakeCurrent();
            if (oldKeyboard?.added == true) oldKeyboard.MakeCurrent();
            settings.backgroundBehavior = background;
            settings.editorInputBehaviorInPlayMode = input;
        }

        object Report() => new { phase, folder, frames = Time.frameCount - started, passed = checks.Count, checks };

        void Check(bool success, string message)
        {
            if (!success)
                throw new InvalidOperationException(string.Join("\n", checks.Append("FAILED: " + message)));
            checks.Add(message);
        }

        void View(GameObject model, bool light, bool heavy, bool repaired)
        {
            var parts = model.GetComponentsInChildren<Transform>(true).ToDictionary(part => part.name);
            Check(parts["FlashlightCase"].gameObject.activeInHierarchy &&
                parts["DirtLight"].gameObject.activeInHierarchy == light &&
                parts["DirtHeavy"].gameObject.activeInHierarchy == heavy &&
                parts["BatteryWell"].gameObject.activeInHierarchy != repaired &&
                parts["BatteryCover"].gameObject.activeInHierarchy == repaired &&
                parts["Lampochkin_Plate"].gameObject.activeInHierarchy && parts["Lampochkin_Ink"].gameObject.activeInHierarchy,
                $"{model.scene.name}: the model, brand, dirt layers and battery parts match the item state.");
        }

        void TextIncludes(params string[] snippets)
        {
            Canvas.ForceUpdateCanvases();
            var labels = Object.FindObjectsByType<Text>();
            Check(snippets.All(snippet => labels.Any(label => label.text.Contains(snippet) &&
                label.preferredWidth <= label.rectTransform.rect.width + 2f &&
                label.preferredHeight <= label.rectTransform.rect.height + 2f)),
                "Visible text fits: " + string.Join(" / ", snippets));
        }

        void CheckSeeds(SearchSession search)
        {
            var pile = Field(search, "pile");
            var area = (Rect)Field(pile, "pileArea");
            var flashlightView = FindFlashlight(search);
            var half = flashlightView.GetComponent<BoxCollider>().size * .5f;
            var generate = pile.GetType().GetMethod("Generate", Members);
            foreach (var seed in new[] { -19341, 12, 102, 2027, 3036, 6073, 9004, 50050 })
            {
                var rows = ((Array)generate.Invoke(pile, new object[] { seed, 3, null, null })).Cast<object>().ToArray();
                var row = rows.Single(item => (string)Field(item, "key") == Id);
                var pos = (Vector3)Field(row, "position");
                var rotation = (Quaternion)Field(row, "rotation");
                var dx = Mathf.Abs((rotation * Vector3.right).x) * half.x +
                    Mathf.Abs((rotation * Vector3.forward).x) * half.z;
                Check(rows.Length == 28 && area.Contains(new Vector2(pos.x, pos.z)) && pos.x - dx >= area.xMin - .001f,
                    $"Seed {seed} generates all finds with the flashlight clear of the left aisle.");
            }
        }

        async Task CloseUp()
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 2 });
            await Frames();
            InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(-52, -65));
            await Frames();
            InputSystem.QueueStateEvent(mouse, new MouseState());
            await Frames();
            for (var notch = 0; notch < 4; notch++)
            {
                InputSystem.QueueDeltaStateEvent(mouse.scroll, new Vector2(0, 120));
                await Frames();
            }
        }

        async Task Capture(string name)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
            await Frames();
        }

        async Task Tap(Key key) => await MoveKeys(key, 3);

        async Task MoveKeys(Key key, int frames)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            await Frames(frames);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames();
        }

        async Task Click(ushort buttons, Vector2 position = default)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = buttons, position = position });
            await Frames();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
            await Frames();
        }

        async Task AimAt(SearchPlayer player, Vector3 world)
        {
            var view = player.ViewCamera.transform;
            var angles = Quaternion.LookRotation(world - view.position).eulerAngles;
            var current = view.eulerAngles;
            InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(
                Mathf.DeltaAngle(current.y, angles.y), -Mathf.DeltaAngle(current.x, angles.x)) / .11f);
            await Frames();
        }
    }

    private static bool Flag(HomeItem item, string name) => (bool)typeof(HomeItem).GetProperty(name, Members).GetValue(item);

    private static JObject Read(string path) => JObject.Parse((string)JObject.Parse(File.ReadAllText(path))["payload"]);

    private static object Field(object target, string name) => target.GetType().GetField(name, Members).GetValue(target);

    private static GameState State(SearchSession session) => (GameState)Field(session, "state");

    private static GameObject Bench(SettlementSession session) => (GameObject)Field(Field(session, "workbench"), "displayed");

    private static GameObject Counter(SettlementSession session) => (GameObject)Field(Field(session, "counter"), "displayed");

    private static SearchItem FindFlashlight(SearchSession session) =>
        ((SearchItem[])Field(session, "items")).Single(item => item.Id == Id);

    private static Vector3? FindAim(Vector3 origin, BoxCollider collider)
    {
        return (from x in new[] { 0f, -.34f, .34f }
                from y in new[] { .31f, 0f, -.31f }
                from z in new[] { 0f, -.34f, .34f }
                let point = collider.transform.TransformPoint(collider.center + Vector3.Scale(collider.size, new Vector3(x, y, z)))
                where Physics.Raycast(origin, point - origin, out var hit, 3f, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) && hit.collider == collider
                select (Vector3?)point).FirstOrDefault();
    }

    private static async Task<SearchSession> SearchReady()
    {
        SearchSession session = null;
        await Wait.Until(() =>
        {
            session = Object.FindAnyObjectByType<SearchSession>();
            return session != null && Field(session, "state") != null && HasControl(session);
        }, because: "the yard has control");
        return session;
    }

    private static async Task<SettlementSession> SettlementReady(string sceneName)
    {
        SettlementSession session = null;
        await Wait.Until(() =>
        {
            session = Object.FindObjectsByType<SettlementSession>().FirstOrDefault(candidate =>
                candidate.gameObject.scene.name == sceneName && HasControl(candidate));
            return session != null;
        }, because: sceneName + " has control");
        return session;
    }

    private static bool HasControl(Component session) => Field(session, "scenes") is object coordinator &&
        (bool)coordinator.GetType().GetProperty("HasControl", Members).GetValue(coordinator);

    private static async Task Frames(int count = 3)
    {
        var until = Time.frameCount + count;
        await Wait.Until(() => Time.frameCount >= until);
    }
}
