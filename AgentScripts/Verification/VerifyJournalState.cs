using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json.Linq;
using TrashHunter;

if (EditorApplication.isPlayingOrWillChangePlaymode ||
    Environment.GetCommandLineArgs().Contains("-trash-hunter-save-dir"))
    throw new InvalidOperationException("Use Edit Mode without a command-line slot override.");

const BindingFlags members = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
const BindingFlags methods = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
const string slotVariable = "TRASH_HUNTER_EDITOR_SAVE_DIR";
const string request = "trader-turntable";
const string step = "show-turntable";
const string otherSide = "story.goal.readOtherSide";
const string askTrader = "story.goal.askAboutTag";
const string workshopYard = "story.goal.workshopYard";

var assembly = typeof(GameState).Assembly;
var loot = LoadCatalog("LootCatalog");
var quests = LoadCatalog("QuestCatalog", loot);
var story = LoadCatalog("StoryCatalog", loot);
var dialogue = LoadCatalog("DialogueCatalog", quests, story);
var root = Path.GetFullPath(Path.Combine("Logs/I-330", Guid.NewGuid().ToString("N")));
var checks = new List<string>();
var previousFolder = Environment.GetEnvironmentVariable(slotVariable);
var fresh = Path.Combine(root, "fresh");
var route = Path.Combine(root, "route");
var reverse = Path.Combine(root, "reverse");
var legacy = Path.Combine(root, "format-1");
var routeSlot = Path.Combine(route, "slot.json");
var tag = new HomeItem { expedition = 1, key = "home-tag" };
var turntable = new HomeItem { expedition = 2, key = "turntable-rp07" };
var recorder = new HomeItem { expedition = 3, key = "batch-recorder" };

try
{
    using (var state = Load(fresh))
    {
        CheckJournal(state, "Empty slot", null, false, null);
        Check(!File.Exists(Path.Combine(fresh, "slot.json")), "Reading an empty journal does not write a slot");
    }

    Directory.CreateDirectory(legacy);
    File.Copy("AgentScripts/Fixtures/i120-search-acceptance.json", Path.Combine(legacy, "slot.json"));
    using (var state = Load(legacy))
        CheckJournal(state, "Legacy slot at the start of a run", null, false, null);

    WriteSeed(reverse, tag);
    using (var state = Load(reverse))
    {
        Check(Call(state, "ReadStockEvidence", tag, true), "The reverse side is read first");
        CheckJournal(state, "Reverse only", null, false, otherSide, "tag-batch:story.batch");
    }

    WriteSeed(route, tag, turntable, recorder);
    using (var state = Load(route))
    {
        CheckJournal(state, "Unaccepted request and unread stock clues", null, false, null);
        Check(state.Quests.Accept(request), "The trader's request is accepted");
        CheckJournal(state, "Accepted request", step, false, null);
        Check(Call(state, "ReadStockEvidence", tag, false), "The address is read first");
        CheckJournal(state, "Address only", step, false, otherSide, "house-address:story.address");

        var before = File.ReadAllText(routeSlot);
        using (new FileStream(Path.Combine(route, "slot.pending"), FileMode.OpenOrCreate,
                   FileAccess.ReadWrite, FileShare.None))
            Check(!Call(state, "ReadStockEvidence", tag, true), "The second side's write is denied");
        CheckJournal(state, "Unpublished fact stays hidden", step, false, otherSide, "house-address:story.address");
        Check(File.ReadAllText(routeSlot) == before, "Journal reads and the failed write preserve the slot bytes");

        Check(Call(state, "ReadStockEvidence", tag, true), "The second side is read on retry");
        CheckJournal(state, "Both sides without the lead", step, false, askTrader,
            "house-address:story.address", "tag-batch:story.batch");
        var executor = Activator.CreateInstance(assembly.GetType("TrashHunter.DialogueExecutor", true),
            members, null, new[] { state, dialogue }, null);
        Check(Call(executor, "TrySelect", "trader-home-tag"), "The trader publishes the lead");
        CheckLead(state, "Lead received", step, false);

        Check(state.Trade.Present(request, step, turntable) && state.Quests.HasContact("repairer"),
            "Presenting the turntable completes the request");
        CheckLead(state, "Completed request and active story goal", null, true);
        Check(state.Sell(state.Quote(tag)) && !state.Home.Contains(tag), "The studied tag is sold");
        CheckLead(state, "Clues after selling the tag", null, true);
    }

    var saved = File.ReadAllText(routeSlot);
    using (var state = Load(route))
    {
        CheckLead(state, "Format 6 reload after the sale", null, true);
        Check(File.ReadAllText(routeSlot) == saved, "Reading the reloaded journal preserves the slot bytes");
        Check(Call(state, "ReadStockEvidence", recorder, false), "The recorder clue is read");
        CheckJournal(state, "End of the current chapter", null, true, null,
            "house-address:story.address", "tag-batch:story.batch", "workshop-lead:story.directions",
            "recorder-batch:story.recorder");
    }

    var diagnostics = TrashHunter.Authoring.StoryEpisodeDiagnostics.Check();
    Check(!string.IsNullOrEmpty(diagnostics), "Story diagnostics resolve journal goal and clue keys in RU and EN");
}
finally
{
    Environment.SetEnvironmentVariable(slotVariable, previousFolder);
}

return new { passed = checks.Count, checks, root };

object LoadCatalog(string type, params object[] args) =>
    assembly.GetType("TrashHunter." + type, true).GetMethod("Load", methods).Invoke(null, args);

GameState Load(string folder)
{
    Environment.SetEnvironmentVariable(slotVariable, folder);
    var state = (GameState)Activator.CreateInstance(typeof(GameState), members, null, new[] { loot, quests, story }, null);
    if (Call(state, "LoadSlot"))
        return state;
    state.Dispose();
    throw new InvalidOperationException(state.Error);
}

void WriteSeed(string folder, params HomeItem[] stock)
{
    Directory.CreateDirectory(folder);
    var payload = new JObject
    {
        ["format"] = 6, ["runId"] = Guid.NewGuid().ToString("N"), ["revision"] = 1,
        ["utcTicks"] = DateTime.UtcNow.Ticks, ["expedition"] = 3, ["location"] = (int)RunLocation.Trader,
        ["world"] = new JArray(), ["home"] = JArray.FromObject(stock), ["hasBag"] = true,
        ["hasSold"] = true, ["quests"] = new JArray(), ["contacts"] = new JArray()
    }.ToString(Newtonsoft.Json.Formatting.None);
    using var hash = SHA256.Create();
    var checksum = Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(payload)));
    File.WriteAllText(Path.Combine(folder, "slot.json"),
        new JObject { ["payload"] = payload, ["checksum"] = checksum }.ToString());
}

void CheckLead(GameState state, string label, string expectedStep, bool completed) =>
    CheckJournal(state, label, expectedStep, completed, workshopYard,
        "house-address:story.address", "tag-batch:story.batch", "workshop-lead:story.directions");

void CheckJournal(GameState state, string label, string expectedStep, bool completed, string goal, params string[] ids)
{
    var journal = typeof(GameState).GetMethod("ReadJournal", members).Invoke(state, null);
    var entry = Get(journal, "Request");
    var requestMatches = expectedStep == null && !completed
        ? entry == null
        : entry != null && (string)Get(entry, "Id") == request && (string)Get(entry, "StepId") == expectedStep &&
            (bool)Get(entry, "IsCompleted") == completed && (string)Get(entry, "TitleKey") == "quest.title" &&
            (string)Get(entry, "TextKey") == (completed ? "quest.result" : "quest.condition");
    var clues = ((System.Collections.IEnumerable)Get(journal, "Clues")).Cast<object>()
        .Select(clue => $"{Get(clue, "Id")}:{Get(clue, "TextKey")}");
    Check(requestMatches && (string)Get(journal, "StoryGoalKey") == goal && ids.SequenceEqual(clues), label);
}

object Get(object target, string name) => target.GetType().GetProperty(name, members).GetValue(target);

bool Call(object target, string method, params object[] args) =>
    (bool)target.GetType().GetMethod(method, members).Invoke(target, args);

void Check(bool condition, string label)
{
    if (!condition)
        throw new InvalidOperationException(label);
    checks.Add(label);
}
