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
using UnityEngine.SceneManagement;
using UnityEngine.Video;
using Object = UnityEngine.Object;

public static class CheckSO170
{
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.SO170.Environment";
    private const string Tv = "vintage-crt-a";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    public static object PrepareRoute()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode && !Environment.GetCommandLineArgs()
            .Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"), "An isolated Edit Mode slot is required.");
        var (runId, sampled) = FindOrdinaryPile();
        SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
        {
            Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
            AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
        }));
        var folder = Path.GetFullPath($"Logs/ItemRoutes/SO170-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        var payload = Fixture(runId).ToString(Formatting.None);
        using var hash = SHA256.Create();
        File.WriteAllText(Path.Combine(folder, "slot.json"), new JObject
        {
            ["payload"] = payload,
            ["checksum"] = Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(payload)))
        }.ToString(Formatting.None));
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, "ru");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        return new { folder, runId, sampled };
    }

    public static void Restore()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Stop Play Mode before restoring settings.");
        var saved = SessionState.GetString(RestoreKey, "");
        if (saved.Length == 0) return;
        var previous = JsonConvert.DeserializeObject<string[]>(saved);
        Environment.SetEnvironmentVariable(SaveDir, previous[0]);
        Environment.SetEnvironmentVariable(Locale, previous[1]);
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous[2])
            ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous[2]);
        SessionState.EraseString(RestoreKey);
    }

    public static Task<object> RunRoute() => Run(false);
    public static Task<object> RunResume() => Run(true);

    private static (string Id, int Samples) FindOrdinaryPile()
    {
        var loot = Call(Runtime("LootCatalog"), "Load");
        var story = Call(Runtime("StoryCatalog"), "Load", loot);
        using var state = (GameState)Activator.CreateInstance(typeof(GameState), Members, null,
            new[] { loot, Call(Runtime("QuestCatalog"), "Load", loot), story }, null);
        var scenePath = "Assets/TrashHunter/Scenes/ContainerSearch.unity";
        Require(!SceneManager.GetSceneByPath(scenePath).isLoaded, "Use an Editor without ContainerSearch open for the generator probe.");
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        try
        {
            var session = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SearchSession>(true)).Single();
            Call(session, "StageSearch");
            var pile = Call(session, "PreparePile", loot);
            var spawn = Activator.CreateInstance(Runtime("PlayerPose"));
            var yard = Enum.Parse(Runtime("SearchYard"), "Service");
            for (var n = 1; n <= 512; n++)
            {
                var runId = new Guid(unchecked(n * 19349663), 0, 0, new byte[8]).ToString("N");
                var snapshot = JsonUtility.FromJson(Fixture(runId).ToString(Formatting.None), Runtime("RunSnapshot"));
                Set(state, "current", snapshot);
                var next = Call(state, "PrepareDeparture", 5, pile, spawn, yard);
                if (next == null || !(bool)Call(state, "Validate", next)) continue;
                if (Convert.ToInt32(Field(next, "pileEvent")) != 0) continue;
                var world = ((Array)Field(next, "world")).Cast<object>();
                var loose = world.Where(item => string.IsNullOrEmpty((string)Field(item, "package")))
                    .Select(item => (string)Field(item, "key")).ToHashSet();
                if (loose.Contains(Tv) && loose.Contains("stone-idol") && loose.Contains("home-tag"))
                    return (runId, n);
            }
            throw new InvalidOperationException("No ordinary outing with CRT, idol and house tag in the sample.");
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static async Task<object> Run(bool resume)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        Require(Application.isPlaying && folder != null && folder.StartsWith(Path.GetFullPath("Logs/ItemRoutes/SO170-"),
            StringComparison.OrdinalIgnoreCase), "Expected the isolated SO-170 slot.");
        var slot = Path.Combine(folder, "slot.json");
        var started = Time.frameCount;
        var checks = new List<string>();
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
            if (!resume)
            {
                var home = await Ready<SettlementSession>("Home");
                await Press(Key.Enter);
                Call(Field(home, "scenes"), "Depart", false);
            }
            var yard = await Ready<SearchSession>("ContainerSearch");
            if (resume) await Press(Key.Enter);
            await LockCursor();
            var state = (GameState)Field(yard, "state");
            var player = (SearchPlayer)Field(yard, "player");
            var view = player.ViewCamera.transform;
            var items = (SearchItem[])Field(yard, "items");
            var item = items.Single(i => i.Id == Tv);
            var tv = item.GetComponent<VintageCRTDisplay>();
            var screen = (Renderer)Field(tv, "screen");
            var off = screen.sharedMaterial;
            var pose = new GameObject("SO-170 viewing pose");
            var origin = player.transform.position;
            var facing = Quaternion.Euler(0, player.transform.eulerAngles.y, 0);
            Check(state.Expedition == 6 && Read(slot).Value<int>("pileEvent") == 0 &&
                item.gameObject.activeInHierarchy && !tv.IsPlaying && Seen() == resume,
                "Day six, ordinary yard, CRT off, observation=" + resume);
            Check(!Read(slot)["quests"].Any(), "No pawnshop orders.");
            await FaceScreen();
            if (!resume)
            {
                await Press(Key.R);
                await Film();
                var show = tv.GetComponent<VideoPlayer>();
                Check(show.clip.name == "PuppetShow" && show.clip.audioTrackCount == 0 &&
                    Math.Abs(show.clip.length - 18) < .1 && show.targetTexture.width == 400 && show.targetTexture.height == 300,
                    "Silent 18-second puppet show uses the full 4:3 film buffer.");
                await Pause(2.4);
                Check(!Scheduled() && Elapsed() < 0 && !Seen(), "Only film before the observed eye.");
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "stage.png"));
                await Wait.Until(() => show.time > 14, timeoutMs: 18000, because: "last shot of the puppet");
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "closeup.png"));
                await Wait.Until(() => show.time < 2 && show.frame > 0, timeoutMs: 8000, because: "loop to the stage");
                Check(show.isPlaying && !Scheduled(), "The show loops to the wide shot without another draw.");
                await Press(Key.R);
                Check(!tv.IsPlaying && screen.sharedMaterial == off && !tv.GetComponent<VideoPlayer>().targetTexture,
                    "R restores unlit glass and releases the film buffer.");
                var eye = items.Single(i => i.Id == "stone-idol").transform.Find("Eye socket");
                var near = eye.position + eye.forward * .97f;
                near.y = ((BoxCollider)Field(yard, "containerFloor")).bounds.max.y + .025f;
                pose.transform.SetPositionAndRotation(near,
                    Quaternion.LookRotation(eye.position - near - (view.position - player.transform.position)));
                player.Place(pose.transform);
                Physics.SyncTransforms();
                await Wait.Until(Seen, timeoutMs: 4000, because: "the eye opens and saves the encounter");
                Check(Quaternion.Angle(Quaternion.identity, eye.Find("Upper eyelid hinge").localRotation) > 40,
                    "The real idol opened in this outing and recorded the encounter.");
                await FaceScreen();
                await Press(Key.E, .59f);
                Check(tv.IsPlaying, "Held E starts the same display.");
                await Press(Key.E, .59f);
                Check(!tv.IsPlaying, "Held E stops the display.");
                await Tune(false);
                var frame = tv.GetComponent<VideoPlayer>().frame;
                await Pause(2.5);
                Check(Elapsed() < 0 && tv.GetComponent<VideoPlayer>().frame > frame,
                    "Ordinary film keeps advancing even after the encounter.");
                await Press(Key.R);
                await Tune(true);
                await Wait.Until(() => Elapsed() >= .35f, timeoutMs: 6000);
                Check(Elapsed() < 1.2f && Mathf.Abs(Seconds() - Elapsed() - 2f) < .001f,
                    "Two seconds of film, then the room and double before the visitor.");
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "room.png"));
                await Frames(3);
                await Press(Key.Escape);
                float frozen = Elapsed();
                await Pause(.35);
                Check(Field(yard, "mode").ToString() == "Pause" && frozen == Elapsed(), "Pause freezes the episode.");
                await Press(Key.Escape);
                await LockCursor();
                await Wait.Until(() => Elapsed() >= 4.25f, timeoutMs: 8000);
                Check(screen.sharedMaterial.GetTexture("_Visitor") != null && screen.sharedMaterial.GetTexture("_Room") != null,
                    "Both shelter frames are bound to the glass at full reveal.");
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "visitor.png"));
                await Frames(3);
                var before = tv.GetComponent<VideoPlayer>().frame;
                await Wait.Until(() => !Scheduled(), timeoutMs: 5000);
                Check(Elapsed() < 0 && Seconds() >= 8 && Seconds() < 8.4f &&
                    tv.GetComponent<VideoPlayer>().frame > before && tv.IsPlaying, "Six seconds end on the running silent film.");
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "film.png"));
                await Frames(3);
                await Press(Key.R);
                await Tune(true);
                await Wait.Until(() => Elapsed() >= .25f, timeoutMs: 6000);
                await Press(Key.R);
                Check(!tv.IsPlaying && !Scheduled() && screen.sharedMaterial == off, "Switching off cancels a repeat.");
                await Tune(true);
                await Wait.Until(() => Elapsed() >= .25f, timeoutMs: 6000);
                Check((bool)Call(yard, "SaveWorld") && Seen(), "Saved during the episode.");
            }
            else
            {
                await Tune(true);
                await Wait.Until(() => Elapsed() >= .35f, timeoutMs: 6000);
                Check(Seen() && tv.IsPlaying, "Fresh on-switch after cold load can draw the episode.");
                await Press(Key.R);
                await Tune(false);
                Check(!Scheduled() && Elapsed() < 0, "A new ordinary draw remains possible.");
                await Press(Key.R);
                Check((bool)Call(state, "Take", "home-tag") && (bool)Call(state, "ReadHeldEvidence", false) &&
                    Read(slot).Value<int>("story") != 0, "The house tag still advances the story.");
            }
            Object.Destroy(pose);

            bool Seen() => Read(slot).Value<bool>("stoneIdolSeen");
            bool Scheduled() => (bool)Field(tv, "scheduled");
            float Seconds() => (float)Field(tv, "seconds");
            float Elapsed() => screen.sharedMaterial.GetFloat("_Elapsed");

            async Task Film()
            {
                var film = tv.GetComponent<VideoPlayer>();
                Check(tv.IsPlaying && film && film.audioOutputMode == VideoAudioOutputMode.None &&
                    film.isLooping && film.targetTexture == screen.sharedMaterial.mainTexture &&
                    screen.sharedMaterial.shader.isSupported, "Looping silent video targets this glass.");
                await Wait.Until(() => film.isPlaying && film.frame > 0, timeoutMs: 5000, because: "video decoding");
            }

            async Task Tune(bool episode)
            {
                for (int attempt = 1; attempt <= 64; attempt++)
                {
                    await Press(Key.R);
                    Require(tv.IsPlaying, "R did not start TV. " + Aim());
                    if (Scheduled() == episode)
                    {
                        await Film();
                        Check(Elapsed() < 0 && Seconds() < 2, $"Draw {episode} after {attempt} switches starts with film.");
                        return;
                    }
                    await Press(Key.R);
                }
                throw new InvalidOperationException("No matching draw in 64 switches.");
            }

            string Aim() => $"player={player.transform.position:F3}, camera={view.position:F3}/{view.forward:F3}, " +
                $"cursor={Cursor.lockState}, keyboard={Keyboard.current?.deviceId}/{keyboard.deviceId}, " +
                $"bounds={item.GetComponent<BoxCollider>().bounds}, hit={((RaycastHit)Call(yard,"AimHit")).collider?.name}.";

            async Task FaceScreen()
            {
                await LockCursor();
                pose.transform.SetPositionAndRotation(origin, facing);
                player.Place(pose.transform);
                await Frames(3);
                // Fix the actual rolled item at eye level for comparable images across both sessions.
                var body = item.GetComponent<Rigidbody>();
                body.isKinematic = true;
                item.transform.rotation = facing * Quaternion.Euler(0,180,0);
                item.transform.position += view.position + Vector3.up * .068f + view.forward * .53f - screen.bounds.center;
                Physics.SyncTransforms();
                await Frames(5);
                Check(Field(yard, "aimedItem") as SearchItem == item, "Target CRT. " + Aim());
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
        return new { phase = resume ? "resume" : "route", folder, frames = Time.frameCount - started, passed = checks.Count, checks };

        void Check(bool success, string message)
        {
            Require(success, string.Join("\n", checks.Append("FAILED: " + message)));
            checks.Add(message);
        }

        async Task Press(Key key, float duration = 0f)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            if (duration > 0f) await Pause(duration); else await Frames(3);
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

    private static JObject Fixture(string runId)
    {
        var fixture = Read("AgentScripts/Fixtures/gp070-departure.json");
        fixture["runId"] = runId;
        fixture["food"] = 100;
        fixture["water"] = 100;
        fixture["hasWorkbench"] = true;
        fixture["supplies"] = new JArray();
        return fixture;
    }

    private static Type Runtime(string name) => typeof(GameState).Assembly.GetType("TrashHunter." + name, true);
    private static object Property(object value, string name) => value.GetType().GetProperty(name, Members).GetValue(value);
    private static object Field(object value, string name) => value.GetType().GetField(name, Members).GetValue(value);
    private static void Set(object value, string name, object data) => value.GetType().GetField(name, Members).SetValue(value, data);
    private static object Call(object value, string name, params object[] args) =>
        (value as Type ?? value.GetType()).GetMethod(name, Members).Invoke(value is Type ? null : value, args);
    private static JObject Read(string path) => JObject.Parse((string)JObject.Parse(File.ReadAllText(path))["payload"]);
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
    private static Task Frames(int count)
    {
        var target = Time.frameCount + count;
        return Wait.Until(() => Time.frameCount >= target);
    }
    private static Task Pause(double duration)
    {
        var target = Time.realtimeSinceStartupAsDouble + duration;
        return Wait.Until(() => Time.realtimeSinceStartupAsDouble >= target);
    }
    private static async Task<T> Ready<T>(string scene) where T : Component
    {
        T value = null;
        await Wait.Until(() =>
        {
            value = Object.FindAnyObjectByType<T>();
            return value != null && value.gameObject.scene.name == scene &&
                Field(value, "scenes") is object coordinator && (bool)Property(coordinator, "HasControl");
        }, because: scene + " has control");
        return value;
    }
}
