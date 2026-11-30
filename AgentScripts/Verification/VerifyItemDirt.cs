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
using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer;
using Object = UnityEngine.Object;

public static class VerifyItemDirt
{
    private const string SlotVariable = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string LocaleVariable = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.I360.Environment";
    private const string Lamp = "lamp-intact";
    private const int Clean = 0, Light = 1, Heavy = 2;
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static object Prepare(string kind)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || kind is not ("fresh" or "legacy"))
            throw new InvalidOperationException("Prepare an isolated I-360 slot in Edit Mode.");
        if (SessionState.GetString(RestoreKey, "") == "")
            SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
            {
                Environment.GetEnvironmentVariable(SlotVariable), Environment.GetEnvironmentVariable(LocaleVariable)
            }));

        var folder = Path.GetFullPath($"Logs/I-360/{kind}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        if (kind == "legacy")
        {
            var snapshot = ReadSnapshot("AgentScripts/Fixtures/i110-pile-measurement.json");
            snapshot["format"] = 6;
            snapshot["location"] = (int)RunLocation.Search;
            snapshot["expedition"] = 3;
            snapshot["quests"] = new JArray();
            snapshot["contacts"] = new JArray();
            snapshot["home"] = new JArray(
                new JObject { ["expedition"] = 1, ["key"] = Lamp, ["work"] = 0 },
                new JObject { ["expedition"] = 2, ["key"] = Lamp, ["work"] = 1 });
            var payload = snapshot.ToString(Formatting.None);
            using var hash = SHA256.Create();
            File.WriteAllText(Path.Combine(folder, "slot.json"), new JObject
            {
                ["payload"] = payload,
                ["checksum"] = Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(payload)))
            }.ToString(Formatting.None));
        }
        Environment.SetEnvironmentVariable(SlotVariable, folder);
        Environment.SetEnvironmentVariable(LocaleVariable, "ru");
        return new { folder, kind };
    }

    public static void Restore()
    {
        var saved = SessionState.GetString(RestoreKey, "");
        if (saved == "")
            return;
        var previous = JsonConvert.DeserializeObject<string[]>(saved);
        Environment.SetEnvironmentVariable(SlotVariable, previous[0]);
        Environment.SetEnvironmentVariable(LocaleVariable, previous[1]);
        SessionState.EraseString(RestoreKey);
    }

    public static async Task<object> Run(string phase)
    {
        var folder = Environment.GetEnvironmentVariable(SlotVariable);
        var root = Path.GetFullPath("Logs/I-360") + Path.DirectorySeparatorChar;
        if (!Application.isPlaying || folder == null || !folder.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Start Play Mode with an isolated I-360 slot.");

        var file = Path.Combine(folder, "slot.json");
        var checks = new List<string>();
        await Wait.Until(() => Object.FindObjectsByType<SearchHud>().Length == 1, because: "mounted HUD");
        var state = Object.FindAnyObjectByType<SearchSceneScope>().Container.Resolve<GameState>();
        var search = Object.FindAnyObjectByType<SearchSession>();
        var session = (MonoBehaviour)search ?? Object.FindAnyObjectByType<SettlementSession>();
        var coordinator = session.GetType().GetField("scenes", Members).GetValue(session);
        await Wait.Until(HasControl, because: "mounted scene accepts commands");

        switch (phase)
        {
            case "fresh":
                Check(state.Expedition == 1 && !state.HasBag && !File.Exists(file), "Fresh trip before the first save.");
                CheckSearchTint(0.72f);
                Check(Apply("EquipBag") && Apply("Take", Lamp) && state.HeldItemId == Lamp && SavedWorldGrade() == Heavy,
                    "Picking up the generated lamp writes its heavy grade in the same world record.");
                break;
            case "held":
                Check(state.Expedition == 1 && state.HeldItemId == Lamp && View().IsHeld && SavedWorldGrade() == Heavy,
                    "A fresh Play Mode restores the same heavy lamp in hand.");
                CheckSearchTint(0.72f);
                Check(Pack() && SavedWorldGrade() == Heavy, "Packing the heavy lamp preserves its grade.");
                await ReturnHome();
                CheckStock(1, Heavy, 34);

                Invoke(coordinator, "Depart", false);
                await Wait.Until(() => state.Location == RunLocation.Search && state.Expedition == 2 &&
                    SceneManager.GetActiveScene().name == "ContainerSearch" && HasControl(), because: "second expedition");
                Check(SavedWorldGrade() == Light, "The next trip generates the same intact SV-04 with a light grade.");
                CheckSearchTint(0.32f);
                Check(Apply("Take", Lamp) && Pack() && SavedWorldGrade() == Light,
                    "Light dirt survives picking up and packing.");
                break;
            case "packed":
                Check(state.Expedition == 2 && state.HeldItemId == null && state.Bag.TryGetPlacement(Lamp, out _) &&
                    SavedWorldGrade() == Light, "A fresh Play Mode restores the light lamp packed in the bag.");
                await ReturnHome();
                CheckStock(1, Heavy, 34);
                CheckStock(2, Light, 34);
                CheckBenchTint(1, 0.72f);
                CheckBenchTint(2, 0.32f);
                break;
            case "home":
                await AtHome();
                CheckStock(1, Heavy, 34);
                CheckStock(2, Light, 34);
                CheckBenchTint(1, 0.72f);
                CheckBenchTint(2, 0.32f);
                var work = typeof(GameState).Assembly.GetType("TrashHunter.HomeWork");
                var wash = Enum.Parse(work, "Dirty");
                Check(Apply("TreatHomeItem", Stock(2), wash), "The existing wash clears the selected grade.");
                CheckStock(2, Clean, 42);
                CheckStock(1, Heavy, 34);
                CheckBenchTint(2, 0f);
                Check(!Apply("TreatHomeItem", Stock(2), wash), "An already clean lamp cannot be washed again.");
                break;
            case "legacy":
                Check(state.Expedition == 3 && state.RecoveryNotice == null &&
                    WorldLamp(ReadSnapshot(file))["dirt"] == null, "The old format 6 slot loads without a grade field.");
                var oldClean = Stock(1);
                var oldDirty = Stock(2);
                Check(Grade(oldClean) == Clean && state.Quote(oldClean).Price == 42 &&
                    Grade(oldDirty) == Heavy && state.Quote(oldDirty).Price == 34,
                    "Legacy clean stock keeps 42 and the old dirty flag keeps its appearance and 34 offer.");
                CheckSearchTint(0f);
                Check(Apply("Take", Lamp) && Pack() && SavedWorldGrade() == Clean, "An old clean find stays clean when packed.");
                await ReturnHome();
                CheckStock(3, Clean, 42);
                Check(state.Quote(oldClean).Price == 42, "Delivery leaves the older clean lamp's offer intact.");
                CheckBenchTint(3, 0f);
                break;
            default:
                throw new ArgumentException("Unknown I-360 phase.", nameof(phase));
        }

        File.WriteAllLines(Path.Combine(folder, phase + ".txt"), checks);
        return new { phase, checks };

        bool Apply(string method, params object[] args) => (bool)Invoke(state, method, args);
        bool HasControl() => (bool)coordinator.GetType().GetProperty("HasControl", Members).GetValue(coordinator);
        bool Pack() => Apply("Pack", new BagPlacement(0, 0, 2, 2, false));
        int SavedWorldGrade() => (int)WorldLamp(ReadSnapshot(file))["dirt"];
        HomeItem Stock(int trip) => state.Home.Single(item => item.key == Lamp && item.expedition == trip);
        SearchItem View() => Object.FindObjectsByType<SearchItem>().Single(item => item.Id == Lamp);

        async Task ReturnHome()
        {
            var trip = state.Expedition;
            Check((bool)Invoke(coordinator, "SaveAndTravel", (Func<bool>)(() => Apply("ReturnHome", trip))),
                $"Trip {trip} commits the packed lamp and starts the Home transition.");
            await AtHome();
        }

        async Task AtHome() => await Wait.Until(() => state.AtHome &&
            SceneManager.GetActiveScene().name == "Home" && HasControl(), because: "Home transition");

        void CheckStock(int trip, int grade, int price)
        {
            var item = Stock(trip);
            var saved = ReadSnapshot(file)["home"].Single(row => (int)row["expedition"] == trip && (string)row["key"] == Lamp);
            Check(Grade(item) == grade && (int)saved["dirt"] == grade && state.Quote(item).Price == price,
                $"Home stock for trip {trip} and the slot both retain grade {grade}. The offer is {price}.");
        }

        void CheckSearchTint(float strength)
        {
            var view = View();
            var shell = ((Renderer[])typeof(SearchItem).GetField("lampShell", Members).GetValue(view)).First();
            var properties = new MaterialPropertyBlock();
            Check(RenderedColor(shell) == ExpectedTint(shell, strength), $"Search shell uses tint strength {strength} before aiming.");
            Invoke(view, "SetAimHighlight", true, properties);
            Check(RenderedColor(shell) != ExpectedTint(shell, strength), "Aiming highlights the shell.");
            Invoke(view, "SetAimHighlight", false, properties);
            Check(RenderedColor(shell) == ExpectedTint(shell, strength), "Leaving the aim restores the dirt tint.");
        }

        void CheckBenchTint(int trip, float strength)
        {
            var bench = Object.FindAnyObjectByType<Workbench>();
            Invoke(bench, "Show", Stock(trip));
            var shell = bench.transform.Find("SV-04 Intact/Base").GetComponent<Renderer>();
            Check(RenderedColor(shell) == ExpectedTint(shell, strength), $"Workbench shows the same grade for trip {trip}.");
            Invoke(bench, "Close");
        }

        void Check(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(string.Join("\n", checks.Append("FAILED: " + message)));
            checks.Add(message);
        }
    }

    private static int Grade(HomeItem item) => (int)typeof(HomeItem).GetProperty("Dirt", Members).GetValue(item);
    private static JToken WorldLamp(JObject snapshot) => snapshot["world"].Single(row => (string)row["key"] == Lamp);
    private static JObject ReadSnapshot(string path) => JObject.Parse((string)JObject.Parse(File.ReadAllText(path))["payload"]);
    private static object Invoke(object instance, string name, params object[] args) =>
        instance.GetType().GetMethod(name, Members).Invoke(instance, args);

    private static Color ExpectedTint(Renderer shell, float strength) =>
        Color.Lerp(shell.sharedMaterial.GetColor("_BaseColor"), new Color(0.41f, 0.32f, 0.22f), strength);

    private static Color RenderedColor(Renderer shell)
    {
        var properties = new MaterialPropertyBlock();
        shell.GetPropertyBlock(properties);
        return properties.isEmpty ? shell.sharedMaterial.GetColor("_BaseColor") : properties.GetColor("_BaseColor");
    }
}
