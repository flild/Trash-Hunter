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
        fixture["supplies"] = new JArray();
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
                var left = eye.position + eye.forward * .97f - eye.right * .24f;
                var right = eye.position + eye.forward * 1.02f + eye.right * .53f;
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
                    var aim = Vector3.Lerp(eye.position - eye.right * .76f, eye.position,
                        Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1, 6, index)));
                    Place(Vector3.Lerp(left, right, progress), aim);
                    if (index == 15) gazeLeft = gaze.localRotation;
                    ScreenCapture.CaptureScreenshot(Path.Combine(frames, $"{index:D3}.png"));
                }
                await Wait.Until(() => File.Exists(Path.Combine(frames, "037.png")));
                Object.Destroy(marker);
                Check(Read(slot).Value<bool>("stoneIdolSeen") &&
                    Quaternion.Angle(Quaternion.identity, upper.localRotation) > 50f,
                    "Looking directly from the pile opens the eye and writes the observation to the autoslot.");
                Check(Quaternion.Angle(gazeLeft, gaze.localRotation) > 12f,
                    $"Shifting sideways changes gaze by {Quaternion.Angle(gazeLeft, gaze.localRotation):F1} degrees.");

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
                var eye = FindIdol(yard).transform.Find("Eye socket");
                Check(Quaternion.Angle(Quaternion.identity, eye.Find("Upper eyelid hinge").localRotation) > 50f,
                    "The same idol restores with the eye already open.");
                await Tap(Key.Enter);
                var home = await ReturnAndSleep(yard);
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

        async Task LockCursor()
        {
            if (Cursor.lockState == CursorLockMode.Locked) return;
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
            await Frames(3);
            InputSystem.QueueStateEvent(mouse, new MouseState());
            await Frames(3);
        }
    }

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
