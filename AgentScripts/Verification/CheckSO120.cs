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

public static class CheckSO120
{
    private const string Output = "Logs/SO120";
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.SO120.Environment";
    private const string Lamp = "lamp-power-open";
    private const string Skill = "sv04-diagnosis";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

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
        snapshot["revision"] = 1;
        snapshot["utcTicks"] = DateTime.UtcNow.Ticks;
        snapshot["food"] = 100;
        snapshot["water"] = 100;
        snapshot["repairShopUnlocked"] = true;
        snapshot["quests"] = JArray.FromObject(new[] { new { id = "trader-turntable", step = "", acceptedExpedition = 4 } });
        snapshot["contacts"] = new JArray("repairer");
        snapshot["learnedSkills"] = new JArray("tier-recognition");
        snapshot["home"] = new JArray(Stock("lamp-intact", "filipych", 4));
        // Generator v52, day six in the service yard, loose SV-04 with an open contact.
        snapshot["runId"] = "0038758f000000000000000000000000";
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
            throw new InvalidOperationException("Expected the isolated SO-120 Play Mode slot.");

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
            var fault = english ? "Open contact: the lamp will not turn on." : "Обрыв контакта: лампа не включается.";
            if (resume)
            {
                var restored = await Ready<SearchSession>("ContainerSearch");
                var loaded = (GameState)Field(restored, "state");
                Check(loaded.RecoveryNotice == null && loaded.HeldItemId == Lamp && Learned(loaded) &&
                    (bool)Call(loaded, "HasLearnedSkill", "tier-recognition"), "Both lessons and the held lamp survive reload.");
                await Press(Key.Enter);
                var detail = await Inspect(restored);
                Check(detail.Contains(fault) && !detail.Contains("<color="), "The reloaded lamp shows the diagnosis with neutral branding.");
            }
            else
            {
                var home = await Ready<SettlementSession>("Home");
                var state = (GameState)Field(home, "state");
                await Press(Key.Enter);
                var skill = Runtime("SkillDefinition").GetField("LampDiagnosis", Members).GetValue(null);
                Check(!Learned(state) && !(bool)Call(state, "TryLearnSkill", skill), "Owning SV-04 at home does not grant training.");
                Call(Field(home, "scenes"), "Depart", false);
                var yard = await Ready<SearchSession>("ContainerSearch");
                Check((bool)Call(state, "Take", Lamp), "Take an unboxed lamp with an open contact from an ordinary pile.");
                Call(yard, "ApplySnapshot");
                var started = Call(Property(state, "Snapshot"), "Copy");
                var world = Snapshot()["world"];
                var before = await Inspect(yard);
                Check(before.Contains("SV-04") && before.Contains(english ? "case and mount" : "Корпус и крепление") &&
                    !before.Contains(fault) && !before.Contains("<color="), "Before training the casing and model are visible, with no diagnosis.");
                await Press(Key.Q);
                await Wait.Until(() => !(bool)Field(yard, "inspecting"));
                var held = (SearchItem)Field(yard, "held");
                Check((bool)Call(state, "Place", held.transform.position, held.transform.rotation) &&
                    Travel(yard, () => (bool)Call(state, "ReturnHome", state.Expedition)), "Leave the faulty lamp in the yard.");
                home = await Ready<SettlementSession>("Home");
                Check(Travel(home, () => (bool)Call(state, "TravelBetweenSettlements", RunLocation.RepairShop)), "Visit the electrician.");
                var shop = await Ready<SettlementSession>("RepairShop");
                var stock = state.Home.Single();
                var cash = state.Balance;
                var price = state.Trade.Quote(stock).Price;
                var withLamp = Call(Property(state, "Snapshot"), "Copy");
                var empty = Call(withLamp, "Copy");
                Set(empty, "home", Array.Empty<HomeItem>());
                Check((bool)Call(state, "Publish", empty), "Set up an empty stock.");
                await OpenBench(shop);
                await Press(Key.L);
                Check(!Learned(state) && ViewText(shop, "feedback").Contains("SV-04") &&
                    !ViewText(shop, "actions").Contains("SV-04") && Fits(shop), "The request is visible but cannot be completed without a lamp.");
                foreach (var key in new[] { "lamp-cracked", Lamp, "radio-b" })
                {
                    var probe = Call(withLamp, "Copy");
                    var item = JsonUtility.FromJson<HomeItem>(Stock(key, key == "radio-b" ? "nasvyasi" : "filipych", 4)
                        .ToString(Formatting.None));
                    Set(probe, "home", new[] { item });
                    Check((bool)Call(state, "Validate", probe) && (bool)Call(state, "Publish", probe) &&
                        (bool)Call(state, "CanLearnSkill", skill) == (key != "radio-b"), "Presentation eligibility for " + key + ".");
                    if (key == Lamp)
                    {
                        Call(shop, "ShowRepairShopStock", null, false);
                        Check(ViewText(shop, "actions").Contains("SV-04") && ViewText(shop, "actions").Contains("Enter") &&
                            Fits(shop), "Repair and training are available independently.");
                        await Press(Key.Enter);
                        Check(Field(shop, "mode").ToString() == "Repair" && !Learned(state), "Asking for a repair does not teach the skill.");
                        await Press(Key.Escape);
                    }
                }
                Check((bool)Call(state, "Publish", withLamp), "Restore the working lamp.");
                Call(shop, "ShowRepairShopStock", null, false);
                Check(ViewText(shop, "actions").Contains("SV-04") && Fits(shop), "A working lamp qualifies even without a repair offer.");
                var animator = UnityEngine.Object.FindAnyObjectByType<ElectricianReaction>().GetComponent<Animator>();
                await Wait.Until(() => animator.GetFloat("Attention") > .99f, timeoutMs: 4000, pollMs: 0,
                    because: "the electrician turns to the visitor");
                var original = File.ReadAllText(slot);
                using (BlockWrite()) await Press(Key.L);
                Check(!Learned(state) && File.ReadAllText(slot) == original && state.Error != null &&
                    ViewText(shop, "actions").Contains("SV-04") && Fits(shop), "A failed write leaves the skill locked and retry available.");
                await Press(Key.L);
                Check(animator.GetFloat("Attention") > .99f && Learned(state) && Snapshot()["learnedSkills"].Values<string>().SequenceEqual(new[] { "tier-recognition", Skill }) &&
                    !ViewText(shop, "actions").Contains("SV-04") && ViewText(shop, "feedback").Contains(english ? "open contact" : "обрыв контакта") &&
                    Fits(shop), "Retry teaches and saves the lesson once, with a localized result.");
                Check(state.Balance == cash && price > 0 && JToken.DeepEquals(Snapshot()["home"], Payload(original)["home"]) &&
                    state.Trade.Quote(stock).Price == price,
                    "No charge, removal, change of condition or price.");
                var saved = File.ReadAllText(slot);
                await Press(Key.L);
                Check(!(bool)Call(state, "TryLearnSkill", skill) && File.ReadAllText(slot) == saved, "A repeat cannot write again.");

                // Replay the very same held item, changing only the skills to those just earned.
                Set(started, "learnedSkills", Field(Property(state, "Snapshot"), "learnedSkills"));
                Check((bool)Call(state, "Validate", started) && Travel(shop, () => (bool)Call(state, "Publish", started)),
                    "Replay the original search snapshot with the learned skills.");
                yard = await Ready<SearchSession>("ContainerSearch");
                var after = await Inspect(yard);
                Check(after.Replace("\n" + fault, "") == before && after.Contains(fault) && !after.Contains("<color="),
                    "The only new information is the open contact.");
                Check(JToken.DeepEquals(world, Snapshot()["world"]), "The complete stored pile is unchanged.");
                var strings = Field(yard, "strings");
                var catalog = Field(yard, "catalog");
                foreach (var id in new[] { "lamp-intact", "lamp-cracked", "turntable-rp07", "radio-b" })
                {
                    var entry = catalog.GetType().GetProperty("Item", Members).GetValue(catalog, new object[] { id });
                    var view = typeof(ItemInspectionView);
                    Check(Equals(Call(view, "ExpeditionCondition", state, strings, entry), Call(view, "VisibleCondition", strings, entry)),
                        id + " retains its ordinary description.");
                }
                var current = Property(state, "Snapshot");
                Set(current, "hasAutoWasher", true);
                try
                {
                    Call(yard, "ShowInspection", (object)null);
                    Check(Detail(yard).text.Contains("<color=") && Detail(yard).text.Contains(fault), "C-126 still enables color independently.");
                }
                finally
                {
                    Set(current, "hasAutoWasher", false);
                    Call(yard, "ShowInspection", (object)null);
                }
            }
            Check(Time.frameCount > frame, "Frames advanced.");
            return new { phase = resume ? "resume" : "route", passed = checks.Count, checks, frames = Time.frameCount - frame, folder };

            async Task<string> Inspect(SearchSession yard)
            {
                await LockCursor();
                await Press(Key.Q);
                Canvas.ForceUpdateCanvases();
                var text = Detail(yard);
                Check((bool)Field(yard, "inspecting") && text.isActiveAndEnabled && text.rectTransform.rect.width > 0 &&
                    text.preferredHeight <= text.rectTransform.rect.height + 1, "Q opens a readable inspection.");
                return text.text;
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

        JObject Snapshot() => Payload(File.ReadAllText(slot));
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

        async Task OpenBench(SettlementSession shop)
        {
            await LockCursor();
            var player = (SearchPlayer)Field(shop, "player");
            var start = player.transform.position;
            var bench = (Transform)Field(shop, "repairShopBench");
            var bounds = bench.Find("Workbench footprint").GetComponent<Collider>().bounds;
            Look(shop, start, bounds.center);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            await Wait.Until(() => player.transform.position.z - start.z > 1.0f, timeoutMs: 5000,
                pollMs: 0, because: "the player walks toward the repair bench");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames();
            Look(shop, player.transform.position, bounds.center);
            await Frames();
            Hits(shop, bench);
            var prompt = english ? "Show equipment to the repairer" : "Показать технику мастеру";
            Check(HudText(shop, "prompt").Contains(prompt), "Walking and looking at the bench exposes its repair interaction.");
            await Press(Key.E);
        }

    }

    private static bool Learned(GameState state) => (bool)Call(state, "HasLearnedSkill", Skill);
    private static Text Detail(SearchSession yard) => (Text)Field(Property(Field(yard, "hud"), "Inspection"), "detail");
    private static bool Travel(Component source, Func<bool> save) => (bool)Call(Field(source, "scenes"), "SaveAndTravel", save);

    private static async Task<T> Ready<T>(string scene) where T : Component
    {
        T room = null;
        await Wait.Until(() =>
        {
            room = UnityEngine.Object.FindAnyObjectByType<T>();
            return room != null && room.gameObject.scene.name == scene &&
                Field(room, "scenes") is { } coordinator && (bool)Property(coordinator, "HasControl");
        }, timeoutMs: 6000, pollMs: 0, because: scene + " has control");
        return room;
    }

    private static void Look(SettlementSession room, Vector3 position, Vector3 target)
    {
        var player = (SearchPlayer)Field(room, "player");
        var camera = (Camera)Field(room, "viewCamera");
        var marker = new GameObject("SO-120 test pose");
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
    private static string ViewText(SettlementSession room, string field) => ((Text)Field(Field(room, "view"), field)).text;
    private static string HudText(SettlementSession room, string field) => ((Text)Field(Field(room, "hud"), field)).text;
    private static Type Runtime(string name) => typeof(GameState).Assembly.GetType("TrashHunter." + name, true);
    private static void Set(object target, string name, object value) => target.GetType().GetField(name, Members).SetValue(target, value);
    private static object Field(object target, string name) => target.GetType().GetField(name, Members).GetValue(target);
    private static object Property(object target, string name) => target.GetType().GetProperty(name, Members).GetValue(target);
    private static object Call(object target, string name, params object[] args) =>
        (target as Type ?? target.GetType()).GetMethod(name, Members).Invoke(target is Type ? null : target, args);
}

public static class CheckSO120English
{
    public static object PrepareRoute() => CheckSO120.Prepare(true);
    public static Task<object> RunRoute() => CheckSO120.Run(false, true);
    public static void Restore() => CheckSO120.Restore();
}
