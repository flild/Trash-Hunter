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
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

public static class CheckSO090
{
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.SO090.Environment";
    private const string Turntable = "turntable-rp07";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static object Sample()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run the sampler in Edit Mode.");
        var preview = EditorSceneManager.OpenPreviewScene("Assets/TrashHunter/Scenes/Pawnshop.unity");
        var mesh = new Mesh();
        try
        {
            var broker = preview.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<BrokerReaction>()).Single();
            var skin = broker.GetComponentInChildren<SkinnedMeshRenderer>();
            var clips = broker.GetComponent<Animator>().runtimeAnimatorController.animationClips;
            var head = skin.bones.Single(b => b.name == "Head");
            var uv = skin.sharedMesh.uv;
            var weights = skin.sharedMesh.boneWeights;
            var bones = skin.bones;
            // Each tool is skinned to the same hand as its grip. Gold on the right outlines the lens.
            int[] Points(string bone, int cell) => Enumerable.Range(0, uv.Length).Where(i =>
                bones[weights[i].boneIndex0].name == bone && Mathf.FloorToInt(uv[i].x * 16) == cell).ToArray();
            var lens = Points("hand_r", 13);
            var watch = Points("hand_l", 11);
            var desk = Points("root", 12);
            var results = new List<object>();
            var vertices = new List<Vector3>();
            foreach (var name in new[] { "Pocket watch", "Visitor", "Appraise" })
            {
                var clip = clips.Single(c => c.name == name);
                var count = Mathf.RoundToInt(clip.length * clip.frameRate);
                Vector3[] first = null;
                Vector3 start = default, last = default;
                float seam = 0, travel = 0, step = 0, clearance = float.PositiveInfinity;
                float minOffset = float.PositiveInfinity, maxOffset = 0;
                for (int i = 0; i <= count; i++)
                {
                    clip.SampleAnimation(broker.gameObject, clip.length * i / count);
                    skin.BakeMesh(mesh);
                    mesh.GetVertices(vertices);
                    if (i == 0) first = vertices.ToArray();
                    if (i == count)
                        for (int j = 0; j < vertices.Count; j++)
                            seam = Mathf.Max(seam, Vector3.Distance(first[j], vertices[j]));

                    var frame = skin.transform.localToWorldMatrix;
                    Vector3 World(int index) => frame.MultiplyPoint3x4(vertices[index]);
                    var rim = new Bounds(World(lens.First()), Vector3.zero);
                    foreach (var index in lens) rim.Encapsulate(World(index));
                    var offset = Vector3.Distance(rim.center, head.position);
                    minOffset = Mathf.Min(minOffset, offset);
                    maxOffset = Mathf.Max(maxOffset, offset);
                    clearance = Mathf.Min(clearance, watch.Min(j => World(j).y) - desk.Max(j => World(j).y));
                    if (i == 0) start = rim.center;
                    else step = Mathf.Max(step, Vector3.Distance(last, rim.center));
                    travel = Mathf.Max(travel, Vector3.Distance(start, rim.center));
                    last = rim.center;
                }
                if (!clip.isLooping || count < 2 || seam > .001f || clearance < .005f ||
                    travel < .02f || step > .035f || name == "Pocket watch" && travel < .12f ||
                    name == "Visitor" && minOffset < .35f || name == "Appraise" && maxOffset > .30f)
                    throw new InvalidOperationException($"{name}: seam {seam}, clearance {clearance}, " +
                        $"travel {travel}, step {step}, lens to head {minOffset}..{maxOffset}.");
                results.Add(new { name, samples = count + 1, seam, travel, step, clearance, minOffset, maxOffset });
            }
            return results;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(mesh);
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    public static object PrepareRoute() => Prepare("ru");

    internal static object Prepare(string locale)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || Environment.GetCommandLineArgs()
            .Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"))
            throw new InvalidOperationException("An isolated Edit Mode slot is required.");

        SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
        {
            Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
            AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
        }));
        var folder = Path.GetFullPath(Path.Combine("Logs/SO090", Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(folder);
        var snapshot = Payload(File.ReadAllText("AgentScripts/Fixtures/gp070-departure.json"));
        snapshot["runId"] = Guid.NewGuid().ToString("N");
        snapshot["revision"] = 1;
        snapshot["utcTicks"] = DateTime.UtcNow.Ticks;
        snapshot["location"] = (int)RunLocation.Trader;
        snapshot["cash"] = 1000;
        var turntable = Stock(Turntable, "technoshik");
        turntable["teaBonus"] = true;
        var dirtyLamp = Stock("lamp-intact", "filipych");
        dirtyLamp["expedition"] = 5;
        dirtyLamp["dirt"] = 1;
        snapshot["home"] = new JArray(turntable, Stock("radio-a", "radioolly"), dirtyLamp,
            Stock("lamp-intact", "filipych"), Stock("strip-a"), Stock("batch-recorder", "nasvyasi"));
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

    public static Task<object> RunRoute() => Run(false);
    public static Task<object> RunResume() => Run(true);

    private static async Task<object> Run(bool resume)
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Play Mode is required.");
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        var slot = Path.Combine(folder, "slot.json");
        var english = Environment.GetEnvironmentVariable(Locale) == "en";
        var checks = new List<string>();
        var frame = Time.frameCount;
        var settings = InputSystem.settings;
        var background = settings.backgroundBehavior;
        var editorInput = settings.editorInputBehaviorInPlayMode;
        var hardware = InputSystem.devices.Where(device => device.enabled && (device is Keyboard or Mouse)).ToArray();
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        foreach (var device in hardware) InputSystem.DisableDevice(device);
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        keyboard.MakeCurrent();
        mouse.MakeCurrent();
        try
        {
            var room = await Ready(resume ? "Pawnshop" : "Trader");
            var state = (GameState)Field(room, "state");
            await Frames();
            Check(Time.frameCount > frame && Mode(room) == "Continue", "The isolated slot opens and frames advance.");
            await Press(Key.Enter);

            if (resume)
            {
                var saved = Payload(File.ReadAllText(slot));
                Check(state.Location == RunLocation.Pawnshop && state.Balance == 1290 &&
                    state.Home.Count == 5 && state.Home.All(item => item.key != Turntable) &&
                    state.Quests.HasContact("pawnshop-owner") && saved.Value<long>("debtRevenue") == 310,
                    "Cold continuation restores the credited balance, debt revenue, remaining items and visit.");
                var resumedTable = await ApproachCounter(room);
                Check(Rows(resumedTable).Count == 5 && !Button(resumedTable, "confirm").interactable,
                    "Reopening the counter keeps the sold item out of inventory and the new table empty.");
                var radio = Item("radio-a");
                async Task Choose(Button button)
                {
                    EventSystem.current.SetSelectedGameObject(button.gameObject);
                    await Press(Key.Enter);
                }
                var order = Button(resumedTable, "orderButton");
                await Choose(order);
                await Choose(Rows(resumedTable)[0]);
                await Choose(order);
                Check(!Button(resumedTable, "confirm").interactable &&
                    ((Text)Field(resumedTable, "total")).text.Contains("430 ₽"),
                    "The standard SV-17 order pays 430 instead of the ordinary quote.");
                await Choose(order);
                var paid = File.ReadAllText(slot);
                Check(Mode(room) == "PawnshopWalk" && state.Balance == 1720 && !state.Home.Contains(radio) &&
                    Payload(paid).Value<long>("debtRevenue") == 740 &&
                    !(bool)Call(state, "SubmitOrder", "pawnshop-sv17", radio, 430L) && File.ReadAllText(slot) == paid,
                    "The standard order pays once, removes the radio and rejects a replay.");
                resumedTable = await ApproachCounter(room);
                Check(Button(resumedTable, "orderButton").GetComponentInChildren<Text>().text.Contains("SV-04"),
                    "After payment the next offer is for a lamp.");
                EventSystem.current.SetSelectedGameObject(Rows(resumedTable)[1].gameObject);
                await Press(Key.Enter);
                var lamp = ((List<GameObject>)Field(Field(room, "counter"), "tableModels")).Single();
                Check(lamp.activeInHierarchy && ((Text)Field(resumedTable, "total")).text.Contains("510 ₽"),
                    "The clean SV-04 can be displayed on the restored shelf.");
                return Result();
            }

            var turntable = Item(Turntable);
            const string quest = "trader-turntable";
            Check(state.Quests.Accept(quest) && state.Trade.Present(quest, "show-turntable", turntable),
                "Presenting RP-07 unlocks both contacts through the existing quest.");
            await OpenTraderOffer(room);
            Check(state.Trade.Quote(turntable).Price == 180 && DisplayedPrice(room).Contains("180 ₽"),
                "Trader offers 170 ₽ plus the 5% tea bonus for the broken RP-07.");
            await Press(Key.Escape);
            Check(Mode(room) == "TraderWalk", "Esc returns to walking in the shop.");
            Call(room, "Travel", RunLocation.Home);
            room = await Ready("Home");
            Call(room, "Travel", RunLocation.Pawnshop);
            var shop = await Ready("Pawnshop");
            var tableBefore = await ApproachCounter(shop);
            var repairLabel = english ? "Repair the item first." : "Вещь нужно починить.";
            Check(!Rows(tableBefore)[0].interactable && Detail(Rows(tableBefore)[0]) == repairLabel &&
                !Button(tableBefore, "confirm").interactable &&
                !state.Trade.Sell(state.Trade.Quote(turntable)),
                "The pawnshop gives no offer for the same broken RP-07, and a Trader quote cannot be used there.");

            Check(RowAction(tableBefore, 1).Contains("260 ₽") && Rows(tableBefore)[1].interactable &&
                !Rows(tableBefore)[2].interactable && Detail(Rows(tableBefore)[2]) ==
                    (english ? "Wash the item first." : "Вещь нужно помыть.") &&
                RowAction(tableBefore, 3).Contains("510 ₽") && Rows(tableBefore)[3].interactable,
                "Clean SV-17 and SV-04 are accepted and the dirty lamp is refused with a wash instruction.");
            Check(!Rows(tableBefore)[4].interactable && Detail(Rows(tableBefore)[4]).Contains("SV-17") &&
                !Rows(tableBefore)[5].interactable &&
                Detail(Rows(tableBefore)[5]) == Label(shop, "story.saleRecorderBlocked"),
                "The pawnshop refuses non-profile goods and retains the cassette's evidence lock and reason.");

            var cassetteQuote = PawnshopQuote(state, Item("batch-recorder"), out var evidenceBlock);
            Check(evidenceBlock == "story.saleRecorderBlocked" && !state.Trade.Sell(cassetteQuote),
                "The trade API also rejects a protected cassette offer.");
            await Press(Key.Escape);
            Call(shop, "Travel", RunLocation.Home);
            room = await Ready("Home");
            Call(room, "Travel", RunLocation.Trader);
            room = await Ready("Trader");

            await OpenTraderOffer(room);
            await Press(Key.M);
            Check(Mode(room) == "Repair" && state.Trade.RepairPrice(turntable) == 20, "The existing repair screen charges 20 ₽.");
            await Press(Key.Enter);
            Check(Mode(room) == "Sale" && state.Trade.Quote(turntable).Price == 260 &&
                DisplayedPrice(room).Contains("260 ₽") && state.Balance == 980,
                "After the repair, the same RP-07 is worth 250 ₽ plus the Trader tea bonus.");
            await Press(Key.Escape);
            Check(Mode(room) == "TraderWalk", "Esc returns to walking in the shop.");
            Call(room, "Travel", RunLocation.Home);
            room = await Ready("Home");
            Call(room, "Travel", RunLocation.Pawnshop);
            shop = await Ready("Pawnshop");
            var table = await ApproachCounter(shop);
            var row = Rows(table)[0];
            var detail = Detail(row);
            Check(row.interactable && RowAction(table, 0).Contains("310 ₽") &&
                !RowAction(table, 0).Contains("330 ₽") && detail.Contains("250 ₽") &&
                detail.Contains("90 ₽") && detail.Contains("25%"),
                "The pawnshop shows 310 ₽, the 250 ₽ appraisal with a 90 ₽ wear deduction, and the 25% premium.");
            Canvas.ForceUpdateCanvases();
            var detailText = row.transform.Find("Detail").GetComponent<Text>();
            Check(detailText.rectTransform.rect.width > 0 &&
                detailText.rectTransform.rect.height >= detailText.preferredHeight - 1f &&
                UnityEngine.Object.FindObjectsByType<EventSystem>().Length == 1,
                $"The appraisal text fits the row and has one EventSystem ({detailText.rectTransform.rect.size}, preferred {detailText.preferredHeight:F1}).");

            var before = File.ReadAllText(slot);
            Check(EventSystem.current.currentSelectedGameObject == row.gameObject,
                "The first eligible row receives keyboard focus.");
            await Press(Key.Enter);
            Check(Button(table, "confirm").interactable && ((Text)Field(table, "total")).text.Contains("310 ₽"),
                "Moving the item onto the counter shows the payable total.");
            await Press(Key.Escape);
            Check(Mode(shop) == "PawnshopWalk" && state.Balance == 980 && state.Home.Contains(turntable) &&
                File.ReadAllText(slot) == before, "Cancel returns to walking and preserves the item, balance and slot.");

            table = await ApproachCounter(shop);
            var quote = PawnshopQuote(state, turntable, out var block);
            Check(block == null && quote.Price == 310, "The offer is still available after cancellation.");
            await Press(Key.Enter);
            var confirm = Button(table, "confirm");
            EventSystem.current.SetSelectedGameObject(confirm.gameObject);
            using (new FileStream(Path.Combine(folder, "slot.pending"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
                await Press(Key.Enter);
            Check(Mode(shop) == "SaleTable" && confirm.interactable &&
                ((Text)Field(table, "feedback")).text == Label(shop, "trade.saveFailed") &&
                File.ReadAllText(slot) == before && state.Balance == 980 && state.Home.Contains(turntable),
                "A failed save reports the failure and leaves the deal intact for retry.");

            await Press(Key.Enter);
            var sold = File.ReadAllText(slot);
            var payload = Payload(sold);
            Check(Mode(shop) == "PawnshopWalk" && state.Balance == 1290 &&
                state.Home.All(item => item.key != Turntable) && payload.Value<long>("cash") == 1290 &&
                payload.Value<long>("debtRevenue") == 310 &&
                payload.Value<long>("revision") == Payload(before).Value<long>("revision") + 1,
                "One confirmation removes the item and persists wallet and debt revenue in one revision.");
            confirm.onClick.Invoke();
            Check(!state.Trade.Sell(quote) && state.Balance == 1290 && File.ReadAllText(slot) == sold,
                "Double confirmation and replaying the old quote cannot pay again.");
            table = await ApproachCounter(shop);
            await Press(Key.Enter);
            var models = (List<GameObject>)Field(Field(shop, "counter"), "tableModels");
            var camera = (Camera)Field(shop, "viewCamera");
            var until = Time.time + 1f;
            await Wait.Until(() => Time.time >= until, pollMs: 0);
            Check(models.Count == 1 && models[0].activeInHierarchy &&
                camera.WorldToViewportPoint(models[0].GetComponentInChildren<MeshRenderer>().bounds.center).y > .49f &&
                ((Text)Field(table, "total")).text.Contains("260 ₽") && File.ReadAllText(slot) == sold,
                "Reopening shows the radio above the menu with its offer and no extra payment.");
            return Result();

            HomeItem Item(string key) => state.Home.Single(item => item.key == key);
        }
        finally
        {
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
            foreach (var device in hardware) InputSystem.EnableDevice(device);
            settings.backgroundBehavior = background;
            settings.editorInputBehaviorInPlayMode = editorInput;
        }

        object Result() => new { phase = resume ? "resume" : "route", passed = checks.Count, checks, frames = Time.frameCount - frame, folder };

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

        async Task OpenTraderOffer(SettlementSession trader)
        {
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
                await Frames();
                InputSystem.QueueStateEvent(mouse, new MouseState());
                await Frames();
            }
            var player = (SearchPlayer)Field(trader, "player");
            var camera = (Camera)Field(trader, "viewCamera");
            var top = ((Transform)Field(trader, "traderCounterTop")).GetComponent<Collider>();
            var marker = new GameObject("SO-090 trader pose");
            var position = new Vector3(-.85f, .025f, -.35f);
            var eyes = position + camera.transform.position - player.transform.position;
            marker.transform.SetPositionAndRotation(position, Quaternion.LookRotation(top.bounds.center - eyes));
            player.Place(marker.transform);
            UnityEngine.Object.Destroy(marker);
            await Frames();
            if (!Physics.Raycast(camera.transform.position, camera.transform.forward, out var hit, 2.5f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.collider != top)
                throw new InvalidOperationException($"Trader aim: player {player.transform.position:F3}, camera {camera.transform.position:F3}, " +
                    $"forward {camera.transform.forward:F3}, input E {keyboard.eKey.isPressed}, target {top.bounds}, hit {hit.collider?.name} at {hit.distance:F3}.");
            await Press(Key.E);
            Check(Mode(trader) == "Trader", "E on the trader's counter opens stock.");
            await Press(Key.Enter);
            Check(Mode(trader) == "Sale", "The Trader stock opens the selected item's offer.");
        }

        async Task<SaleTableView> ApproachCounter(SettlementSession shop)
        {
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
                await Frames();
                InputSystem.QueueStateEvent(mouse, new MouseState());
                await Frames();
            }
            var player = (SearchPlayer)Field(shop, "player");
            var counter = (Transform)Field(shop, "pawnshopCounter");
            var camera = (Camera)Field(shop, "viewCamera");
            var marker = new GameObject("SO-090 counter pose");
            var position = new Vector3(0, .025f, -.35f);
            var eyes = position + camera.transform.position - player.transform.position;
            marker.transform.SetPositionAndRotation(position,
                Quaternion.LookRotation(counter.TransformPoint(new Vector3(0, 1.64f, .13f)) - eyes));
            player.Place(marker.transform);
            UnityEngine.Object.Destroy(marker);
            await Frames();
            var hits = Physics.Raycast(camera.transform.position, camera.transform.forward, out var hit, 2.5f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider.transform.IsChildOf(counter);
            if (!hits)
                throw new InvalidOperationException($"Counter aim: player {player.transform.position:F3}, camera {camera.transform.position:F3}, " +
                    $"forward {camera.transform.forward:F3}, input E {keyboard.eKey.isPressed}, target {counter.GetComponentInChildren<Collider>().bounds}, hit {hit.collider?.name} at {hit.distance:F3}.");
            await Press(Key.E);
            var table = (SaleTableView)Property(Field(shop, "hud"), "SaleTable");
            Canvas.ForceUpdateCanvases();
            var requirements = (Text)Field(table, "emptyTable");
            Check(Mode(shop) == "SaleTable" && table.gameObject.activeInHierarchy &&
                requirements.text.Contains("SV-04") && requirements.rectTransform.rect.width > 0 &&
                requirements.rectTransform.rect.height >= requirements.preferredHeight - 1f,
                "E at the pawnshop counter opens the sale table and its requirements fit the panel.");
            return table;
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

    private static Task Frames()
    {
        var next = Time.frameCount + 3;
        return Wait.Until(() => Time.frameCount >= next, pollMs: 0);
    }

    private static SaleOffer PawnshopQuote(GameState state, HomeItem item, out string block)
    {
        var method = typeof(TradeCounter).GetMethod("Quote", Members, null,
            new[] { typeof(HomeItem), typeof(RunLocation), typeof(string).MakeByRefType() }, null);
        var args = new object[] { item, RunLocation.Pawnshop, null };
        var quote = (SaleOffer)method.Invoke(state.Trade, args);
        block = (string)args[2];
        return quote;
    }

    private static JObject Stock(string key, string brand = null) =>
        new() { ["key"] = key, ["brandId"] = brand, ["expedition"] = 4 };

    private static JObject Payload(string envelope) => JObject.Parse((string)JObject.Parse(envelope)["payload"]);
    private static string Mode(SettlementSession room) => Field(room, "mode").ToString();
    private static string DisplayedPrice(SettlementSession room) => ((Text)Field(Field(room, "view"), "subtitle")).text;
    private static string Label(SettlementSession room, string key) => (string)Call(Field(room, "strings"), "Get", key, null);
    private static List<Button> Rows(SaleTableView table) => (List<Button>)Field(table, "rows");
    private static Button Button(SaleTableView table, string key) => (Button)Field(table, key);
    private static string Detail(Button row) => row.transform.Find("Detail").GetComponent<Text>().text;
    private static string RowAction(SaleTableView table, int row) => Rows(table)[row].transform.Find("Action").GetComponent<Text>().text;
    private static object Field(object target, string name) => target.GetType().GetField(name, Members).GetValue(target);
    private static object Property(object target, string name) => target.GetType().GetProperty(name, Members).GetValue(target);
    private static object Call(object target, string name, params object[] args) =>
        target.GetType().GetMethod(name, Members).Invoke(target, args);
}

public static class CheckSO090English
{
    public static object PrepareRoute() => CheckSO090.Prepare("en");
    public static Task<object> RunRoute() => CheckSO090.RunRoute();
    public static void Restore() => CheckSO090.Restore();
}
