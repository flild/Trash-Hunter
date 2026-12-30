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

public static class CheckSO100
{
    private const string Output = "Logs/SO100";
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.SO100.Environment";
    private const string Turntable = "turntable-rp07";
    private const string Recorder = "batch-recorder";
    private const string Lamp = "lamp-power-open";
    private const string Shop = "Мастерская электрика";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static async Task FrameWork()
    {
        if (!Application.isPlaying || Environment.GetEnvironmentVariable(SaveDir) is not { } folder ||
            !folder.StartsWith(Path.GetFullPath(Output) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Expected an isolated SO-100 slot.");
        var shop = await Ready("RepairShop");
        Call(shop, "ShowStock", (object)null);
        var animator = UnityEngine.Object.FindAnyObjectByType<ElectricianReaction>().GetComponent<Animator>();
        await Wait.Until(() => animator.GetFloat("Attention") == 0f, timeoutMs: 4000, pollMs: 0);
        Look(shop, ((SearchPlayer)Field(shop, "player")).transform.position, new Vector3(0, 1.10f, 1.16f));
        await Frames();
    }

    public static object Sample()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run the sampler in Edit Mode.");
        var preview = EditorSceneManager.OpenPreviewScene("Assets/TrashHunter/Scenes/RepairShop.unity");
        var mesh = new Mesh();
        try
        {
            var master = preview.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ElectricianReaction>()).Single();
            var mat = master.transform.parent.Find("Rubber service mat").GetComponent<Renderer>().bounds;
            var skin = master.GetComponentInChildren<SkinnedMeshRenderer>();
            var bones = skin.bones;
            var weights = skin.sharedMesh.boneWeights;
            var uv = skin.sharedMesh.uv;
            // Palette cells distinguish the slotted screws, blade and casing from the hands.
            int[] Points(string bone, int cell) => Enumerable.Range(0, uv.Length).Where(i =>
                bones[weights[i].boneIndex0].name == bone && Mathf.FloorToInt(uv[i].x * 16) == cell).ToArray();
            var screws = Points("root", 11);
            var casing = Points("root", 7);
            var board = Points("root", 12);
            var fingers = Points("hand_l", 0);
            var blade = Points("hand_r", 3);
            var vertices = new List<Vector3>();
            var results = new List<object>();
            var clips = master.GetComponent<Animator>().runtimeAnimatorController.animationClips;
            foreach (var name in new[] { "Terminals", "Visitor" })
            {
                var clip = clips.Single(c => c.name == name);
                int count = Mathf.RoundToInt(clip.length * clip.frameRate);
                Vector3[] first = null;
                Vector3 last = default;
                float seam = 0, step = 0, baseGap = 0, braceGap = 0, tipGap = 0, lift = 0;
                for (int i = 0; i <= count; i++)
                {
                    clip.SampleAnimation(master.gameObject, i / clip.frameRate);
                    skin.BakeMesh(mesh);
                    mesh.GetVertices(vertices);
                    if (i == 0) first = vertices.ToArray();
                    if (i == count)
                        for (int j = 0; j < vertices.Count; j++)
                            seam = Mathf.Max(seam, Vector3.Distance(first[j], vertices[j]));

                    var frame = skin.transform.localToWorldMatrix;
                    Vector3 World(int index) => frame.MultiplyPoint3x4(vertices[index]);
                    var low = blade.Min(j => World(j).y);
                    var tip = Vector3.zero;
                    int points = 0;
                    foreach (var j in blade)
                        if (World(j).y - low < .0001f) { tip += World(j); points++; }
                    tip /= points;
                    baseGap = Mathf.Max(baseGap, Mathf.Abs(casing.Min(j => World(j).y) - mat.max.y));
                    if (i > 0) step = Mathf.Max(step, Vector3.Distance(tip, last));
                    last = tip;
                    var height = screws.Max(j => World(j).y);
                    lift = Mathf.Max(lift, tip.y - height);
                    if (tip.y < height - .001f) throw new InvalidOperationException($"Blade below screw at {name} {i}");
                    if (name != "Terminals") continue;
                    braceGap = Mathf.Max(braceGap, Mathf.Abs(fingers.Min(j => World(j).y) - board.Max(j => World(j).y)));
                    if (i % 120 > 72) continue;
                    var screw = new Bounds();
                    bool start = true;
                    foreach (var j in screws)
                    {
                        var v = World(j);
                        if ((v.x < master.transform.position.x - .055f) != (i / 120 % 2 == 0)) continue;
                        if (start) screw = new Bounds(v, Vector3.zero);
                        else screw.Encapsulate(v);
                        start = false;
                    }
                    tipGap = Mathf.Max(tipGap, Vector3.Distance(tip, new Vector3(screw.center.x, height, screw.center.z)));
                }
                if (!clip.isLooping || count != 240 || step > .025f || seam > .001f || baseGap > .001f ||
                    braceGap > .001f || tipGap > .001f || lift < .05f)
                    throw new InvalidOperationException($"{name}: seam {seam}, step {step}, mat {baseGap}, brace {braceGap}, tip {tipGap}, lift {lift}.");
                results.Add(new { name, samples = count + 1, seam, step, baseGap, braceGap, tipGap, lift });
            }
            return results;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(mesh);
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    public static object PrepareRoute() => Prepare(false);

    internal static object Prepare(bool english)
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
        snapshot["cash"] = 70;
        snapshot["home"] = new JArray(Stock(Turntable, "technoshik", 3), Stock(Turntable, "technoshik", 4),
            Stock(Recorder, "nasvyasi", 4), Stock(Lamp, "filipych", 5), Stock("strip-a", "", 4));
        if (english)
        {
            snapshot["location"] = (int)RunLocation.RepairShop;
            snapshot["repairShopUnlocked"] = true;
            snapshot["repairShopTripPaid"] = true;
            snapshot["quests"] = JArray.FromObject(new[] { new { id = "trader-turntable", step = "", acceptedExpedition = 4 } });
            snapshot["contacts"] = new JArray("repairer");
            snapshot["cash"] = 5;
            snapshot["home"] = new JArray(Stock(Recorder, "nasvyasi", 4));
        }
        var payload = snapshot.ToString(Formatting.None);
        using var hash = SHA256.Create();
        File.WriteAllText(Path.Combine(folder, "slot.json"), new JObject
        {
            ["payload"] = payload,
            ["checksum"] = Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(payload)))
        }.ToString(Formatting.None));
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, english ? "en" : "ru");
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

    internal static async Task<object> Run(bool resume, bool english = false)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        if (!Application.isPlaying || folder == null ||
            !folder.StartsWith(Path.GetFullPath(Output) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Expected the isolated SO-100 Play Mode slot.");

        var slot = Path.Combine(folder, "slot.json");
        var checks = new List<string>();
        var frame = Time.frameCount;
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
            var room = await Ready(resume || english ? "RepairShop" : "Home");
            var state = (GameState)Field(room, "state");
            await Frames();
            Check(Time.frameCount > frame && Mode(room) == "Continue", $"Frames advance and the isolated slot opens at Continue (mode {Mode(room)}, frames {Time.frameCount - frame}).");
            await Press(Key.Enter);
            if (english)
            {
                await OpenBench(room, walk: true);
                Check(ViewText(room, "heading") == "Electrical repair shop", "The English repair bench opens its localized stock list.");
                await Press(Key.Enter);
                Check(Mode(room) == "Repair" && ViewText(room, "body").Contains("Diagnosis · The cassette door is jammed.") &&
                    ViewText(room, "body").Contains("restore playback") && ViewText(room, "subtitle").Contains("10 ₽") &&
                    ViewText(room, "feedback").Contains("Not enough cash") && Fits(room),
                    "The English cassette diagnosis, service, price and shortage notice fit.");
                await Attention(true);
            }
            else if (!resume)
            {
                Check(!Flag("repairShopUnlocked") && !Flag("repairShopTripPaid"), "A slot without SO-100 fields begins with a closed route.");
                await OpenRoutes(room);
                Check(!ViewText(room, "body").Contains(Shop) && !CanTravelToShop(), "Before the first paid repair the route is hidden and guarded.");
                await Depart(room, "Старьёвщик");
                var trader = await Ready("Trader");
                Check(Needs(35, 40) && Flag("traderTripPaid"), "The trader trip pays its own fare.");
                var first = Item(Turntable, 3);
                Check(state.Quests.Accept("trader-turntable") &&
                    state.Trade.Present("trader-turntable", "show-turntable", first) &&
                    state.Quests.HasContact("repairer") && !Flag("repairShopUnlocked"), "Presenting RP-07 grants the contact without opening the workshop.");
                Call(trader, "UpdateTraderTarget", Field(trader, "traderCounterTop"), true);
                await Press(Key.Enter);
                await Press(Key.M);
                Check(Mode(trader) == "Repair" && ViewText(trader, "subtitle").Contains("20 ₽"), "The early RP-07 repair remains available at the trader.");
                var unpaid = File.ReadAllText(slot);
                using (BlockWrite()) await Press(Key.Enter);
                Check(!Flag("repairShopUnlocked") && state.Balance == 70 && !Repaired(first) && File.ReadAllText(slot) == unpaid,
                    "A failed first repair neither pays for the repair nor opens the route.");
                await Press(Key.Enter);
                Check(state.Balance == 50 && Flag("repairShopUnlocked") && Repaired(Item(Turntable, 3)) &&
                    ViewText(trader, "feedback").Contains("можно поехать в мастерскую"), "A paid repair atomically opens the route and tells the player.");
                await Press(Key.Escape);
                Call(trader, "UpdateTraderTarget", Field(trader, "traderCounterTop"), true);
                await Press(Key.DownArrow);
                await Press(Key.DownArrow);
                var cassette = Item(Recorder);
                Check(state.Trade.RepairPrice(cassette) == 10 && Blocked(cassette), "The cassette costs 10 ₽ to fix and is protected from sale.");
                await Press(Key.Enter);
                await Press(Key.M);
                Check(Mode(trader) == "Repair" && ViewText(trader, "subtitle").Contains("10 ₽"), "The existing trader offers the cassette repair.");
                await Press(Key.Enter);
                Check(state.Balance == 40 && Repaired(Item(Recorder)) && Blocked(Item(Recorder)), "Repair restores playback but sale still waits for the recording.");
                await Press(Key.Q);
                Check(Mode(trader) == "Evidence" && (Snapshot().Value<int>("story") & 8) == 8,
                    "Inspection reads the cassette marking after repair.");
                await Press(Key.Enter);
                Check((Snapshot().Value<int>("story") & 16) == 16 && !Blocked(Item(Recorder)),
                    "Studying the restored recording persists the next story fact and releases the sale restriction.");
                await Press(Key.Q);
                Call(trader, "UpdateTraderTarget", Field(trader, "traderExit"), true);
                room = await Ready("Home");
                await OpenRoutes(room);
                Check(ViewText(room, "body").Contains(Shop), "The workshop is now listed in the physical Home exit menu.");
                await Choose(room, Shop);
                Check(ViewText(room, "body").Contains("еда −10, вода −10"), "The first workshop trip quotes 10 food and 10 water.");
                var beforeTrip = File.ReadAllText(slot);
                using (BlockWrite()) await Press(Key.Enter);
                Check(state.Location == RunLocation.Home && File.ReadAllText(slot) == beforeTrip && Needs(35, 40),
                    "A failed outbound write preserves needs, location and the fare flag.");
                await OpenRoutes(room);
                await Depart(room, Shop);
                room = await Ready("RepairShop");
                Check(Mode(room) == "RepairShopWalk" && Needs(25, 30) && Flag("repairShopTripPaid") && Flag("traderTripPaid") &&
                    !Flag("pawnshopTripPaid"), "The workshop enters its own scene and records its separate fare.");

                await OpenBench(room, walk: true);
                var second = Item(Turntable, 4);
                Check(Mode(room) == "RepairShopStock" && !ViewText(room, "body").Contains("рейка", StringComparison.OrdinalIgnoreCase)
                    && state.Trade.RepairPrice(Item("strip-a")) == 0 && state.Trade.RepairPrice(Item(Turntable, 3)) == 0,
                    "The bench lists eligible broken equipment and rejects intact, unrelated or already repaired items.");
                await Press(Key.Enter);
                Check(Mode(room) == "Repair" && ViewText(room, "subtitle").Contains("20 ₽") &&
                    ViewText(room, "body").Contains("Диск не вращается") &&
                    ViewText(room, "body").Contains("Один режим скорости останется неисправным") && Fits(room),
                    "The diagnosis shows the starting defect, tariff and partial repair without clipping.");
                var beforeRepair = File.ReadAllText(slot);
                Check(!Diagnosed(second) && !Repaired(second) && state.Balance == 40,
                    "The free proposal leaves the item and wallet untouched.");
                await Press(Key.Escape);
                Check(File.ReadAllText(slot) == beforeRepair && Mode(room) == "RepairShopStock", "Cancel does not persist the diagnosis or a charge.");
                await Press(Key.Enter);
                using (BlockWrite()) await Press(Key.Enter);
                Check(File.ReadAllText(slot) == beforeRepair && !Repaired(Item(Turntable, 4)) && state.Balance == 40
                    && ViewText(room, "feedback").Length > 0, "Failed repair saves neither the state change nor the charge.");
                await Press(Key.Enter);
                Check(Mode(room) == "RepairShopStock" && Diagnosed(Item(Turntable, 4)) && Repaired(Item(Turntable, 4)) &&
                    state.Balance == 20 && state.Quote(Item(Turntable, 4)).Price == 250 && !state.Trade.Repair(Item(Turntable, 4)),
                    "Retry performs one paid improvement to the selected RP-07 and rejects a repeat.");
                await Press(Key.Enter);
                Check(Mode(room) == "Repair" && state.Trade.RepairPrice(Item(Lamp)) == 50 &&
                    ViewText(room, "body").Contains("Оборван контакт питания") &&
                    ViewText(room, "feedback").Contains("Не хватает денег") && Fits(room),
                    "The SV-04 diagnosis reveals the electrical fault and the insufficient funds notice fits.");
                var poor = File.ReadAllText(slot);
                await Press(Key.Enter);
                Check(File.ReadAllText(slot) == poor && !state.Trade.Repair(Item(Lamp)) && !Diagnosed(Item(Lamp)) &&
                    !Repaired(Item(Lamp)) && state.Balance == 20, "With 20 ₽ the 50 ₽ repair cannot be charged or applied.");
                await Press(Key.Escape);
                await Press(Key.Escape);
                await Attention(false);
                await Leave(room);
                room = await Ready("Home");
                Check(Needs(25, 30), "Returning from the workshop uses no food or water.");
                await OpenRoutes(room);
                await Choose(room, Shop);
                Check(ViewText(room, "body").Contains("не тратит еду и воду"), "The second visit on the same day is quoted as free.");
                await Press(Key.Enter);
                await Leave(await Ready("RepairShop"));
                room = await Ready("Home");
                Check(Needs(25, 30) && (bool)Call(state, "Sleep") && !Flag("repairShopTripPaid") && Flag("repairShopUnlocked"),
                    "Repeating is free and sleep resets only the daily fare, retaining the access.");
                SetNeeds(state, 6, 8);
                await OpenRoutes(room);
                await Choose(room, Shop);
                Check(ViewText(room, "body").Contains("еда −6, вода −8"), "The next day the fare is limited to positive available reserves.");
                await Press(Key.Enter);
                room = await Ready("RepairShop");
                Check(Needs(0, 0), "The new day charges the workshop again, down to zero.");
                var master = UnityEngine.Object.FindAnyObjectByType<ElectricianReaction>();
                await LockCursor();
                Look(room, new Vector3(-.26f, .025f, -.15f), master.transform.position + Vector3.up * 1.02f);
                await Frames();
                Hits(room, master.transform);
                await Press(Key.E);
                await Attention(true);
                await Press(Key.Escape);
                var animator = master.GetComponent<Animator>();
                await Wait.Until(() => animator.GetFloat("Attention") < .8f, timeoutMs: 3000, pollMs: 0);
                Check(Mode(room) == "RepairShopWalk" && animator.GetFloat("Attention") > 0f, "Esc starts the return to work.");
                await LockCursor();
                Hits(room, master.transform);
                await Press(Key.E);
                await Attention(true);
                Check(Mode(room) == "RepairShopStock" && Fits(room), "E on the electrician reopens the bench after travel.");
            }
            else
            {
                Check(Mode(room) == "RepairShopWalk" && Needs(0, 0) && Flag("repairShopUnlocked") && Flag("repairShopTripPaid") &&
                    !Flag("traderTripPaid") && !Flag("pawnshopTripPaid") && state.Balance == 20 &&
                    Repaired(Item(Turntable, 3)) && Repaired(Item(Turntable, 4)) && Repaired(Item(Recorder)) &&
                    !Diagnosed(Item(Lamp)) && (Snapshot().Value<int>("story") & 16) == 16,
                    "A fresh Play session restores the visit, both independent trip flags, repair results, wallet and cassette story.");
                var repairShopSlot = File.ReadAllText(slot);
                using (BlockWrite()) await Leave(room);
                Check(state.Location == RunLocation.RepairShop && Mode(room) == "RepairShopWalk" &&
                    File.ReadAllText(slot) == repairShopSlot && state.Error != null,
                    $"The failed return can be retried from the workshop (error: {state.Error}).");
                await Leave(room);
                Check(state.Location == RunLocation.Home,
                    $"The second exit saves the return (mode: {Mode(room)}, slot error: {state.Error}).");
                room = await Ready("Home");
                Check(Needs(0, 0), "Returning is free even with both needs at zero.");
                foreach (var (food, water) in new[] { (0, 7), (7, 0) })
                {
                    SetNeeds(state, food, water);
                    await OpenRoutes(room);
                    await SelectRoute(room, Shop);
                    await Press(Key.Enter);
                    Check(Mode(room) == "Routes" && ViewText(room, "feedback").Contains("выше нуля") &&
                        !CanTravelToShop() && Needs(food, water), $"The workshop rejects departure at {food}/{water}.");
                    await Press(Key.Escape);
                }
            }

            return new { phase = resume ? "resume" : "route", passed = checks.Count, checks, frames = Time.frameCount - frame, folder };

            bool Needs(int food, int water) => (int)Property(state, "Food") == food && (int)Property(state, "Water") == water;
            bool CanTravelToShop() => (bool)Call(state, "TravelBetweenSettlements", RunLocation.RepairShop);
            bool Blocked(HomeItem item) => Call(state.Trade, "SaleBlock", item) != null;
            HomeItem Item(string id, int day = 0) => state.Home.Single(item => item.key == id && (day == 0 || item.expedition == day));
        }
        finally
        {
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
            foreach (var device in hardware) InputSystem.EnableDevice(device);
            settings.backgroundBehavior = background;
            settings.editorInputBehaviorInPlayMode = editorInput;
        }

        JObject Snapshot() => Payload(File.ReadAllText(slot));
        bool Flag(string flag) => Snapshot().Value<bool?>(flag) ?? false;
        FileStream BlockWrite() => new(Path.Combine(folder, "slot.pending"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        void Check(bool success, string description)
        {
            if (!success) throw new InvalidOperationException(string.Join("\n", checks.Append("FAILED: " + description)));
            checks.Add(description);
        }

        async Task Press(Key key)
        {
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            await Frames();
            if (!keyboard[key].isPressed)
                throw new InvalidOperationException($"Virtual keyboard did not register {key} at frame {Time.frameCount}.");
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
            Hits(home, exit);
            await Press(Key.E);
            if (Mode(home) != "Routes")
                throw new InvalidOperationException($"E did not open Routes: mode {Mode(home)}, prompt {HudText(home, "prompt")}, lock {Cursor.lockState}.");
        }

        async Task SelectRoute(SettlementSession home, string label)
        {
            for (int i = 0; i < 7 && !ViewText(home, "body").Contains("›  " + label); i++)
                await Press(Key.DownArrow);
            if (!ViewText(home, "body").Contains("›  " + label)) throw new InvalidOperationException("Route not found: " + label);
        }

        async Task Choose(SettlementSession home, string label)
        {
            await SelectRoute(home, label);
            await Press(Key.Enter);
            if (Mode(home) != "Departure" || ViewText(home, "heading") != label)
                throw new InvalidOperationException("Wrong departure confirmation: " + label);
        }

        async Task Depart(SettlementSession home, string label)
        {
            await Choose(home, label);
            await Press(Key.Enter);
        }

        async Task OpenBench(SettlementSession shop, bool walk)
        {
            await LockCursor();
            var player = (SearchPlayer)Field(shop, "player");
            var start = player.transform.position;
            var bench = (Transform)Field(shop, "repairShopBench");
            var bounds = bench.Find("Workbench footprint").GetComponent<Collider>().bounds;
            Look(shop, start, bounds.center);
            if (walk)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                await Wait.Until(() => player.transform.position.z - start.z > 1.0f, timeoutMs: 5000,
                    pollMs: 0, because: "the player walks toward the repair bench");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            }
            await Frames();
            Look(shop, player.transform.position, bounds.center);
            await Frames();
            Hits(shop, bench);
            var prompt = english ? "Show equipment to the repairer" : "Показать технику мастеру";
            Check(HudText(shop, "prompt").Contains(prompt), "Walking and looking at the bench exposes its repair interaction.");
            await Press(Key.E);
            await Attention(true);
        }

        async Task Attention(bool engaged)
        {
            var animator = UnityEngine.Object.FindAnyObjectByType<ElectricianReaction>().GetComponent<Animator>();
            var hand = animator.GetComponentsInChildren<Transform>().Single(b => b.name == "hand_l");
            await Wait.Until(() => Mathf.Approximately(animator.GetFloat("Attention"), engaged ? 1f : 0f),
                timeoutMs: 4000, pollMs: 0, because: "the electrician completes his gesture");
            await Frames();
            Check(engaged ? hand.position.y > 1.2f : Mathf.Abs(hand.position.y - 1.13f) < .002f,
                engaged ? "The electrician raises his free hand." : "The electrician braces the device again.");
        }

        async Task Leave(SettlementSession shop)
        {
            await LockCursor();
            var exit = (Transform)Field(shop, "repairShopExit");
            var player = (SearchPlayer)Field(shop, "player");
            Look(shop, player.transform.position, exit.TransformPoint(new Vector3(0, 1.52f, .08f)));
            await Frames();
            Hits(shop, exit);
            if (!HudText(shop, "prompt").Contains("вернуться домой"))
                throw new InvalidOperationException("The workshop exit lacks the return action.");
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
        var marker = new GameObject("SO-100 test pose");
        var eyes = position + camera.transform.position - player.transform.position;
        marker.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - eyes));
        player.Place(marker.transform);
        UnityEngine.Object.Destroy(marker);
    }

    private static void Hits(SettlementSession room, Transform target)
    {
        var camera = (Camera)Field(room, "viewCamera");
        if (Physics.Raycast(camera.transform.position, camera.transform.forward, out var hit, 2.5f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider.transform.IsChildOf(target))
            return;
        var player = (SearchPlayer)Field(room, "player");
        throw new InvalidOperationException($"Aim: player {player.transform.position:F3}, camera {camera.transform.position:F3}, " +
            $"look {camera.transform.forward:F3}, E {Keyboard.current?.eKey.isPressed}, W {Keyboard.current?.wKey.isPressed}, " +
            $"target {target.GetComponentInChildren<Collider>().bounds}, first hit {hit.collider?.name}, distance {hit.distance:F3}.");
    }

    private static bool Fits(SettlementSession room) => new[] { "heading", "body", "subtitle", "actions", "feedback" }.All(name =>
    {
        var text = (Text)Field(Field(room, "view"), name);
        return text.preferredHeight <= text.rectTransform.rect.height + 1;
    });

    private static Task Frames()
    {
        var next = Time.frameCount + 3;
        return Wait.Until(() => Time.frameCount >= next, pollMs: 0);
    }

    private static JObject Stock(string id, string brand, int expedition) =>
        new() { ["key"] = id, ["brandId"] = brand, ["expedition"] = expedition };
    private static JObject Payload(string envelope) => JObject.Parse((string)JObject.Parse(envelope)["payload"]);
    private static bool Repaired(HomeItem item) => (bool)Property(item, "IsRepaired");
    private static bool Diagnosed(HomeItem item) => (bool)Property(item, "IsDiagnosed");
    private static string ViewText(SettlementSession room, string field) => ((Text)Field(Field(room, "view"), field)).text;
    private static string HudText(SettlementSession room, string field) => ((Text)Field(Field(room, "hud"), field)).text;
    private static string Mode(SettlementSession room) => Field(room, "mode").ToString();
    private static object Field(object target, string name) => target.GetType().GetField(name, Members).GetValue(target);
    private static object Property(object target, string name) => target.GetType().GetProperty(name, Members).GetValue(target);
    private static object Call(object target, string name, params object[] args) =>
        target.GetType().GetMethod(name, Members).Invoke(target, args);
}

public static class CheckSO100English
{
    public static object PrepareRoute() => CheckSO100.Prepare(true);
    public static Task<object> RunRoute() => CheckSO100.Run(false, true);
    public static void Restore() => CheckSO100.Restore();
}
