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

    public static object PrepareRoute()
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
            Stock("turntable-rp07", 4, "technoshik"), Stock("home-tag", 4), Stock("batch-recorder", 5, "nasvyasi"));
        var payload = snapshot.ToString(Formatting.None);
        using var hash = SHA256.Create();
        File.WriteAllText(Path.Combine(folder, "slot.json"), new JObject
        {
            ["payload"] = payload,
            ["checksum"] = Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(payload)))
        }.ToString(Formatting.None));
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, "ru");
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
            Check(state.Trade.RepairPrice(turntable) == 250 && state.Trade.RepairPrice(recorder) == 200,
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

    private static JObject Stock(string key, int expedition, string brand = null) =>
        new JObject { ["key"] = key, ["brandId"] = brand, ["expedition"] = expedition };

    private static JObject Payload(string envelope) => JObject.Parse((string)JObject.Parse(envelope)["payload"]);
    private static long Revision(string envelope) => Payload(envelope).Value<long>("revision");
    private static object Field(object target, string name) => target.GetType().GetField(name, Members).GetValue(target);
    private static object Property(object target, string name) => target.GetType().GetProperty(name, Members).GetValue(target);
    private static object Call(object target, string name, params object[] args) =>
        target.GetType().GetMethod(name, Members).Invoke(target, args);
}
