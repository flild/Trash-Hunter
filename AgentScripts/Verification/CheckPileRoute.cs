using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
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

public static class CheckGP010Yard
{
    public static object PrepareRoute() => CheckPileRoute.Prepare("ContainerSearch");
    public static Task<object> RunRoute() => CheckPileRoute.Run("route");
    public static Task<object> RunResume() => CheckPileRoute.Run("resume");
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckGP010Workshop
{
    public static object PrepareRoute() => CheckPileRoute.Prepare("SecondYard");
    public static Task<object> RunRoute() => CheckPileRoute.Run("route");
    public static Task<object> RunResume() => CheckPileRoute.Run("resume");
    public static void Restore() => CheckPileRoute.Restore();
}

public static class CheckGP010Training
{
    public static object PrepareRoute() => CheckPileRoute.Prepare(null);
    public static Task<object> RunRoute() => CheckPileRoute.Run("route", true);
    public static Task<object> RunResume() => CheckPileRoute.Run("resume", true);
    public static void Restore() => CheckPileRoute.Restore();
}

internal static class CheckPileRoute
{
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.PileRoute.Environment";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static object Prepare(string scene)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Environment.GetCommandLineArgs().Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"))
            throw new InvalidOperationException("Prepare an isolated fixture in Edit Mode.");

        if (SessionState.GetString(RestoreKey, "") == "")
            SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
            {
                Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
                AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
            }));

        var folder = Path.GetFullPath($"Logs/ItemRoutes/GP010-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        if (scene != null)
            File.Copy($"AgentScripts/Fixtures/gp010-{scene}.json", Path.Combine(folder, "slot.json"));
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, "ru");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        return new { folder, scene };
    }

    public static void Restore()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before restoring settings.");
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

    public static async Task<object> Run(string phase, bool training = false)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        if (!Application.isPlaying || folder == null || !folder.StartsWith(Path.GetFullPath("Logs/ItemRoutes/GP010-"), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Expected isolated GP010 run.");

        var slot = Path.Combine(folder, "slot.json");
        var checks = new List<string>();
        var settings = InputSystem.settings;
        var background = settings.backgroundBehavior;
        var input = settings.editorInputBehaviorInPlayMode;
        var oldKeyboard = Keyboard.current;
        var oldMouse = Mouse.current;
        var isolatedDevices = Array.Empty<InputDevice>();
        Keyboard keyboard = null;
        Mouse mouse = null;
        var started = 0;

        try
        {
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            isolatedDevices = InputSystem.devices.Where(device => device.enabled && device is (Keyboard or Mouse)).ToArray();
            foreach (var device in isolatedDevices)
                InputSystem.DisableDevice(device);
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            keyboard.MakeCurrent();
            mouse.MakeCurrent();
            started = Time.frameCount;
            Check(isolatedDevices.All(device => !device.enabled) && keyboard.enabled && mouse.enabled,
                $"Virtual input is enabled and {isolatedDevices.Length} existing keyboard/mouse devices are muted in Input System.");

            var session = await SearchReady();
            var state = (GameState)Field(session, "state");
            if (training)
            {
                var hero = (SearchPlayer)Field(session,"player");
                var starter = (Collider)Field(session,"starterBag");
                if (phase == "route")
                {
                    Check(!File.Exists(slot) && !state.HasBag && state.Expedition==1,"Fresh run");
                    if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
                    await Tap(Key.Tab);
                    Check(!Object.FindAnyObjectByType<SearchHud>().Bag.gameObject.activeSelf, "Bag gated");
                    await AimAt(hero,starter.bounds.center);
                    await Tap(Key.E);
                    Check(state.HasBag && !starter.gameObject.activeSelf && File.Exists(slot),
                        "Starter bag creates the save"+(state.HasBag?"":DescribeAimFailure(hero,starter)));
                    hero.Place((Transform)Field(session,"outside"));
                }
                else
                {
                    Check(state.HasBag && state.Bag.Count==0 && !starter.gameObject.activeSelf,"Restored empty bag");
                    await Tap(Key.Enter);
                    hero.Place((Transform)Field(session,"outside"));
                    await Frames();
                    await Tap(Key.E);
                    Check(hero.transform.position.z>.5f,"Entered after pickup");
                }
                await AimAt(hero,new Vector3(.32f,.66f,3.1f));
                await Frames(15);
                return Report();
            }
            var saved = Read(slot);
            var rows = saved["world"].ToArray();
            var player = Object.FindAnyObjectByType<SearchPlayer>();
            var items = ((SearchItem[])Field(session,"items")).ToDictionary(i=>i.Id);
            var second = (bool)saved["secondYard"];
            var evidence = second ? "batch-recorder" : "home-tag";
            var run = Field(state,"current");
            var actual = JObject.Parse(JsonUtility.ToJson(run));
            Check(state.Error == null && state.RecoveryNotice == null &&
                JToken.DeepEquals(JObject.Parse(JsonUtility.ToJson(JsonUtility.FromJson(saved.ToString(Formatting.None),run.GetType())))["world"],actual["world"]), $"Restored {rows.Length} poses and item states");
            await Tap(Key.Enter);
            await Frames(15);
            if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
            if (phase == "resume")
            {
                Check(state.Bag.TryGetPlacement(evidence,out _) && (second || state.Bag.TryGetPlacement("turntable-rp07",out _)),
                    "Evidence still packed");
                Check(rows.Any(row=>(string)row["key"]=="sack-a" && (bool)row["opened"]) &&
                    rows.All(row=>string.IsNullOrEmpty((string)row["package"])), "No respawn in open shells");
                await Aim("sack-a");
                await Click(1);
                Check(Read(slot)["revision"].Value<long>() == saved["revision"].Value<long>(), "No second spill");
                await Tap(Key.E);
                Check(player.transform.position.z < 0, "Climbed out");
                await ReturnHome();
                Check(state.AtHome && state.Home.Count(t=>t.key==evidence)==1, "One copy home");
                return Report();
            }
            Check(state.Bag.TryGetPlacement("dial-a",out _) && (int)saved["pileGeneratorVersion"] == (second?8:40),
                "Previous pile with one packed item");
            await Tap(Key.E);
            await ReturnHome();
            // Stage the progress flags at home, then use normal departure and all normal search actions.
            run = Field(state,"current");
            var flags = JObject.Parse(JsonUtility.ToJson(run));
            flags["hasSold"] = true;
            flags["story"] = second ? 7 : 0;
            flags["quests"] = new JArray(new JObject {["id"]="trader-turntable",["step"]="show-turntable",["acceptedExpedition"]=1});
            JsonUtility.FromJsonOverwrite(flags.ToString(Formatting.None),run);
            await Tap(second?Key.V:Key.E);
            session = await SearchReady();
            player = (SearchPlayer)Field(session,"player");
            items = ((SearchItem[])Field(session,"items")).ToDictionary(i=>i.Id);
            saved = Read(slot);
            Check((int)saved["pileGeneratorVersion"]==41 && (bool)saved["secondYard"]==second &&
                (int)saved["goodsCount"]==(second?12:10), $"New {saved["pileStage"]} pile, seed {saved["pileSeed"]}");
            player.Place((Transform)Field(session,"outside"));
            await Frames();
            if (Cursor.lockState != CursorLockMode.Locked) await Click(1);
            await Tap(Key.E);
            Check(player.transform.position.z > .5f, $"Entered at {player.transform.position}");
            await Frames(45);
            var support = ((BoxCollider)Field(session,"containerFloor")).transform.parent.Find("Pile supports");
            Check(support && support.childCount > 0 && support.GetComponentsInChildren<MeshRenderer>()
                .Count(r=>r.enabled && r.GetComponent<MeshFilter>().sharedMesh != null)==support.childCount,
                "All support pieces rendered");
            await Sample(session,state,player,items,second,checks);
            await Frames(30);
            if (!second) await Pack("turntable-rp07",0,0);
            await Pack(evidence,second?0:2,0);
            foreach (var shell in second ? new[]{"parcel-a","sack-a"} : new[]{"sack-a"})
            {
                await Aim(shell);
                await Click(1);
                await Frames(20);
                var after = Read(slot)["world"];
                Check(after.Any(row=>(string)row["key"]==shell && (bool)row["opened"]) &&
                    after.All(row=>(string)row["package"]!=shell), shell+" opened");
            }
            var released = Read(slot)["world"].Where(row=>(string)row["originalPackage"]=="sack-a").ToArray();
            var single = released.Select(row=>items[(string)row["key"]]).FirstOrDefault(i=>
                i.Placement(0,0,false).Width*i.Placement(0,0,false).Height==1);
            if (single!=null) await Pack(single.Id,2,second?0:1);
            Check(state.Error == null && state.Bag.Count >= (second?1:2), "Partial pile saved");
            return Report();

            async Task ReturnHome()
            {
                player.Place((Transform)Field(session,"exit"));
                await Tap(Key.E);
                await Tap(Key.Enter);
                await Wait.Until(()=>Object.FindAnyObjectByType<SettlementSession>() is {} home && HasControl(home));
                await Frames();
            }

            async Task Aim(string id)
            {
                var shape=items[id].GetComponent<Collider>();
                var aim=FindAim(player.ViewCamera.transform.position,shape);
                if (aim.HasValue) await AimAt(player,aim.Value);
                var view=player.ViewCamera.transform;
                var ok=aim.HasValue && Physics.Raycast(view.position,view.forward,out var hit,3f,Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) && hit.collider==shape;
                Check(ok, "Aim "+id+(ok?"":DescribeAimFailure(player,shape)+$" delta={mouse.delta.ReadValue()}"));
            }

            async Task Pack(string id,int x,int y)
            {
                await Aim(id);
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons=1 });
                await Frames();
                Check(state.HeldItemId==id,"Grab "+id);
                await Tap(Key.Q);
                if (id=="home-tag") await Tap(Key.R);
                await Tap(Key.Tab);
                InputSystem.QueueStateEvent(mouse,new MouseState());
                await Frames();
                var grid=(RectTransform)Object.FindAnyObjectByType<SearchHud>().Bag.transform.Find("BagPanel/BagGrid");
                Canvas.ForceUpdateCanvases();
                var pointer=RectTransformUtility.WorldToScreenPoint(null,grid.TransformPoint(
                    new Vector3(BagView.CellSize*(x+.5f),-BagView.CellSize*(y+.5f))));
                await Click(1,pointer);
                Check(state.Bag.TryGetPlacement(id,out _), "Packed "+id);
                await Tap(Key.Tab);
            }
        }
        finally
        {
            if (mouse?.added == true) InputSystem.RemoveDevice(mouse);
            if (keyboard?.added == true) InputSystem.RemoveDevice(keyboard);
            foreach (var device in isolatedDevices)
            {
                if (device.added) InputSystem.EnableDevice(device);
            }
            if (oldMouse?.added == true && oldMouse.enabled) oldMouse.MakeCurrent();
            if (oldKeyboard?.added == true && oldKeyboard.enabled) oldKeyboard.MakeCurrent();
            settings.backgroundBehavior = background;
            settings.editorInputBehaviorInPlayMode = input;
        }

        object Report() => new { phase, folder, frames = Time.frameCount - started, passed = checks.Count, checks };

        void Check(bool success, string message)
        {
            if (!success)
                throw new InvalidOperationException(string.Join("\n", checks.Append("FAILED: " + message)));
            checks.Add(message);
        }

        async Task Tap(Key key) => await MoveKeys(key, 3);

        async Task MoveKeys(Key key, int frames)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            await Frames(frames);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames();
        }

        async Task Click(ushort buttons, Vector2 position = default)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = buttons, position = position });
            await Frames();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
            await Frames();
        }

        async Task AimAt(SearchPlayer player, Vector3 world)
        {
            var view = player.ViewCamera.transform;
            mouse.MakeCurrent();
            var angles = Quaternion.LookRotation(world - view.position).eulerAngles;
            var current = view.eulerAngles;
            InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(
                Mathf.DeltaAngle(current.y, angles.y), -Mathf.DeltaAngle(current.x, angles.x)) / .11f);
            await Frames();
        }
    }

    private static JObject Read(string path) => JObject.Parse((string)JObject.Parse(File.ReadAllText(path))["payload"]);

    private static object Field(object target, string name) => target.GetType().GetField(name, Members).GetValue(target);

    private static Vector3? FindAim(Vector3 origin, Collider collider)
    {
        var box = collider as BoxCollider;
        var bounds = collider.bounds;
        return (from x in new[] { 0f, -.34f, .34f }
                from y in new[] { .31f, 0f, -.31f }
                from z in new[] { 0f, -.34f, .34f }
                let sample = new Vector3(x, y, z)
                let point = box != null
                    ? box.transform.TransformPoint(box.center + Vector3.Scale(box.size, sample))
                    : bounds.center + Vector3.Scale(bounds.size, sample)
                where Physics.Raycast(origin, point - origin, out var hit, 3f, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) && hit.collider == collider
                select (Vector3?)point).FirstOrDefault();
    }

    private static string DescribeAimFailure(SearchPlayer player, Collider shape)
    {
        var camera = player.ViewCamera.transform;
        var bounds = shape.bounds;
        var offset = bounds.center - camera.position;
        var blocker = "none";
        if (Physics.Raycast(camera.position, offset.normalized, out var hit, offset.magnitude + .1f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            blocker = $"{hit.collider.name} (tag={hit.collider.tag}, layer={LayerMask.LayerToName(hit.collider.gameObject.layer)}, distance={hit.distance:F3} m)";
        }

        return $"\nDiagnostics: player={player.transform.position:F3}, camera={camera.position:F3}, " +
               $"forward={camera.forward:F3}, target={bounds.center:F3}, boundsSize={bounds.size:F3}, " +
               $"distance={offset.magnitude:F3} m, angle={Vector3.Angle(camera.forward, offset):F1}°, " +
               $"collider={shape.name} (enabled={shape.enabled}, trigger={shape.isTrigger}, " +
               $"layer={LayerMask.LayerToName(shape.gameObject.layer)}), firstBlocker={blocker}";
    }

    private static async Task Sample(SearchSession session, GameState state, SearchPlayer player,
        Dictionary<string, SearchItem> items, bool second, List<string> checks)
    {
        var run = Field(state,"current");
        var current = typeof(GameState).GetField("current",Members);
        var pile = Field(session,"pile");
        var rules = Field(state,"pileRules");
        var simulation = Physics.simulationMode;
        var targets = second ? new[] {"batch-recorder","sack-a","parcel-a"} : new[] {"home-tag","turntable-rp07","sack-a"};
        var reach = player.ViewCamera.transform;
        try
        {
            Physics.simulationMode = SimulationMode.Script;
            for (int grade=0;grade<3;grade++)
            {
                var samples=new List<string>();
                for (int i=1;i<=10;i++)
                {
                    var copy=run.GetType().GetMethod("Copy",Members).Invoke(run,null);
                    copy.GetType().GetField("pileSeed").SetValue(copy,unchecked(i*1597334677));
                    var world=(Array)pile.GetType().GetMethod("Generate",Members).Invoke(pile,new object[]{
                        copy,rules,second?null:"turntable-rp07",second?"batch-recorder":"home-tag",grade});
                    copy.GetType().GetField("world").SetValue(copy,world);
                    current.SetValue(state,copy);
                    foreach(var view in items.Values) view.Restore(state);
                    Physics.SyncTransforms();
                    for(int frame=0;frame<100;frame++) Physics.Simulate(.02f);
                    var live=items.Values.Where(v=>v.gameObject.activeSelf).ToArray();
                    int misses=targets.Count(id=>!FindAim(reach.position,items[id].GetComponent<Collider>()).HasValue);
                    int lost=live.Count(item=>Mathf.Abs(item.transform.position.x)>2.09f ||
                        item.transform.position.z<0 || item.transform.position.z>5.21f);
                    if(misses+lost!=0) throw new Exception($"grade={grade} n={i} missed={misses} lost={lost} "+
                        string.Join(" ",targets.Select(id=>DescribeAimFailure(player,items[id].GetComponent<Collider>()))));
                    int covered=0;
                    float peak=0;
                    // 5 cm grid over the goods zone, excluding landing, aisle and package apron.
                    for (int x=0;x<51;x++)
                    for (int z=0;z<49;z++)
                    {
                        var start=new Vector3(-.595f+x*.05f,3f,2.45f+z*.05f);
                        if (Physics.Raycast(start,Vector3.down,out var hit,3f,Physics.DefaultRaycastLayers,
                            QueryTriggerInteraction.Ignore) && hit.point.y > .210f)
                        {
                            covered++;
                            peak=Mathf.Max(peak,hit.point.y);
                        }
                    }
                    samples.Add($"{100f*covered/(51*49):F1}/{100f*(peak-.205f)/1.325f:F1}/{live.Length}");
                }
                checks.Add($"class {grade} coverage/height/bodies "+string.Join(" ",samples));
            }
        }
        finally
        {
            current.SetValue(state,run);
            foreach(var view in items.Values) view.Restore(state);
            Physics.SyncTransforms();
            Physics.simulationMode=simulation;
        }
        await Frames();
    }

    private static async Task<SearchSession> SearchReady()
    {
        SearchSession session = null;
        await Wait.Until(() =>
        {
            session = Object.FindAnyObjectByType<SearchSession>();
            return session != null && Field(session, "state") != null && HasControl(session);
        }, because: "the yard has control");
        return session;
    }
    private static bool HasControl(Component session) => Field(session, "scenes") is object coordinator &&
        (bool)coordinator.GetType().GetProperty("HasControl", Members).GetValue(coordinator);

    private static async Task Frames(int count = 3)
    {
        var until = Time.frameCount + count;
        await Wait.Until(() => Time.frameCount >= until);
    }
}
