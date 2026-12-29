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

public static class CheckFD230
{
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.FD230.Environment";
    private const string Idol = "stone-idol";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    public static object PrepareRoute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Environment.GetCommandLineArgs().Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"))
            throw new InvalidOperationException("Run with an isolated slot in Edit Mode.");

        SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
        {
            Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
            AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
        }));
        var folder = Path.GetFullPath($"Logs/ItemRoutes/FD230-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        var fixture = Read("AgentScripts/Fixtures/gp070-departure.json");
        fixture["expedition"] = 1;
        fixture["food"] = 100;
        fixture["water"] = 100;
        fixture["hasWorkbench"] = true;
        fixture["supplies"] = new JArray(
            new JObject { ["id"] = "supply-can", ["expedition"] = 1 },
            new JObject { ["id"] = "supply-water", ["expedition"] = 1 });
        fixture["debtNotice"] = 0;
        var payload = fixture.ToString(Formatting.None);
        using var hash = SHA256.Create();
        File.WriteAllText(Path.Combine(folder, "slot.json"), new JObject
        {
            ["payload"] = payload,
            ["checksum"] = Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(payload)))
        }.ToString(Formatting.None));
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, "ru");
        EditorSceneManager.playModeStartScene =
            AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        return new { folder };
    }

    public static void Restore()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before restoring settings.");
        var saved = SessionState.GetString(RestoreKey, "");
        if (saved.Length == 0) return;
        var previous = JsonConvert.DeserializeObject<string[]>(saved);
        Environment.SetEnvironmentVariable(SaveDir, previous[0]);
        Environment.SetEnvironmentVariable(Locale, previous[1]);
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous[2])
            ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous[2]);
        SessionState.EraseString(RestoreKey);
    }

    public static Task<object> RunRoute() => Run("route");
    public static Task<object> RunResume() => Run("resume");

    private static async Task<object> Run(string phase)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        if (!Application.isPlaying || folder == null ||
            !folder.StartsWith(Path.GetFullPath("Logs/ItemRoutes/FD230-"), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Expected an isolated FD-230 slot.");

        var checks = new List<string>();
        var started = Time.frameCount;
        var slot = Path.Combine(folder, "slot.json");
        var settings = InputSystem.settings;
        var background = settings.backgroundBehavior;
        var editorInput = settings.editorInputBehaviorInPlayMode;
        var hardware = InputSystem.devices.Where(device => device.enabled && device is (Keyboard or Mouse)).ToArray();
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        foreach (var device in hardware) InputSystem.DisableDevice(device);
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        keyboard.MakeCurrent();
        mouse.MakeCurrent();
        try
        {
            if (phase == "route")
            {
                var home = await Ready<SettlementSession>("Home");
                await Tap(Key.Enter);
                Check(!(bool)State(home).GetType().GetProperty("ResumePending", Members).GetValue(State(home)),
                    "Continued the existing early-game slot.");
                var dayTwo = await Depart(home, 2);
                Check(Present("home-tag") && !Present(Idol), "The house tag is present on the second day, independently of the idol.");
                var state = State(dayTwo);
                Call(state, "TickSurvival", 3600f);
                await Seconds(.65);
                Check(state.Expedition == 2 && !Present(Idol), "An hour of elapsed survival time and advancing game frames do not change the expedition or spawn the idol.");
                home = await ReturnAndSleep(dayTwo);
                for (var day = 3; day <= 4; day++)
                {
                    var early = await Depart(home, day);
                    Check(!Present(Idol), $"No idol on day {day}, including a fast route.");
                    home = await ReturnAndSleep(early);
                }

                var fifth = await Depart(home, 5);
                Check(Present(Idol) && !Read(slot).Value<bool>("stoneIdolSeen"), "Day five puts a closed idol in the ordinary pile.");
                var snapshot = Field(State(fifth), "current");
                var unsold = Call(snapshot, "Copy");
                unsold.GetType().GetField("hasSold").SetValue(unsold, false);
                var idolType = typeof(SearchItem).Assembly.GetType("TrashHunter.StoneIdol");
                Check(!(bool)idolType.GetMethod("MayAppear", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new[] { unsold }),
                    "The same day without a first sale cannot introduce the idol.");

                home = await ReturnAndSleep(fifth);
                var sixth = await Depart(home, 6);
                Check(Present(Idol) && !Read(slot).Value<bool>("stoneIdolSeen"), "Leaving the first idol in the pile offers it again.");
                var player = (SearchPlayer)Field(sixth, "player");
                var idol = FindIdol(sixth);
                var eye = idol.transform.Find("Eye socket");
                var gaze = eye.Find("Gaze");
                var upper = eye.Find("Upper eyelid hinge");
                var floor = (BoxCollider)Field(sixth, "containerFloor");
                var marker = new GameObject("FD-230 verification pose");
                var view = player.ViewCamera.transform;
                var level = floor.bounds.max.y + .025f;
                var left = eye.position + eye.forward * .91f - eye.right * .27f;
                var right = eye.position + eye.forward * .98f + eye.right * .54f;
                left.y = right.y = level;

                await LockCursor();
                await Tap(Key.F);
                Check(view.Find("Player Flashlight")?.GetComponent<Light>().enabled == true, "F illuminates the ordinary pile for the clip.");
                await Tap(Key.Escape);
                Check(Field(sixth, "mode").ToString() == "Pause", $"Escape opens the pause menu (mode {Field(sixth, "mode")}).");
                Place(left, eye.position);
                await Seconds(.65);
                Check(Quaternion.Angle(Quaternion.identity, upper.localRotation) < 1f && !Read(slot).Value<bool>("stoneIdolSeen"),
                    "Pausing with a direct view of the idol leaves the lid closed.");
                await Tap(Key.Escape);
                await LockCursor();
                Place(left, eye.position - eye.right * .76f);
                await Seconds(.1);
                Check(Quaternion.Angle(Quaternion.identity, upper.localRotation) < 1f, "Looking off the idol leaves the eye closed.");
                var direction = eye.position - view.position;
                var shape = idol.GetComponent<BoxCollider>();
                var rayHits = Physics.Raycast(view.position, direction.normalized, out var firstHit, 2.8f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                Check(rayHits && firstHit.collider == shape,
                    $"The first ray hits the idol: player={player.transform.position:F2}, camera={view.position:F2}, eye={eye.position:F2}, bounds={shape.bounds}, hit={firstHit.collider?.name}.");

                var frames = Path.Combine(folder, "clip-frames");
                Directory.CreateDirectory(frames);
                var captureStart = Time.realtimeSinceStartupAsDouble;
                var gazeLeft = Quaternion.identity;
                for (int index = 0; index < 38; index++)
                {
                    await Wait.Until(() => Time.realtimeSinceStartupAsDouble >= captureStart + index / 16d);
                    var progress = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(15, 33, index));
                    var aim = Vector3.Lerp(eye.position - eye.right * .76f, eye.position + eye.right * .14f,
                        Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1, 6, index)));
                    Place(Vector3.Lerp(left, right, progress), aim);
                    if (index == 15) gazeLeft = gaze.localRotation;
                    ScreenCapture.CaptureScreenshot(Path.Combine(frames, $"{index:D3}.png"));
                    await Frames(1);
                }
                await Wait.Until(() => File.Exists(Path.Combine(frames, "037.png")));
                Check(Read(slot).Value<bool>("stoneIdolSeen") &&
                    Quaternion.Angle(Quaternion.identity, upper.localRotation) > 50f,
                    "Looking directly from the pile opens the eye and writes the observation to the autoslot.");
                Check(Quaternion.Angle(gazeLeft, gaze.localRotation) > 12f,
                    $"Shifting sideways changes gaze by {Quaternion.Angle(gazeLeft, gaze.localRotation):F1} degrees.");
                var distant = eye.position + eye.forward * 3.1f - eye.right * .9f;
                distant.y = level;
                Place(distant, eye.position - eye.right * 5f);
                await Seconds(.75);
                Check(Vector3.Distance(view.position, eye.position) > 2.8f &&
                      GazeError(gaze, view) < 3f && Read(slot).Value<bool>("stoneIdolSeen"),
                    "Once awake the globe still follows when the player looks away beyond the wake radius.");
                var effect = Field(sixth, "stoneIdol");
                var sideStop = EyeLimit("GazeSideLimit");
                var upperStop = EyeLimit("GazeUpLimit");
                var lowerStop = EyeLimit("GazeDownLimit");
                var leftLimit = SampleGaze(new Vector3(-3f, 0f, .05f));
                var rightLimit = SampleGaze(new Vector3(3f, 0f, .05f));
                Check(sideStop < 90f && Mathf.Abs(leftLimit.y + sideStop) < 1f && Mathf.Abs(rightLimit.y - sideStop) < 1f,
                    $"The eye stops at both sides of the socket ({leftLimit.y:F1}°, {rightLimit.y:F1}°).");
                var topLimit = SampleGaze(new Vector3(0f, 3f, .05f));
                var bottomLimit = SampleGaze(new Vector3(0f, -3f, .05f));
                Check(upperStop < 90f && lowerStop < 90f &&
                      Mathf.Abs(topLimit.x + upperStop) < 1f && Mathf.Abs(bottomLimit.x - lowerStop) < 1f,
                    $"The eye stops at the upper and lower edges ({-topLimit.x:F1}° up, {bottomLimit.x:F1}° down).");
                var rearLeft = SampleGaze(new Vector3(-.03f, 0f, -3f));
                var rearRight = SampleGaze(new Vector3(.03f, 0f, -3f));
                Check(Mathf.Abs(rearLeft.y) < 2f && Mathf.Abs(rearRight.y) < 2f,
                    "Passing directly behind brings the pupil smoothly to neutral instead of turning backward.");
                Object.Destroy(marker);

                float EyeLimit(string name) =>
                    (float)effect.GetType().GetField(name, BindingFlags.Static | BindingFlags.NonPublic).GetRawConstantValue();

                Vector2 SampleGaze(Vector3 viewerOffset)
                {
                    marker.transform.position = eye.TransformPoint(viewerOffset);
                    Call(effect, "Follow", marker.transform, shape, .85f, false);
                    var angles = gaze.localEulerAngles;
                    return new Vector2(Mathf.DeltaAngle(0f, angles.x), Mathf.DeltaAngle(0f, angles.y));
                }

                void Place(Vector3 position, Vector3 target)
                {
                    marker.transform.SetPositionAndRotation(position,
                        Quaternion.LookRotation(target - position - (view.position - player.transform.position)));
                    player.Place(marker.transform);
                    Physics.SyncTransforms();
                }
            }
            else
            {
                var yard = await Ready<SearchSession>("ContainerSearch");
                Check(State(yard).Expedition == 6 && Present(Idol) && Read(slot).Value<bool>("stoneIdolSeen"),
                    "The saved sixth-day manifest and observation survive a cold restart.");
                var item = FindIdol(yard);
                var eye = item.transform.Find("Eye socket");
                var lid = eye.Find("Upper eyelid hinge");
                Check(Quaternion.Angle(Quaternion.identity, lid.localRotation) > 50f,
                    "The same idol restores with the eye already open.");
                await Tap(Key.Enter);
                await LockCursor();
                var player = (SearchPlayer)Field(yard, "player");
                var camera = player.ViewCamera;
                var view = camera.transform;
                var floor = (BoxCollider)Field(yard, "containerFloor");
                var position = eye.position + eye.forward * .97f;
                position.y = floor.bounds.max.y + .025f;
                var marker = new GameObject("FD-230 inspection pose");
                marker.transform.SetPositionAndRotation(position,
                    Quaternion.LookRotation(eye.position - position - (view.position - player.transform.position)));
                player.Place(marker.transform);
                Physics.SyncTransforms();
                Check(Physics.Raycast(view.position, (eye.position - view.position).normalized, out var hit, 2.8f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider == item.GetComponent<BoxCollider>(),
                    $"The hand route reaches the idol, first hit {hit.collider?.name}.");
                Object.Destroy(marker);
                Call(yard, "GrabWorldItem", item, hit, true);
                await Tap(Key.Q);
                Check(State(yard).HeldItemId == Idol && (bool)Field(yard, "inspecting"),
                    "Q starts the normal hand inspection.");
                var gaze = eye.Find("Gaze");
                await Seconds(.65);
                Check(GazeError(gaze, view) < 3f, "The eye meets the camera in hand inspection.");
                var detail = Path.Combine(folder, "inspection-frames");
                Directory.CreateDirectory(detail);
                var inspectStart = Time.realtimeSinceStartupAsDouble;
                var minLid = 180f;
                var reopened = false;
                for (int index = 0; index < 69; index++)
                {
                    await Wait.Until(() => Time.realtimeSinceStartupAsDouble >= inspectStart + index / 16d);
                    if (index is 5 or 33 or 54)
                    {
                        var previous = gaze.localRotation;
                        await TurnHand(new Vector2(index == 33 ? -110f : 55f, 0f));
                        if (index == 5)
                            Check(GazeError(gaze, view) > 8f && Quaternion.Angle(previous, gaze.localRotation) < 31f &&
                                  Vector3.Dot(eye.forward, (view.position - eye.position).normalized) > .5f,
                                $"Turning the idol leaves the lid aperture visible and the eye lags by {GazeError(gaze, view):F1} degrees.");
                    }
                    if (index is 20 or 48 or 66)
                        Check(GazeError(gaze, view) < 3f, $"The globe settles on the camera after turn {index}: error {GazeError(gaze, view):F1} degrees.");
                    var angle = Quaternion.Angle(Quaternion.identity, lid.localRotation);
                    minLid = Mathf.Min(angle, minLid);
                    reopened |= minLid < 8f && angle > 54f;
                    ScreenCapture.CaptureScreenshot(Path.Combine(detail, $"{index:D3}.png"));
                    await Frames(1);
                }
                Check(reopened, $"The stone eyelid blinks shut and reopens during inspection (minimum angle {minLid:F1}).");
                var front = item.transform.rotation;
                for (int turn = 0; turn < 4; turn++)
                {
                    await TurnHand(new Vector2(90f / .55f, 0f));
                    if (turn == 1)
                    {
                        Check(Quaternion.Angle(front, item.transform.rotation) > 175f,
                            "The full back of the idol is visible in hand inspection.");
                        ScreenCapture.CaptureScreenshot(Path.Combine(detail, "back.png"));
                    }
                }
                Check(Quaternion.Angle(front, item.transform.rotation) < 3f,
                    "Hand inspection completes a full turn and returns to the front.");
                var quarterTilt = view.rotation * Quaternion.Euler(90f, 0f, 0f) * Quaternion.Inverse(view.rotation);
                await TurnHand(new Vector2(0f, 90f / .55f));
                Check(Quaternion.Angle(quarterTilt * front, item.transform.rotation) < 3f,
                    "Hand inspection can tilt the idol a full quarter turn to see its base.");
                await TurnHand(new Vector2(0f, -180f / .55f));
                Check(Quaternion.Angle(Quaternion.Inverse(quarterTilt) * front, item.transform.rotation) < 3f,
                    "Hand inspection can turn the idol the other way to see its top.");
                await TurnHand(new Vector2(0f, 90f / .55f));
                var sclera = gaze.Find("Cornea").GetComponent<Renderer>().sharedMaterial.mainTexture;
                Check(sclera != null && sclera.name == "IdolSclera" && sclera.width == 1024,
                    "The moving cornea renders a dedicated sclera texture.");
                for (int zoom = 0; zoom < 4; zoom++)
                {
                    InputSystem.QueueStateEvent(mouse, new MouseState { scroll = Vector2.up * 120f });
                    await Frames(1);
                    InputSystem.QueueStateEvent(mouse, new MouseState());
                    await Frames(1);
                }
                await Wait.Until(() => Quaternion.Angle(Quaternion.identity, lid.localRotation) > 55f);
                await Seconds(.3);
                var closeup = Path.Combine(detail, "closeup.png");
                ScreenCapture.CaptureScreenshot(closeup);
                await Wait.Until(() => File.Exists(closeup) && File.Exists(Path.Combine(detail, "068.png")));
                await Tap(Key.Q);
                await Seconds(.23);
                Check((bool)Call(yard, "ApplyBagPlacement", new BagPlacement(0, 0, 4, 5, false)),
                    "The unsellable idol still fits in the backpack.");
                var home = await ReturnAndSleep(yard);
                Check(State(home).Home.Single().key == Idol, "The packed idol arrives in home stock.");
                Call(home, "OpenBench");
                await Tap(Key.Q);
                Check(Field(home, "mode").ToString() == "BenchInspect", "Q opens the workbench inspection.");
                var bench = (Workbench)Field(home, "workbench");
                var benchEye = ((GameObject)Field(bench, "displayed")).transform.Find("Eye socket");
                var homeCamera = ((Camera)Field(home, "viewCamera")).transform;
                var benchFront = benchEye.forward;
                var halfTurn = new Vector2(180f / .55f, 0f);
                Call(bench, "MoveInspection", halfTurn, false, 0f);
                Check(Vector3.Dot(benchFront, benchEye.forward) < -.99f, "The workbench can show the back of the idol.");
                Call(bench, "MoveInspection", halfTurn, false, 0f);
                await Seconds(.65);
                Check(GazeError(benchEye.Find("Gaze"), homeCamera) < 3f, "The workbench preview also meets the camera after rotation.");
                await Tap(Key.Escape);
                Check((bool)Call(State(home), "ResolveSupply", 0, true, false) &&
                      (bool)Call(State(home), "ResolveSupply", 0, true, false),
                    "Home food and water restore access to the trader after the long-day check.");
                Check((bool)State(home).GetType().GetProperty("CanVisitContact", Members).GetValue(State(home)),
                    "The standard travel gate allows the trader visit.");
                Call(home, "Travel", RunLocation.Trader);
                var trader = await Ready<SettlementSession>("Trader");
                Call(trader, "UpdateTraderTarget", Field(trader, "traderCounterTop"), true);
                var stock = State(trader);
                var statue = stock.Home.Single();
                var price = stock.Quote(statue);
                var cash = stock.Balance;
                Check(price.Price == 0 && !stock.Sell(price) && stock.Balance == cash && stock.Home.Contains(statue),
                    "The single-item sale cannot remove or pay for the idol.");
                await Tap(Key.Q);
                Check(Field(trader, "mode").ToString() == "Evidence", "Trader stock offers visual inspection.");
                var counter = (CounterDisplay)Field(trader, "counter");
                var counterEye = ((GameObject)Field(counter, "displayed")).transform.Find("Eye socket");
                var counterFront = counterEye.forward;
                Call(counter, "MoveInspection", halfTurn, false, 0f);
                Check(Vector3.Dot(counterFront, counterEye.forward) < -.99f, "The trader can show the back of the idol.");
                Call(counter, "MoveInspection", halfTurn, false, 0f);
                await Seconds(.65);
                Check(GazeError(counterEye.Find("Gaze"), ((Camera)Field(trader, "viewCamera")).transform) < 3f,
                    "The trader preview meets the camera after rotation.");
                await Tap(Key.Escape);
                Call(trader, "UpdateTraderTarget", Field(trader, "dealer"), true);
                Call(trader, "BeginSale");
                var saleTable = Object.FindAnyObjectByType<SaleTableView>();
                var rows = (List<UnityEngine.UI.Button>)Field(saleTable, "rows");
                Check(rows.Count == 1 && !rows[0].interactable &&
                      rows[0].transform.Find("Action").GetComponent<UnityEngine.UI.Text>().text.Length == 0 &&
                      !((UnityEngine.UI.Button)Field(saleTable, "confirm")).interactable,
                    "In the sale table the idol cannot be added or confirmed and has no price.");
                Call(trader, "CancelTableSale");
                Call(trader, "Travel", RunLocation.Home);
                home = await Ready<SettlementSession>("Home");
                await Depart(home, 7);
                Check(!Present(Idol) && Read(slot).Value<bool>("stoneIdolSeen"), "A seen idol is not generated on the next visit.");
            }
        }
        finally
        {
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
            foreach (var device in hardware) InputSystem.EnableDevice(device);
            settings.backgroundBehavior = background;
            settings.editorInputBehaviorInPlayMode = editorInput;
        }

        return new { phase, folder, frames = Time.frameCount - started, passed = checks.Count, checks };

        bool Present(string id) => Read(slot)["world"].Any(item => item.Value<string>("key") == id);

        void Check(bool success, string message)
        {
            if (!success) throw new InvalidOperationException(string.Join("\n", checks.Append("FAILED: " + message)));
            checks.Add(message);
        }

        async Task<SearchSession> Depart(SettlementSession home, int day)
        {
            Call(Field(home, "scenes"), "Depart", false);
            var yard = await Ready<SearchSession>("ContainerSearch");
            Check(State(yard).Expedition == day, $"Service yard opened for day {day}.");
            return yard;
        }

        async Task<SettlementSession> ReturnAndSleep(SearchSession yard)
        {
            var state = State(yard);
            Check((bool)Call(Field(yard, "scenes"), "SaveAndTravel",
                (Func<bool>)(() => (bool)Call(state, "ReturnHome", state.Expedition))), $"Returned from day {state.Expedition}.");
            var home = await Ready<SettlementSession>("Home");
            if (Read(slot).Value<int>("debtNotice") == 1)
                Check((bool)Call(State(home), "ReadDebtNotice"), "The normal debt notice can be read after the fifth return.");
            Check((bool)Call(State(home), "Sleep"), "The normal sleep action allows another departure.");
            return home;
        }

        async Task Tap(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            await Frames(3);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames(3);
        }

        async Task TurnHand(Vector2 delta)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { delta = delta });
            await Frames(1);
            InputSystem.QueueStateEvent(mouse, new MouseState());
            await Frames(1);
        }

        async Task LockCursor()
        {
            if (Cursor.lockState == CursorLockMode.Locked) return;
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
            await Frames(3);
            InputSystem.QueueStateEvent(mouse, new MouseState());
            await Frames(3);
        }
    }

    private static float GazeError(Transform gaze, Transform viewer) =>
        Vector3.Angle(gaze.forward, viewer.position - gaze.position);

    private static SearchItem FindIdol(SearchSession yard) =>
        ((SearchItem[])Field(yard, "items")).Single(item => item.Id == Idol);

    private static async Task<T> Ready<T>(string scene) where T : Component
    {
        T value = null;
        await Wait.Until(() =>
        {
            value = Object.FindAnyObjectByType<T>();
            return value != null && value.gameObject.scene.name == scene &&
                Field(value, "scenes") is object coordinator &&
                (bool)coordinator.GetType().GetProperty("HasControl", Members).GetValue(coordinator);
        }, because: scene + " has control");
        return value;
    }

    private static async Task Frames(int count)
    {
        var target = Time.frameCount + count;
        await Wait.Until(() => Time.frameCount >= target);
    }

    private static async Task Seconds(double elapsed)
    {
        var target = Time.realtimeSinceStartupAsDouble + elapsed;
        await Wait.Until(() => Time.realtimeSinceStartupAsDouble >= target);
    }

    private static GameState State(Component value) => (GameState)Field(value, "state");
    private static object Field(object value, string name) => value.GetType().GetField(name, Members).GetValue(value);
    private static object Call(object value, string name, params object[] args) =>
        value.GetType().GetMethod(name, Members).Invoke(value, args);
    private static JObject Read(string path) => JObject.Parse((string)JObject.Parse(File.ReadAllText(path))["payload"]);
}
