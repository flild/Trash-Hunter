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

public static class CheckSO080
{
    private const string Output = "Logs/SO080";
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.SO080.Environment";
    private const string Quest = "trader-turntable";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static object PrepareRoute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || Environment.GetCommandLineArgs()
            .Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"))
            throw new InvalidOperationException("An isolated Edit Mode slot is required.");

        SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
        {
            Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
            AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
        }));
        var folder = Path.GetFullPath(Path.Combine(Output, Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(folder);
        var snapshot = Payload(File.ReadAllText("AgentScripts/Fixtures/gp070-departure.json"));
        snapshot["runId"] = Guid.NewGuid().ToString("N");
        snapshot["revision"] = 1;
        snapshot["utcTicks"] = DateTime.UtcNow.Ticks;
        snapshot["needsSleep"] = true;
        snapshot["home"] = new JArray(new JObject
        {
            ["key"] = "turntable-rp07", ["brandId"] = "technoshik", ["expedition"] = 4
        });
        var payload = snapshot.ToString(Formatting.None);
        using var hash = SHA256.Create();
        File.WriteAllText(Path.Combine(folder, "slot.json"), new JObject
        {
            ["payload"] = payload,
            ["checksum"] = Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(payload)))
        }.ToString(Formatting.None));
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, "ru");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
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

    public static Task<object> RunRoute() => Run(false);
    public static Task<object> RunResume() => Run(true);

    public static async Task FrameShowcase()
    {
        if (!Application.isPlaying || !(Environment.GetEnvironmentVariable(SaveDir) ?? string.Empty)
            .StartsWith(Path.GetFullPath(Output) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Expected the isolated SO-080 Play Mode slot.");
        var shop = await Ready("Pawnshop");
        var display = GameObject.Find("Radio showcase").transform;
        Look(shop, new Vector3(.73f, .025f, -.55f), display.TransformPoint(new Vector3(0, 1.0f, 0)));
        await Frames();
    }

    private static async Task<object> Run(bool resume)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        if (!Application.isPlaying || folder == null ||
            !folder.StartsWith(Path.GetFullPath(Output) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Expected the isolated SO-080 slot.");

        var slot = Path.Combine(folder, "slot.json");
        var frame = Time.frameCount;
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
            var room = await Ready(resume ? "Pawnshop" : "Home");
            var state = (GameState)Field(room, "state");
            var day = (long)Property(state, "Day");
            await Frames();
            Check(Time.frameCount > frame && Mode(room) == "Continue", $"Frames advance and the isolated slot opens at Continue (mode {Mode(room)}, food {Property(state, "Food")}).");
            await Press(Key.Enter);

            if (!resume)
            {
                Check(Needs(45, 50) && !Flag("pawnshopTripPaid"), "A pre-SO-080 slot defaults to an unpaid pawnshop trip.");
                await OpenRoutes(room);
                Check(!TextOf(View(room), "body").Contains("Ломбард") &&
                    !(bool)Call(state, "TravelBetweenSettlements", RunLocation.Pawnshop),
                    "Before presentation, the Home exit hides the route and the state rejects direct travel.");

                await Choose(room, "Старьёвщик");
                await Press(Key.Enter);
                var trader = await Ready("Trader");
                Check(Needs(35, 40) && Flag("traderTripPaid") && !Flag("pawnshopTripPaid"),
                    "Trader departure still debits 10/10 and records its own flag.");
                var record = state.Home.Single(item => item.key == "turntable-rp07");
                Check(state.Quests.Accept(Quest) && state.Trade.Present(Quest, "show-turntable", record) &&
                    state.Quests.HasContact("pawnshop-owner") && state.Home.Contains(record),
                    "Presenting RP-07 grants the referral and preserves the item.");
                Check(!(bool)Call(state, "TravelBetweenSettlements", RunLocation.Pawnshop),
                    "The pawnshop departure is available from Home.");
                await LockCursor();
                var visitor = (SearchPlayer)Field(trader, "player");
                var exit = (Transform)Field(trader, "traderExit");
                var door = exit.Find("Door").GetComponent<Collider>().bounds;
                Check(Mode(trader) == "TraderWalk", "The visit starts on foot.");
                await MoveUntil(Key.D, () => visitor.transform.position.x >= door.center.x - .10f);
                await MoveUntil(Key.W, () => visitor.transform.position.z >= door.min.z - 1.65f);
                Check(Hits(trader, exit) && TextOf(Hud(trader), "prompt").Contains("вернуться домой"),
                    "The lane beside the counter leads to the trader's door.");
                await Press(Key.E);
                room = await Ready("Home");
                await OpenRoutes(room);
                Check(TextOf(View(room), "body").Contains("Ломбард") && (long)Property(state, "Day") == day,
                    "The Home exit offers the new route immediately on the same day.");

                var unpaid = File.ReadAllText(slot);
                await Choose(room, "Ломбард");
                Check(TextOf(View(room), "body").Contains("еда −10, вода −10"), "Confirmation shows the separate first-trip cost.");
                await Press(Key.Escape);
                Check(Mode(room) == "Routes" && File.ReadAllText(slot) == unpaid && Needs(35, 40),
                    "Cancel preserves both needs and the slot.");
                await Choose(room, "Ломбард");
                using (BlockWrite()) await Press(Key.Enter);
                Check(state.Location == RunLocation.Home && File.ReadAllText(slot) == unpaid && !Flag("pawnshopTripPaid") &&
                    Needs(35, 40), "A failed outbound write preserves location, needs and the trip flag.");

                await OpenRoutes(room);
                await Choose(room, "Ломбард");
                await Press(Key.Enter);
                var shop = await Ready("Pawnshop");
                Check(Mode(shop) == "PawnshopWalk" && Needs(25, 30) && Flag("pawnshopTripPaid") && Flag("traderTripPaid") &&
                    Payload(File.ReadAllText(slot)).Value<long>("revision") == Payload(unpaid).Value<long>("revision") + 1,
                    "The trip enters the registered scene and saves one debit alongside its location.");

                var priceTags = UnityEngine.Object.FindObjectsByType<TextMesh>().Count(text =>
                    text.gameObject.scene.name == "Pawnshop" && text.text.EndsWith("₽"));
                Check(priceTags == 4 && GameObject.Find("Security bar") != null && GameObject.Find("Radio showcase") != null &&
                    GameObject.Find("Clock and cassette showcase") != null, "The scene contains both showcases, four price tags and a security grille.");
                await LockCursor();
                var player = (SearchPlayer)Field(shop, "player");
                var startedAt = player.transform.position;
                await MoveUntil(Key.W, () => player.transform.position.z > -.40f);
                var counter = (Transform)Field(shop, "pawnshopCounter");
                Look(shop, player.transform.position, counter.TransformPoint(new Vector3(0, 1.64f, .13f)));
                await Frames();
                Check(player.transform.position.z - startedAt.z > 2.2f && Hits(shop, counter) &&
                    TextOf(Hud(shop), "prompt").Contains("Позвать владельца"),
                    "Walking advances through the shop and the first raycast hit exposes the counter action.");
                await Press(Key.E);
                Check(Mode(shop) == "SaleTable", "Interaction at the counter opens the sale table.");
                await Press(Key.Escape);
                await LeavePawnshop(shop, walkBack: true);
                room = await Ready("Home");
                Check(Needs(25, 30), "Returning from the pawnshop is free.");

                await OpenRoutes(room);
                await Choose(room, "Ломбард");
                Check(TextOf(View(room), "body").Contains("не тратит еду и воду"), "Same-day confirmation shows the free repeat.");
                await Press(Key.Enter);
                shop = await Ready("Pawnshop");
                Check(Needs(25, 30) && (long)Property(state, "Day") == day, "A repeat trip spends neither food nor water.");
                await LeavePawnshop(shop);
                room = await Ready("Home");
                Check((bool)Call(state, "Sleep") && !Flag("pawnshopTripPaid") && !Flag("traderTripPaid") &&
                    (long)Property(state, "Day") == day + 1, "Sleeping resets both daily flags.");

                SetNeeds(state, 6, 8);
                await OpenRoutes(room);
                await Choose(room, "Ломбард");
                Check(TextOf(View(room), "body").Contains("еда −6, вода −8"), "Confirmation clips the debit to the current reserves.");
                await Press(Key.Enter);
                await Ready("Pawnshop");
                Check(Needs(0, 0) && Flag("pawnshopTripPaid") && !Flag("traderTripPaid") && state.Home.Contains(record),
                    "The next day accepts positive reserves below 10, spends them to zero and preserves the inventory.");
            }
            else
            {
                Check(Mode(room) == "PawnshopWalk" && Needs(0, 0) && Flag("pawnshopTripPaid") && !Flag("traderTripPaid") &&
                    state.Quests.HasContact("pawnshop-owner") && state.Home.Any(item => item.key == "turntable-rp07"),
                    "Cold continuation restores the pawnshop, food, water, referral and independent daily flags.");
                var paid = File.ReadAllText(slot);
                using (BlockWrite()) await LeavePawnshop(room);
                Check(state.Location == RunLocation.Pawnshop && Mode(room) == "PawnshopWalk" && File.ReadAllText(slot) == paid,
                    "A failed return preserves the visit and the player can retry the door.");
                await LeavePawnshop(room);
                room = await Ready("Home");
                Check(Needs(0, 0) && Flag("pawnshopTripPaid"), "The exit returns Home for free with both reserves at zero.");

                foreach (var (food, water) in new[] { (0, 7), (7, 0) })
                {
                    SetNeeds(state, food, water);
                    await OpenRoutes(room);
                    await SelectRoute(room, "Ломбард");
                    await Press(Key.Enter);
                    Check(Mode(room) == "Routes" && TextOf(View(room), "feedback").Contains("нужны еда и вода выше нуля") &&
                        !(bool)Call(state, "TravelBetweenSettlements", RunLocation.Pawnshop) && Needs(food, water),
                        $"The paid route blocks departure with {food} food and {water} water.");
                    await Press(Key.Escape);
                }
            }

            return new { phase = resume ? "resume" : "route", passed = checks.Count, checks, frames = Time.frameCount - frame, folder };

            bool Needs(int food, int water) => (int)Property(state, "Food") == food && (int)Property(state, "Water") == water;
        }
        finally
        {
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
            foreach (var device in hardware) InputSystem.EnableDevice(device);
            settings.backgroundBehavior = background;
            settings.editorInputBehaviorInPlayMode = editorInput;
        }

        bool Flag(string flag) => Payload(File.ReadAllText(slot)).Value<bool?>(flag) ?? false;
        FileStream BlockWrite() => new(Path.Combine(folder, "slot.pending"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        void Check(bool success, string description)
        {
            if (!success) throw new InvalidOperationException(string.Join("\n", checks.Append("FAILED: " + description)));
            checks.Add(description);
        }

        async Task Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            await Frames();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames();
        }

        async Task MoveUntil(Key key, Func<bool> reached)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            await Wait.Until(reached, timeoutMs: 5000, pollMs: 0, because: "the player reaches the intended distance");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames();
        }

        async Task LockCursor()
        {
            if (Cursor.lockState == CursorLockMode.Locked) return;
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
            await Frames();
            InputSystem.QueueStateEvent(mouse, new MouseState());
            await Frames();
        }

        async Task OpenRoutes(SettlementSession home)
        {
            await LockCursor();
            var exit = GameObject.Find("Environment/Entrance").transform;
            var target = exit.Find("Open entrance leaf/Door").GetComponent<Collider>().bounds.center;
            Look(home, new Vector3(2.55f, .025f, 4.12f), target);
            await Frames();
            if (!Hits(home, exit)) throw new InvalidOperationException("The Home exit is obscured from the fixture pose.");
            await Press(Key.E);
            if (Mode(home) != "Routes") throw new InvalidOperationException("E did not open the Home route menu.");
        }

        async Task SelectRoute(SettlementSession home, string label)
        {
            for (int i = 0; i < 7 && !TextOf(View(home), "body").Contains("›  " + label); i++)
                await Press(Key.DownArrow);
            if (!TextOf(View(home), "body").Contains("›  " + label)) throw new InvalidOperationException("Route not found: " + label);
        }

        async Task Choose(SettlementSession home, string label)
        {
            await SelectRoute(home, label);
            await Press(Key.Enter);
            if (Mode(home) != "Departure" || TextOf(View(home), "heading") != label)
                throw new InvalidOperationException("Wrong departure confirmation: " + label);
        }

        async Task LeavePawnshop(SettlementSession shop, bool walkBack = false)
        {
            await LockCursor();
            var player = (SearchPlayer)Field(shop, "player");
            var door = (Transform)Field(shop, "pawnshopExit");
            var target = door.TransformPoint(new Vector3(0, 1.54f, .12f));
            Look(shop, player.transform.position, target);
            if (walkBack) await MoveUntil(Key.W, () => player.transform.position.z < -1.65f);
            await Frames();
            if (!Hits(shop, door) || !TextOf(Hud(shop), "prompt").Contains("вернуться домой"))
                throw new InvalidOperationException("The physical exit does not show the return action.");
            await Press(Key.E);
        }
    }

    private static async Task<SettlementSession> Ready(string scene)
    {
        SettlementSession room = null;
        await Wait.Until(() =>
        {
            room = UnityEngine.Object.FindAnyObjectByType<SettlementSession>();
            return room != null && room.gameObject.scene.name == scene &&
                Field(room, "scenes") is { } coordinator && (bool)Property(coordinator, "HasControl");
        }, timeoutMs: 6000, pollMs: 0, because: scene + " has control");
        return room;
    }

    private static void SetNeeds(GameState state, int food, int water)
    {
        var next = Call(Property(state, "Snapshot"), "Copy");
        next.GetType().GetField("food").SetValue(next, food);
        next.GetType().GetField("water").SetValue(next, water);
        if (!(bool)Call(state, "Publish", next)) throw new InvalidOperationException("Could not save reserve fixture.");
    }

    private static void Look(SettlementSession room, Vector3 position, Vector3 target)
    {
        var player = (SearchPlayer)Field(room, "player");
        var camera = (Camera)Field(room, "viewCamera");
        var marker = new GameObject("SO-080 test pose");
        var eyes = position + camera.transform.position - player.transform.position;
        marker.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - eyes));
        player.Place(marker.transform);
        UnityEngine.Object.Destroy(marker);
    }

    private static bool Hits(SettlementSession room, Transform target)
    {
        var camera = (Camera)Field(room, "viewCamera");
        var hits = Physics.Raycast(camera.transform.position, camera.transform.forward, out var hit, 2.5f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider.transform.IsChildOf(target);
        if (!hits)
        {
            var player = (SearchPlayer)Field(room, "player");
            var collider = target.GetComponentInChildren<Collider>();
            throw new InvalidOperationException($"Aim: player {player.transform.position:F3}, camera {camera.transform.position:F3}, " +
                $"look {camera.transform.forward:F3}, E {Keyboard.current?.eKey.isPressed}, W {Keyboard.current?.wKey.isPressed}, " +
                $"target {collider.bounds}, first hit {hit.collider?.name}, distance {hit.distance:F3}.");
        }
        return true;
    }

    private static Task Frames()
    {
        var next = Time.frameCount + 3;
        return Wait.Until(() => Time.frameCount >= next, pollMs: 0);
    }

    private static JObject Payload(string envelope) => JObject.Parse((string)JObject.Parse(envelope)["payload"]);
    private static string TextOf(object owner, string field) => ((Text)Field(owner, field)).text;
    private static string Mode(SettlementSession room) => Field(room, "mode").ToString();
    private static object View(SettlementSession room) => Field(room, "view");
    private static object Hud(SettlementSession room) => Field(room, "hud");
    private static object Field(object target, string name) => target.GetType().GetField(name, Members).GetValue(target);
    private static object Property(object target, string name) => target.GetType().GetProperty(name, Members).GetValue(target);
    private static object Call(object target, string name, params object[] args) =>
        target.GetType().GetMethod(name, Members).Invoke(target, args);
}
