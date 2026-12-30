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

public static class CheckSO110
{
    private const string Output = "Logs/SO110";
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.SO110.Environment";
    private const string Shop = "Коллекционер-оценщик";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static object Sample()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run the sampler in Edit Mode.");
        var preview = EditorSceneManager.OpenPreviewScene("Assets/TrashHunter/Scenes/Appraiser.unity");
        var mesh = new Mesh();
        try
        {
            var master = preview.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<AppraiserReaction>()).Single();
            var desk = master.transform.parent.Find("Desk footprint").GetComponent<Collider>().bounds;
            var skin = master.GetComponentInChildren<SkinnedMeshRenderer>();
            var bones = skin.bones;
            var weights = skin.sharedMesh.boneWeights;
            var uv = skin.sharedMesh.uv;
            int[] Card(string hand) => Enumerable.Range(0, uv.Length).Where(i =>
                bones[weights[i].boneIndex0].name == hand && Mathf.FloorToInt(uv[i].x * 16) == 15).ToArray();
            var reference = Card("hand_r");
            var deck = Card("hand_l");
            var vertices = new List<Vector3>();
            var results = new List<object>();
            var clips = master.GetComponent<Animator>().runtimeAnimatorController.animationClips;
            foreach (var name in new[] { "Catalogue", "Visitor", "Compare" })
            {
                var clip = clips.Single(c => c.name == name);
                int count = Mathf.RoundToInt(clip.length * clip.frameRate);
                Vector3[] first = null;
                Vector3[] previous = null;
                float seam = 0, step = 0, low = 10, high = 0, clearance = 10, floor = 10;
                for (int i = 0; i <= count; i++)
                {
                    clip.SampleAnimation(master.gameObject, i / clip.frameRate);
                    skin.BakeMesh(mesh);
                    mesh.GetVertices(vertices);
                    var frame = skin.transform.localToWorldMatrix;
                    if (i == 0)
                    {
                        first = vertices.ToArray();
                        previous = vertices.ToArray();
                    }
                    for (int j = 0; j < vertices.Count; j++)
                    {
                        var v = vertices[j];
                        var world = frame.MultiplyPoint3x4(v);
                        floor = Mathf.Min(floor, world.y);
                        if (world.y <= desk.max.y)
                            clearance = Mathf.Min(clearance, world.z - desk.max.z);
                        if (i == count) seam = Mathf.Max(seam, Vector3.Distance(first[j], v));
                        step = Mathf.Max(step, Vector3.Distance(previous[j], v));
                        previous[j] = v;
                    }
                    float Height(int j) => frame.MultiplyPoint3x4(vertices[j]).y;
                    var top = reference.Max(Height);
                    low = Mathf.Min(low, top);
                    high = Mathf.Max(high, top);
                    if (Mathf.Min(reference.Min(Height), deck.Min(Height)) <= desk.max.y)
                        throw new InvalidOperationException($"Card below desk at {name} {i}");
                }
                results.Add(new { name, samples = count + 1, seam, step, low, high, clearance, floor });
                if (seam > .001f || step > .03f || clearance < 0 || Mathf.Abs(floor) > .005f ||
                    (name == "Catalogue" && high - low < .08f) || (name == "Visitor" && high > 1.39f) ||
                    (name == "Compare" && low < 1.48f))
                    throw new InvalidOperationException(JsonConvert.SerializeObject(results));
            }
            return results;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(mesh);
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    public static async Task FrameCompare()
    {
        if (!Application.isPlaying || Environment.GetEnvironmentVariable(SaveDir) is not { } folder ||
            !folder.StartsWith(Path.GetFullPath(Output) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Expected the isolated SO-110 slot.");
        var shop = await Ready("Appraiser");
        Call(shop, "EndFreeWalk");
        Call(shop, "ShowRadios");
        FieldInfo selection = shop.GetType().GetField("radioSelection", Members);
        selection.SetValue(shop, 2);
        Call(shop, "ShowAppraisal", false);
        var animator = UnityEngine.Object.FindAnyObjectByType<AppraiserReaction>().GetComponent<Animator>();
        await Wait.Until(() => animator.GetFloat("Attention") == 2f, timeoutMs: 4000, pollMs: 0);
        await Frames();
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
        snapshot["quests"] = JArray.FromObject(new[] { new { id = "trader-turntable", step = "", acceptedExpedition = 4 } });
        snapshot["contacts"] = new JArray("repairer");
        snapshot["cash"] = 40;
        snapshot["repairShopUnlocked"] = true;
        var rare = Stock("radio-a", "radioolly", 3);
        rare["rareSeries"] = true;
        snapshot["home"] = new JArray(rare, Stock("radio-a", "radioolly", 4), Stock("radio-b", "radioolly", 5),
            Stock("strip-a", "", 4));
        if (english)
        {
            snapshot["location"] = (int)RunLocation.Appraiser;
            snapshot["appraiserUnlocked"] = true;
            snapshot["appraiserTripPaid"] = true;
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
            throw new InvalidOperationException("Expected the isolated SO-110 Play Mode slot.");

        var slot = Path.Combine(folder, "slot.json");
        var checks = new List<string>();
        var previousView = new Pose();
        var deskView = new Pose();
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
            var room = await Ready(resume || english ? "Appraiser" : "Home");
            var state = (GameState)Field(room, "state");
            await Frames();
            Check(Time.frameCount > frame && Mode(room) == "Continue", "Frames advance and the isolated slot opens at Continue.");
            await Press(Key.Enter);
            if (english)
            {
                await OpenDesk(room);
                await Press(Key.Enter);
                await CheckPose(room, 2);
                Check(Mode(room) == "Appraisal" && ViewText(room, "body").Contains("10%") &&
                    ViewText(room, "body").Contains("300 ₽") && Fits(room), "English terms fit.");
                await Press(Key.Enter);
                Check(Fits(room) && ViewText(room, "feedback").Contains("Rare series"), "English result fits.");
            }
            else if (!resume)
            {
                Check(TestDraw(), "All SV-17 variants draw both outcomes reproducibly and other items never qualify.");
                await OpenRoutes(room);
                Check(!Flag("appraiserUnlocked") && !ViewText(room, "body").Contains(Shop) && !CanTravelToShop(),
                    "No address before an eligible quote.");
                await Depart(room, "Ломбард");
                room = await Ready("Pawnshop");
                Check(Needs(35, 40) && Flag("pawnshopTripPaid") && !Flag("appraiserUnlocked"),
                    "Entering the pawnshop alone does not grant access.");
                var before = File.ReadAllText(slot);
                SaleTableView table;
                using (BlockWrite()) table = await Counter(room);
                Check(before == File.ReadAllText(slot) && !(bool)Property(state, "HasAppraiserAccess") &&
                    Feedback(table).text.Length > 0, "Failed referral write leaves the route locked.");
                await Press(Key.Escape);
                table = await Counter(room);
                Check(Flag("appraiserUnlocked") && state.Home.Count == 4 && state.Balance == 40 &&
                    Feedback(table).text.Contains("адрес") && FitsText(Feedback(table)), "Address displayed and saved without sale.");
                Check(Rows(table).Take(2).All(row => ActionText(row).Contains("260 ₽")) && !Rows(table)[2].interactable,
                    "Undisclosed rare and ordinary radios quote alike, broken radio refused.");
                await Press(Key.Escape);
                await Leave(room);
                room = await Ready("Home");
                await OpenRoutes(room);
                Check(ViewText(room, "body").Contains(Shop) && Fits(room), "Home lists the new route immediately.");
                await Choose(room, Shop);
                Check(ViewText(room, "body").Contains("еда −10, вода −10"), "Separate fare quoted.");
                var trip = File.ReadAllText(slot);
                using (BlockWrite()) await Press(Key.Enter);
                Check(!Flag("appraiserTripPaid") && Needs(35, 40) && File.ReadAllText(slot) == trip, "Failed trip preserved.");
                await OpenRoutes(room);
                await Depart(room, Shop);
                room = await Ready("Appraiser");
                Check(Mode(room) == "AppraiserWalk" && Needs(25, 30) && Flag("appraiserTripPaid") &&
                    Flag("pawnshopTripPaid") && !Flag("repairShopTripPaid"), "Independent fare and walkable office.");
                await OpenDesk(room);
                Check(Mode(room) == "AppraiserStock" && !ViewText(room, "body").Contains("рейка") &&
                    !ViewText(room, "body").Contains("редкая") && Fits(room), "Only radios listed, series hidden.");
                var pending = File.ReadAllText(slot);
                await Press(Key.Enter);
                await CheckPose(room, 2);
                Check(Mode(room) == "Appraisal" && ViewText(room, "subtitle").Contains("20 ₽") &&
                    ViewText(room, "body").Contains("210 ₽") && Fits(room), "10% of 210 rounded to 20 before bonuses, terms fit.");
                await Press(Key.Escape);
                await CheckPose(room, 1);
                Check(Mode(room) == "AppraiserStock" && pending == File.ReadAllText(slot), "Cancel is free.");
                await Press(Key.Enter);
                using (BlockWrite()) await Press(Key.Enter);
                Check(pending == File.ReadAllText(slot) && !Checked(3) && state.Balance == 40 &&
                    ViewText(room, "feedback").Length > 0, "No disclosure or debit on failed save.");
                await Press(Key.Enter);
                await CheckPose(room, 1);
                Check(Checked(3) && !Checked(4) && state.Balance == 20 && Fits(room) &&
                    ViewText(room, "feedback").Contains("300 ₽"), "One charge, only selected instance confirmed.");
                var paid = File.ReadAllText(slot);
                await Press(Key.Enter);
                Check(paid == File.ReadAllText(slot) && !(bool)Call(state, "CheckSeries", Item("radio-a", 3)),
                    "Paid instance cannot be charged twice.");
                await Press(Key.DownArrow);
                await Press(Key.Enter);
                await Press(Key.Enter);
                Check(state.Balance == 0 && Checked(4) && ViewText(room, "feedback").Contains("Обычная"),
                    "Identical ordinary radio also costs 20, no premium.");
                await Press(Key.DownArrow);
                await Press(Key.Enter);
                Check(ViewText(room, "subtitle").Contains("10 ₽") && ViewText(room, "body").Contains("100 ₽") &&
                    ViewText(room, "feedback").Contains("Не хватает") && Fits(room), "Missing dial discount reduces fee to 10.");
                var empty = File.ReadAllText(slot);
                await Press(Key.Enter);
                Check(empty == File.ReadAllText(slot) && !(bool)Call(state, "CheckSeries", Item("radio-b")),
                    "Insufficient balance cannot reveal or charge.");
                await Press(Key.Escape);
                await Press(Key.Escape);
                await CheckPose(room, 0);
                await OpenDesk(room, false);
                await Press(Key.Escape);
                await CheckPose(room, 0);
                await Leave(room);
                room = await Ready("Home");
                await OpenRoutes(room);
                await Depart(room, Shop);
                room = await Ready("Appraiser");
                Check(Needs(25, 30), "Free same-day return visit.");
                Look(room, new Vector3(-.24f, .025f, -.55f), new Vector3(.05f, 1.31f, 1.42f));
                await Frames();
            }
            else
            {
                Check(Mode(room) == "AppraiserWalk" && Flag("appraiserUnlocked") && Flag("appraiserTripPaid") &&
                    Checked(3) && Checked(4) && state.Balance == 0, "Cold resume in the office with both results.");
                await OpenDesk(room);
                var retained = File.ReadAllText(slot);
                await Press(Key.Enter);
                Check(Mode(room) == "AppraiserStock" && retained == File.ReadAllText(slot) &&
                    ViewText(room, "feedback").Contains("300 ₽"), "Rare result retained, no second check on resume.");
                await Press(Key.DownArrow);
                Check(ViewText(room, "feedback").Contains("Обычная"), "Ordinary result retained.");
                await Press(Key.Escape);
                SetNeeds(state, 0, 0);
                await Leave(room);
                room = await Ready("Home");
                Check(Needs(0, 0) && !CanTravelToShop(), "Free exit with zero reserves, departure blocked.");
                SetNeeds(state, 10, 0);
                Check(!CanTravelToShop(), "Water required.");
                SetNeeds(state, 0, 10);
                Check(!CanTravelToShop(), "Food required.");
                SetNeeds(state, 15, 15);
                await OpenRoutes(room);
                await Depart(room, "Ломбард");
                room = await Ready("Pawnshop");
                var table = await Counter(room);
                var rows = Rows(table);
                Check(ActionText(rows[0]).Contains("560 ₽") && ActionText(rows[1]).Contains("260 ₽") &&
                    rows[0].transform.Find("Detail").GetComponent<Text>().text.Contains("300 ₽"),
                    $"Only confirmed rare radio earns +300 ({ActionText(rows[0])}, {ActionText(rows[1])}).");
                foreach (var row in rows.Take(2))
                foreach (var field in new[] { "Name", "Detail" })
                {
                    var text = row.transform.Find(field).GetComponent<Text>();
                    Check(FitsText(text), $"{text.text} fits {text.rectTransform.rect.size}, preferred height {text.preferredHeight}.");
                }
                Check(state.Quote(Item("radio-a", 3)).Price == 210 && state.Quote(Item("radio-a", 4)).Price == 210,
                    "Trader price unaffected.");
                rows[0].onClick.Invoke();
                var sell = (Button)Field(table, "confirm");
                var before = File.ReadAllText(slot);
                using (BlockWrite()) sell.onClick.Invoke();
                Check(state.Balance == 0 && before == File.ReadAllText(slot), "Sale write failure keeps radio and cash.");
                sell.onClick.Invoke();
                Check(state.Balance == 560 && state.Home.Count == 3 && Checked(4) && Snapshot().Value<int>("cash") == 560,
                    "Exact sale saved and ordinary radio retained.");
                await Leave(room);
                room = await Ready("Home");
                Check((bool)Call(state, "Sleep") && !Flag("appraiserTripPaid") && Flag("appraiserUnlocked"),
                    "Sleep resets fare and preserves address.");
            }

            return new { phase = resume ? "resume" : "route", passed = checks.Count, checks, frames = Time.frameCount - frame, folder };

            bool Needs(int food, int water) => (int)Property(state, "Food") == food && (int)Property(state, "Water") == water;
            bool CanTravelToShop() => (bool)Call(state, "TravelBetweenSettlements", RunLocation.Appraiser);
            bool Checked(int day) => (bool)Field(Item("radio-a", day), "seriesChecked");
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
            for (int i = 0; i < 8 && !ViewText(home, "body").Contains("›  " + label); i++)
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

        async Task<SaleTableView> Counter(SettlementSession shop)
        {
            await LockCursor();
            var counter = (Transform)Field(shop, "pawnshopCounter");
            Look(shop, new Vector3(0, .025f, -.35f), counter.TransformPoint(new Vector3(0, 1.64f, .13f)));
            await Frames();
            Hits(shop, counter);
            await Press(Key.E);
            Canvas.ForceUpdateCanvases();
            if (Mode(shop) != "SaleTable") throw new InvalidOperationException("Sale table not open.");
            return (SaleTableView)Property(Field(shop, "hud"), "SaleTable");
        }

        async Task CheckPose(SettlementSession shop, int pose)
        {
            var master = ((Transform)Field(shop, "appraiserDesk")).GetComponentInChildren<AppraiserReaction>();
            var animator = master.GetComponent<Animator>();
            await Wait.Until(() => Mathf.Approximately(animator.GetFloat("Attention"), pose),
                timeoutMs: 4000, pollMs: 0, because: "appraiser changes activity");
            await Frames();
            var camera = (Camera)Field(shop, "viewCamera");
            var expected = pose == 0 ? previousView : deskView;
            Check(Vector3.Distance(camera.transform.position, expected.position) < .01f &&
                Quaternion.Angle(camera.transform.rotation, expected.rotation) < .1f,
                pose == 0 ? "Esc restored the walking view." : "Desk view remains fixed.");
            var skin = master.GetComponentInChildren<SkinnedMeshRenderer>();
            Transform Bone(string name) => skin.bones.Single(b => b.name == name);
            if (pose == 0)
            {
                Check(Mode(shop) == "AppraiserWalk" && Cursor.lockState == CursorLockMode.Locked,
                    "Back to walking and comparing catalogue cards.");
                return;
            }

            Canvas.ForceUpdateCanvases();
            var panel = (RectTransform)Field(Field(shop, "view"), "panel");
            var corners = new Vector3[4];
            panel.GetWorldCorners(corners);
            var canvas = panel.GetComponentInParent<Canvas>();
            var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var points = corners.Select(c => RectTransformUtility.WorldToScreenPoint(uiCamera, c)).ToArray();
            Check(points.All(p => p.x >= 0 && p.x < Screen.width * .5f && p.y >= 0 && p.y <= Screen.height),
                "Menu fits in the left half of the screen.");
            var right = Bone("hand_r");
            var shown = new[] { Bone("Head"), Bone("hand_l"), right }
                .Select(b => camera.WorldToViewportPoint(b.position)).ToArray();
            Check(shown.All(p => p.z > 0 && p.x > .5f && p.x < 1 && p.y > 0 && p.y < 1) &&
                (pose == 2 ? right.position.y > 1.37f : right.position.y < 1.34f),
                pose == 2 ? "Visible inspection with the reference raised." : "Both hands lowered, visitor visible.");
        }

        async Task OpenDesk(SettlementSession shop, bool approach = true)
        {
            await LockCursor();
            var player = (SearchPlayer)Field(shop, "player");
            var start = player.transform.position;
            var bench = (Transform)Field(shop, "appraiserDesk");
            var bounds = bench.Find("Desk footprint").GetComponent<Collider>().bounds;
            if (approach)
            {
                Look(shop, start, bounds.center);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                await Wait.Until(() => player.transform.position.z - start.z > 1.0f, timeoutMs: 5000,
                    pollMs: 0, because: "the player walks toward the desk");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Frames();
            }
            var master = bench.GetComponentInChildren<AppraiserReaction>();
            var target = approach ? master.transform.position + Vector3.up * 1.44f : bounds.center;
            Look(shop, player.transform.position, target);
            await Frames();
            Hits(shop, approach ? master.transform : bench);
            var prompt = english ? "Show a radio to the collector" : "Показать приёмник оценщику";
            Check(HudText(shop, "prompt").Contains(prompt), "Walking and looking at the desk offers appraisal.");
            var camera = (Camera)Field(shop, "viewCamera");
            previousView = new Pose(camera.transform.position, camera.transform.rotation);
            await Press(Key.E);
            deskView = new Pose(camera.transform.position, camera.transform.rotation);
            Check(Mode(shop) == "AppraiserStock" && Vector3.Distance(previousView.position, deskView.position) > .1f,
                "E switches to a dedicated view of the appraiser.");
            await CheckPose(shop, 1);
        }

        async Task Leave(SettlementSession shop)
        {
            await LockCursor();
            var exit = (Transform)Field(shop, shop.gameObject.scene.name == "Appraiser" ? "appraiserExit" : "pawnshopExit");
            Look(shop, exit.position + new Vector3(0, .025f, 1.1f), exit.TransformPoint(new Vector3(0, 1.52f, .08f)));
            await Frames();
            Hits(shop, exit);
            if (!HudText(shop, "prompt").Contains("вернуться домой"))
                throw new InvalidOperationException("The exit lacks the return action.");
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
        var marker = new GameObject("SO-110 test pose");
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
    private static List<Button> Rows(SaleTableView table) => (List<Button>)Field(table, "rows");
    private static Text Feedback(SaleTableView table) => (Text)Field(table, "feedback");
    private static bool FitsText(Text text) => text.preferredHeight <= text.rectTransform.rect.height + 1;
    private static string ActionText(Button row) => row.transform.Find("Action").GetComponent<Text>().text;

    private static bool TestDraw()
    {
        var assembly = typeof(GameState).Assembly;
        var type = assembly.GetType("TrashHunter.WorldItem");
        var draw = assembly.GetType("TrashHunter.SearchPile").GetMethod("AssignSeries", BindingFlags.Static | BindingFlags.NonPublic);
        var ids = new[] { "radio-a", "radio-b", "radio-c", "strip-a" };
        var layout = Array.CreateInstance(type, ids.Length);
        for (var i = 0; i < ids.Length; i++)
        {
            var item = Activator.CreateInstance(type);
            type.GetField("key").SetValue(item, ids[i]);
            layout.SetValue(item, i);
        }
        var counts = new int[ids.Length];
        for (int seed = 0; seed < 1000; seed++)
        {
            draw.Invoke(null, new object[] { layout, seed });
            var first = JsonUtility.ToJson(layout.GetValue(0));
            draw.Invoke(null, new object[] { layout, seed });
            if (first != JsonUtility.ToJson(layout.GetValue(0))) return false;
            for (int i = 0; i < ids.Length; i++)
                if ((bool)Field(layout.GetValue(i), "rareSeries")) counts[i]++;
        }
        return counts.Take(3).All(count => count > 150 && count < 250) && counts[3] == 0;
    }

    private static string ViewText(SettlementSession room, string field) => ((Text)Field(Field(room, "view"), field)).text;
    private static string HudText(SettlementSession room, string field) => ((Text)Field(Field(room, "hud"), field)).text;
    private static string Mode(SettlementSession room) => Field(room, "mode").ToString();
    private static object Field(object target, string name) => target.GetType().GetField(name, Members).GetValue(target);
    private static object Property(object target, string name) => target.GetType().GetProperty(name, Members).GetValue(target);
    private static object Call(object target, string name, params object[] args) =>
        target.GetType().GetMethod(name, Members).Invoke(target, args);
}

public static class CheckSO110English
{
    public static object PrepareRoute() => CheckSO110.Prepare(true);
    public static Task<object> RunRoute() => CheckSO110.Run(false, true);
    public static void Restore() => CheckSO110.Restore();
}
