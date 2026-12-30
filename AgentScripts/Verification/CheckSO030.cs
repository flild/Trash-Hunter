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
using Object = UnityEngine.Object;

public static class CheckSO030Intact
{
    public static object PrepareRoute() => CheckSO030.Prepare("b2c42045000000000000000000000000", "Intact");
    public static Task<object> RunRoute() => CheckSO030.Run("Intact", false);
    public static Task<object> RunResume() => CheckSO030.Run("Intact", true);
    public static void Restore() => CheckSO030.Restore();
}

public static class CheckSO030Used
{
    public static object PrepareRoute() => CheckSO030.Prepare("114cc951000000000000000000000000", "Used");
    public static Task<object> RunRoute() => CheckSO030.Run("Used", false);
    public static Task<object> RunResume() => CheckSO030.Run("Used", true);
    public static void Restore() => CheckSO030.Restore();
}

public static class CheckSO030Torn
{
    public static object PrepareRoute() => CheckSO030.Prepare("cd4aee8e000000000000000000000000", "TornNumber");
    public static Task<object> RunRoute() => CheckSO030.Run("TornNumber", false);
    public static Task<object> RunResume() => CheckSO030.Run("TornNumber", true);
    public static void Restore() => CheckSO030.Restore();
}

public static class CheckSO040Loss
{
    public static object PrepareRoute() => CheckSO030.Prepare("b2c42045000000000000000000000000", "Intact", "Loss");
    public static Task<object> RunRoute() => CheckSO030.Run("Intact", false, "Loss");
    public static Task<object> RunResume() => CheckSO030.Run("Intact", true, "Loss");
    public static void Restore() => CheckSO030.Restore();
}

public static class CheckSO040Win
{
    public static object PrepareRoute() => CheckSO030.Prepare("000007c5000000000000000000000000", "TornEdge", "Win");
    public static Task<object> RunRoute() => CheckSO030.Run("TornEdge", false, "Win");
    public static Task<object> RunResume() => CheckSO030.Run("TornEdge", true, "Win");
    public static void Restore() => CheckSO030.Restore();
}

public static class CheckSO040Jackpot
{
    public static object PrepareRoute() => CheckSO030.Prepare("000214f6000000000000000000000000", "Intact", "Jackpot");
    public static Task<object> RunRoute() => CheckSO030.Run("Intact", false, "Jackpot");
    public static Task<object> RunResume() => CheckSO030.Run("Intact", true, "Jackpot");
    public static void Restore() => CheckSO030.Restore();
}

public static class CheckSO050
{
    public static object Sample()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run the sampler in Edit Mode.");
        var preview = EditorSceneManager.OpenPreviewScene("Assets/TrashHunter/Scenes/Home.unity");
        var mesh = new Mesh();
        try
        {
            var kiosk = preview.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>())
                .Single(t => t.name == "Grocery kiosk");
            var vendor = kiosk.Find("Vendor").gameObject;
            var top = kiosk.Find("Countertop").GetComponent<Collider>().bounds;
            var skin = vendor.GetComponentInChildren<SkinnedMeshRenderer>();
            var clip = vendor.GetComponent<Animator>().runtimeAnimatorController.animationClips.Single();
            var count = Mathf.RoundToInt(clip.length * clip.frameRate);
            Vector3[] first = null;
            var uv = skin.sharedMesh.uv;
            var weights = skin.sharedMesh.boneWeights;
            var hand = skin.bones.Single(b => b.name == "hand_l");
            var leftBones = skin.bones.Select(b => b.IsChildOf(hand)).ToArray();
            float min = float.PositiveInfinity, max = 0, seam = 0;
            for (int i = 0; i <= count; i++)
            {
                clip.SampleAnimation(vendor, clip.length * i / count);
                skin.BakeMesh(mesh);
                var vertices = mesh.vertices;
                if (i == 0) first = vertices;
                var left = float.PositiveInfinity;
                var right = float.PositiveInfinity;
                var cloth = float.PositiveInfinity;
                var surface = 0f;
                for (int j = 0; j < vertices.Length; j++)
                {
                    if (i == count) seam = Mathf.Max(seam, Vector3.Distance(first[j], vertices[j]));
                    var point = skin.transform.position + skin.transform.rotation * vertices[j];
                    if (point.z > top.max.z || point.y < .9f) continue;
                    // Grey underside and ivory top of the cloth. Both hands use the first palette cell.
                    var cell = Mathf.FloorToInt(uv[j].x * 16);
                    if (cell == 5) cloth = Mathf.Min(cloth, point.y);
                    if (cell == 6 && point.y < 1.05f) surface = Mathf.Max(surface, point.y);
                    if (cell != 0 || point.y > 1.11f) continue;
                    if (leftBones[weights[j].boneIndex0]) left = Mathf.Min(left, point.y);
                    else right = Mathf.Min(right, point.y);
                }
                var gaps = new[] { left - top.max.y, right - surface, cloth - top.max.y };
                min = Mathf.Min(min, gaps.Min());
                max = Mathf.Max(max, gaps.Max());
            }
            if (!clip.isLooping || count < 2 || seam > .001f || min < -.0005f || max > .003f)
                throw new InvalidOperationException($"Check seam {seam}, contact {min}..{max}, counter {top}.");
            return new { clip.name, count, min, max, seam };
        }
        finally
        {
            Object.DestroyImmediate(mesh);
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    public static object PrepareRoute() => CheckSO030.PreparePayout("ru");
    public static Task<object> RunRoute() => CheckSO030.RunPayout(false);
    public static Task<object> RunResume() => CheckSO030.RunPayout(true);
    public static void Restore() => CheckSO030.Restore();
}

public static class CheckSO050English
{
    public static object PrepareRoute() => CheckSO030.PreparePayout("en");
    public static Task<object> RunRoute() => CheckSO030.RunPayout(false);
    public static void Restore() => CheckSO030.Restore();
}

public static class CheckSO030
{
    private const string Id = "lottery-ticket";
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.SO030.Environment";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static |
        BindingFlags.Public | BindingFlags.NonPublic;

    public static object InspectGeneration()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Run this probe in Edit Mode.");
        var prefab = Resources.Load<GameObject>("LotteryTicket/lottery-ticket");
        Require(prefab != null && prefab.transform.Find("Ticket artwork").childCount == 5,
            "The prefab has five distinct physical variants.");
        var loot = Call(Runtime("LootCatalog"), "Load");
        using var state = (GameState)Activator.CreateInstance(typeof(GameState), Members, null,
            new[] { loot, Call(Runtime("QuestCatalog"), "Load", loot), Call(Runtime("StoryCatalog"), "Load", loot) }, null);
        var path = "Assets/TrashHunter/Scenes/ContainerSearch.unity";
        Require(!SceneManager.GetSceneByPath(path).isLoaded, "Close ContainerSearch for the isolated generator probe.");
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        var outcomes = new Dictionary<string, int>();
        var cases = new Dictionary<string, string>();
        var admitted = new HashSet<string>();
        var eligible = 0;
        var excludedEvents = 0;
        const int samples = 384;
        try
        {
            var session = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SearchSession>(true)).Single();
            Call(session, "StageSearch");
            var pile = Call(session, "PreparePile", loot);
            var yard = Enum.ToObject(Runtime("SearchYard"), 0);
            var spawn = Activator.CreateInstance(Runtime("PlayerPose"));
            for (var n = 1; n <= samples; n++)
            {
                var runId = new Guid(unchecked(n * 19349663), 0, 0, new byte[8]).ToString("N");
                var run = JsonUtility.FromJson(Fixture(runId).ToString(Formatting.None), Runtime("RunSnapshot"));
                Require((bool)Call(state, "Validate", run), "The old fixture without ticket data is valid.");
                Set(state, "current", run);
                var next = Call(state, "PrepareDeparture", 5, pile, spawn, yard);
                Require(next != null && (bool)Call(state, "Validate", next), $"Valid generated world for sample {n}.");
                var world = ((Array)Field(next, "world")).Cast<object>().ToArray();
                var item = world.SingleOrDefault(record => (string)Field(record, "key") == Id);
                if (Convert.ToInt32(Field(next, "pileEvent")) != 0)
                {
                    Require(item == null, "Special yard events contain no ticket.");
                    excludedEvents++;
                    continue;
                }

                eligible++;
                if (item == null) continue;
                Require(string.IsNullOrEmpty((string)Field(item, "originalPackage")) &&
                    string.IsNullOrEmpty((string)Field(item, "package")), "The ticket is loose.");
                var ticket = Field(item, "ticket");
                var condition = Field(ticket, "condition").ToString();
                if ((bool)Property(ticket, "CanPlay")) admitted.Add(condition);
                var code = (int)Field(ticket, "outcomeCode");
                Require(code > 0 && code == (int)Field(Call(Runtime("LotteryTicket"), "Draw", next), "outcomeCode"),
                    "The world holds the same hidden code as the deterministic draw.");
                outcomes[condition] = outcomes.GetValueOrDefault(condition) + 1;
                cases.TryAdd(condition, runId);
                if (cases.Count == 1 && outcomes.Values.Sum() == 1)
                {
                    var copy = Call(next, "Copy");
                    Set(copy, "expedition", 1);
                    AssertNoDraw(copy, "First expedition");
                    Set(copy, "expedition", 2);
                    Require((int)Field(Call(Runtime("LotteryTicket"), "Draw", copy), "outcomeCode") == code,
                        "Ordinary day two accepts the same roll.");
                    Set(copy, "starterYard", true);
                    AssertNoDraw(copy, "Training yard");
                    Set(copy, "starterYard", false);
                    Set(copy, "pileGeneratorVersion", 49);
                    AssertNoDraw(copy, "Old pile generator");
                }
            }
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
        }
        Require(outcomes.Count == 5, "Generated all five physical conditions.");
        Require(admitted.SetEquals(new[] { "Intact", "TornEdge" }), "Only sealed tickets with intact numbers are playable.");
        return new { samples, eligible, excludedEvents, outcomes, admitted, cases };

        static void AssertNoDraw(object run, string reason) =>
            Require((int)Field(Call(Runtime("LotteryTicket"), "Draw", run), "outcomeCode") == 0, reason);
    }

    public static object Prepare(string runId, string condition, string result = null)
    {
        var fixture = Fixture(runId);
        fixture["hasWorkbench"] = true;
        return PrepareSlot(fixture, result == null ? $"SO030-{condition}" : $"SO040-{result}", "ru");
    }

    public static object PreparePayout(string locale)
    {
        var fixture = Fixture("b2c42045000000000000000000000000");
        fixture["expedition"] = 12;
        fixture["cash"] = 0;
        fixture["debtNextDue"] = 14;
        fixture["debtRevenue"] = 100;
        fixture["home"] = new JArray(
            Ticket(2, "Used", 1, 0), Ticket(3, "Intact", 1, 1), Ticket(4, "Intact", 500, 3),
            Ticket(5, "TornEdge", 1, 3), Ticket(10, "Intact", 1000, 3));
        return PrepareSlot(fixture, $"SO050-{locale}", locale);

        static JObject Ticket(int day, string condition, int code, int revealedFields)
        {
            const int fullField = (1 << 24) - 1;
            return new JObject
            {
                ["key"] = Id,
                ["expedition"] = day,
                ["ticket"] = new JObject
                {
                    ["condition"] = Convert.ToInt32(Enum.Parse(Runtime("TicketCondition"), condition)),
                    ["outcomeCode"] = code,
                    ["scratch"] = new JObject
                    {
                        ["first"] = revealedFields > 0 ? fullField : 0,
                        ["second"] = revealedFields > 1 ? fullField : 0,
                        ["third"] = revealedFields > 2 ? fullField : 0
                    }
                }
            };
        }
    }

    private static object PrepareSlot(JObject fixture, string prefix, string locale)
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode &&
            !Environment.GetCommandLineArgs().Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"),
            "The route needs an isolated slot in Edit Mode.");
        var payload = fixture.ToString(Formatting.None);
        SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
        {
            Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
            AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
        }));
        var folder = Path.GetFullPath($"Logs/ItemRoutes/{prefix}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        using var hash = SHA256.Create();
        File.WriteAllText(Path.Combine(folder, "slot.json"), new JObject
        {
            ["payload"] = payload,
            ["checksum"] = Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(payload)))
        }.ToString(Formatting.None));
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, locale);
        EditorSceneManager.playModeStartScene =
            AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        return new { folder };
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

    public static async Task<object> RunPayout(bool resume)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        Require(Application.isPlaying && folder != null &&
            folder.StartsWith(Path.GetFullPath("Logs/ItemRoutes/SO050-"), StringComparison.OrdinalIgnoreCase),
            "Expected an isolated payout slot.");
        var slot = Path.Combine(folder, "slot.json");
        var english = Environment.GetEnvironmentVariable(Locale) == "en";
        var paidLabel = english ? "Paid" : "Выплачено";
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
            var home = await Ready<SettlementSession>("Home");
            await Press(Key.Enter);
            var state = State(home);
            var view = Field(home, "view");
            Check(state.Error == null && state.RecoveryNotice == null && state.Expedition == 12 && state.Home.Count == 5,
                "Loaded five distinct tickets in the day-13 home stock from the isolated slot.");
            Check(Convert.ToInt64(Property(state, "Day")) == 13L, "The presentation day differs from both winning tickets' find days.");
            var prior = Read(slot);

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
                await Frames(3);
                InputSystem.QueueStateEvent(mouse, new MouseState());
                await Frames(3);
            }
            var hero = (SearchPlayer)Field(home, "player");
            var camera = (Camera)Property(hero, "ViewCamera");
            var counter = GameObject.Find("Kiosk counter").GetComponent<Collider>();
            var stand = new GameObject("SO-050 kiosk test stand");
            try
            {
                stand.transform.position = new Vector3(2.55f, 0f, 6.46f);
                hero.Place(stand.transform);
                stand.transform.rotation = Quaternion.LookRotation(counter.bounds.center - camera.transform.position);
                hero.Place(stand.transform);
                await Frames(3);
                Physics.Raycast(camera.transform.position, camera.transform.forward, out var first, 2.5f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                Check(first.collider == counter && Cursor.lockState == CursorLockMode.Locked,
                    $"Kiosk ray from {camera.transform.position:F3} toward {camera.transform.forward:F3}, bounds {counter.bounds}, first hit {first.collider?.name}, cursor {Cursor.lockState}.");
            }
            finally { Object.Destroy(stand); }

            var vendor = GameObject.Find("Grocery kiosk").transform.Find("Vendor");
            var work = vendor.GetComponent<Animator>();
            var bones = vendor.GetComponentInChildren<SkinnedMeshRenderer>().bones;
            var head = bones.Single(b => b.name == "Head");
            var hand = bones.Single(b => b.name == "hand_r");
            var rest = bones.Single(b => b.name == "hand_l");
            float Gaze() => Vector3.Angle(head.forward, camera.transform.position - (head.position + Vector3.up * .1f));
            var start = Time.time;
            var initial = hand.position;
            var support = rest.position;
            float stroke = 0;
            while (Time.time < start + 1.25f)
            {
                await Frames(2);
                stroke = Mathf.Max(stroke, Vector3.Distance(initial, hand.position));
            }
            Check(stroke > .025f && Vector3.Distance(support, rest.position) < .003f && Gaze() > 15f,
                $"Vendor wipes the counter before contact, travel {stroke:F3} m, gaze {Gaze():F1}°.");

            var origin = camera.transform.position;
            var facing = camera.transform.rotation;
            var playerOrigin = hero.transform.position;
            Physics.Raycast(origin, head.position - origin, out var faceHit, 2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Check(faceHit.transform == vendor, $"Player {playerOrigin:F3}, camera {origin:F3}, vendor {vendor.GetComponentInChildren<SkinnedMeshRenderer>().bounds}, hit toward head {faceHit.collider?.name}.");
            await Press(Key.E);
            Check(Mode() == "Shop", "E at the kiosk opens the supply menu.");
            await Wait.Until(() => work.speed == 0f && Gaze() < 7f);
            var held = hand.position;
            CheckWindow();
            await Press(Key.Escape);
            await Wait.Until(() => work.speed == 1f && Vector3.Distance(held, hand.position) > .015f);
            Check(Mode() == "HomeWalk" && Vector3.Distance(camera.transform.position, origin) < .01f &&
                Quaternion.Angle(facing, camera.transform.rotation) < .1f && Gaze() > 15f,
                $"Esc restores view and work: {Mode()}, player {hero.transform.position:F3}, camera {camera.transform.position:F3}, " +
                $"angle {Quaternion.Angle(facing, camera.transform.rotation):F3}, gaze {Gaze():F1}, mouse {mouse.delta.ReadValue()}.");
            await Press(Key.E);
            await Wait.Until(() => work.speed == 0f && Gaze() < 7f);
            held = hand.position;
            Check(Mode() == "Shop", "Second E reopens the shop and stops the wiping hand.");
            Check(Text("body").text.Contains(english ? "Lottery tickets" : "Лотерейные билеты"), "The kiosk lists the lottery action.");
            for (var index = 0; index < 4; index++) await Press(Key.DownArrow);
            await Press(Key.Enter);
            Check(Mode() == "ShopTickets", "Enter on the lottery row opens ticket presentation.");
            CheckWindow();

            if (!resume)
            {
                var invalidLabels = english
                    ? new[] { "Ticket cannot be played", "Scratch area is only partly revealed", "No prize" }
                    : new[] { "Билет не подходит для игры", "Игровое поле раскрыто не полностью", "Без выигрыша" };
                var initialSlot = File.ReadAllText(slot);
                for (var index = 0; index < invalidLabels.Length; index++)
                {
                    Check(Text("body").text.Contains(invalidLabels[index]), $"Ticket {index + 2} explains why payout is unavailable.");
                    Check(!(bool)Call(state, "ClaimLotteryPrize", state.Home[index], 0L), $"State rejects ticket {index + 2}.");
                    await Press(Key.Enter);
                    Check(state.Balance == 0 && File.ReadAllText(slot) == initialSlot, $"Enter on ticket {index + 2} does not pay or write.");
                    await Press(Key.DownArrow);
                }

                var winner = state.Home[3];
                CheckOffer(5, 15);
                using (new FileStream(Path.Combine(folder, "slot.pending"), FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                    await Press(Key.Enter);
                Check(state.Balance == 0 && !Paid(5) && state.Error != null && File.ReadAllText(slot) == initialSlot &&
                    Text("body").text.Contains("15 ₽") && Text("feedback").text == state.Error,
                    "Blocked write leaves the wallet, ticket and persisted slot unchanged and reports failure.");

                await Press(Key.Enter);
                Check(state.Balance == 15 && Paid(5) && !Paid(10) && Text("body").text.Contains(paidLabel) &&
                    Text("feedback").text == "+15 ₽", "Retry pays 15 rubles and marks only the day-5 ticket paid.");
                Check(!(bool)Call(state, "ClaimLotteryPrize", winner, 0L), "The state rejects a stale copy of the already paid ticket.");
                await CheckRepeated(15);

                await Press(Key.DownArrow);
                CheckOffer(10, 100);
                await Press(Key.Enter);
                Check(state.Balance == 115 && Paid(5) && Paid(10) && state.Home.Count == 5 && Text("body").text.Contains(paidLabel),
                    "Pays 100 rubles for the day-10 ticket and keeps both physical tickets.");
                await CheckRepeated(115);
                await Press(Key.Escape);
                for (var index = 0; index < 4; index++) await Press(Key.UpArrow);
                await Press(Key.Enter);
                Check(Mode() == "Shop" && state.Balance == 5 && Read(slot)["supplies"].Single().Value<string>("id") == "supply-crackers",
                    "Bought 110-ruble crackers with the proceeds using the ordinary kiosk menu.");
            }
            else
            {
                Check(state.Balance == 5 && Paid(5) && Paid(10) && Read(slot)["supplies"].Single().Value<string>("id") == "supply-crackers",
                    "Cold load restores the two paid tickets, the remaining balance and the purchased supply.");
                for (var index = 0; index < 3; index++) await Press(Key.DownArrow);
                Check(Text("body").text.Contains("000005") && Text("body").text.Contains(paidLabel), "Ticket 000005 shows its paid mark after loading.");
                await CheckRepeated(5);
                await Press(Key.DownArrow);
                Check(Text("body").text.Contains("000010") && Text("body").text.Contains(paidLabel), "Ticket 000010 shows its paid mark after loading.");
                await CheckRepeated(5);
            }

            var snapshot = Read(slot);
            Check(prior.Properties().Where(p => p.Name.StartsWith("debt", StringComparison.Ordinal)).All(p => JToken.DeepEquals(p.Value, snapshot[p.Name])) &&
                snapshot.Value<long>("debtRevenue") == 100 && snapshot.Value<long>("debtPayment") == 600,
                "Lottery and supply purchase leave debt revenue, payment, due day and arrears unchanged.");
            Check(work.speed == 0f && Gaze() < 7f && Vector3.Distance(held, hand.position) < .002f,
                "Ticket navigation, refusals and transactions keep the vendor engaged.");

            void CheckWindow()
            {
                Canvas.ForceUpdateCanvases();
                var panel = (RectTransform)Field(view, "panel");
                var corners = new Vector3[4];
                panel.GetWorldCorners(corners);
                var canvas = panel.GetComponentInParent<Canvas>().rootCanvas;
                var edge = canvas.renderMode == RenderMode.ScreenSpaceOverlay
                    ? corners[2].x / Screen.width : camera.WorldToViewportPoint(corners[2]).x;
                var points = new[] { head, hand, rest, GameObject.Find("Water bottle").transform }
                    .Select(b => camera.WorldToViewportPoint(b.position)).ToArray();
                Check(edge > 0 && edge < .5f && points.All(p => p.x > edge && p.x < 1 && p.y > 0 && p.y < 1 && p.z > 0),
                    $"{Mode()} panel ends at {edge:F2}, head, hands and product visible: {string.Join(", ", points)}.");
                Check(new[] { "heading", "subtitle", "body", "actions", "feedback" }.Select(Text)
                    .All(t => t.preferredHeight <= t.rectTransform.rect.height + 1f),
                    $"{Mode()} text fits the side panel.");
            }
            return new { phase = resume ? "resume" : "route", english, folder, frames = Time.frameCount - started, passed = checks.Count, checks };

            string Mode() => Field(home, "mode").ToString();
            UnityEngine.UI.Text Text(string name) => (UnityEngine.UI.Text)Field(view, name);
            bool Paid(int day) => Read(slot)["home"].Single(item => item.Value<int>("expedition") == day)["ticket"].Value<bool?>("paid") == true;
            void CheckOffer(int day, int amount)
            {
                Check(Text("body").text.Contains(day.ToString("D6")) && Text("body").text.Contains($"{amount} ₽") &&
                    Text("actions").text.Contains(english ? "Claim" : "Предъявить"), $"The kiosk offers {amount} rubles for ticket {day:D6}.");
                var body = Text("body");
                var actions = Text("actions");
                Check(body.preferredHeight <= body.rectTransform.rect.height + 1f &&
                    actions.preferredWidth <= actions.rectTransform.rect.width + 1f &&
                    actions.preferredHeight <= actions.rectTransform.rect.height + 1f, "Ticket text and controls fit their allocated bounds.");
            }
            async Task CheckRepeated(long balance)
            {
                var written = File.ReadAllText(slot);
                await Press(Key.Enter);
                Check(state.Balance == balance && File.ReadAllText(slot) == written, "Repeating presentation does not pay or add a revision.");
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

        void Check(bool success, string message)
        {
            Require(success, string.Join("\n", checks.Append("FAILED: " + message)));
            checks.Add(message);
        }

        async Task Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            await Frames(3);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames(3);
        }
    }

    public static async Task<object> Run(string condition, bool resume, string result = null)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        Require(Application.isPlaying && folder != null &&
            folder.StartsWith(Path.GetFullPath(result == null ? "Logs/ItemRoutes/SO030-" : "Logs/ItemRoutes/SO040-"),
                StringComparison.OrdinalIgnoreCase), "Expected an isolated lottery slot.");
        var slot = Path.Combine(folder, "slot.json");
        var expectedFile = Path.Combine(folder, "ticket.json");
        var checks = new List<string>();
        var started = Time.frameCount;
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
        int code;
        try
        {
            var home = await Ready<SettlementSession>("Home");
            await Press(Key.Enter);
            var state = State(home);
            if (!resume)
            {
                Call(Field(home, "scenes"), "Depart", false);
                var yard = await Ready<SearchSession>("ContainerSearch");
                state = State(yard);
                var ticketView = ((SearchItem[])Field(yard, "items")).Single(item => item.Id == Id);
                var ticket = Item("world")?["ticket"];
                Check(state.Expedition == 6 && Read(slot).Value<int>("pileEvent") == 0 && ticket != null &&
                    state.HeldItemId == null && ticketView.gameObject.activeSelf, "Generated a loose ticket in the actual yard.");
                code = ticket.Value<int>("outcomeCode");
                Check(code > 0 && StateName(ticket) == condition, "The slot already contains the expected condition and hidden draw.");
                CheckFace(ticketView.gameObject);

                await Aim(yard, ticketView.GetComponent<BoxCollider>(), false);
                var before = File.ReadAllText(slot);
                string failedPress;
                using (BlockWrite()) failedPress = await TapPickup(yard);
                Check(File.ReadAllText(slot) == before && state.HeldItemId == null &&
                    ticketView.gameObject.activeInHierarchy && state.Error != null,
                    "A rejected pickup save leaves the ticket in the world. " + failedPress);
                await Aim(yard, ticketView.GetComponent<BoxCollider>(), false);
                var acceptedPress = await TapPickup(yard);
                Check(state.HeldItemId == Id && JToken.DeepEquals(ticket, Item("world")["ticket"]),
                    "E takes the same ticket without rerolling. " + acceptedPress);
                await Press(Key.Q);
                Check((bool)Field(yard, "inspecting") && JToken.DeepEquals(ticket, Item("world")["ticket"]),
                    "Q inspects the ticket without changing it.");
                CheckFace(ticketView.gameObject);
                var yardCamera = (Camera)Property(Field(yard, "player"), "ViewCamera");
                if (result != null)
                {
                    Check(Cursor.lockState == CursorLockMode.None, "The yard ticket gives the player a free cursor.");
                    var sealedSlot = File.ReadAllText(slot);
                    await Pointer(ticketView.gameObject, yardCamera, 0, 2f, .55f, true);
                    await Pointer(ticketView.gameObject, yardCamera, 0, 2f, .55f, false);
                    Check(File.ReadAllText(slot) == sealedSlot, "A stationary click does not scratch.");
                    using (BlockWrite())
                        await Stroke(ticketView.gameObject, yardCamera, 0, .8f, 4.2f, .55f);
                    Check(File.ReadAllText(slot) == sealedSlot && PrintVertices(ticketView.gameObject) == 0 &&
                        state.Error != null, "A failed scratch write leaves the print and saved mask intact.");
                    await Stroke(ticketView.gameObject, yardCamera, 0, .8f, 4.2f, .55f);
                    ticket = Item("world")["ticket"];
                    var partial = Mask(ticket, "first");
                    Check(partial > 0 && partial < 16777215 && Mask(ticket, "second") == 0 && Mask(ticket, "third") == 0 &&
                        PrintVertices(ticketView.gameObject) == CountBits(partial) * 4 &&
                        Prompt(yard).Length == 0, "A local stroke reveals only part of the first field and keeps the result hidden.");
                    var partialSave = File.ReadAllText(slot);
                    await Press(Key.Q);
                    await Wait.Until(() => !(bool)Field(yard, "inspecting"));
                    Check(Cursor.lockState == CursorLockMode.Locked, "Closing ticket inspection restores yard mouse look.");
                    await Press(Key.Q);
                    Check(File.ReadAllText(slot) == partialSave && PrintVertices(ticketView.gameObject) == CountBits(partial) * 4,
                        "Reopening the ticket preserves the exact scratch marks.");
                    if (result == "Jackpot")
                    {
                        await ClearFields(ticketView.gameObject, yardCamera, 0, 3);
                        CheckResult(yard, ticketView.gameObject, Item("world")["ticket"], code);
                        ticket = Item("world")["ticket"];
                    }
                }
                else if (condition is "Used" or "TornNumber")
                {
                    var blocked = File.ReadAllText(slot);
                    await ClearFields(ticketView.gameObject, yardCamera, 0, 3);
                    Check(blocked == File.ReadAllText(slot) && PrintVertices(ticketView.gameObject) == 0 &&
                        Prompt(yard) == "Билет не подходит для игры", "An ineligible ticket rejects scratch gestures.");
                }
                await Press(Key.Q);
                await Wait.Until(() => !(bool)Field(yard, "inspecting"), because: "return from inspection");

                var placement = new BagPlacement(0, 0, 3, 2, false);
                before = File.ReadAllText(slot);
                using (BlockWrite())
                    Check(!(bool)Call(state, "Pack", placement) && state.HeldItemId == Id,
                        "A rejected packing save keeps the ticket in hand.");
                Check(File.ReadAllText(slot) == before && JToken.DeepEquals(ticket, Item("world")["ticket"]),
                    "The slot and hidden draw survive a packing failure.");
                Check((bool)Call(state, "Pack", placement) && Item("world").Value<bool>("packed") &&
                    JToken.DeepEquals(ticket, Item("world")["ticket"]), "Packing occupies the carrier with the same ticket.");
                Call(yard, "ApplySnapshot");
                Check((bool)Call(Field(yard, "scenes"), "SaveAndTravel",
                    (Func<bool>)(() => (bool)Call(state, "ReturnHome", state.Expedition))),
                    "Returning home transfers the packed ticket.");
                home = await Ready<SettlementSession>("Home");
                state = State(home);
                var stock = state.Home.Single(item => item.key == Id);
                var offer = state.Quote(stock);
                Check(JToken.DeepEquals(ticket, Item("home")["ticket"]) && offer.Price == 0,
                    "The home stock keeps the ticket without assigning a sale price.");
                var bench = Field(home, "workbench");
                if (result == null)
                    Call(bench, "Show", stock, false);
                else
                {
                    Set(home, "selection", state.Home.ToList().IndexOf(stock));
                    Call(home, "OpenBench");
                }
                var onBench = (GameObject)Field(bench, "displayed");
                Check(onBench != null && onBench.activeInHierarchy, "The same ticket appears on the home workbench.");
                CheckFace(onBench);
                if (result == null)
                    Call(bench, "Close");
                else
                {
                    await Press(Key.Q);
                    Check(Field(home, "mode").ToString() == "BenchInspect", "Q opens the workbench ticket inspection.");
                    var benchCamera = (Camera)Field(home, "viewCamera");
                    if (result == "Jackpot")
                        CheckResult(home, onBench, Item("home")["ticket"], code);
                    else
                    {
                        Check(PrintVertices(onBench) == CountBits(Mask(ticket, "first")) * 4,
                            "The bench shows the transported partial scratch mask.");
                        await ClearFields(onBench, benchCamera, 0, result == "Win" ? 3 : 2);
                        ticket = Item("home")["ticket"];
                        if (result == "Win")
                            CheckResult(home, onBench, ticket, code);
                        else
                            Check(Mask(ticket, "first") == 16777215 && Mask(ticket, "second") == 16777215 &&
                                Mask(ticket, "third") == 0 && Prompt(home).Length == 0,
                                "Two completely scratched fields still keep the result hidden on the bench.");
                    }
                    await Press(Key.Q);
                    await Press(Key.Escape);
                    stock = state.Home.Single(item => item.key == Id);
                }
                Check((bool)Call(state, "PlaceHomeItem", stock, new Vector3(0f, 0f, -2.4f), 0) &&
                    JToken.DeepEquals(ticket, Item("home")["ticket"]), "Placing the ticket retains its condition and draw.");
                File.WriteAllText(expectedFile, ticket.ToString(Formatting.None));
            }
            else
            {
                var ticket = Item("home")?["ticket"];
                Check(state.RecoveryNotice == null && state.Error == null &&
                    JToken.DeepEquals(JObject.Parse(File.ReadAllText(expectedFile)), ticket),
                    "A fresh Play session restores the same ticket and hidden draw.");
                code = ticket.Value<int>("outcomeCode");
                var display = GameObject.Find(Id + " home 6").GetComponent<HomeAppliance>();
                var model = (GameObject)Property(display, "Model");
                CheckFace(model);
                await Aim(home, model.GetComponent<BoxCollider>(), true);
                await Press(Key.Q);
                Check(ReferenceEquals(Field(home, "inspectedCache"), display), "Q inspects the placed ticket at home.");
                CheckFace(model);
                var camera = (Camera)Property(Field(home, "player"), "ViewCamera");
                Check(Vector3.Dot(model.transform.up, -camera.transform.forward) > .999f,
                    "The printed side faces the player at the start of inspection.");
                if (result == "Loss")
                {
                    Check(PrintVertices(model) == 48 * 4 && Prompt(home).Length == 0,
                        "A cold load restores two revealed fields and no result.");
                    await ClearFields(model, camera, 2, 1);
                    ticket = Item("home")["ticket"];
                    File.WriteAllText(expectedFile, ticket.ToString(Formatting.None));
                }
                if (result != null) CheckResult(home, model, ticket, code);
                await Press(Key.Q);
                await Press(Key.Q);
                Check(ReferenceEquals(Field(home, "inspectedCache"), display) &&
                    JToken.DeepEquals(JObject.Parse(File.ReadAllText(expectedFile)), Item("home")["ticket"]),
                    "Repeated inspection keeps the same visible variant and hidden draw.");
                if (result != null)
                {
                    var finished = File.ReadAllText(slot);
                    await ClearFields(model, camera, 0, 3);
                    Check(finished == File.ReadAllText(slot), "A completed ticket rejects further scratch writes.");
                    CheckResult(home, model, Item("home")["ticket"], code);
                }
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
        return new { phase = resume ? "resume" : "route", condition, code, result, folder, frames = Time.frameCount - started,
            passed = checks.Count, checks };

        JToken Item(string location) => Read(slot)[location].SingleOrDefault(item => item.Value<string>("key") == Id);
        int Mask(JToken ticket, string field) => ticket["scratch"].Value<int>(field);
        string Prompt(Component session) => ((UnityEngine.UI.Text)Field(Field(session, "hud"), "prompt")).text;
        int PrintVertices(GameObject view) =>
            view.transform.Find("Revealed ticket print")?.GetComponent<MeshFilter>().sharedMesh.vertexCount ?? 0;
        int CountBits(int value)
        {
            var count = 0;
            while (value != 0)
            {
                value &= value - 1;
                count++;
            }
            return count;
        }
        void CheckResult(Component session, GameObject view, JToken ticket, int expectedCode)
        {
            var draw = JsonUtility.FromJson(ticket.ToString(Formatting.None), Runtime("LotteryTicket"));
            var symbols = Enumerable.Range(0, 3).Select(index => (int)Call(draw, "SymbolAt", index)).ToArray();
            var expectedPrompt = result switch { "Win" => "Выигрыш", "Jackpot" => "Крупный выигрыш", _ => "Без выигрыша" };
            var matches = symbols.Distinct().Count() == 1;
            var jackpot = symbols.SequenceEqual(new[] { 0, 1, 2 });
            Check(Property(draw, "Result").ToString() == result && Prompt(session) == expectedPrompt &&
                PrintVertices(view) == 72 * 4 && ticket.Value<int>("outcomeCode") == expectedCode &&
                (result == "Win" ? matches : result == "Jackpot" ? jackpot : !matches && !jackpot),
                $"The finished ticket shows {result}, glyphs {string.Join(",", symbols)}, and retains its generated draw.");
        }
        async Task Pointer(GameObject view, Camera camera, int field, float column, float row, bool down)
        {
            var fieldPoint = (Vector2)Call(Runtime("LotteryScratch"), "Point", field, column, row);
            var screen = (Vector2)camera.WorldToScreenPoint(view.transform.TransformPoint(
                new Vector3(fieldPoint.x, .001f, fieldPoint.y)));
            InputSystem.QueueStateEvent(mouse, new MouseState { position = screen, buttons = (ushort)(down ? 1 : 0) });
            await Frames(2);
        }
        async Task Stroke(GameObject view, Camera camera, int field, float from, float to, float row)
        {
            await Pointer(view, camera, field, from, row, true);
            await Pointer(view, camera, field, to, row, true);
            await Pointer(view, camera, field, to, row, false);
        }
        async Task ClearFields(GameObject view, Camera camera, int first, int count)
        {
            for (var field = first; field < first + count; field++)
            {
                await Stroke(view, camera, field, .8f, 5.2f, 1f);
                await Stroke(view, camera, field, 5.2f, .8f, 3f);
            }
        }
        FileStream BlockWrite() => new(Path.Combine(folder, "slot.pending"), FileMode.Create, FileAccess.ReadWrite, FileShare.None);
        void Check(bool success, string message)
        {
            Require(success, string.Join("\n", checks.Append("FAILED: " + message)));
            checks.Add(message);
        }
        void CheckFace(GameObject view)
        {
            var face = view.transform.Find("Ticket artwork").Cast<Transform>().Single(node => node.gameObject.activeSelf);
            Check(face.name == condition && face.GetComponentInChildren<TextMesh>().text ==
                (condition == "TornNumber" ? "000" : "000006"), "Printed variant and legible number match the saved condition.");
        }
        async Task Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            await Frames(3);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames(3);
        }
        async Task<string> TapPickup(SearchSession yard)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
            await Frames(2);
            var heldInput = keyboard.eKey.isPressed;
            var action = Field(yard, "pendingHandAction");
            var target = ((RaycastHit)Call(yard, "AimHit")).collider;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames(2);
            var camera = (Camera)Property(Field(yard, "player"), "ViewCamera");
            return $"Input E={heldInput}, action={action}, ray={target?.name}, eye={camera.transform.position:F3}, " +
                $"mode={Field(yard, "mode")}, cursor={Cursor.lockState}, saveError={State(yard).Error}.";
        }
        async Task Aim(Component session, Collider collider, bool atHome)
        {
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
                await Frames(3);
                InputSystem.QueueStateEvent(mouse, new MouseState());
                await Frames(3);
            }
            var player = (SearchPlayer)Field(session, "player");
            var view = (Camera)Property(player, "ViewCamera");
            var offset = view.transform.position - player.transform.position;
            var target = collider.bounds.center;
            var marker = new GameObject("SO-030 test pose");
            var positions = new List<Vector3>();
            if (atHome)
                positions.Add(new Vector3(0f, 0f, -1f));
            else
            {
                foreach (var radius in new[] { 1.05f, 1.4f, .8f })
                    for (var angle = 0; angle < 360; angle += 30)
                    {
                        var origin = target + Quaternion.Euler(0, angle, 0) * Vector3.forward * radius + Vector3.up * 1.5f;
                        var support = Physics.RaycastAll(origin, Vector3.down, 3f, Physics.DefaultRaycastLayers,
                                QueryTriggerInteraction.Ignore)
                            .Where(hit => hit.collider.gameObject.scene == session.gameObject.scene &&
                                hit.rigidbody == null && hit.normal.y > .85f)
                            .OrderBy(hit => hit.distance).FirstOrDefault();
                        if (support.collider != null)
                            positions.Add(support.point + Vector3.up * .01f);
                    }
            }
            var colliderName = "";
            try
            {
                foreach (var position in positions)
                {
                    marker.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position - offset));
                    player.Place(marker.transform);
                    await Frames(4);
                    target = collider.bounds.center;
                    var settled = player.transform.position;
                    marker.transform.SetPositionAndRotation(settled, Quaternion.LookRotation(target - view.transform.position));
                    player.Place(marker.transform);
                    await Frames(3);
                    var ray = new Ray(view.transform.position, view.transform.forward);
                    if (Physics.Raycast(ray, out var first, 2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    {
                        if (first.collider == collider)
                        {
                            Check(true, $"Aimed at the ticket from {ray.origin:F3}.");
                            return;
                        }
                        colliderName = first.collider.name;
                    }
                }
                Check(false, $"Ticket aim missed. Eye {view.transform.position:F3}, collider {target:F3}, first hit {colliderName}.");
            }
            finally
            {
                Object.Destroy(marker);
            }
        }
    }

    private static JObject Fixture(string runId)
    {
        var fixture = Read("AgentScripts/Fixtures/gp070-departure.json");
        fixture["runId"] = runId;
        fixture["food"] = 100;
        fixture["water"] = 100;
        fixture["supplies"] = new JArray();
        return fixture;
    }

    private static string StateName(JToken ticket) => Enum.GetName(Runtime("TicketCondition"), ticket.Value<int>("condition"));
    private static GameState State(Component value) => (GameState)Field(value, "state");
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
