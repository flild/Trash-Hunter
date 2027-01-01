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

public static class CheckYardContainerService
{
    public static object PrepareRoute() => CheckYardContainer.Prepare("ContainerSearch");
    public static Task<object> RunRoute() => CheckYardContainer.Run("ContainerSearch");
    public static void Restore() => CheckYardContainer.Restore();
}

public static class CheckYardContainerWorkshop
{
    public static object PrepareRoute() => CheckYardContainer.Prepare("SecondYard");
    public static Task<object> RunRoute() => CheckYardContainer.Run("SecondYard");
    public static void Restore() => CheckYardContainer.Restore();
}

public static class CheckYardContainerCrows
{
    public static object PrepareRoute() => CheckYardContainer.Prepare("SecondYard", watching: true);
    public static Task<object> RunRoute() => CheckYardContainer.Run("SecondYard", verifyLight: true, watching: true);
    public static void Restore() => CheckYardContainer.Restore();
}

public static class CheckYardContainerResidential
{
    public static object PrepareRoute() => CheckYardContainer.Prepare("ResidentialYard");
    public static Task<object> RunRoute() => CheckYardContainer.Run("ResidentialYard");
    public static void Restore() => CheckYardContainer.Restore();
}

public static class CheckYardContainerResidentialMove
{
    public static object PrepareRoute() => CheckYardContainer.Prepare("ResidentialYard", moving: true);
    public static Task<object> RunRoute() => CheckYardContainer.Run("ResidentialYard", moving: true);
    public static void Restore() => CheckYardContainer.Restore();
}

public static class CheckYardContainerResidentialArgument
{
    public static object PrepareRoute() => CheckYardContainer.Prepare("ResidentialYard", argument: true);
    public static Task<object> RunRoute() => CheckYardContainer.Run("ResidentialYard", argument: true);
    public static void Restore() => CheckYardContainer.Restore();
}

public static class CheckYardContainerResidentialArgumentMove
{
    public static object PrepareRoute() => CheckYardContainer.Prepare("ResidentialYard", moving: true, argument: true);
    public static Task<object> RunRoute() => CheckYardContainer.Run("ResidentialYard", moving: true, argument: true);
    public static void Restore() => CheckYardContainer.Restore();
}

public static class CheckFD210Service
{
    public static object PrepareRoute() => CheckYardContainer.Prepare("ContainerSearch");
    public static Task<object> RunRoute() => CheckYardContainer.Run("ContainerSearch", verifyLight: true);
    public static void Restore() => CheckYardContainer.Restore();
}

public static class CheckFD210Workshop
{
    public static object PrepareRoute() => CheckYardContainer.Prepare("SecondYard");
    public static Task<object> RunRoute() => CheckYardContainer.Run("SecondYard", verifyLight: true);
    public static void Restore() => CheckYardContainer.Restore();
}

public static class CheckFD210Residential
{
    public static object PrepareRoute() => CheckYardContainer.Prepare("ResidentialYard", stairwell: true);
    public static Task<object> RunRoute() => CheckYardContainer.Run("ResidentialYard", verifyLight: true);
    public static void Restore() => CheckYardContainer.Restore();
}

public static class CheckFD210Cart
{
    public static object PrepareRoute() => CheckYardContainer.Prepare("ContainerSearch", useCart: true);
    public static Task<object> RunRoute() => CheckYardContainer.Run("ContainerSearch", verifyLight: true, verifyCart: true);
    public static void Restore() => CheckYardContainer.Restore();
}

public static class CheckYardContainer
{
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.YardContainerRoute";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static object Prepare(string scene, bool useCart = false, bool stairwell = false, bool moving = false, bool argument = false, bool watching = false)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Environment.GetCommandLineArgs().Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"))
            throw new InvalidOperationException("Prepare an isolated fixture in Edit Mode.");

        var fixture = scene switch
        {
            "ResidentialYard" => "gp070-departure",
            "SecondYard" => watching ? "gp070-departure" : "gp010-SecondYard",
            _ => "gp010-ContainerSearch"
        };
        var envelope = JObject.Parse(File.ReadAllText("AgentScripts/Fixtures/" + fixture + ".json"));
        if (scene == "ResidentialYard" || useCart || watching)
        {
            var payload = JObject.Parse((string)envelope["payload"]);
            if (watching)
            {
                payload["story"] = 7;
                payload["stoneIdolSeen"] = true;
                payload["runId"] = (6247 - 6 * 1009).ToString("x8") + "f1be47fe8490f649f7dfaf77";
            }
            else if (useCart)
            {
                payload["hasCart"] = true;
                payload["carrier"] = 3;
            }
            else
                payload["hasResidentialAccess"] = true;
            if (stairwell || moving || argument)
            {
                // Argument alone, or both balcony and stairwell.
                int seed = argument ? (moving ? 5114 : 5140) : (moving ? 205325353 : 256);
                payload["expedition"] = 4;
                payload["supplies"][0]["expedition"] = 4;
                payload["runId"] = (seed - 5 * 1009).ToString("x8") + "f1be47fe8490f649f7dfaf77";
            }
            var json = payload.ToString(Formatting.None);
            using var sha = SHA256.Create();
            envelope["payload"] = json;
            envelope["checksum"] = Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(json)));
        }
        var folder = Path.GetFullPath("Logs/ItemRoutes/YardContainer-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "slot.json"), envelope.ToString(Formatting.None));
        SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
        {
            Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
            AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
        }));
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, "ru");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        return new { folder };
    }

    public static void Restore()
    {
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

    public static async Task<object> Run(string scene, bool verifyLight = false, bool verifyCart = false, bool moving = false, bool argument = false, bool watching = false)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        if (!Application.isPlaying || folder == null ||
            !folder.StartsWith(Path.GetFullPath("Logs/ItemRoutes/YardContainer-"), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Expected an isolated container route.");

        var settings = InputSystem.settings;
        var background = settings.backgroundBehavior;
        var editorInput = settings.editorInputBehaviorInPlayMode;
        var physical = InputSystem.devices.Where(device => device.enabled && device is (Keyboard or Mouse)).ToArray();
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        foreach (var device in physical)
            InputSystem.DisableDevice(device);
        var keys = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        GameObject marker = null;
        var checks = new List<string>();
        var started = Time.frameCount;
        try
        {
            if (scene == "ResidentialYard" || watching)
            {
                SettlementSession home = null;
                await Wait.Until(() => (home = Object.FindAnyObjectByType<SettlementSession>()) != null && HasControl(home));
                await Tap(Key.Enter);
                var coordinator = Field(home, "scenes");
                if (watching) coordinator.GetType().GetMethod("Depart", Members).Invoke(coordinator, new object[] { true });
                else coordinator.GetType().GetMethod("DepartResidential", Members).Invoke(coordinator, null);
            }
            SearchSession session = null;
            await Wait.Until(() =>
            {
                session = Object.FindAnyObjectByType<SearchSession>();
                return session != null && HasControl(session);
            });
            Check(session.gameObject.scene.name == scene, "Loaded " + scene + " from " + session.gameObject.scene.name + ".");
            var state = (GameState)Field(session, "state");
            var player = (SearchPlayer)Field(session, "player");
            var view = player.ViewCamera.transform;
            var shell = GameObject.Find("Search container shell");
            Check(shell != null && shell.GetComponentsInChildren<MeshRenderer>().Single().enabled,
                "The replacement shell is enabled.");
            if (Field(session, "mode").ToString() == "Continue")
                await Tap(Key.Enter);
            Check(Field(session, "mode").ToString() == "Search", "The yard is playable.");
            if (Cursor.lockState != CursorLockMode.Locked)
                await MouseButtons(1);

            if (scene == "ResidentialYard")
            {
                var neighbours = (GameObject)Field(session, "arguingNeighbours");
                Check(neighbours.activeInHierarchy == argument, "Expected neighbours present: " + argument);
                if (argument)
                {
                    marker = new GameObject("Porch view position");
                    await WatchArgument();
                }
                else if (moving)
                {
                    Check(Field(Field(state, "current"), "pileEvent").ToString() == "Move",
                        "Moving day in the residential yard.");
                    var actor = Resident();
                    await Wait.Until(() => actor.GetCurrentAnimatorStateInfo(0).normalizedTime >= .2f);
                    Check(Stream(actor) > .3f, "Resident pours during moving day.");
                    var head = actor.GetComponentInChildren<SkinnedMeshRenderer>().bones.Single(b => b.name == "Head");
                    var screen = player.ViewCamera.WorldToViewportPoint(head.position);
                    Check(screen.z > 0 && screen.x is > 0 and < 1 && screen.y is > 0 and < 1,
                        $"Resident in view from {view.position:F2} at {screen:F2}.");
                    await Capture("resident-entry");
                }
                else if (verifyLight)
                {
                    Check(state.Expedition == 5 && (int)Field(Field(state, "current"), "pileSeed") == 256 &&
                        ((SearchItem[])Field(session, "items")).Any(i => i.Id == "lottery-ticket" && i.gameObject.activeInHierarchy),
                        "Trip five includes the drawn lottery ticket.");
                    await WatchStairwell(true);
                }
                else
                {
                    var lights = session.GetComponent<StairwellLights>();
                    Check(!((GameObject)Field(session, "balconyResident")).activeSelf, "No resident on the control visit.");
                    Check(!lights.enabled && ((MeshRenderer[])Field(lights, "panes")).All(p => !p.enabled),
                        "No stairwell event on the control visit. Original facade visible.");
                }
            }

            Light beam = null;
            if (verifyLight)
            {
                Check(player.ViewCamera.clearFlags == CameraClearFlags.Skybox &&
                    RenderSettings.skybox?.name == "Yard Overcast" && RenderSettings.sun?.shadows == LightShadows.Soft &&
                    RenderSettings.ambientMode == UnityEngine.Rendering.AmbientMode.Trilight,
                    "Game camera renders the overcast sky with diffuse ambient and soft directional shadows.");
                var controls = (UnityEngine.UI.Text)Field(Object.FindAnyObjectByType<SearchHud>(), "controls");
                Canvas.ForceUpdateCanvases();
                Check(controls.text.Contains("F Фонарь") && controls.cachedTextGenerator.lineCount == 2,
                    "The search HUD displays F and keeps both lines within the controls block.");
                if (scene == "ContainerSearch" && !verifyCart)
                {
                    var english = JObject.Parse(Resources.Load<TextAsset>("Localization/en").text)["entries"];
                    var layout = controls.GetGenerationSettings(controls.rectTransform.rect.size);
                    foreach (var key in new[] { "search.controlsWithoutBag", "search.controlsWithBag", "cart.searchControls", "home.walkControls" })
                    {
                        var text = (string)english.Single(entry => (string)entry["key"] == key)["value"];
                        var generator = new TextGenerator();
                        Check(text.Contains("F Flashlight") || text.Contains("F  Flashlight"), key + " contains the English F binding.");
                        Check(generator.Populate(text, layout) && generator.lineCount == text.Count(c => c == '\n') + 1,
                            key + " fits the English controls without extra wrapping.");
                    }
                }
                await Tap(Key.F);
                beam = view.Find("Player Flashlight")?.GetComponent<Light>();
                Check(beam != null && beam.enabled && beam.type == LightType.Spot && beam.shadows == LightShadows.Soft &&
                    beam.GetComponent<Renderer>() == null && state.HeldItemId == null,
                    "F activates the camera-aligned shadowed light with an empty hand.");
                await Tap(Key.F);
                Check(!beam.enabled, "F turns off the same light.");
            }

            marker ??= new GameObject("Container view position");
            if (verifyCart)
            {
                var cart = (Component)Field(session, "cart");
                Check(cart != null && state.Bag.Width == 34, "The isolated search slot starts with the current cart.");
                var pushing = cart.GetType().GetProperty("Pushing", Members);
                marker.transform.SetPositionAndRotation(cart.transform.TransformPoint(new Vector3(0, 0, -1.35f)), cart.transform.rotation);
                player.Place(marker.transform);
                await Frames();
                await AimAt((Vector3)cart.GetType().GetProperty("Handle", Members).GetValue(cart));
                await Tap(Key.F);
                Check(beam.enabled && !(bool)pushing.GetValue(cart),
                    $"F switches the light without gripping the cart. Player {player.transform.position:F2}, camera {view.position:F2}, first hit {CameraHit()}.");
                await Tap(Key.E);
                Check((bool)pushing.GetValue(cart), "E grips the handle while the beam is on.");
                await Tap(Key.F);
                Check(!beam.enabled && (bool)pushing.GetValue(cart), "F turns off the beam without releasing the handle.");
                await Tap(Key.E);
                Check(!(bool)pushing.GetValue(cart), "E releases the handle.");
                return new { phase = "route", scene, checks, folder, passed = checks.Count, frames = Time.frameCount - started };
            }

            if (watching)
            {
                await WatchFlock();
            }
            else if (verifyLight && scene == "SecondYard")
            {
                var birds = session.gameObject.scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<CrowIdle>(true))
                    .OrderBy(b => b.transform.position.x).Select(b => b.GetComponent<Animator>()).ToArray();
                Check(birds.Length == 5 && birds.All(b => b.isActiveAndEnabled && !b.GetComponentInChildren<Collider>(true)),
                    "Five animated crows without colliders.");
                var heads = birds.Select(b => b.GetComponentInChildren<SkinnedMeshRenderer>().bones.Single(t => t.name == "Head")).ToArray();
                var initial = heads.Select(h => h.localRotation).ToArray();
                var start = birds.Select(b => b.GetCurrentAnimatorStateInfo(0).normalizedTime).ToArray();
                await WatchWire(new Vector3(-3.55f, 0, -3.04f), "wire-wide");
                var middle = heads.Select(h => h.localRotation).ToArray();
                await WatchWire(new Vector3(3.2f, 0, 4.3f), "wire-near");
                var end = birds.Select(b => b.GetCurrentAnimatorStateInfo(0).normalizedTime).ToArray();
                var phases = end.Select(t => Mathf.Repeat(t, 1)).OrderBy(t => t).ToArray();
                var gaps = phases.Skip(1).Append(phases[0] + 1).Zip(phases, (a, b) => a - b);
                Check(gaps.Min() > .1f && end.Zip(start, (a, b) => a - b).Min() > .1f,
                    "Distinct moving idle phases: " + string.Join(", ", phases.Select(p => p.ToString("F3"))));
                var turns = heads.Select((h, i) => Mathf.Max(Quaternion.Angle(middle[i], initial[i]),
                    Quaternion.Angle(h.localRotation, initial[i]))).ToArray();
                Check(turns.Count(t => t > 1) >= 3, "Head turns in degrees: " + string.Join(", ", turns.Select(t => t.ToString("F2"))));
                Check(birds.All(b => !Physics.Linecast(view.position, b.transform.position + Vector3.up * .18f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)), "Clear sight to all five crows.");

                var homeSeats = birds.Select(b => b.transform.position).ToArray();
                var flight = birds[4].GetComponentInParent<CrowFlight>();
                Check(flight && homeSeats[4].x > 1.87f && homeSeats[3].x > 1.34f, "Both right crows start perched.");
                var destination = new[] { ((Pose)Field(flight, "followerPerch")).position, ((Pose)Field(flight, "leaderPerch")).position };
                marker.transform.SetPositionAndRotation(new Vector3(3.1f, 0, 2.7f), Quaternion.Euler(-46, 0, 0));
                player.Place(marker.transform);
                await Frames();
                await WalkBesideSkip(Key.W, 5.2f);
                await AimAt(new Vector3(.35f, 5.85f, 7.55f));
                await FollowPair(true, true);
                await Frames(45);
                Check(Seated(true), "The pair stays away while the player stands still.");
                await AimAt(view.position + Vector3.forward);
                await WalkBesideSkip(Key.S, 2.7f);
                await FollowPair(false, false);
                await WalkBesideSkip(Key.W, 5.2f);
                await FollowPair(true, false);

                var savedAt = player.transform.position;
                await ReloadByWire();
                await Frames(90);
                var restored = Object.FindObjectsByType<CrowIdle>().OrderBy(b => b.transform.position.x).ToArray();
                Check(session.gameObject.scene.name == scene && Vector3.Distance(savedAt, player.transform.position) < .15f &&
                    restored.Length == 5 && restored.Select(b => b.transform.position).SequenceEqual(homeSeats),
                    $"F5 reload near the wire, player {player.transform.position:F2}, original five seats.");

                bool Seated(bool away) => birds.Select((bird, i) => bird.transform.position ==
                    (away && i >= 3 ? destination[i - 3] : homeSeats[i])).All(b => b);

                async Task FollowPair(bool away, bool capture)
                {
                    float delay = -1, highest = 0;
                    var startedAt = Time.time;
                    bool firstShot = false, secondShot = false, landing = false;
                    while (!Seated(away) && Time.time - startedAt < 4)
                    {
                        await Awaitable.NextFrameAsync();
                        float clock = (float)Field(flight, "clock");
                        if (birds[3].transform.position.y > 5.03f && delay < 0 && clock < 1)
                            delay = clock;
                        highest = Mathf.Max(highest, birds[4].transform.position.y);
                        if (!capture) continue;
                        if (!firstShot && clock > .54f)
                        {
                            firstShot = true;
                            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "launch.png"));
                        }
                        if (!secondShot && clock > 1.16f)
                        {
                            secondShot = true;
                            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "turn.png"));
                        }
                        if (!landing && clock > 1.55f)
                        {
                            landing = true;
                            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "landing.png"));
                        }
                    }
                    Check(Seated(away) && highest > 6 && delay is > .5f and < .75f,
                        $"Away {away}, second lift at {delay:F3}s, leader peak {highest:F3}, positions " +
                        string.Join(", ", birds.Select(b => b.transform.position.ToString("F2"))));
                    await Wait.Until(() => !(bool)Field(flight, "flying"));
                    Check(birds.Skip(3).All(b =>
                    {
                        var skin = b.GetComponentInChildren<SkinnedMeshRenderer>();
                        return Enumerable.Range(0, 3).All(i => skin.GetBlendShapeWeight(i) == 0) &&
                            Vector3.Distance(skin.rootBone.position, b.transform.position) < .0001f;
                    }), "Both birds grip the wire again with folded wings.");
                }

                marker.transform.SetPositionAndRotation(new Vector3(0, 0, -2.62f), Quaternion.identity);
                player.Place(marker.transform);
                await Frames();
                keys.MakeCurrent();
                InputSystem.QueueStateEvent(keys, new KeyboardState(Key.W));
                var deadline = Time.realtimeSinceStartup + 3;
                await Wait.Until(() => player.transform.position.z >= -1.32f || Time.realtimeSinceStartup >= deadline);
                InputSystem.QueueStateEvent(keys, new KeyboardState());
                await Frames();
                Check(player.transform.position.z is >= -1.32f and < 0,
                    $"W reaches the skip approach at {player.transform.position:F2}, camera {view.position:F2}, first hit {CameraHit()}.");
            }

            var side = scene == "SecondYard" ? -1 : 1;
            marker.transform.SetPositionAndRotation(new Vector3(side * 3.55f, 0, -3.04f), Quaternion.Euler(0, -side * 40, 0));
            player.Place(marker.transform);
            await Frames();
            await AimAt(new Vector3(.3f, .8f, 1.94f));
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, scene + ".png"));
            await Frames(5);

            if (verifyLight && scene == "ResidentialYard")
            {
                string Balcony() => string.Concat(((MeshRenderer[])Field(session, "yardDetails"))
                    .Select(r => r.enabled ? '1' : '0'));
                string layout = Balcony();
                int seed = (int)Field(Field(state, "current"), "pileSeed");
                var goods = ((SearchItem[])Field(session, "items")).Where(i => i.gameObject.activeInHierarchy)
                    .Select(i => i.Id).OrderBy(id => id).ToArray();
                await AimAt(new Vector3(-.6f, 3.65f, 7.08f));
                await Capture("balconies");
                // Preview a different roll without touching the actual run or the slot.
                typeof(SearchSession).GetMethod("DressYard", Members).Invoke(session, new object[] { -64 });
                Check(Balcony() == "110" && Balcony() != layout, $"Balcony preview {Balcony()} differs from {layout} for {seed}.");
                await Frames();
                await Capture("balconies-alternate");
                var old = session;
                await Tap(Key.F5);
                await Wait.Until(() => old == null && (session = Object.FindAnyObjectByType<SearchSession>()) && HasControl(session));
                state = (GameState)Field(session, "state");
                player = (SearchPlayer)Field(session, "player");
                view = player.ViewCamera.transform;
                if (Field(session, "mode").ToString() == "Continue") await Tap(Key.Enter);
                if (Cursor.lockState != CursorLockMode.Locked) await MouseButtons(1);
                Check(session.gameObject.scene.name == scene && (int)Field(Field(state, "current"), "pileSeed") == seed &&
                    Balcony() == layout && goods.SequenceEqual(((SearchItem[])Field(session, "items"))
                        .Where(i => i.gameObject.activeInHierarchy).Select(i => i.Id).OrderBy(id => id)),
                    $"F5 restores balcony {Balcony()} and {goods.Length} active finds.");
                await WatchStairwell(false);
                await Tap(Key.F);
                beam = view.Find("Player Flashlight")?.GetComponent<Light>();
                Check(beam && beam.enabled, "Flashlight works after residential reload.");
                await Tap(Key.F);
            }

            var outside = (Transform)Field(session, "outside");
            var inside = (Transform)Field(session, "inside");
            player.Place(outside);
            await Frames();
            await Tap(Key.E);
            Check(player.transform.position.z > .50f, "E enters the skip." +
                $" Marker {outside.position:F2}, player {player.transform.position:F2}, camera {view.position:F2}." +
                $" E down {keys.eKey.isPressed}, frames {Time.frameCount}, first hit {CameraHit()}.");
            var targets = ((SearchItem[])Field(session, "items")).Where(item => item.gameObject.activeInHierarchy &&
                item.Id is not ("sack-a" or "parcel-a" or "crate-a" or "cabinet-a" or "home-tag" or "batch-recorder"));
            var sample = (from item in targets
                          let collider = item.GetComponent<Collider>()
                          where collider != null && collider.enabled
                          from height in new[] { .1f, 0f, -.1f }
                          let point = collider.bounds.center + Vector3.up * height
                          where Physics.Raycast(view.position, point - view.position, out var hit, 2.45f,
                              Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider == collider
                          orderby Vector3.Distance(view.position, point)
                          select (item, collider, point)).FirstOrDefault();
            Check(sample.item != null, $"A loose item is reachable from {player.transform.position:F2} (camera {view.position:F2}).");
            await AimAt(sample.point);
            Physics.Raycast(view.position, view.forward, out var first, 2.45f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Check(first.collider == sample.collider, $"Aimed at {sample.item.Id}, first hit {first.collider?.name}.");
            if (verifyLight)
            {
                Check(Field(session, "highlightedItem") == null && ReferenceEquals(Field(session, "aimedItem"), sample.item),
                    "A loot target is actionable without selective lighting or tint.");
                await Tap(Key.F);
            }
            await Tap(Key.E);
            Check(state.HeldItemId == sample.item.Id, "E takes " + sample.item.Id);
            if (verifyLight)
            {
                Check(beam.enabled, "The beam stays on while a find occupies the hand.");
                mouse.MakeCurrent();
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
                await Frames();
                await Tap(Key.F);
                Check(!beam.enabled && state.HeldItemId == sample.item.Id &&
                    (bool)typeof(SearchItem).GetProperty("HeldInWorld", Members).GetValue(sample.item) &&
                    !(bool)Field(session, "latchedGrip"), "F switches independently while LMB keeps the physical grip.");
                await Tap(Key.F);
                InputSystem.QueueStateEvent(mouse, new MouseState());
                await Frames();
                Check(beam.enabled, "Releasing LMB leaves the beam on.");
            }
            else
            {
                await AimAt(view.position + new Vector3(0, .8f, 1));
                await Tap(Key.E);
            }
            Check(state.HeldItemId == null, "Released the test item.");
            if (scene == "ContainerSearch")
            {
                marker.transform.SetPositionAndRotation(new Vector3(1.19f, .22f, 1.65f), Quaternion.Euler(0, 68, 0));
                player.Place(marker.transform);
                await Frames();
                await AimAt(new Vector3(2.17f, 1.10f, 2.26f));
                if (verifyLight)
                {
                    await Capture("container-light-on");
                    await Tap(Key.F);
                    await Capture("container-light-off");
                }
                else
                    await Capture("ContainerSearch-Interior");
            }
            player.Place(inside);
            await Frames();
            await AimAt(view.position + new Vector3(0, 1f, 1));
            await Tap(Key.E);
            Check(player.transform.position.z < 0, "E exits the skip." +
                $" Marker {inside.position:F2}, player {player.transform.position:F2}, camera {view.position:F2}." +
                $" E down {keys.eKey.isPressed}, frames {Time.frameCount}, first hit {CameraHit()}.");
            if (verifyLight || argument)
            {
                if (argument && moving)
                {
                    var pair = (GameObject)Field(session, "arguingNeighbours");
                    Check(pair.GetComponentsInChildren<Animator>().All(a => a.GetCurrentAnimatorStateInfo(0).IsName("Argument")),
                        "Leave during the argument.");
                }
                if (scene == "ContainerSearch")
                    await CaptureShadow();
                player.Place((Transform)Field(session, "exit"));
                await Frames();
                await AimAt(view.position + Vector3.up + view.forward);
                await Tap(Key.E);
                Check(Field(session, "mode").ToString() == "Return", "E opens return at the yard exit.");
                await Tap(Key.Enter);
                await Wait.Until(() => Object.FindAnyObjectByType<SettlementSession>() is { } home &&
                    home.gameObject.scene.name == "Home" && HasControl(home));
                Check(state.AtHome, "Confirm returns to shelter.");
                if (watching)
                    Check(!Object.FindAnyObjectByType<CrowFlight>() && (int)Field(Field(state, "current"), "story") == 7 &&
                        (bool)Field(Field(state, "current"), "stoneIdolSeen"), "Flock gone, facts and idol observation retained.");
            }
            return new { phase = "route", scene, checks, folder, passed = checks.Count, frames = Time.frameCount - started };

            async Task ReloadByWire()
            {
                var old = session;
                await Tap(Key.F5);
                await Wait.Until(() => old == null && (session = Object.FindAnyObjectByType<SearchSession>()) && HasControl(session));
                if (!marker) marker = new GameObject("Container view position");
                player = (SearchPlayer)Field(session, "player");
                view = player.ViewCamera.transform;
                state = (GameState)Field(session, "state");
                if (Field(session, "mode").ToString() == "Continue") await Tap(Key.Enter);
                if (Cursor.lockState != CursorLockMode.Locked) await MouseButtons(1);
                await Tap(Key.F);
                beam = view.Find("Player Flashlight")?.GetComponent<Light>();
                Check(beam && beam.enabled, "Flashlight works after reload.");
                await Tap(Key.F);
            }

            async Task WatchFlock()
            {
                CrowIdle[] Birds() => Object.FindObjectsByType<CrowIdle>().OrderBy(c => c.transform.position.x).ToArray();
                var birds = Birds();
                var seats = birds.Select(c => c.transform.position).ToArray();
                string[] Finds() => ((SearchItem[])Field(session, "items")).Where(i => i.gameObject.activeInHierarchy)
                    .Select(i => i.Id).OrderBy(id => id).ToArray();
                var goods = Finds();
                Check(goods.Contains("batch-recorder") && seats.Length == 5, "Recorder and five crows present.");
                Quaternion[] Gaze(string phase)
                {
                    var run = Field(state, "current");
                    Check(state.Expedition == 6 && (int)Field(run, "pileSeed") == 6247 &&
                        Field(run, "pileEvent").ToString() == "Move" && (int)Field(run, "story") == 7 &&
                        (bool)Field(run, "stoneIdolSeen") && goods.SequenceEqual(Finds()), phase + ": moving day, same finds and facts.");
                    Check(birds.Select(c => c.transform.position).SequenceEqual(seats) &&
                        birds.All(c => !c.GetComponent<Animator>().enabled && !c.GetComponentInChildren<Collider>(true)) &&
                        !(bool)Field(birds[0].GetComponentInParent<CrowFlight>(), "flying"), phase + ": all five still on the wire.");
                    var heads = birds.Select(c => c.GetComponentInChildren<SkinnedMeshRenderer>().bones.Single(b => b.name == "Head")).ToArray();
                    float error = heads.Max(h => Vector3.Angle(-h.up, view.position - h.position));
                    Check(error < 2, $"{phase}: worst gaze error {error:F2} degrees at {view.position:F2}.");
                    return heads.Select(h => h.rotation).ToArray();
                }

                await WatchWire(new Vector3(-3.55f, 0, -3.04f), "wire-wide");
                var left = Gaze("Wide");
                await WatchWire(new Vector3(3.2f, 0, 4.3f), "wire-near");
                var right = Gaze("Right");
                Check(left.Zip(right, Quaternion.Angle).All(turn => turn > 15), "Each head followed to the right.");
                marker.transform.SetPositionAndRotation(new Vector3(3.1f, 0, 2.7f), Quaternion.Euler(-46, 0, 0));
                player.Place(marker.transform);
                await Frames();
                await WalkBesideSkip(Key.W, 5.2f);
                await AimAt(new Vector3(1.34f, 5.2f, 7.55f));
                var until = Time.time + 2.5f;
                await Wait.Until(() => Time.time >= until);
                Gaze("Inside takeoff range");
                await Capture("watching");
                var savedAt = player.transform.position;
                await ReloadByWire();
                birds = Birds();
                until = Time.time + 1;
                await Wait.Until(() => Time.time >= until);
                Check(Vector3.Distance(savedAt, player.transform.position) < .15f, "Reloaded beside the wire.");
                Gaze("F5");
                await AimAt(view.position + Vector3.forward);
                await WalkBesideSkip(Key.S, 2.7f);
                await Frames(45);
                Gaze("Retreat");
            }

            async Task WatchArgument()
            {
                var target = new Vector3(5.8f, 1.53f, 7.6f);
                var pair = (GameObject)Field(session, "arguingNeighbours");
                var actors = pair.GetComponentsInChildren<Animator>();
                var seed = moving ? 5114 : 5140;
                string lootEvent = moving ? "Move" : "None";
                void StartCheck()
                {
                    var run = Field(state, "current");
                    Check(state.Expedition == 5 && (int)Field(run, "pileSeed") == seed &&
                        Field(run, "pileEvent").ToString() == lootEvent, $"Trip five {seed}, {lootEvent}.");
                    Check(actors.Length == 2 && actors.All(a => a.GetCurrentAnimatorStateInfo(0).IsName("Argument") &&
                        a.GetCurrentAnimatorStateInfo(0).normalizedTime < .15f) &&
                        !pair.GetComponentInChildren<Collider>() && !pair.GetComponentInChildren<SearchItem>() &&
                        !((GameObject)Field(session, "balconyResident")).activeSelf &&
                        !session.GetComponent<StairwellLights>().enabled, "Only the pair starts on control.");
                }
                StartCheck();
                await AimAt(target);
                await Wait.Until(() => actors[0].GetCurrentAnimatorStateInfo(0).normalizedTime > .18f);
                await Capture("porch");
                if (moving) return;

                var pos = new Vector3(5.8f, 0, 4.65f);
                marker.transform.SetPositionAndRotation(pos, Quaternion.identity);
                player.Place(marker.transform);
                await Frames();
                await Wait.Until(() => actors[0].GetCurrentAnimatorStateInfo(0).normalizedTime > .40f);
                await Capture("objection");
                var times = actors.Select(a => a.GetCurrentAnimatorStateInfo(0).normalizedTime).ToArray();
                Check(times[0] < .65f && Mathf.Abs(times[0] - times[1]) < .001f, $"Synchronized at {times[0]:F3}.");
                // Simulate saving on the step before the grille existed.
                var old = session;
                var previousGate = (BoxCollider)Field(session, "porchGrille");
                previousGate.enabled = false;
                marker.transform.position = new Vector3(5.8f, .2f, 7.6f);
                player.Place(marker.transform);
                await Frames();
                Check(player.transform.position.z > 7.5f, "Old porch position before F5.");
                await Tap(Key.F5);
                await Wait.Until(() => old == null && (session = Object.FindAnyObjectByType<SearchSession>()) && HasControl(session));
                state = (GameState)Field(session, "state");
                player = (SearchPlayer)Field(session, "player");
                view = player.ViewCamera.transform;
                if (Field(session, "mode").ToString() == "Continue") await Tap(Key.Enter);
                if (Cursor.lockState != CursorLockMode.Locked) await MouseButtons(1);
                pair = (GameObject)Field(session, "arguingNeighbours");
                actors = pair.GetComponentsInChildren<Animator>();
                var gate = (BoxCollider)Field(session, "porchGrille");
                Check(gate.enabled && player.transform.position.z < gate.bounds.min.z &&
                    Vector3.Distance(player.transform.position, new Vector3(5.8f, 0, 6.75f)) < .3f,
                    $"F5 restores in front of the grille at {player.transform.position:F2}.");
                StartCheck();
                marker = new GameObject("Reloaded porch view position");
                marker.transform.SetPositionAndRotation(pos, Quaternion.identity);
                player.Place(marker.transform);
                await Frames();
                await Wait.Until(() => actors[0].GetCurrentAnimatorStateInfo(0).normalizedTime > .20f);
                await Capture("point");
                await Wait.Until(() => actors[0].GetCurrentAnimatorStateInfo(0).normalizedTime > .68f);
                await Capture("palms");
                await Wait.Until(() => actors.All(a => a.GetCurrentAnimatorStateInfo(0).IsName("Rest")));
                await Frames(15);
                await Capture("rest");
                foreach (float side in new[] { -1f, 1f })
                {
                    var eye = target + Vector3.right * (side * 2f);
                    Check(Physics.Linecast(eye, target, out var sideHit) && sideHit.collider == gate,
                        $"Grille covers side from {eye:F2}, first hit {sideHit.collider?.name}.");
                }
                keys.MakeCurrent();
                InputSystem.QueueStateEvent(keys, new KeyboardState(Key.W));
                await Wait.Until(() => player.transform.position.z > 6);
                InputSystem.QueueStateEvent(keys, new KeyboardState(Key.W, Key.Space));
                var until = Time.time + 1.2f;
                float highest = 0, furthest = 0;
                while (Time.time < until)
                {
                    await Awaitable.NextFrameAsync();
                    highest = Mathf.Max(highest, player.transform.position.y);
                    furthest = Mathf.Max(furthest, player.transform.position.z);
                }
                InputSystem.QueueStateEvent(keys, new KeyboardState());
                await Frames();
                var hit = CameraHit();
                Check(highest > .5f && furthest < gate.bounds.min.z && furthest > gate.bounds.min.z - .6f &&
                    hit == gate.name && actors.All(a => a.GetCurrentAnimatorStateInfo(0).IsName("Rest")),
                    $"W + Space at {player.transform.position:F2}, camera {view.position:F2}, jump {highest:F2}, " +
                    $"max Z {furthest:F2}, gate {gate.bounds}, first hit {hit}, W {keys.wKey.isPressed}.");

                player.Place(marker.transform);
                foreach (bool visible in new[] { true, false })
                {
                    pair.SetActive(visible);
                    await Frames(15);
                    var samples = new float[120];
                    for (int i = 0; i < samples.Length; i++)
                    {
                        await Awaitable.NextFrameAsync();
                        samples[i] = Time.unscaledDeltaTime * 1000;
                    }
                    Array.Sort(samples);
                    Check(samples[0] > 0, $"Neighbours {visible}, median {samples[59]:F2}, p95 {samples[113]:F2} ms.");
                }
            }

            Animator Resident()
            {
                var obj = (GameObject)Field(session, "balconyResident");
                var actor = obj.GetComponent<Animator>();
                var start = actor.GetCurrentAnimatorStateInfo(0);
                Check(obj.activeInHierarchy && !obj.GetComponentInChildren<Collider>() &&
                    !obj.GetComponentInChildren<SearchItem>() && start.IsName("Watering") && start.normalizedTime < .15f,
                    $"Resident starts at {start.normalizedTime:F3} without colliders or loot.");
                return actor;
            }

            float Stream(Animator actor)
            {
                var bones = actor.GetComponentInChildren<SkinnedMeshRenderer>().bones;
                var end = bones.Single(b => b.name == "Water4").position;
                var height = bones.Single(b => b.name == "Water0").position.y - end.y;
                if (height > .3f)
                    Check(Mathf.Abs(end.x - .04f) < .47f && Mathf.Abs(end.z - 6.93f) < .103f && Mathf.Abs(end.y - 4.28f) < .02f,
                        $"Stream lands in the planter at {end:F3}.");
                return height;
            }

            async Task WatchStairwell(bool capture)
            {
                var lights = session.GetComponent<StairwellLights>();
                var resident = Resident();
                var panes = (MeshRenderer[])Field(lights, "panes");
                string Pattern() => string.Concat(panes.Select(p => !p.enabled ? '-' :
                    p.sharedMaterial.name == "Curtains" ? '1' : p.sharedMaterial.name == "Cold glass" ? '0' : '?'));
                Check(lights.enabled && Pattern() == "000" && panes.All(p => !p.GetComponent<Collider>()) &&
                    !panes.Where((p, i) => Mathf.Abs(p.bounds.center.y - (1.88f + 2.92f * i)) > .001f).Any(),
                    $"Stairwell starts dark at {view.position:F2}, bottom to top {Pattern()}.");
                if (capture)
                {
                    await Capture("stairs-entry");
                    await AimAt(panes[1].bounds.center);
                }
                foreach (var expected in new[] { "100", "110", "111" })
                {
                    var limit = Time.realtimeSinceStartup + 4f;
                    await Wait.Until(() => Pattern() == expected || Time.realtimeSinceStartup > limit);
                    Check(Pattern() == expected, $"Stairwell {Pattern()}, expected {expected}.");
                    if (expected == "110") Check(Stream(resident) > .3f, "First pour reaches flowers.");
                    if (capture) await Capture("stairs-" + expected);
                }
                await Frames(15);
                Check(!lights.enabled && Pattern() == "111", "All three windows stay on after the sequence stops.");
                if (!capture) return;
                await Wait.Until(() => resident.GetCurrentAnimatorStateInfo(0).normalizedTime >= .45f);
                Check(Stream(resident) < .01f, "Water stops while the resident looks away.");
                await Capture("resident-glance");
                await Wait.Until(() => resident.GetCurrentAnimatorStateInfo(0).normalizedTime >= .7f);
                Check(Stream(resident) > .3f, "Second pour reaches flowers.");
                await Wait.Until(() => resident.GetCurrentAnimatorStateInfo(0).IsName("Rest"));
                Check(Stream(resident) < .01f, "Watering finishes in idle.");
            }

            async Task WalkBesideSkip(Key key, float z)
            {
                keys.MakeCurrent();
                InputSystem.QueueStateEvent(keys, new KeyboardState(key));
                var until = Time.realtimeSinceStartup + 3;
                bool Reached() => key == Key.W ? player.transform.position.z >= z : player.transform.position.z <= z;
                await Wait.Until(() => Reached() || Time.realtimeSinceStartup >= until);
                var held = keys[key].isPressed;
                InputSystem.QueueStateEvent(keys, new KeyboardState());
                await Frames();
                Check(held && Reached(), $"{key} held {held}, player {player.transform.position:F2}, camera {view.position:F2}, " +
                    $"target Z {z:F2}, first hit {CameraHit()}.");
            }

            async Task WatchWire(Vector3 position, string name)
            {
                var target = new Vector3(-.8f, 5.2f, 7.55f);
                marker.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position - Vector3.up * 1.56f));
                player.Place(marker.transform);
                await Frames(45);
                Check(Vector3.Distance(view.position, position + Vector3.up * 1.56f) < .1f &&
                    Vector3.Angle(view.forward, target - view.position) < 2,
                    $"{name} at {view.position:F3}, forward {view.forward:F3}, {Screen.width}x{Screen.height}.");
                var ms = new float[240];
                var first = Time.frameCount;
                for (int i = 0; i < ms.Length; i++)
                {
                    await Awaitable.NextFrameAsync();
                    ms[i] = Time.unscaledDeltaTime * 1000;
                }
                Array.Sort(ms);
                Check(Time.frameCount - first >= ms.Length - 1 && ms[0] > 0,
                    $"{name}, {Time.frameCount - first} frames, median {ms[119]:F2}, p95 {ms[227]:F2}, max {ms[239]:F2} ms.");
                await Capture(name);
            }

            async Task Capture(string name)
            {
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
                await Frames(5);
            }

            async Task CaptureShadow()
            {
                await AimAt(view.position + view.forward + Vector3.up * .9f);
                var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.SetColor("_BaseColor", new Color(.86f, .86f, .86f));
                material.SetFloat("_Smoothness", .1f);
                var card = GameObject.CreatePrimitive(PrimitiveType.Cube);
                var shade = GameObject.CreatePrimitive(PrimitiveType.Cube);
                try
                {
                    var target = view.TransformPoint(new Vector3(0f, 0f, 1.55f));
                    card.transform.SetPositionAndRotation(target, view.rotation);
                    card.transform.localScale = new Vector3(.55f, .55f, .02f);
                    card.GetComponent<Renderer>().sharedMaterial = material;
                    shade.transform.SetPositionAndRotation(Vector3.Lerp(beam.transform.position, target, .24f), view.rotation);
                    shade.transform.localScale = new Vector3(.04f, .04f, .035f);
                    shade.SetActive(false);
                    await Frames();
                    await Capture("white-card-off");
                    await Tap(Key.F);
                    await Capture("white-card-on");
                    shade.SetActive(true);
                    await Frames();
                    await Capture("white-card-shadow");
                }
                finally
                {
                    Object.Destroy(card);
                    Object.Destroy(shade);
                    Object.Destroy(material);
                }
            }

            async Task AimAt(Vector3 point)
            {
                var want = Quaternion.LookRotation(point - view.position).eulerAngles;
                var have = view.eulerAngles;
                mouse.MakeCurrent();
                InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(
                    Mathf.DeltaAngle(have.y, want.y), -Mathf.DeltaAngle(have.x, want.x)) / .11f);
                await Frames();
            }

            string CameraHit() => Physics.Raycast(view.position, view.forward, out var hit, 2.45f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.collider.name : "none";

            async Task Tap(Key key)
            {
                keys.MakeCurrent();
                InputSystem.QueueStateEvent(keys, new KeyboardState(key));
                await Frames();
                InputSystem.QueueStateEvent(keys, new KeyboardState());
                await Frames();
            }

            async Task MouseButtons(ushort buttons)
            {
                mouse.MakeCurrent();
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = buttons });
                await Frames();
                InputSystem.QueueStateEvent(mouse, new MouseState());
                await Frames();
            }
        }
        finally
        {
            InputSystem.RemoveDevice(keys);
            InputSystem.RemoveDevice(mouse);
            foreach (var device in physical)
                InputSystem.EnableDevice(device);
            settings.backgroundBehavior = background;
            settings.editorInputBehaviorInPlayMode = editorInput;
            Object.Destroy(marker);
        }

        void Check(bool success, string message)
        {
            if (!success) throw new InvalidOperationException(string.Join("\n", checks.Append("FAILED: " + message)));
            checks.Add(message);
        }
    }

    private static object Field(object target, string name) => target.GetType().GetField(name, Members).GetValue(target);

    private static bool HasControl(Component session) =>
        Field(session, "state") != null && Field(session, "scenes") is object scenes &&
        (bool)scenes.GetType().GetProperty("HasControl", Members).GetValue(scenes);

    private static async Task Frames(int count = 3)
    {
        var until = Time.frameCount + count;
        await Wait.Until(() => Time.frameCount >= until);
    }
}
