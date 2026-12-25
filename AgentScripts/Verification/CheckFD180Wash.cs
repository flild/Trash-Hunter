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

public static class CheckFD180Wash
{
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.FD180.Restore";
    private const string SavedMaskKey = "TrashHunter.FD180.InitialMask";
    private const string Startup = "Assets/TrashHunter/Scenes/Startup.unity";
    private const string Fan = "desk-fan-a";
    private const string Remote = "tv-remote-a";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    public static object PrepareRoute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Environment.GetCommandLineArgs().Any(arg => arg is "-trash-hunter-save-dir" or "-trash-hunter-locale"))
            throw new InvalidOperationException("Run FD-180 from Edit Mode on an isolated slot.");
        SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
        {
            Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
            AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
        }));

        var catalog = LoadCatalog();
        var ids = JObject.Parse(Resources.Load<TextAsset>("LootCatalog").text)["items"]
            .Select(entry => (string)entry["id"]);
        var home = new JArray();
        foreach (var id in ids)
        foreach (var level in new[] { 1, 2 })
        {
            var entry = Entry(catalog, id);
            if (Get<int>(entry, level == 1 ? "lightDirtDiscount" : "heavyDirtDiscount") <= 0)
                continue;
            bool repaired = id == Fan;
            home.Add(Item(id, level, level, repaired));
            if (Get<int>(entry, "specialistFee") > 0)
                home.Add(Item(id, level + 3, level, !repaired));
        }
        home.Add(Item(Fan, 3, 2, repaired: true));
        home.Add(Item(Remote, 3, 2));

        var folder = Path.GetFullPath($"Logs/ItemRoutes/FD180-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        var wrapper = JObject.Parse(File.ReadAllText("AgentScripts/Fixtures/gp070-departure.json"));
        var data = JObject.Parse((string)wrapper["payload"]);
        data["hasWorkbench"] = true;
        data["homeWater"] = 2;
        data["cash"] = 12000;
        data["home"] = home;
        var json = data.ToString(Formatting.None);
        wrapper["payload"] = json;
        using var hash = System.Security.Cryptography.SHA256.Create();
        wrapper["checksum"] = Convert.ToBase64String(hash.ComputeHash(System.Text.Encoding.UTF8.GetBytes(json)));
        File.WriteAllText(Path.Combine(folder, "slot.json"), wrapper.ToString(Formatting.None));
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, "ru");
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Startup);
        return new { folder };

        JObject Item(string id, int expedition, int dirt, bool repaired = false) => new()
        {
            ["expedition"] = expedition, ["key"] = id, ["brandId"] = Property<string>(Entry(catalog, id), "DefaultBrandId"),
            ["dirt"] = dirt, ["work"] = repaired ? 6 : 0
        };
    }

    public static void Restore()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before restoring settings.");
        var saved = SessionState.GetString(RestoreKey, "");
        if (saved == "") return;
        var previous = JsonConvert.DeserializeObject<string[]>(saved);
        Environment.SetEnvironmentVariable(SaveDir, previous[0]);
        Environment.SetEnvironmentVariable(Locale, previous[1]);
        EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous[2])
            ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous[2]);
        SessionState.EraseString(RestoreKey);
        SessionState.EraseString(SavedMaskKey);
    }

    public static Task<object> RunRoute() => Run(false);
    public static Task<object> RunResume() => Run(true);

    private static async Task<object> Run(bool resume)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        if (!Application.isPlaying || folder == null || !folder.StartsWith(Path.GetFullPath("Logs/ItemRoutes/FD180-"), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The isolated FD-180 slot is required.");
        var slot = Path.Combine(folder, "slot.json");
        var checks = new List<string>();
        var diagnostics = new List<object>();
        var failures = new List<string>();
        var startFrame = Time.frameCount;
        var marker = new GameObject("FD180 test player pose");
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        keyboard.MakeCurrent();
        mouse.MakeCurrent();

        try
        {
            var session = await Wait.Until(() => Object.FindObjectsByType<SettlementSession>()
                .FirstOrDefault(candidate => candidate.gameObject.scene.name == "Home"), candidate => candidate != null,
                because: "the isolated Home scene is ready");
            var state = Get<GameState>(session, "state");
            var player = Get<SearchPlayer>(session, "player");
            var water = Get<HomeWater>(session, "homeWater");
            var placement = Get<HomePlacement>(session, "homePlacement");
            var camera = player.ViewCamera;
            var catalog = LoadCatalog();
            var basin = water.transform.parent;
            var ground = player.transform.position.y;
            var eyeHeight = camera.transform.position.y - ground;
            var eyeFrom = new Vector3(basin.position.x, ground + eyeHeight, basin.position.z - .92f);
            var fan = new HomeItem { key = Fan, expedition = 2 };
            var auto = new HomeItem { key = Fan, expedition = 3 };
            var remote = new HomeItem { key = Remote, expedition = 3 };
            Check(Property<bool>(state, "HasWorkbench") && Convert.ToInt32(Get<object>(Property<object>(state, "Snapshot"), "homeWater")) == 2, "Home loads with an owned bench and open water.");
            await Press(Key.Enter);

            if (resume)
            {
                Check(Get<HomeAppliance>(water, "rinseView") == null && !Property<bool>(water, "HoldingHose"), "The cold slot opens without a staged model or held hose.");
                Check(state.Home.Where(IsCatalogCase).All(item => !Dirty(item)) &&
                    WasRepaired(Stock(fan)),
                    "Both catalog dirt levels stayed clean and the repaired fan retained its work flags.");
                Check(Dirt(Stock(remote)) == 2,
                    "The partial remote reloads at its original dirt level.");
                Stage(Stock(remote));
                Check(Masks().SequenceEqual(JsonConvert.DeserializeObject<ulong[]>(SessionState.GetString(SavedMaskKey, "[]"))),
                    "The original contact mask is rebuilt after a cold load.");
                Check(Property<bool>(state, "HasAutoWasher") && WasherLoad().Count == 1 && WasherLoad()[0].Equals(auto),
                    "The purchased washer and its loaded batch survive a cold load.");
                await Wait.Until(() => Property<bool>(state, "WasherReady"), because: "the existing timed washer cycle has finished");
                Invoke(session, "OpenWasher", new object[] { null });
                await Press(Key.Enter);
                Check(WasherLoad().Count == 0 && !Dirty(Stock(auto)) && WasRepaired(Stock(auto)),
                    "Collecting the automatic wash removes dirt and keeps repair and diagnosis.");
                var manualPrice = state.Quote(fan).Price;
                var automaticPrice = state.Quote(auto).Price;
                Check(manualPrice > 0 && manualPrice == automaticPrice, $"Manual and automatic repaired fans both quote {manualPrice}.");
                Check((bool)Invoke(state, "TravelBetweenSettlements", RunLocation.Trader), "The cleaned items reach the trader.");
                var balance = state.Balance;
                Check(state.Sell(state.Quote(fan)) && state.Sell(state.Quote(auto)) &&
                    state.Balance == balance + manualPrice + automaticPrice &&
                    !state.Home.Contains(fan) && !state.Home.Contains(auto),
                    "Both cleaned items sell once at the clean repaired price.");
                return Report();
            }

            var ownedStock = state.Home.ToArray();
            Check(ownedStock.Length > 2 && ownedStock.All(item => (bool)Invoke(placement, "Supports", item.key)),
                "All variants with a dirt discount have a Home placement model.");
            var selection = Array.FindIndex(ownedStock, item => item.Equals(remote));
            Set(session, "selection", selection);
            Invoke(session, "OpenBench");
            var beforeW = File.ReadAllText(slot);
            await Press(Key.W);
            Check(Property<bool>(state, "HasWorkbench") && Get<object>(session, "mode").ToString() == "Bench" &&
                File.ReadAllText(slot) == beforeW && Dirty(Stock(remote)),
                "W at the purchased workbench leaves the dirty remote and slot unchanged.");
            await Press(Key.Escape);
            Invoke(session, "BeginHomeWalk", new object[] { null });
            Aim(eyeFrom, basin.position + Vector3.up);
            Invoke(water, "Take", camera);

            foreach (var item in ownedStock.Where(IsCatalogCase))
            {
                var oldPrice = state.Quote(item).Price;
                Stage(item);
                if (item.key == "microwave-a" && item.expedition == 2)
                {
                    var target = Get<HomeAppliance>(water, "rinseView").transform;
                    target.rotation = Quaternion.Euler(0, 180f, 0) * basin.rotation;
                    Invoke(water, "SettleInBasin");
                    Aim(eyeFrom, target.position + Vector3.up * .13f);
                    await Frames();
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, "microwave-dirty.png"));
                    await Frames();
                }
                var contactCount = Masks().Sum(CountBits);
                WashVisible(finish: true);
                var geometry = new List<object>();
                if (Masks().Any(mask => mask != 0))
                {
                    var rinseModel = Property<GameObject>(Get<HomeAppliance>(water, "rinseView"), "Model");
                    foreach (var patch in Patches())
                    {
                        var surface = Property<Transform>(patch, "Surface");
                        var normal = Property<Vector3>(patch, "WorldNormal");
                        var mask = Get<ulong>(patch, "cells");
                        var centers = Get<Vector3[]>(patch, "centers");
                        for (var index = 0; index < centers.Length; index++)
                        {
                            if ((mask & (1UL << index)) == 0) continue;
                            var center = surface.TransformPoint(centers[index]);
                            var ray = new Ray(center + normal, -normal);
                            var args = new object[] { ray, 2f, default(RaycastHit) };
                            var first = (Transform)Invoke(Get<object>(Wash(), "surfaces"), "HitContact", args);
                            var modelPosition = rinseModel.transform.InverseTransformPoint(center);
                            var modelNormal = rinseModel.transform.InverseTransformDirection(normal);
                            geometry.Add(new { surface = surface.name, index, center = modelPosition.ToString("F3"),
                                normal = modelNormal.ToString("F3"), first = first?.name,
                                firstDistance = ((RaycastHit)args[2]).distance });
                        }
                    }
                }
                var stored = Stock(item);
                bool clean = !Dirty(stored);
                var price = state.Quote(item).Price;
                if (contactCount <= 1 || !clean || price <= oldPrice || Work(stored) != Work(item))
                    failures.Add($"{item.key}/{Dirt(item)}/work={Work(item)}: contacts={contactCount}, left={Masks().Sum(CountBits)}, price={oldPrice}->{price}, work after={Work(stored)}");
                diagnostics.Add(new { item.key, dirt = Dirt(item), repaired = WasRepaired(item), contactCount, oldPrice, price, clean, geometry });
                Invoke(water, "StopJet");
                await Frames();
            }
            File.WriteAllText(Path.Combine(folder, "catalog.json"), JsonConvert.SerializeObject(diagnostics, Formatting.Indented));
            Check(failures.Count == 0, $"All catalog variants finish from the Home approach. {string.Join(" | ", failures)}");

            await UseFixture(9, () => Get<object>(session, "mode").ToString() == "HomeStock");
            Check(Get<object>(session, "mode").ToString() == "HomeStock", "E opens the physical stock cabinet.");
            Set(session, "selection", Array.IndexOf(ownedStock, remote));
            Invoke(session, "ShowHomeStock");
            await Press(Key.Enter);
            Check(Get<object>(session, "mode").ToString() == "HomeWalk" &&
                Get<HomeItem>(water, "rinseItem").Equals(remote) && Masks().Any(mask => mask != 0),
                "Enter stages the newly supported remote through the stock screen.");
            await UseFixture(16, () => Property<bool>(water, "HoldingHose"));
            Check(Property<bool>(water, "HoldingHose"), "E takes the hose at the mounted holder.");
            var original = Masks();
            SessionState.SetString(SavedMaskKey, JsonConvert.SerializeObject(original));
            var beforePartial = File.ReadAllText(slot);
            WashVisible(finish: false);
            Check(!Masks().SequenceEqual(original) && Masks().Any(mask => mask != 0) && File.ReadAllText(slot) == beforePartial,
                "A partial wash on a newly supported remote changes the mask without recording any progress.");
            Invoke(water, "Return");

            Check(!Property<bool>(state, "HasAutoWasher") && (bool)Invoke(state, "TravelBetweenSettlements", RunLocation.Trader), "The route starts without a purchased washer.");
            var beforePurchase = state.Balance;
            Check((bool)Invoke(state.Trade, "BuyAutoWasher") && state.Balance == beforePurchase - (int)typeof(TradeCounter).GetField("AutoWasherPrice", BindingFlags.Static | BindingFlags.NonPublic).GetRawConstantValue() &&
                (bool)Invoke(state, "TravelBetweenSettlements", RunLocation.Home), "The trader sells the automatic washer once at the listed price.");
            Invoke(session, "OpenWasher", new object[] { null });
            Check(Get<List<HomeItem>>(session, "washerCandidates")[0].Equals(auto), "The repaired fan appears in the purchased washer.");
            await Press(Key.Space);
            await Press(Key.Enter);
            Check(!state.Home.Contains(auto) && WasherLoad().Count == 1 &&
                Dirty(WasherLoad()[0]) && WasRepaired(WasherLoad()[0]),
                "The purchased washer accepts a repaired, dirty fan and keeps it in the saved batch.");
            return Report();

            void Stage(HomeItem item) => Invoke(water, "StageRinse", item, placement, catalog);
            HomeItem Stock(HomeItem item) => state.Home.Single(candidate => candidate.Equals(item));
            IReadOnlyList<HomeItem> WasherLoad() => Property<IReadOnlyList<HomeItem>>(state, "WasherLoad");
            object Wash() => Get<object>(water, "wash");
            object[] Patches() => Wash() == null ? Array.Empty<object>() : Get<Array>(Wash(), "patches").Cast<object>().ToArray();
            ulong[] Masks() => Patches().Select(patch => Get<ulong>(patch, "cells")).ToArray();

            void Aim(Vector3 eye, Vector3 target)
            {
                marker.transform.SetPositionAndRotation(eye - Vector3.up * eyeHeight, Quaternion.LookRotation(target - eye));
                player.Place(marker.transform);
                Physics.SyncTransforms();
            }

            async Task UseFixture(int kind, Func<bool> used)
            {
                var fixture = Object.FindObjectsByType<HomeFixture>()
                    .Single(candidate => Convert.ToInt32(Property<object>(candidate, "Kind")) == kind);
                var collider = fixture.GetComponent<BoxCollider>();
                foreach (var side in new[] { 0f, .28f, -.28f, .55f, -.55f })
                {
                    if (Cursor.lockState != CursorLockMode.Locked)
                    {
                        mouse.MakeCurrent();
                        InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
                        await Frames();
                        InputSystem.QueueStateEvent(mouse, new MouseState());
                        await Frames();
                    }
                    var target = collider.bounds.center;
                    Aim(new Vector3(target.x + side, eyeFrom.y, target.z - 1.02f), target);
                    await Frames();
                    if (Physics.Raycast(camera.transform.position, camera.transform.forward, out var hit, 2.5f) &&
                        hit.collider == collider)
                    {
                        await Press(Key.E);
                        if (used()) return;
                    }
                }
                Physics.Raycast(camera.transform.position, camera.transform.forward, out var first, 2.5f);
                throw new InvalidOperationException($"Could not use {fixture.name} from {camera.transform.position:F3}; " +
                    $"first hit {first.collider?.name}, cursor {Cursor.lockState}, mode {Get<object>(session, "mode")}.");
            }

            void WashVisible(bool finish)
            {
                var patches = Patches();
                if (patches.Length == 0) return;
                var target = Get<HomeAppliance>(water, "rinseView").transform;
                foreach (var pitch in new[] { 0f, 35f, -35f, 70f, -70f, 105f, -105f, 160f })
                foreach (var yaw in new[] { 0f, 45f, 90f, 135f, 180f, 225f, 270f, 315f })
                {
                    target.rotation = Quaternion.Euler(pitch, yaw, 0) * basin.rotation;
                    Invoke(water, "SettleInBasin");
                    foreach (var side in new[] { 0f, -.24f, .23f })
                    foreach (var patch in patches)
                    {
                        var centers = Get<Vector3[]>(patch, "centers");
                        var before = Get<ulong>(patch, "cells");
                        for (var index = 0; index < centers.Length; index++)
                        {
                            if ((Get<ulong>(patch, "cells") & (1UL << index)) == 0) continue;
                            var point = Property<Transform>(patch, "Surface").TransformPoint(centers[index]);
                            Aim(eyeFrom + Vector3.right * side, point);
                            var ray = new Ray(camera.transform.position, camera.transform.forward);
                            var args = new object[] { ray, 2.5f, default(RaycastHit) };
                            if ((Transform)Invoke(Wash(), "HitVisible", args) != Property<Transform>(patch, "Surface") ||
                                (((RaycastHit)args[2]).point - point).sqrMagnitude > .000004f) continue;
                            if ((bool)Invoke(water, "Spray", state, catalog) || !finish && Get<ulong>(patch, "cells") != before)
                                return;
                        }
                    }
                }
            }

            object Report() => new { phase = resume ? "resume" : "route", folder, frames = Time.frameCount - startFrame, passed = checks.Count, variants = diagnostics.Count, checks };
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            Object.Destroy(marker);
        }

        void Check(bool success, string message)
        {
            if (!success) throw new InvalidOperationException(string.Join("\n", checks.Append("FAILED: " + message)));
            checks.Add(message);
        }

        async Task Press(Key key)
        {
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            await Frames();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames();
        }
    }

    private static object LoadCatalog() => typeof(GameState).Assembly.GetType("TrashHunter.LootCatalog")
        .GetMethod("Load", BindingFlags.Static | BindingFlags.Public).Invoke(null, null);
    private static object Entry(object catalog, string id) => catalog.GetType().GetProperty("Item").GetValue(catalog, new object[] { id });
    private static int Dirt(HomeItem item) => Convert.ToInt32(Property<object>(item, "Dirt"));
    private static bool IsCatalogCase(HomeItem item) => item.expedition != 3;
    private static bool Dirty(HomeItem item) => Dirt(item) != 0;
    private static int Work(HomeItem item) => Convert.ToInt32(Get<object>(item, "work"));
    private static bool WasRepaired(HomeItem item) => Property<bool>(item, "IsRepaired") && Property<bool>(item, "IsDiagnosed");
    private static int CountBits(ulong mask)
    {
        var count = 0;
        for (; mask != 0; mask &= mask - 1) count++;
        return count;
    }

    private static T Property<T>(object target, string name) => (T)target.GetType().GetProperty(name, Members).GetValue(target);
    private static T Get<T>(object target, string field) => (T)target.GetType().GetField(field, Members).GetValue(target);
    private static void Set(object target, string field, object value) => target.GetType().GetField(field, Members).SetValue(target, value);
    private static object Invoke(object target, string method, params object[] args) =>
        target.GetType().GetMethod(method, Members).Invoke(target, args);

    private static async Task Frames()
    {
        var frame = Time.frameCount + 2;
        await Wait.Until(() => Time.frameCount >= frame, because: "the test frames advance");
    }
}
