using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TrashHunter;
#if UNITY_EDITOR
using Unity.Pipeline.Scripting;
using UnityEditor;
using UnityEditor.SceneManagement;
#endif
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VContainer;
using Object = UnityEngine.Object;

using UnityEngine.EventSystems;

public static class VerifyDecemberEditor
{
    private const string SaveDir = "TRASH_HUNTER_EDITOR_SAVE_DIR";
    private const string Locale = "TRASH_HUNTER_LOCALE";
    private const string RestoreKey = "TrashHunter.I460.Environment";
    private const string Output = "Logs/I-460";
    private const string Tag = "home-tag";
    private const string Recorder = "batch-recorder";
    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static void Restore()
    {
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

    public static object Prepare(string phase, string source, string trainingSource)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Array.IndexOf(Environment.GetCommandLineArgs(), "-trash-hunter-save-dir") >= 0)
            throw new InvalidOperationException("Prepare in Edit Mode without a command-line save override.");
        if (SessionState.GetString(RestoreKey, "") == "")
            SessionState.SetString(RestoreKey, JsonConvert.SerializeObject(new[]
            {
                Environment.GetEnvironmentVariable(SaveDir), Environment.GetEnvironmentVariable(Locale),
                AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)
            }));

        var folder = Path.GetFullPath($"{Output}/{phase}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);
        if (!string.IsNullOrEmpty(source))
            File.Copy(source, Path.Combine(folder, "slot.json"));
        if (!string.IsNullOrEmpty(trainingSource))
        {
            var path = Path.Combine(folder, "slot.json");
            var lamp = Snapshot(path);
            var trained = Snapshot(trainingSource);
            if ((string)lamp["runId"] != (string)trained["runId"] ||
                (string)lamp["held"] != "lamp-intact" ||
                !trained["learnedSkills"].Values<string>().SequenceEqual(new[] { "tier-recognition" }))
                throw new InvalidOperationException("The lamp and training checkpoints must use the same run.");
            lamp["learnedSkills"] = trained["learnedSkills"].DeepClone();
            var payload = lamp.ToString(Formatting.None);
            using var hash = System.Security.Cryptography.SHA256.Create();
            File.WriteAllText(path, new JObject
            {
                ["payload"] = payload,
                ["checksum"] = Convert.ToBase64String(hash.ComputeHash(System.Text.Encoding.UTF8.GetBytes(payload)))
            }.ToString(Formatting.None));
        }
        Environment.SetEnvironmentVariable(SaveDir, folder);
        Environment.SetEnvironmentVariable(Locale, phase.StartsWith("en", StringComparison.Ordinal) ? "en" : "ru");
        EditorSceneManager.playModeStartScene =
            AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/TrashHunter/Scenes/Startup.unity");
        return new { folder };
    }

    public static async Task<object> Run(string phase)
    {
        var folder = Environment.GetEnvironmentVariable(SaveDir);
        if (!Application.isPlaying || folder == null ||
            !folder.StartsWith(Path.GetFullPath(Output) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Start with an isolated I-460 slot.");

        var slot = Path.Combine(folder, "slot.json");
        var pending = Path.Combine(folder, "slot.pending");
        var checks = new List<string>();
        var layouts = new List<object>();
        await Wait.Until(() => Object.FindObjectsByType<SearchHud>().Length == 1, because: "mounted HUD");
        await Wait.Until(() => ActiveSession() != null ||
            Search() is { } search && Field(search, "scenes") is object coordinator &&
            (bool)coordinator.GetType().GetProperty("HasControl", Members).GetValue(coordinator),
            because: "the mounted scene has control");
        await Frames();
        var state = Object.FindAnyObjectByType<SearchSceneScope>().Container.Resolve<GameState>();
        var initial = File.Exists(slot) ? File.ReadAllText(slot) : null;
        var settings = InputSystem.settings;
        var background = settings.backgroundBehavior;
        var inputBehavior = settings.editorInputBehaviorInPlayMode;
        var previousKeyboard = Keyboard.current;
        var previousMouse = Mouse.current;
        var keys = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        keys.MakeCurrent();
        mouse.MakeCurrent();
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        Transform lamp = null;
        Camera camera = null;
        try
        {
            await Frames();
            if (Mode() == "Continue")
            {
                Check(state.RecoveryNotice == null, "Continue uses the primary slot.");
                for (var attempt = 0; attempt < 3 && Mode() == "Continue"; attempt++)
                    await Tap(Key.Enter);
                Check(Mode() != "Continue", "Enter dismisses the continue prompt.");
            }

            switch (phase)
            {
                case "first": await First(); break;
                case "author-negative": await AuthorNegative(); break;
                case "lamps": await Lamps(); break;
                case "training": await Training(); break;
                case "workshop": await Workshop(); break;
                case "recorder": await Recording(false); break;
                case "resume": await Resume(); break;
                case "legacy": await Legacy(); break;
                case "legacy-expense": await LegacyExpense(); break;
                case "en": await Recording(true); break;
                case "en-dialogue":
                case "en-training": await EnglishDialogue(); break;
                case "same-lamp":
                case "en-lamp": await SameLamp(); break;
                default: throw new ArgumentException(phase, nameof(phase));
            }
            return new { phase, folder, checks, layouts, frames = Time.frameCount,
                runId = (string)Saved()["runId"], story = (int)Saved()["story"], cash = state.Balance, revision = (int)Saved()["revision"] };
        }
        finally
        {
            settings.backgroundBehavior = background;
            settings.editorInputBehaviorInPlayMode = inputBehavior;
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keys);
            if (previousMouse?.added == true) previousMouse.MakeCurrent();
            if (previousKeyboard?.added == true) previousKeyboard.MakeCurrent();
        }


        async Task AuthorNegative()
        {
            Check(state.Location == RunLocation.Trader && Story() == 0, "The author-control fixture opens before the address is known.");
            var before = File.ReadAllText(slot);
            await Tap(Key.F);
            var view = Hud().GetComponentInChildren<TraderDialogueView>();
            var topics = view.transform.Find("Panel/Topics").GetComponentsInChildren<Button>();
            Check(Mode() == "Dialogue" && topics.Length == 3 && !HasText("О домашней метке") &&
                !HasText("Партия 17-Б") && File.ReadAllText(slot) == before,
                "The imported edit hides the changed topic and added fact topics when the address is absent.");
        }

        async Task First()
        {
            Check(initial == null && state.Expedition == 1 && !state.HasBag, "The route starts with a new run.");
            var starter = Field<Collider>(Search(), "starterBag");
            PositionPlayer(Player().transform.position, starter.bounds.center);
            Cursor.lockState = CursorLockMode.Locked;
            await Tap(Key.E);
            Check(state.HasBag, "E equips the starter bag.");
            await ClimbIn();
            Check(Grade("lamp-intact") == 2, "The first yard generates heavy dirt on the first SV-04.");
            await Take("lamp-intact", inspect: true);
            Check(InspectionText().Any(text => text == "Складная лампа"), "Before training the separate inspection shows the lamp without a tier.");
            Checkpoint("novice-lamp");
            await Pack(0, 0);
            await Take("radio-a");
            await Pack(2, 0);
            await GoHome();
            var heavy = Stock("lamp-intact", 1);
            Check(Price(heavy) == 34, "Heavy dirt carries through the bag into the 34 RUB home-stock quote.");
            await GoTrader();
            await SellItem(Stock("radio-a"), 26);
            await Topic("Поручение о РП-07");
            Check(HasText("Принять поручение"), "The first sale unlocks the RP-07 request.");
            await Confirm();
            Check(state.Quests.TryGetProgress("trader-turntable", out var step) && step == "show-turntable",
                "The trader dialogue accepts the request.");
            await ExitDialogue();
            await Journal("Поищите проигрыватель РП-07");
            Checkpoint("en-dialogue-source");
            await BackHome();
            await Depart();
            Check(state.Expedition == 2 && WorldHas(Tag) && Grade("lamp-intact") == 1,
                "The first post-sale trip generates the tag and light dirt on a second SV-04.");
            await ClimbIn();
            await Take(Tag, inspect: true);
            Check(Story() == 1 && HasText("Прочитайте другую сторону метки."), "The first side sets the HUD goal for the reverse.");
            Fit("Прочитайте другую сторону метки.");
            await Tap(Key.R);
            Check(Story() == 3 && HasText("Спросите старьёвщика о метке."), "Reading the reverse updates the HUD goal.");
            await Pack(2, 0);
            await Journal("Спросите старьёвщика о метке.");
            await Take("lamp-intact");
            await Pack(0, 0);
            await GoHome();
            Check(Price(Stock("lamp-intact", 1)) == 34 && Price(Stock("lamp-intact", 2)) == 38,
                "Both separately collected dirt grades survive the return home.");
            Checkpoint("first-complete");
        }




        async Task Lamps()
        {
            Check(state.AtHome && Story() == 3 && state.Balance == 26, "The same run returns home with both sides of the tag.");
            var heavy = Stock("lamp-intact", 1);
            var light = Stock("lamp-intact", 2);
            await GoTrader();
            await OpenOffer(heavy, 34);
            await Tap(Key.Escape);
            await OpenOffer(light, 38);
            await Tap(Key.Escape);
            await BackHome();
            await OpenBench(light);
            Check(Triangles() > 0, "The lightly dirty lamp opens with visible dirt on the workbench.");
            await WipeUntilDone();
            Check(state.Error == null && !Flag(light, "IsDirty") && Price(Stock("lamp-intact", 2)) == 42 &&
                Flag(heavy, "IsDirty") && Price(Stock("lamp-intact", 1)) == 34, "Manual washing raises only this lamp's offer from 38 to 42 RUB.");
            await Tap(Key.Escape);
            await GoTrader();
            await SellItem(Stock("lamp-intact", 2), 42);
            await Tap(Key.K);
            await Tap(Key.Enter);
            Check(state.HasBackpack && state.Balance == 23, "A purchase from normal sales funds the backpack needed for the straight rail.");
            await Topic("О домашней метке");
            Check(HasText("17-Б"), "The trader sees the two known details in the tag reply.");
            await Confirm();
            Check(Story() == 7 && HasText("двор мастерских"), "The confirmation records and displays the lead.");
            await ExitDialogue();
            Check(HasText("Осмотрите находки во дворе мастерских."), "The lead changes the HUD goal.");
            await Journal("Осмотрите находки во дворе мастерских.");
            await SellItem(Stock(Tag), 5);
            await Journal("17-Б");
            await BackHome();

            await Depart();
            await ClimbIn();
            await Take("lamp-cracked");
            await Pack(0, 0);
            await Take("strip-b");
            await Pack(2, 0);
            await GoHome();
            var cracked = Stock("lamp-cracked");
            var rail = Stock("strip-b");
            Check(Price(cracked) == 18 && Price(rail) == 11, "The cracked lamp and the first rail come home from the yard.");
            await Depart();
            await ClimbIn();
            await Take("strip-b");
            await Pack(2, 0);
            if (WorldHas("turntable-rp07"))
            {
                await Take("turntable-rp07");
                await Pack(0, 0);
            }
            await GoHome();
            var spare = state.Home.Single(item => item.key == "strip-b" && !item.Equals(rail));
            await OpenBench(cracked);
            await Tap(Key.D);
            Check(Flag(cracked, "IsDiagnosed") && Cracked().activeInHierarchy && Price(cracked) == 18,
                "Diagnosis identifies the damaged hinge and preserves the price.");
            var target = await SelectRail(rail);
            await Grab(target);
            Check((bool)Field(ActiveSession(), "railFitsMount"), "Dragging aligns the selected rail over the mount.");
            var diagnosed = File.ReadAllText(slot);
            await Tap(Key.Escape);
            await MouseAt(target, 0);
            Check(Mode() == "Home" && state.Home.Contains(rail) && state.Home.Contains(spare) &&
                !Flag(cracked, "IsRepaired") && File.ReadAllText(slot) == diagnosed, "Cancelling a fitted drag leaves both rails and the slot intact.");

            await OpenBench(cracked);
            target = await SelectRail(rail);
            Directory.CreateDirectory(pending);
            try
            {
                await Grab(target);
                await MouseAt(target, 0);
                Check(state.Error != null && state.Home.Contains(rail) && state.Home.Contains(spare) &&
                    !Flag(cracked, "IsRepaired") && Price(cracked) == 18 && File.ReadAllText(slot) == diagnosed &&
                    !Installed().activeInHierarchy && HasText("Работу не удалось сохранить"),
                    "A refused write at rail consumption preserves both rails, the mount, the quote and the exact slot.");
            }
            finally
            {
                Directory.Delete(pending);
            }
            var beforeRepair = Revision();
            await Grab(target);
            await MouseAt(target, 0);
            Check(state.Error == null && Flag(cracked, "IsRepaired") && Installed().activeInHierarchy &&
                !state.Home.Contains(rail) && state.Home.Contains(spare) && Price(Stock("lamp-cracked")) == 42 &&
                Revision() == beforeRepair + 1, "The retry installs one rail, retains the spare and raises the offer to 42 RUB.");
            await Tap(Key.Escape);
            await GoTrader();
            await SellItem(Stock("lamp-cracked"), 42);
            await OpenOffer(Stock("lamp-intact"), 34);
            await Tap(Key.Escape);
            Checkpoint("lamps-complete");
        }

        async Task Training()
        {
            Check(state.Location == RunLocation.Trader && Story() == 7 && !Skill() &&
                state.Home.Count(item => item.key == "strip-b") == 1, "The same run continues with the lead and one spare rail.");
            for (var visit = 0; visit < 3 && !state.Home.Any(item => item.key == "turntable-rp07"); visit++)
            {
                await BackHome();
                await Depart();
                await ClimbIn();
                if (WorldHas("turntable-rp07"))
                {
                    await Take("turntable-rp07");
                    await Pack(0, 0);
                }
                await GoHome();
                await GoTrader();
            }
            var rp07 = Stock("turntable-rp07");
            Check(!state.Quests.HasContact("repairer"), "The repair contact is unavailable before presentation.");
            await Topic("Поручение о РП-07");
            Check(HasText("Показать РП-07"), "The trader offers to inspect the collected RP-07.");
            await Confirm();
            Check(state.Quests.HasContact("repairer") && state.Trade.RepairPrice(rp07) == 25 &&
                HasText("Научиться распознаванию"), "Presenting RP-07 opens the contact and the separate training action.");
            Checkpoint("en-training-source");
            var revision = Revision();
            await Confirm();
            Check(Skill() && Revision() == revision + 1 && HasText("Освоено умение"), "Training saves the skill once through the trader reply.");
            await ExitDialogue();
            await OpenOffer(rp07, 30);
            await Tap(Key.M);
            Check(Mode() == "Repair" && HasText("25 ₽") && HasText("останется неисправным"), "The specialist quotes 25 RUB and keeps one speed faulty.");
            var balance = state.Balance;
            await Tap(Key.Enter);
            Check(Mode() == "Sale" && Flag(rp07, "IsRepaired") && state.Balance == balance - 25 &&
                HasText("72 ₽") && HasText("режим скорости неисправен"), "Repair debits 25 RUB and preserves the residual defect.");
            await Tap(Key.Escape);
            await Journal("Осмотрите находки во дворе мастерских.");
            await BackHome();
            Checkpoint("trained");
        }

        async Task Workshop()
        {
            Check(state.AtHome && Story() == 7 && Skill(), "The trained player is home with the workshop lead.");
            await Depart();
            await ClimbIn();
            await Take("lamp-intact", inspect: true);
            Check(InspectionText().Any(text => text == "Складная лампа  ·  Тир 3"), "After training a separate SV-04 inspection shows tier 3.");
            Fit("Складная лампа  ·  Тир 3");
            await Pack(0, 0);
            await GoHome();
            await Depart(second: true);
            Check(SceneManager.GetActiveScene().name == "SecondYard" && HasText("Осмотрите находки во дворе мастерских.") &&
                WorldHas(Recorder), "The player enters the real workshop yard with the current goal and one quest recorder.");
            var rim = Field<Transform>(Search(), "outside");
            await WalkTo(new Vector3(3.6f, 0, -.95f));
            await WalkTo(rim.position);
            await Tap(Key.E);
            Check(Vector3.Distance(Player().transform.position, Field<Transform>(Search(), "inside").position) < .5f,
                "Walking from the workshop gate reaches the container rim.");
            await Take(Recorder, inspect: true);
            Check(Story() == 15 && HasText("17-Б") && !HasText("Осмотрите находки во дворе мастерских."),
                "Inspecting the unrepaired recorder logs the batch and completes the workshop goal.");
            await Pack(0, 0);
            await GoHome();
            await GoTrader();
            Checkpoint("before-recorder");
        }



        async Task Recording(bool english)
        {
            var goal = english ? "Find the old sorting station." : "Найдите старый сортировочный пункт.";
            var controls = english ? "Enter — study recording" : "Enter — изучить запись";
            var blocked = english ? "Study the cassette recording first." : "Сначала изучите запись на кассете.";
            var transcript = english
                ? "Run 17-Б. 6 Quiet Lane. Checkpoints in order: workshop yard, weigh station, loading bay. Final stop: the old sorting station, 4 Freight Street."
                : "Рейс 17-Б. Тихий переулок, 6. Отметки по порядку: двор мастерских, весовая, погрузочный проём. Конечная — старый сортировочный пункт, Грузовая улица, 4.";
            Check(state.Location == RunLocation.Trader && Story() == 15 && Skill() && state.Quests.HasContact("repairer"),
                "The run reaches the trader with the recorder, the workshop facts and the learned skill.");
            var recorder = Stock(Recorder);
            var balance = state.Balance;
            await OpenOffer(recorder);
            Check(HasText(blocked) && !Flag(recorder, "IsRepaired"), "The quote blocks sale before the recording is read.");
            Fit(blocked);
            await Tap(Key.Q);
            Check(Mode() == "Evidence" && !HasText(controls) && !HasText(transcript), "Before repair, inspection provides only the original batch evidence.");
            await Tap(Key.Q);
            await OpenOffer(recorder);
            await Tap(Key.M);
            Check(Mode() == "Repair" && HasText("20 ₽") &&
                HasText(english ? "restore playback" : "воспроизвед"), "The specialist offers to restore playback for 20 RUB.");
            if (english)
                Fit("restore playback");
            await Tap(Key.Enter);
            Check(Mode() == "Sale" && Flag(recorder, "IsRepaired") && state.Balance == balance - 20 &&
                Story() == 15 && HasText(blocked), "Repair changes the recorder and debits 20 RUB; the sale stays blocked.");
            var repaired = File.ReadAllText(slot);
            await Tap(Key.Q);
            Check(Mode() == "Evidence" && HasText(controls) && !HasText(transcript) && !HasText(goal),
                "A separate inspection action is required to read the recording.");
            Fit(controls);

            if (!english)
            {
                Directory.CreateDirectory(pending);
                try
                {
                    await Tap(Key.Enter);
                    Check(HasText("Запись не сохранилась в журнале") && Story() == 15 && !HasText(goal) &&
                        !HasText(transcript) && File.ReadAllText(slot) == repaired, "A failed clue write retains the old goal, does not expose the transcript and allows retry.");
                }
                finally
                {
                    Directory.Delete(pending);
                }
            }

            var revision = Revision();
            await Tap(Key.Enter);
            Check(Story() == 31 && Revision() == revision + 1 && HasText(transcript) && HasText(goal),
                "Reading publishes the transcript and the next HUD goal in one saved revision.");
            Fit(transcript);
            Fit(goal);
            await Tap(Key.Q);
            await Journal(transcript);
            if (!english)
            {
                var ready = Stock(Recorder);
                await SellItem(ready, Price(ready));
                Check(!state.Home.Any(item => item.key is Tag or Recorder) && Story() == 31 && HasText(goal),
                    "The final sale removes the recorder while preserving all five facts and the next HUD goal.");
                await Journal(transcript);
                Checkpoint("finished");
            }
        }

        async Task Resume()
        {
            var finished = Snapshot(Path.Combine(folder, "finished.json"));
            var loaded = Saved();
            Check((int)loaded["format"] == 7 && (int)loaded["revision"] == (int)finished["revision"] + 1,
                "The final slot opens in a new Play-session from the last normal exit.");
            foreach (var key in new[] { "revision", "utcTicks" })
            {
                loaded.Remove(key);
                finished.Remove(key);
            }
            Check(JToken.DeepEquals(loaded, finished) && JToken.DeepEquals(loaded, ReadState(withRevision: false)),
                "All serialized gameplay fields match the final checkpoint and the loaded runtime.");
            Check(state.Location == RunLocation.Trader && Story() == 31 && Skill() && state.HasBackpack &&
                state.Home.Count(item => item.key == "strip-b") == 1 && Flag(Stock("turntable-rp07"), "IsRepaired") &&
                Price(Stock("lamp-intact", 1)) == 34 && HasText("Найдите старый сортировочный пункт."),
                "Cash, remaining rail, heavy-lamp quote, repaired RP-07, skill and active goal are restored.");
            await Journal("Конечная — старый сортировочный пункт, Грузовая улица, 4.");
            Check(File.ReadAllText(slot) == initial, "Opening the journal after continue performs no write.");
        }

        async Task Legacy()
        {
            var original = Payload(initial);
            var restored = ReadState(withRevision: true);
            Check((int)original["format"] == 6 && (int)restored["format"] == 7 &&
                restored["learnedSkills"].Count() == 0 && state.Location == RunLocation.Search &&
                SceneManager.GetActiveScene().name == "SecondYard" && state.HeldItemId == Recorder &&
                state.Balance == 23 && state.HasBackpack && Story() == 15, "The original Windows format-6 chapter slot opens in the workshop yard with the recorder in hand.");
            foreach (var item in original["world"].Children<JObject>())
                if (item["dirt"] == null)
                    item["dirt"] = 0;
            Check(new[] { "runId", "revision", "expedition", "secondYard", "story", "cash", "world", "held", "home", "quests", "contacts" }
                .All(key => JToken.DeepEquals(original[key], restored[key])), "Format migration preserves identities, the exact story bitmask, loot, stock and money.");
            await Tap(Key.Q);
            Check(InspectionText().Any(text => text.Contains("17-Б")) &&
                InspectionText().All(text => !text.Contains("Тир") && !text.Contains("Рейс 17-Б")), "The held legacy recorder opens with the known batch and no unlearned tier or transcript.");
            await Journal("Партия 17-Б, как на метке.");
            Check(File.ReadAllText(slot) == initial, "Continuing and viewing preserved clues does not rewrite the original format-6 file.");
        }

        async Task LegacyExpense()
        {
            Check((int)Saved()["format"] == 6 && state.Balance == 59 && !state.HasBackpack && state.Location == RunLocation.Trader &&
                state.Home.Count(item => item.key == "strip-b") == 1 && Price(Stock("turntable-rp07")) == 72 && !Skill(),
                "The old workbench slot retains its money, items, remaining rail, repair price and empty skills.");
            await Tap(Key.K);
            Check(Mode() == "Backpack" && HasText("45 ₽"), "The backpack screen offers a 45 RUB expense on the legacy slot.");
            Directory.CreateDirectory(pending);
            try
            {
                await Tap(Key.Enter);
                Check(Mode() == "Backpack" && state.Error != null && state.Balance == 59 && !state.HasBackpack &&
                    File.ReadAllText(slot) == initial, "A refused expense leaves the legacy bytes, balance and backpack untouched.");
            }
            finally
            {
                Directory.Delete(pending);
            }
            await Tap(Key.Enter);
            Check(state.HasBackpack && state.Balance == 14 && Revision() == (int)Payload(initial)["revision"] + 1 &&
                (int)Saved()["format"] == 7 && JToken.DeepEquals(Saved()["home"], Payload(initial)["home"]),
                "Retry debits 45 RUB once, migrates on the successful write and preserves stock.");
        }

        async Task EnglishDialogue()
        {
            await Topic("The RP-07 request");
            var phrase = phase == "en-training" ? "I can show you how to tell what tier a find belongs to." : "Look for the RP-07 in the yard container.";
            Check(HasText(phrase), "The current dialogue reply is in English.");
            Fit("The RP-07 request");
            Fit(phrase);
            if (phase == "en-training")
            {
                Fit("Learn tier recognition");
                await Confirm();
                Check(Skill() && HasText("Skill learned: Tier Recognition."), "The English confirmation announces the learned skill.");
                Fit("Skill learned: Tier Recognition.");
            }
            await ExitDialogue();
            if (phase == "en-dialogue")
                await Journal("Bring it to the trader so he can check it.");
        }

        async Task SameLamp()
        {
            Check(Skill() && state.HeldItemId == "lamp-intact" && state.Expedition == 1 && Grade("lamp-intact") == 2,
                "The controlled copy reopens the original held lamp after applying only the skill from the completed run.");
            await Tap(Key.Q);
            var english = phase == "en-lamp";
            var label = english ? "Folding lamp  ·  Tier 3" : "Складная лампа  ·  Тир 3";
            Check(InspectionText().Contains(label) && InspectionText().Any(text => text ==
                (english ? "The hinge tab is intact. The diffuser sits flush." : "Ушко крепления целое. Рассеиватель прилегает к корпусу.")),
                "The same run, trip and item now show tier 3 while the visible condition stays the same.");
            Fit(label);
            await Tap(Key.Tab);
            Check(Hud().Bag.gameObject.activeSelf && !HasText(label) && File.ReadAllText(slot) == initial,
                "The tier stays out of the bag UI and this comparison does not write the slot.");
        }

        JObject ReadState(bool withRevision)
        {
            var live = typeof(GameState).GetProperty("Snapshot", Members).GetValue(state);
            var stored = JObject.Parse(JsonUtility.ToJson(live));
            if (!withRevision)
            {
                stored.Remove("revision");
                stored.Remove("utcTicks");
            }
            return stored;
        }


        JObject Saved() => Snapshot(slot);
        int Story() => (int)Saved()["story"];
        int Revision() => (int)Saved()["revision"];
        int Grade(string key) => (int)Saved()["world"].Single(item => (string)item["key"] == key)["dirt"];
        bool WorldHas(string key) => Saved()["world"].Any(item => (string)item["key"] == key);
        void Checkpoint(string name) => File.WriteAllText(Path.Combine(folder, name + ".json"), File.ReadAllText(slot));
        bool Skill() => ((JArray)Saved()["learnedSkills"])?.Values<string>().Contains("tier-recognition") == true;
        HomeItem Stock(string key, int trip = 0) => state.Home.Single(item => item.key == key && (trip == 0 || item.expedition == trip));
        int Price(HomeItem item) => state.Quote(item).Price;
        bool Flag(HomeItem item, string name) =>
            (bool)typeof(HomeItem).GetProperty(name, Members).GetValue(Stock(item.key, item.expedition));

        Text[] Labels() => Hud().GetComponentsInChildren<Text>().Where(text => text.isActiveAndEnabled).ToArray();
        bool HasText(string phrase) => Labels().Any(text => text.text.Contains(phrase, StringComparison.OrdinalIgnoreCase));
        GameObject Cracked() => (GameObject)Field(Bench(), "crackedLamp");
        Workbench Bench() => (Workbench)Field(ActiveSession(), "workbench");
        BoxCollider Rail() => (BoxCollider)Field(Bench(), "repairRail");
        GameObject Installed() => (GameObject)Field(Bench(), "repairedLamp");

        void Check(bool success, string message)
        {
            if (!success)
                throw new InvalidOperationException(string.Join("\n", checks.Append("FAILED: " + message)) +
                    $"\nPhase {phase}; mode {Mode()}; trip {state.Expedition}; cash {state.Balance}; " +
                    string.Join(" / ", Labels().Select(text => text.text)));
            checks.Add(message);
        }

        void Fit(string phrase)
        {
            Canvas.ForceUpdateCanvases();
            var label = Labels().First(text => text.text.Contains(phrase, StringComparison.OrdinalIgnoreCase));
            var rect = label.rectTransform.rect;
            layouts.Add(new { text = label.text, width = rect.width, height = rect.height,
                neededWidth = label.preferredWidth, neededHeight = label.preferredHeight });
            Check(rect.width > 0 && label.preferredHeight <= rect.height + 1 &&
                (label.horizontalOverflow == HorizontalWrapMode.Wrap || label.preferredWidth <= rect.width + 1),
                $"Text fits: {phrase}.");
        }

        async Task Journal(string phrase)
        {
            await Tap(Key.J);
            Check(Mode() == "Journal" && HasText(phrase), $"The journal shows {phrase}.");
            Fit(phrase);
            await Tap(Key.J);
        }

        async Task Select(HomeItem item)
        {
            var index = state.Home.ToList().IndexOf(item);
            Check(index >= 0 && Mode() is "Home" or "Trader", $"Stock contains {item.key} from trip {item.expedition}.");
            var current = (int)Field(ActiveSession(), "selection");
            for (var i = 0; i < Math.Abs(index - current); i++)
                await Tap(index > current ? Key.DownArrow : Key.UpArrow);
        }

        async Task OpenOffer(HomeItem item, int? price = null)
        {
            await Select(item);
            await Tap(Key.Enter);
            var offer = (SaleOffer)Field(ActiveSession(), "offer");
            Check(Mode() == "Sale" && offer.Item.Equals(item) &&
                (!price.HasValue || offer.Price == price && HasText($"{price} ₽")), $"The counter opens {item.key} from trip {item.expedition}.");
        }

        async Task SellItem(HomeItem item, int price)
        {
            var cash = state.Balance;
            await OpenOffer(item, price);
            var revision = Revision();
            await Tap(Key.Enter);
            Check(Mode() == "Trader" && !state.Home.Contains(item) && state.Balance == cash + price &&
                Revision() == revision + 1, $"The sale pays {price} RUB once.");
        }

        async Task OpenBench(HomeItem item)
        {
            await Select(item);
            await Tap(Key.B);
            Check(Mode() == "Bench" && ((HomeItem)Field(ActiveSession(), "benchItem")).Equals(item), "The bench opens the intended item.");
            lamp = Bench().transform.Find("SV-04 Intact");
            camera = (Camera)Field(ActiveSession(), "viewCamera");
        }

        async Task Topic(string label)
        {
            await Tap(Key.F);
            Check(Mode() == "Dialogue", "F opens the dialogue.");
            var button = Hud().GetComponentInChildren<TraderDialogueView>().GetComponentsInChildren<Button>()
                .Single(item => item.GetComponentInChildren<Text>().text == label);
            Submit(button);
            await Frames();
        }

        async Task Confirm()
        {
            var button = Hud().GetComponentInChildren<TraderDialogueView>().GetComponentsInChildren<Button>()
                .Single(item => item.name == "Confirm");
            Submit(button);
            await Frames();
        }

        static void Submit(Button target)
        {
            EventSystem.current.SetSelectedGameObject(target.gameObject);
            ExecuteEvents.Execute(target.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
        }

        async Task ExitDialogue()
        {
            await Tap(Key.Escape);
            await Tap(Key.Escape);
            Check(Mode() == "Trader", "Esc returns to the trader stock.");
        }


        async Task At(string name)
        {
            await Wait.Until(() => SceneManager.GetActiveScene().name == name &&
                Object.FindObjectsByType<SearchHud>().Length == 1, because: name);
            await Frames();
        }

        async Task GoTrader()
        {
            await Tap(Key.T);
            await At("Trader");
        }

        async Task BackHome()
        {
            await Tap(Key.E);
            await At("Home");
        }

        async Task Depart(bool second = false)
        {
            await Tap(second ? Key.V : Key.E);
            await At(second ? "SecondYard" : "ContainerSearch");
        }

        async Task GoHome()
        {
            var exit = Field<Transform>(Search(), "exit").position;
            PositionPlayer(exit, exit + Vector3.up * 1.5f + Vector3.forward);
            Cursor.lockState = CursorLockMode.Locked;
            await Tap(Key.E);
            Check(Mode() == "Return", "The yard exit opens the return confirmation.");
            await Tap(Key.Enter);
            await At("Home");
        }

        async Task ClimbIn()
        {
            var rim = Field<Transform>(Search(), "outside");
            Player().Place(rim);
            Cursor.lockState = CursorLockMode.Locked;
            await Tap(Key.E);
            Check(Player().transform.position.z > 0.2f, "E crosses the container rim.");
        }

        async Task Take(string id, bool inspect = false)
        {
            var item = Object.FindObjectsByType<SearchItem>().Single(value => value.Id == id);
            var floor = Field<BoxCollider>(Search(), "containerFloor").bounds;
            var shape = item.GetComponent<BoxCollider>();
            foreach (var distance in new[] { .85f, 1.15f, 1.45f })
            foreach (var degrees in new[] { 0, 90, 180, 270, 45, 135, 225, 315 })
            {
                var target = shape.bounds.center;
                var offset = Quaternion.Euler(0, degrees, 0) * Vector3.back * distance;
                var feet = new Vector3(target.x, floor.max.y + .035f, target.z) + offset;
                if (feet.x < floor.min.x + .32f || feet.x > floor.max.x - .32f ||
                    feet.z < floor.min.z + .32f || feet.z > floor.max.z - .32f)
                    continue;
                PositionPlayer(feet, target);
                await Frames();
                if (Field<SearchItem>(Search(), "aimedItem") != item)
                    continue;

                await MouseAt(Vector2.zero, 1);
                Check(state.HeldItemId == id, $"LMB takes the physical {id}.");
                await Tap(inspect ? Key.Q : Key.Tab);
                await MouseAt(Vector2.zero, 0);
                return;
            }
            throw new InvalidOperationException($"Could not aim at {id}.");
        }

        async Task Pack(int col, int row)
        {
            var id = state.HeldItemId;
            var bag = Hud().Bag;
            if (!bag.gameObject.activeSelf)
                await Tap(Key.Tab);
            var grid = Field<RectTransform>(bag, "grid");
            var pointer = RectTransformUtility.WorldToScreenPoint(null, grid.TransformPoint(
                grid.rect.xMin + (col + .5f) * BagView.CellSize, grid.rect.yMax - (row + .5f) * BagView.CellSize, 0f));
            await MouseAt(pointer, 0);
            await MouseAt(pointer, 1);
            await MouseAt(pointer, 0);
            Check(state.Bag.TryGetPlacement(id, out var placement) && placement.Column == col && placement.Row == row,
                $"The bag stores {id} in the selected cells.");
            await Tap(Key.Tab);
        }

        async Task WalkTo(Vector3 target)
        {
            var player = Player();
            var start = player.transform.position;
            var direction = Vector3.ProjectOnPlane(target - start, Vector3.up);
            PositionPlayer(start, start + direction + Vector3.up * CameraHeight());
            InputSystem.QueueStateEvent(keys, new KeyboardState(Key.W));
            var initialTime = Time.realtimeSinceStartupAsDouble;
            await Wait.Until(() => Vector3.Dot(target - player.transform.position, direction.normalized) <= .20f ||
                Time.realtimeSinceStartupAsDouble - initialTime > 4, because: "walking to " + target);
            InputSystem.QueueStateEvent(keys, new KeyboardState());
            await Frames();
            Check(Vector3.Distance(Vector3.ProjectOnPlane(target - player.transform.position, Vector3.up), Vector3.zero) < .65f,
                $"The player can walk to {target} from {start}.");
        }

        async Task Tap(Key key)
        {
            keys.MakeCurrent();
            InputSystem.QueueStateEvent(keys, new KeyboardState(key));
            var deadline = Time.realtimeSinceStartupAsDouble + 1;
            await Wait.Until(() => keys[key].isPressed || Time.realtimeSinceStartupAsDouble >= deadline,
                because: $"receiving virtual {key}");
            if (!keys[key].isPressed)
                throw new InvalidOperationException($"Virtual keyboard did not receive {key} (focus={Application.isFocused}).");
            await Frames();
            InputSystem.QueueStateEvent(keys, new KeyboardState());
            await Wait.Until(() => !keys[key].isPressed, because: $"releasing virtual {key}");
            await Frames();
        }

        async Task MouseAt(Vector2 pointer, ushort buttons, Vector2 delta = default)
        {
            mouse.MakeCurrent();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer, buttons = buttons, delta = delta });
            await Frames();
        }

        // Surface probing and virtual mouse contact follow VerifyWashPrice.
        MeshFilter[] Patches() => lamp.GetComponentsInChildren<MeshFilter>()
            .Where(filter => filter.gameObject.name == "Mud patch" && filter.sharedMesh.GetIndexCount(0) > 0).ToArray();
        int Triangles() => Patches().Sum(patch => (int)patch.sharedMesh.GetIndexCount(0) / 3);
        Vector2 ScreenPoint(Vector3 world) => camera.WorldToScreenPoint(world);

        Vector2 VisiblePoint()
        {
            var colliders = lamp.GetComponentsInChildren<MeshCollider>();
            Physics.SyncTransforms();
            foreach (var patch in Patches())
            {
                var vertices = patch.sharedMesh.vertices;
                var triangles = patch.sharedMesh.triangles;
                for (var i = 0; i < triangles.Length; i += 6)
                {
                    var first = triangles[i];
                    var center = patch.transform.TransformPoint((vertices[first] + vertices[first + 2]) * 0.5f);
                    var point = ScreenPoint(center);
                    if (!camera.pixelRect.Contains(point))
                        continue;
                    var ray = camera.ScreenPointToRay(point);
                    var surface = colliders.Select(collider => collider.Raycast(ray, out var hit, camera.farClipPlane) ? hit : default)
                        .Where(hit => hit.collider != null).OrderBy(hit => hit.distance).FirstOrDefault();
                    if (surface.collider != null && surface.collider.transform.parent == patch.transform.parent &&
                        Vector3.Distance(center, surface.point) < 0.011f)
                        return point;
                }
            }
            throw new InvalidOperationException("The lamp has no accessible dirt cell.");
        }

        async Task Contact(Vector2 point)
        {
            await MouseAt(point, 1);
            await MouseAt(point, 0);
        }

        async Task WipeUntilDone()
        {
            for (var i = 0; i < 50 && Triangles() > 0; i++)
            {
                var before = Triangles();
                Vector2 point;
                try { point = VisiblePoint(); }
                catch (InvalidOperationException)
                {
                    await MouseAt(camera.pixelRect.center, 2, new Vector2(82f, 0f));
                    await MouseAt(camera.pixelRect.center, 0);
                    continue;
                }
                await Contact(point);
                if (state.Error != null)
                    return;
                if (Triangles() >= before)
                    throw new InvalidOperationException("The wipe did not remove a dirt cell.");
            }
        }

        // Mount probing and drag follow VerifyLampInstallation.
        async Task<Vector2> SelectRail(HomeItem required)
        {
            var hit = typeof(Workbench).GetMethod("PointsAtDamagedMount", Members);
            for (var turn = 0; turn < 8; turn++)
            {
                foreach (var name in new[] { "Mount_Upper_Fragment", "Mount_Lower_Fragment", "Shade_Pivot.001" })
                {
                    var center = ScreenPoint(Cracked().GetComponentsInChildren<Renderer>().Single(renderer => renderer.name == name).bounds.center);
                    for (var x = -12; x <= 12; x += 3)
                    for (var y = -12; y <= 12; y += 3)
                    {
                        var point = center + new Vector2(x, y);
                        if (!(bool)hit.Invoke(Bench(), new object[] { camera, point }))
                            continue;
                        await Contact(point);
                        await Tap(Key.R);
                        var candidates = (List<HomeItem>)Field(ActiveSession(), "railCandidates");
                        var index = candidates.IndexOf(required);
                        Check(index >= 0, "The collected straight rail appears in the parts list.");
                        var current = (int)Field(ActiveSession(), "railSelection");
                        for (var i = 0; i < Math.Abs(index - current); i++)
                            await Tap(index > current ? Key.DownArrow : Key.UpArrow);
                        await Tap(Key.Enter);
                        Check(Field(ActiveSession(), "selectedRail") is HomeItem selected && selected.Equals(required) &&
                            Rail().gameObject.activeInHierarchy, "The selected straight rail is selected via the parts list.");
                        return point;
                    }
                }
                await MouseAt(camera.pixelRect.center, 2, new Vector2(82f, 0f));
                await MouseAt(camera.pixelRect.center, 0);
            }
            throw new InvalidOperationException("No visible mount fragment in a full rotation.");
        }

        async Task Grab(Vector2 target)
        {
            await MouseAt(ScreenPoint(Rail().transform.position), 1);
            await MouseAt(target, 1);
        }
    
    }

    private static float CameraHeight() => Player().ViewCamera.transform.position.y - Player().transform.position.y;
    private static void PositionPlayer(Vector3 feet, Vector3 target)
    {
        var marker = new GameObject("Verification waypoint");
        marker.transform.SetPositionAndRotation(feet, Quaternion.LookRotation(target - feet - Vector3.up * CameraHeight()));
        Player().Place(marker.transform);
        Object.Destroy(marker);
    }

    private static string[] InspectionText() =>
        Hud().GetComponentInChildren<ItemInspectionView>()?.GetComponentsInChildren<Text>()
            .Select(t => t.text).ToArray() ?? Array.Empty<string>();
    private static SearchHud Hud() => Object.FindObjectsByType<SearchHud>().Single();
    private static SearchPlayer Player() => Object.FindAnyObjectByType<SearchPlayer>();
    private static SearchSession Search() => Object.FindAnyObjectByType<SearchSession>();
    private static string Mode()
    {
        var session = Object.FindAnyObjectByType<SettlementSession>();
        return Field<object>(session != null ? (object)session : Search(), "mode").ToString();
    }

    private static T Field<T>(object target, string name) => (T)target.GetType().GetField(name, Members).GetValue(target);

    private static JObject Snapshot(string path) => Payload(File.ReadAllText(path));
    private static JObject Payload(string bytes) => JObject.Parse((string)JObject.Parse(bytes)["payload"]);
    private static object Field(object value, string name) => value.GetType().GetField(name, Members).GetValue(value);
    private static SettlementSession ActiveSession() => Object.FindObjectsByType<SettlementSession>()
        .FirstOrDefault(session => Field(session, "scenes") is object coordinator &&
            (bool)coordinator.GetType().GetProperty("HasControl", Members).GetValue(coordinator));

    private static async Task Frames()
    {
        var target = Time.frameCount + 4;
        await Wait.Until(() => Time.frameCount >= target, because: "game frames advance");
    }
}
