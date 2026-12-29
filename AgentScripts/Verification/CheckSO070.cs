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
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public static class CheckSO070
{
    private const string Output = "Logs/SO070";
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.SO070.Environment";
    private const string Quest = "trader-turntable";
    private const string Step = "show-turntable";
    private const string Contact = "pawnshop-owner";
    private const string Lead = "trader-home-tag";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static object PrepareRoute() => Prepare(false);

    internal static object Prepare(bool counter, string locale = "ru")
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
        snapshot["location"] = (int)RunLocation.Trader;
        snapshot["cash"] = 1000;
        snapshot["home"] = new JArray(
            Stock("turntable-rp07", 4, "technoshik"),
            counter ? Stock("strip-a", 4, "") : Stock("home-tag", 4),
            Stock("batch-recorder", 5, "nasvyasi"));
        var payload = snapshot.ToString(Formatting.None);
        using var hash = SHA256.Create();
        File.WriteAllText(Path.Combine(folder, "slot.json"), new JObject
        {
            ["payload"] = payload,
            ["checksum"] = Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(payload)))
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
            !folder.StartsWith(Path.GetFullPath(Output) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Expected the isolated SO-070 slot.");

        var frame = Time.frameCount;
        SettlementSession trader = null;
        await Wait.Until(() =>
        {
            trader = GameObject.FindAnyObjectByType<SettlementSession>();
            return Time.frameCount > frame && trader != null && trader.gameObject.scene.name == "Trader" &&
                Field(trader, "scenes") is { } coordinator && (bool)Property(coordinator, "HasControl");
        }, because: "the Trader scene has control");
        var state = (GameState)Field(trader, "state");
        var dialogue = (TraderDialogueView)Property(Field(trader, "hud"), "TraderDialogue");
        Call(trader, "OpenDialogue");
        var body = (Text)Field(dialogue, "replyBody");
        var confirm = (Button)Field(dialogue, "confirmButton");
        var slot = Path.Combine(folder, "slot.json");
        var checks = new List<string>();
        var turntable = Item("turntable-rp07");
        var recorder = Item("batch-recorder");
        Check(Time.frameCount > frame && state.Location == RunLocation.Trader && state.Home.Count == 3,
            "The isolated Trader scene advances frames and restores all three items.");

        if (phase == "route")
        {
            Check(!HasReferral() && !state.Quests.HasContact("repairer") && state.Quests.IsAvailable(Quest),
                "A first sale makes the request available while both contacts are closed.");

            var tag = Item("home-tag");
            var executor = Field(trader, "dialogue");
            Check(Call(executor, "FindVisibleTopic", Lead) == null && !CanVisitWorkshops() &&
                Call(state, "SaleBlock", tag) != null && Call(state, "SaleBlock", recorder) != null,
                "The lead and evidence sale follow the original story gates.");
            Check((bool)Call(state, "ReadStockEvidence", tag, false) &&
                Call(executor, "FindVisibleTopic", Lead) == null && (bool)Call(state, "ReadStockEvidence", tag, true),
                "Both sides of the house tag are still required.");
            Call(trader, "ShowStoryReply", Call(executor, "FindVisibleTopic", Lead), false);
            confirm.onClick.Invoke();
            Check(CanVisitWorkshops() && !HasReferral(), "The workshop lead opens independently of the referral.");

            OpenTurntable();
            Check(confirm.gameObject.activeInHierarchy && body.text.Contains("РП-07"), "The trader still offers RP-07.");
            confirm.onClick.Invoke();
            Check(state.Quests.TryGetProgress(Quest, out var step) && step == Step && !HasReferral() &&
                !state.Trade.Present(Quest, Step, tag) && state.Trade.RepairPrice(turntable) == 0,
                "Acceptance and a wrong item do not unlock either contact.");

            var before = File.ReadAllText(slot);
            var balance = state.Balance;
            using (new FileStream(Path.Combine(folder, "slot.pending"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
                confirm.onClick.Invoke();
            Check(!HasReferral() && !state.Quests.HasContact("repairer") && state.Home.Contains(turntable) &&
                state.Balance == balance && File.ReadAllText(slot) == before && confirm.gameObject.activeInHierarchy &&
                body.text.Contains("Не удалось сохранить"), "A failed write leaves both contacts closed and preserves the slot.");
            confirm.onClick.Invoke();
            Check(HasReferral() && state.Quests.HasContact("repairer") && state.Home.Contains(turntable) &&
                state.Balance == balance && Revision(File.ReadAllText(slot)) == Revision(before) + 1,
                "Successful presentation unlocks both contacts in a single save and keeps the item and cash.");
            var catalog = Field(trader, "catalog");
            bool Quoted(HomeItem item)
            {
                var entry = catalog.GetType().GetProperty("Item", Members).GetValue(catalog, new object[] { item.key });
                int fee = (int)Field(entry, "specialistFee");
                return fee > 0 && state.Trade.RepairPrice(item) == fee;
            }
            Check(Quoted(turntable) && Quoted(recorder),
                "The existing specialist still quotes RP-07 and the story recorder.");
            Check(body.text.Contains("контакт владельца ломбарда") && body.text.Contains("под заказ") &&
                confirm.gameObject.activeInHierarchy, "The reply explains the referral and offers the appraisal lesson.");
            confirm.onClick.Invoke();
            Check((bool)Call(state, "HasLearnedSkill", "tier-recognition"), "The trader still teaches item appraisal.");

            Check((bool)Call(state, "ReadStockEvidence", recorder, false) && Call(state, "SaleBlock", recorder) != null &&
                state.Trade.Repair(recorder) && (bool)Call(state, "TryStudyStockRecording", Item("batch-recorder"), null) &&
                Call(state, "SaleBlock", Item("batch-recorder")) == null,
                "The cassette remains protected until repair and recovery of the recording.");
        }
        else
        {
            var snapshot = Payload(File.ReadAllText(slot));
            Check(HasReferral() && state.Quests.HasContact("repairer") && state.Home.Contains(turntable) &&
                snapshot["contacts"].Values<string>().SequenceEqual(new[] { "repairer" }),
                "Cold continuation derives the referral from quest completion in the existing save shape.");
            Check(CanVisitWorkshops() && state.Trade.RepairPrice(recorder) == 0 && Call(state, "SaleBlock", recorder) == null &&
                (bool)Call(state, "HasLearnedSkill", "tier-recognition"),
                "The lead, repaired recorder, recording and appraisal lesson survive the reload.");
        }

        var completed = File.ReadAllText(slot);
        OpenTurntable();
        Check(body.text.Contains("контакт владельца ломбарда") && !confirm.gameObject.activeInHierarchy &&
            !state.Trade.Present(Quest, Step, turntable) && File.ReadAllText(slot) == completed,
            "Reopening the completed request shows the referral without repeating the grant or writing.");
        await Wait.Until(() => body.rectTransform.rect.width > 0);
        Canvas.ForceUpdateCanvases();
        Check(body.rectTransform.rect.height >= body.preferredHeight - 1f && body.rectTransform.rect.width > 0,
            "The reply body fits the existing scroll content in Russian.");
        return new { phase, passed = checks.Count, checks, frames = Time.frameCount - frame, folder };

        bool HasReferral() => state.Quests.HasContact(Contact);
        bool CanVisitWorkshops() => (bool)Property(state, "CanVisitSecondYard");
        HomeItem Item(string key) => state.Home.Single(item => item.key == key);
        void OpenTurntable()
        {
            Call(trader, "OpenDialogue");
            Call(trader, "ShowTurntableReply", (object)null);
        }
        void Check(bool condition, string description)
        {
            if (!condition) throw new InvalidOperationException(description);
            checks.Add(description);
        }
    }

    // Reuse the isolated three-item trader slot and the runner's input restore point.
    public static async Task<object> CheckCounter(string phase)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        if (!Application.isPlaying || folder == null ||
            !folder.StartsWith(Path.GetFullPath(Output) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Expected an isolated trader slot.");
        int frame = Time.frameCount;
        var checks = new List<string>();
        var settings = InputSystem.settings;
        var background = settings.backgroundBehavior;
        var editor = settings.editorInputBehaviorInPlayMode;
        var hardware = InputSystem.devices.Where(d => d.enabled && d is Keyboard or Mouse).ToArray();
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        foreach (var device in hardware) InputSystem.DisableDevice(device);
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        try
        {
            SettlementSession trader = null;
            await Wait.Until(() =>
            {
                trader = GameObject.FindAnyObjectByType<SettlementSession>();
                return trader && trader.gameObject.scene.name == "Trader" &&
                    Field(trader, "scenes") is { } coordinator && (bool)Property(coordinator, "HasControl");
            });
            var camera = (Camera)Field(trader, "viewCamera");
            var counter = (CounterDisplay)Field(trader, "counter");
            var surface = (Collider)Field(counter, "surface");
            var state = (GameState)Field(trader, "state");
            string Mode() => Field(trader, "mode").ToString();
            await Press(Key.Enter);
            var player = (SearchPlayer)Field(trader, "player");
            var hud = (SearchHud)Field(trader, "hud");
            var dialogue = (TraderDialogueView)Property(hud, "TraderDialogue");
            var prompt = (Text)Field(hud, "prompt");
            var english = Environment.GetEnvironmentVariable(Locale) == "en";
            bool Walking() => Mode() == "TraderWalk" && !((ExpeditionView)Field(trader, "view")).gameObject.activeSelf
                && !dialogue.gameObject.activeSelf && ((Text)Field(hud, "controls")).text == "" &&
                !((GameObject)Field(hud, "storyGoalBacking")).activeSelf &&
                !((Text)Field(hud, "needs")).transform.parent.gameObject.activeSelf;
            Check(Walking() && !prompt.enabled, "Continue starts on foot with no window, status panels or prompt.");
            await Press(Key.E);
            Check(Walking(), "E away from a target does nothing.");
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
                await Frames();
                InputSystem.QueueStateEvent(mouse, new MouseState());
                await Frames();
            }
            await Move(Key.W, () => player.transform.position.z >= -.25f);
            await Move(Key.A, () => player.transform.position.x <= -1.38f);
            var position = player.transform.position;
            mouse.MakeCurrent();
            InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(0, -60));
            await Frames();
            var dealer = trader.gameObject.scene.GetRootGameObjects().Single(go => go.name == "Dealer");
            var skin = dealer.GetComponentInChildren<SkinnedMeshRenderer>();
            Transform Bone(string name) => skin.bones.Single(b => b.name == name);
            var head = Bone("Head");
            var left = Bone("hand_l");
            var right = Bone("hand_r");
            bool Visible(Transform bone)
            {
                var point = camera.WorldToViewportPoint(bone.position);
                return point.x > 0 && point.x < 1 && point.y > 0 && point.y < 1 && point.z > 0;
            }
            var body = dealer.GetComponent<CapsuleCollider>();
            Check(Visible(head) && Visible(left) && Visible(right) && Hits(body) && prompt.text.Contains(english ? "Talk" : "Поговорить"),
                "Walking up to the dealer targets him above the counter. " + Trace(body));
            var animator = dealer.GetComponent<Animator>();
            var finger = Bone("index_03_r");
            float Gaze() => Vector3.Angle(head.forward, camera.transform.position - head.position);
            bool Reading() => animator.speed == 1 && Gaze() > 20;
            bool Listening() => animator.speed == 0 && Gaze() < 7 && Visible(head);
            Check(Reading(), "Entering the shop starts at the book.");

            if (phase == "resume")
            {
                Check(state.Home.Count == 2 && state.Home.All(i => i.key != "strip-a") && state.Balance > 1000,
                    "The sale persists after leaving during an offer.");
                await Press(Key.E);
                Call(trader, "ShowTurntableReply", (object)null);
                ((Button)Field(dialogue, "confirmButton")).onClick.Invoke();
                await Settle();
                Check(Listening() && Displayed("turntable-rp07") && state.Quests.TryGetProgress(Quest, out var step)
                    && step == Step, "The dealer looks up while RP-07 is presented.");
                var balance = state.Balance;
                await Press(Key.Escape);
                await Settle();
                Check(Walking() && Reading() && !Displayed("turntable-rp07") && !state.Quests.HasContact(Contact),
                    "Backing out of the presentation returns to the ledger without granting the contact.");
                await Press(Key.E);
                Call(trader, "ShowTurntableReply", (object)null);
                await Settle();
                CheckPanel();
                Check(Listening() && Displayed("turntable-rp07") && state.Home.Count == 2 && state.Balance == balance,
                    "Reopening the request restores the display without payment.");
                return new { phase, passed = checks.Count, checks, frames = Time.frameCount - frame, folder };
            }

            var start = animator.GetCurrentAnimatorStateInfo(0);
            var rotation = head.rotation;
            float angle = 0;
            float travel = 0;
            var anchor = left.position;
            var tip = finger.position;
            await Wait.Until(() =>
            {
                angle = Mathf.Max(angle, Quaternion.Angle(rotation, head.rotation));
                travel = Mathf.Max(travel, Vector3.Distance(tip, finger.position));
                if (!Visible(head) || Vector3.Distance(left.position, anchor) > .003f)
                    throw new InvalidOperationException("Head out of frame or supporting hand moved.");
                return animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= start.normalizedTime + 1;
            }, timeoutMs: 20000, pollMs: 0, because: "the dealer finishes a full idle cycle");
            Check(start.loop && angle > 3 && travel > .01f,
                $"Looping pose, head turn {angle:F2} degrees, finger travel {travel:F3} m.");
            await Press(Key.E);
            Check(Mode() == "Dialogue", "E on the dealer opens topics.");
            CheckPanel();
            await Press(Key.Escape);
            await Settle();
            Check(Walking() && Reading() && Vector3.Distance(position, player.transform.position) < .02f && Hits(body),
                "Interrupting a greeting restores the approach position, view and ledger.");
            await Press(Key.E);
            await Settle();
            Check(Mode() == "Dialogue" && Listening(), $"Facing the player, angle {Gaze():F2} degrees.");
            var resting = finger.position;
            var paused = animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
            Call(trader, "BeginSale");
            foreach (var item in state.Home.Take(2))
                Call(trader, "MoveTableItem", state.Trade.Quote(item), true);
            await Frames();
            var models = (List<GameObject>)Field(counter, "tableModels");
            Check(Mode() == "SaleTable" && models.Count == 2 && models.All(m => m.activeInHierarchy),
                "Two items fit on the sale table.");
            await Settle();
            Check(Listening() && Vector3.Distance(resting, finger.position) < .001f &&
                Vector3.Distance(anchor, left.position) < .003f, "Both hands hold the page while talking and trading.");
            await Press(Key.Escape);
            Check(Walking() && models.Count == 0, "Esc clears the table and restores movement.");
            await Settle();
            float advance = animator.GetCurrentAnimatorStateInfo(0).normalizedTime - paused;
            Check(Walking() && Reading() && advance > 0 && advance < .25f,
                $"Resumed the same line, advanced {advance:F3} cycles.");

            mouse.MakeCurrent();
            InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(0, -155));
            await Frames();
            Check(Hits(surface) && prompt.text.Contains(english ? "Offer" : "Предложить"), "Aiming down selects the counter. " + Trace(surface));
            await Press(Key.E);
            Check(Mode() == "Trader", "E on the counter opens the item list.");
            await Press(Key.Escape);
            Check(Walking() && Hits(surface), "Closing the list preserves the mouse pitch.");
            await Press(Key.E);
            await Press(Key.DownArrow);
            await Press(Key.Enter);
            Check(Mode() == "Sale" && Displayed("strip-a"), "Keyboard selects and shows the second item.");
            await Press(Key.Escape);
            await Press(Key.E);
            await Press(Key.Enter);
            await Settle();
            var price = state.Trade.Quote(state.Home[1]).Price;
            Check(Listening() && Mode() == "Sale" && state.Balance == 1000 && state.Home.Count == 3 && price > 0,
                "Reopening a cancelled offer costs nothing.");
            await Press(Key.Enter);
            await Settle();
            Check(Walking() && Reading() && state.Balance == 1000 + price && state.Home.Count == 2 &&
                state.Home.All(i => i.key != "strip-a"), $"Sold one item for {price} and returned to the book.");
            await Press(Key.E);
            await Press(Key.UpArrow);
            var point = camera.WorldToScreenPoint(counter.transform.position);
            var ray = camera.ScreenPointToRay(point);
            Check(camera.pixelRect.Contains(point) && surface.Raycast(ray, out _, camera.farClipPlane),
                $"The visible display point hits the counter. Camera {camera.transform.position}, ray {ray}, table {surface.bounds}.");
            mouse.MakeCurrent();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point, buttons = 1 });
            await Frames();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
            await Frames();
            await Settle();
            Check(Mode() == "Sale" && Listening() && Displayed("turntable-rp07") && state.Balance == 1000 + price &&
                state.Home.Count == 2, "Clicking the counter shows RP-07 without selling it.");
            return new { phase, passed = checks.Count, checks, frames = Time.frameCount - frame, folder };

            void CheckPanel()
            {
                Canvas.ForceUpdateCanvases();
                var panel = (RectTransform)Field(dialogue, "panel");
                var corners = new Vector3[4];
                panel.GetWorldCorners(corners);
                float top = RectTransformUtility.WorldToScreenPoint(null, corners[1]).y;
                Check(panel.rect.height > 0 && top < camera.WorldToScreenPoint(counter.transform.position).y &&
                    top < camera.WorldToScreenPoint(left.position).y && top < camera.WorldToScreenPoint(right.position).y &&
                    GameObject.FindObjectsByType<UnityEngine.EventSystems.EventSystem>().Single().currentInputModule
                        is UnityEngine.InputSystem.UI.InputSystemUIInputModule,
                    $"Dialogue below the hands and display, panel {panel.rect.size}, top {top}.");
            }

            async Task Move(Key key, Func<bool> reached)
            {
                keyboard.MakeCurrent();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                var until = Time.realtimeSinceStartup + 4f;
                await Wait.Until(() => reached() || Time.realtimeSinceStartup > until, pollMs: 0);
                Check(reached(), $"Walk {key}, input {keyboard[key].isPressed}, cursor {Cursor.lockState}. " + Trace(surface));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Frames();
            }

            bool Hits(Collider expected) => Physics.Raycast(camera.transform.position, camera.transform.forward,
                out var hit, 2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider == expected;

            string Trace(Collider expected)
            {
                Physics.Raycast(camera.transform.position, camera.transform.forward, out var hit, 2.5f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                return $"Player {player.transform.position}, camera {camera.transform.position} forward {camera.transform.forward}, " +
                    $"target {expected.bounds}, first {hit.collider?.name}, prompt {prompt.text}, mode {Mode()}.";
            }

            bool Displayed(string key) => Field(counter, "displayed") is GameObject item &&
                item.activeInHierarchy && item.name == key;
        }
        finally
        {
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
            foreach (var device in hardware) InputSystem.EnableDevice(device);
            settings.backgroundBehavior = background;
            settings.editorInputBehaviorInPlayMode = editor;
        }

        void Check(bool ok, string description)
        {
            if (!ok) throw new InvalidOperationException(description);
            checks.Add(description);
        }

        async Task Press(Key key)
        {
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            await Frames();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames();
        }

        Task Settle()
        {
            float end = Time.time + 1.1f;
            return Wait.Until(() => Time.time >= end, pollMs: 0);
        }

        Task Frames()
        {
            int target = Time.frameCount + 3;
            return Wait.Until(() => Time.frameCount >= target, pollMs: 0);
        }
    }

    private static JObject Stock(string key, int expedition, string brand = null) =>
        new JObject { ["key"] = key, ["brandId"] = brand, ["expedition"] = expedition };

    private static JObject Payload(string envelope) => JObject.Parse((string)JObject.Parse(envelope)["payload"]);
    private static long Revision(string envelope) => Payload(envelope).Value<long>("revision");
    private static object Field(object target, string name) => target.GetType().GetField(name, Members).GetValue(target);
    private static object Property(object target, string name) => target.GetType().GetProperty(name, Members).GetValue(target);
    private static object Call(object target, string name, params object[] args) =>
        target.GetType().GetMethod(name, Members).Invoke(target, args);
}

public static class CheckLY060English
{
    public static object PrepareRoute() => CheckSO070.Prepare(true, "en");
    public static Task<object> RunRoute() => CheckLY060.RunRoute();
    public static Task<object> RunResume() => CheckLY060.RunResume();
    public static void Restore() => CheckSO070.Restore();
}

public static class CheckLY060
{
    public static object PrepareRoute() => CheckSO070.Prepare(true);
    public static Task<object> RunRoute() => CheckSO070.CheckCounter("route");
    public static Task<object> RunResume() => CheckSO070.CheckCounter("resume");
    public static void Restore() => CheckSO070.Restore();

    public static async Task FrameWalk()
    {
        if (!Application.isPlaying) throw new InvalidOperationException();
        var session = GameObject.FindAnyObjectByType<SettlementSession>();
        typeof(SettlementSession).GetMethod("ShowStock", BindingFlags.NonPublic | BindingFlags.Instance)
            .Invoke(session, new object[] { null });
        var end = Time.time + 1;
        await Wait.Until(() => Time.time >= end, pollMs: 0);
    }

    public static object Sample()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run the sampler in Edit Mode.");
        var preview = EditorSceneManager.OpenPreviewScene("Assets/TrashHunter/Scenes/Trader.unity");
        var mesh = new Mesh();
        try
        {
            var dealer = preview.GetRootGameObjects().Single(r => r.name == "Dealer");
            var skin = dealer.GetComponentInChildren<SkinnedMeshRenderer>();
            var clip = dealer.GetComponent<Animator>().runtimeAnimatorController.animationClips.Single();
            var top = preview.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Collider>())
                .Single(c => c.name == "Counter Top").bounds;
            var count = Mathf.RoundToInt(clip.length * clip.frameRate);
            if (count < 2) throw new InvalidOperationException("Empty animation.");
            Vector3[] first = null;
            Vector2[] uv = null;
            float maxGap = 0, minGap = float.PositiveInfinity, seam = 0, height = 0;
            float front = float.PositiveInfinity;
            for (var i = 0; i <= count; i++)
            {
                clip.SampleAnimation(dealer, clip.length * i / count);
                skin.BakeMesh(mesh);
                var vertices = mesh.vertices;
                if (i == 0) { first = vertices; uv = mesh.uv; }
                var tips = new[] { float.PositiveInfinity, float.PositiveInfinity };
                for (int j = 0; j < vertices.Length; j++)
                {
                    if (i == count) seam = Mathf.Max(seam, Vector3.Distance(vertices[j], first[j]));
                    Vector3 p = skin.transform.TransformPoint(vertices[j]);
                    height = Mathf.Max(height, p.y);
                    if (p.y >= top.max.y - .0001f) front = Mathf.Min(front, p.z);
                    // Skin occupies the first palette cell. Only fingers reach over the open pages.
                    if (p.z > top.max.z || uv[j].x > 1f / 16 || p.y < .9f) continue;
                    var side = p.x < dealer.transform.position.x ? 0 : 1;
                    tips[side] = Mathf.Min(tips[side], p.y - top.max.y - .024f);
                }
                minGap = Mathf.Min(minGap, tips.Min());
                maxGap = Mathf.Max(maxGap, tips.Max());
            }
            // CounterDisplay.ShowTable reserves 52 cm at the center of the top.
            if (seam > .001f || front < top.center.z + .26f || minGap < -.0005f || maxGap > .003f)
                throw new InvalidOperationException($"Check seam {seam}, front {front}, fingers {minGap}..{maxGap}.");
            return new { count, height, minGap, maxGap, seam, front, table = top.ToString("F4") };
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(mesh);
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }
}
