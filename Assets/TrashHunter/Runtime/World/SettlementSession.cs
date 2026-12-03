using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TrashHunter
{
    public sealed class SettlementSession : MonoBehaviour
    {
        private const int VisibleRows = 5;
        private const string QuestId = QuestCatalog.TraderTurntable;
        private const string TurntableOffer = "trader-turntable-offer";
        private enum Mode { Home, Trader, Sale, SaleTable, Pause, Continue, Journal, Bench, BenchParts, Repair, Backpack, Evidence, Dialogue }

        [SerializeField] private Workbench workbench;
        [SerializeField] private CounterDisplay counter;

        private GameState state;
        private LootCatalog catalog;
        private SceneCoordinator scenes;
        private DialogueExecutor dialogue;
        private ExpeditionView view;
        private SearchHud hud;
        private Camera viewCamera;
        private HomeItem benchItem;
        private UiStrings strings;
        private RunLocation location;
        private Mode mode;
        private int selection;
        private SaleOffer offer;
        private readonly List<SaleOffer> tableOffers = new();
        private string receipt;
        private bool reverseEvidence;
        private bool quitting;
        private int dialogueClosedFrame = -1;
        private bool waitForBenchClick;
        private bool pointingAtMount;
        private bool mountFound;
        private readonly List<HomeItem> railCandidates = new();
        private int railSelection;
        private HomeItem? selectedRail;
        private bool draggingRail;
        private bool railFitsMount;

        private bool AtTrader => location == RunLocation.Trader;
        private string Title => strings.Get(AtTrader ? "trader.title" : "home.title");

        internal void Initialize(GameState gameState, LootCatalog lootCatalog, SceneCoordinator coordinator,
            RunLocation sceneLocation, PlayerPose spawn, SearchPlayer player, SearchHud searchHud,
            DialogueExecutor dialogueExecutor)
        {
            state = gameState;
            catalog = lootCatalog;
            scenes = coordinator;
            dialogue = dialogueExecutor;
            location = sceneLocation;
            hud = searchHud;
            view = hud.Expedition;
            viewCamera = player.ViewCamera;
            strings = new UiStrings();
            player.Restore(spawn);
            workbench?.FrameStock(viewCamera);
            counter?.Frame(viewCamera);
            hud.Show(string.Empty, string.Empty, false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Application.wantsToQuit += SaveBeforeQuit;

            if (state.ResumePending)
            {
                mode = Mode.Continue;
                view.Show(strings.Get("continue.title"), Title, string.Empty,
                    strings.Get("continue.actions"), state.RecoveryNotice);
            }
            else
                ShowStock();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (scenes == null || !scenes.HasControl || keyboard == null || Time.frameCount == dialogueClosedFrame)
                return;

            var confirm = keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame;
            var cancel = keyboard.escapeKey.wasPressedThisFrame;
            switch (mode)
            {
                case Mode.Continue:
                    if (confirm)
                    {
                        state.AcknowledgeResume();
                        ShowStock();
                    }
                    else if (cancel)
                        Application.Quit();
                    break;
                case Mode.Pause:
                    if (cancel || confirm)
                        ShowStock();
                    else if (keyboard.qKey.wasPressedThisFrame && SaveBeforeQuit())
                        Application.Quit();
                    break;
                case Mode.Dialogue:
                    if (cancel)
                        hud.TraderDialogue.Back();
                    else if (keyboard.pageUpKey.wasPressedThisFrame)
                        hud.TraderDialogue.ScrollReply(1);
                    else if (keyboard.pageDownKey.wasPressedThisFrame)
                        hud.TraderDialogue.ScrollReply(-1);
                    break;
                case Mode.Journal:
                    hud.Journal.HandleKeys(keyboard);
                    break;
                case Mode.Evidence:
                    if (cancel || keyboard.qKey.wasPressedThisFrame)
                        ShowStock();
                    else if (confirm)
                        StudyRecording();
                    else if (keyboard.rKey.wasPressedThisFrame && state.Story.Evidence(state.Home[selection].key)?.Back != null)
                    {
                        reverseEvidence = !reverseEvidence;
                        ShowEvidence();
                    }
                    break;
                case Mode.Bench:
                    if (cancel)
                        ShowStock();
                    else
                        UpdateBench(keyboard);
                    break;
                case Mode.BenchParts:
                    if (cancel)
                    {
                        mode = Mode.Bench;
                        ShowBench();
                    }
                    else
                        UpdateRailSelection(keyboard, confirm);
                    break;
                case Mode.Repair:
                    if (cancel)
                        ShowSale();
                    else if (confirm && state.Balance >= state.Trade.RepairPrice(offer.Item))
                    {
                        if (state.Trade.Repair(offer.Item))
                        {
                            offer = state.Trade.Quote(offer.Item);
                            ShowSale(strings.Get($"item.{offer.Item.key}.repairReturned"));
                        }
                        else
                            ShowRepair(state.Error != null);
                    }
                    break;
                case Mode.Backpack:
                    if (cancel)
                        ShowStock();
                    else if (confirm && state.Balance >= TradeCounter.BackpackPrice)
                    {
                        if (state.Trade.BuyBackpack())
                        {
                            receipt = strings.Get("backpack.bought");
                            ShowStock();
                        }
                        else
                            ShowBackpack(state.Error != null);
                    }
                    break;
                case Mode.SaleTable:
                    if (cancel)
                        CancelTableSale();
                    break;
                case Mode.Sale:
                    if (cancel)
                        ShowStock();
                    else if (confirm && state.Trade.SaleBlock(offer.Item) == null)
                    {
                        if (state.Trade.Sell(offer))
                        {
                            receipt = $"{ItemLabel(offer.Item)}  +{offer.Price} ₽";
                            ShowStock();
                        }
                        else
                        {
                            offer = state.Trade.Quote(offer.Item);
                            if (offer.Price > 0)
                                ShowSale();
                            else
                                ShowStock();
                        }
                    }
                    else if (keyboard.qKey.wasPressedThisFrame && state.Story.Evidence(offer.Item.key) != null)
                        BeginStockInspection();
                    else if (keyboard.mKey.wasPressedThisFrame && state.Trade.RepairPrice(offer.Item) > 0)
                        ShowRepair();
                    break;
                default:
                    UpdateStock(keyboard, confirm, cancel);
                    break;
            }
        }

        private void LateUpdate()
        {
            if (hud != null)
                hud.UpdateGoals(state, strings, scenes.HasControl &&
                    mode is Mode.Home or Mode.Trader or Mode.Evidence or Mode.Bench);
        }

        private void UpdateStock(Keyboard keyboard, bool confirm, bool cancel)
        {
            if (cancel)
                Pause();
            else if (keyboard.f5Key.wasPressedThisFrame)
            {
                if (!scenes.SaveAndTravel(state.Save))
                    ShowStock();
            }
            else if (AtTrader && keyboard.fKey.wasPressedThisFrame)
                OpenDialogue();
            else if (keyboard.jKey.wasPressedThisFrame)
                ShowJournal();
            else if (AtTrader && !state.HasBackpack && keyboard.kKey.wasPressedThisFrame)
                ShowBackpack();
            else if (AtTrader && keyboard.eKey.wasPressedThisFrame)
                Travel(RunLocation.Home);
            else if (!AtTrader && keyboard.tKey.wasPressedThisFrame)
                Travel(RunLocation.Trader);
            else if (!AtTrader && keyboard.eKey.wasPressedThisFrame)
                scenes.Depart();
            else if (!AtTrader && keyboard.vKey.wasPressedThisFrame && state.CanVisitSecondYard)
                scenes.Depart(secondYard: true);
            else if (!AtTrader && CanUseBench && (keyboard.bKey.wasPressedThisFrame || ClickedBench()))
            {
                benchItem = state.Home[selection];
                waitForBenchClick = Mouse.current?.leftButton.isPressed == true;
                mode = Mode.Bench;
                workbench.Focus(viewCamera);
                ShowBench();
            }
            else if (state.Home.Count > 0)
            {
                if (AtTrader && keyboard.qKey.wasPressedThisFrame && state.Story.Evidence(state.Home[selection].key) != null)
                {
                    BeginStockInspection();
                    return;
                }
                if (keyboard.upArrowKey.wasPressedThisFrame)
                    selection--;
                else if (keyboard.downArrowKey.wasPressedThisFrame)
                    selection++;
                else if (AtTrader && (confirm || ClickedCounter()))
                {
                    offer = state.Trade.Quote(state.Home[selection]);
                    ShowSale();
                    return;
                }
                else
                    return;

                ShowStock();
            }
        }

        private bool ClickedCounter()
        {
            var mouse = Mouse.current;
            return counter != null && mouse != null && mouse.leftButton.wasPressedThisFrame &&
                counter.IsPointedAt(viewCamera, mouse.position.ReadValue());
        }

        private bool CanUseBench => workbench != null && state.Home.Count > 0 &&
            catalog[state.Home[selection].key].benchCheck != BenchCheck.None;

        private bool ClickedBench()
        {
            var mouse = Mouse.current;
            return mouse != null && mouse.leftButton.wasPressedThisFrame &&
                workbench.IsPointedAt(viewCamera, mouse.position.ReadValue());
        }

        private void UpdateBench(Keyboard keyboard)
        {
            var entry = catalog[benchItem.key];
            if (Mouse.current?.leftButton.isPressed != true)
                waitForBenchClick = false;
            if (draggingRail)
            {
                UpdateRailDrag(Mouse.current);
                return;
            }
            if (workbench.HasManualWash && UpdateManualWash())
                return;

            if (benchItem.IsDirty && !workbench.HasManualWash && keyboard.wKey.wasPressedThisFrame)
                ApplyWork(HomeWork.Dirty);
            else if (CanDiagnose(benchItem, entry) && keyboard.dKey.wasPressedThisFrame)
                ApplyWork(HomeWork.Diagnosed);
            else if (NeedsRepair(benchItem, entry))
                UpdateMountSearch(keyboard, entry);
        }

        private bool UpdateManualWash()
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.isPressed || mouse.rightButton.isPressed)
            {
                workbench.EndWashingStroke();
                if (mouse?.rightButton.isPressed == true)
                    workbench.RotateLamp(mouse.delta.ReadValue().x);
                return false;
            }

            if (waitForBenchClick)
                return false;

            if (!workbench.Wash(viewCamera, mouse.position.ReadValue(), mouse.leftButton.wasPressedThisFrame))
                return false;

            if (!state.TreatHomeItem(benchItem, HomeWork.Dirty))
                workbench.RestoreFinalContact();
            ShowBench();
            return true;
        }

        private void UpdateMountSearch(Keyboard keyboard, LootCatalog.Entry entry)
        {
            if (mountFound && keyboard.rKey.wasPressedThisFrame)
            {
                railCandidates.Clear();
                foreach (var item in state.Home)
                {
                    if (item.key == "strip-a" || item.key == entry.repairPart)
                        railCandidates.Add(item);
                }

                if (railCandidates.Count > 0)
                {
                    railSelection = Mathf.Max(0, selectedRail.HasValue ? railCandidates.IndexOf(selectedRail.Value) : 0);
                    mode = Mode.BenchParts;
                    workbench.ShowRepairRail(false);
                    hud.Inspection.Hide();
                    hud.Show(string.Empty, string.Empty, false);
                    hud.ShowError(null);
                    ShowRails();
                }
                else
                    ShowBench("bench.noRails");
                return;
            }

            var mouse = Mouse.current;
            if (mouse?.rightButton.isPressed == true)
                workbench.RotateLamp(mouse.delta.ReadValue().x);
            else if (selectedRail.HasValue && mouse != null && !waitForBenchClick &&
                mouse.leftButton.wasPressedThisFrame &&
                workbench.GrabRepairRail(viewCamera, mouse.position.ReadValue()))
            {
                draggingRail = true;
                ShowBench();
                return;
            }

            var pointed = !mountFound && mouse != null && !mouse.rightButton.isPressed &&
                workbench.PointsAtDamagedMount(viewCamera, mouse.position.ReadValue());
            if (pointed && !waitForBenchClick && mouse.leftButton.wasPressedThisFrame)
            {
                mountFound = true;
                pointed = false;
            }
            else if (pointed == pointingAtMount)
                return;

            pointingAtMount = pointed;
            ShowBench();
        }

        private void UpdateRailDrag(Mouse mouse)
        {
            var fits = mouse != null && workbench.MoveRepairRail(viewCamera, mouse.position.ReadValue());
            if (mouse != null && mouse.leftButton.isPressed && !mouse.leftButton.wasReleasedThisFrame)
            {
                if (fits != railFitsMount)
                {
                    railFitsMount = fits;
                    ShowBench();
                }
                return;
            }

            draggingRail = false;
            railFitsMount = false;
            workbench.ResetRepairRail();
            var released = mouse?.leftButton.wasReleasedThisFrame == true;
            if (!released || !fits)
            {
                ShowBench(released ? "bench.railMiss" : null);
                return;
            }

            if (state.InstallLampMount(benchItem, selectedRail.Value))
            {
                selectedRail = null;
                for (var i = 0; i < state.Home.Count; i++)
                {
                    if (state.Home[i].Equals(benchItem))
                    {
                        selection = i;
                        break;
                    }
                }
                ShowBench();
            }
            else if (!state.TryGetHomeItem(selectedRail.Value, out _))
            {
                selectedRail = null;
                ShowBench("bench.railUnavailable");
            }
            else
                ShowBench();
        }

        private void UpdateRailSelection(Keyboard keyboard, bool confirm)
        {
            if (confirm)
            {
                var candidate = railCandidates[railSelection];
                if (candidate.key != catalog[benchItem.key].repairPart || !state.TryGetHomeItem(candidate, out _))
                {
                    ShowRails("bench.railRejected");
                    return;
                }

                selectedRail = candidate;
                mode = Mode.Bench;
                ShowBench();
            }
            else if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
            {
                var step = keyboard.upArrowKey.wasPressedThisFrame ? -1 : 1;
                railSelection = Mathf.Clamp(railSelection + step, 0, railCandidates.Count - 1);
                ShowRails();
            }
        }

        private void ShowRails(string feedback = null)
        {
            var rows = new StringBuilder();
            var first = Mathf.Clamp(railSelection - VisibleRows / 2, 0, Mathf.Max(0, railCandidates.Count - VisibleRows));
            for (var i = first; i < Mathf.Min(first + VisibleRows, railCandidates.Count); i++)
            {
                var item = railCandidates[i];
                var condition = strings.Get($"item.{item.key}.saleCondition", catalog[item.key].condition);
                var label = $"{ItemLabel(item)} · {condition}";
                rows.AppendLine(i == railSelection ? $"<color=#F0C776>›  {label}</color>" : $"    {label}");
            }

            view.Show(strings.Get("bench.chooseRail"), ItemLabel(benchItem), rows.ToString().TrimEnd(),
                strings.Get("bench.railControls"), feedback == null ? null : strings.Get(feedback),
                isWarning: feedback != null, homeStock: true);
        }

        private void ApplyWork(HomeWork operation)
        {
            state.TreatHomeItem(benchItem, operation);
            ShowBench();
        }

        private void ShowBench(string notice = null)
        {
            if (!state.TryGetHomeItem(benchItem, out benchItem))
            {
                ShowStock();
                return;
            }

            var entry = catalog[benchItem.key];
            workbench.Show(benchItem);
            workbench.ShowRepairRail(selectedRail.HasValue && NeedsRepair(benchItem, entry));
            view.Hide();
            hud.Inspection.Show(ItemLabel(benchItem), Describe(benchItem, entry, entry.condition, true), twoLines: true);
            var keys = new StringBuilder();
            if (workbench.HasManualWash)
                keys.AppendLine(strings.Get("bench.manualWash"));
            else if (benchItem.IsDirty)
                keys.AppendLine(strings.Get("bench.wash"));
            if (CanDiagnose(benchItem, entry))
                keys.AppendLine(strings.Get("bench.diagnose"));
            var hint = string.Empty;
            if (NeedsRepair(benchItem, entry))
            {
                if (selectedRail.HasValue)
                {
                    if (!draggingRail)
                        keys.AppendLine(strings.Get("bench.railOptions"));
                    keys.AppendLine(strings.Get(draggingRail ? "bench.railRelease" : "bench.railDrag"));
                }
                else
                {
                    keys.AppendLine(strings.Get("bench.rotate"));
                    keys.AppendLine(strings.Get(mountFound ? "bench.pickRail" : "bench.findMount"));
                }
                if (notice != null)
                    hint = strings.Get(notice);
                else if (railFitsMount)
                    hint = strings.Get("bench.railAligned");
                else if (selectedRail.HasValue)
                    hint = string.Format(strings.Get("bench.railSelected"), ItemLabel(selectedRail.Value));
                else if (mountFound)
                    hint = strings.Get("bench.mountFound");
                else if (pointingAtMount)
                    hint = strings.Get("bench.mountTarget");
            }
            keys.Append(strings.Get("bench.close"));
            hud.Show(hint, keys.ToString(), false);
            hud.ShowError(state.Error == null ? null : strings.Get("bench.saveFailed"));
        }

        private static bool CanDiagnose(HomeItem item, LootCatalog.Entry entry) =>
            !item.IsDiagnosed && entry.benchCheck is BenchCheck.Working or BenchCheck.LampHinge;

        private static bool NeedsRepair(HomeItem item, LootCatalog.Entry entry) =>
            item.IsDiagnosed && !item.IsRepaired && entry.benchCheck == BenchCheck.LampHinge;

        private string Describe(HomeItem item, LootCatalog.Entry entry, string fallback, bool atBench)
        {
            if (item.IsRepaired && entry.specialistFee > 0)
                return strings.Get($"item.{item.key}.repairCondition", entry.specialistCondition);

            var visible = item.IsRepaired ? strings.Get("bench.repaired", fallback)
                : strings.Get($"item.{item.key}.{(atBench ? "condition" : "saleCondition")}", fallback);
            if (item.IsDirty)
                return $"{visible}\n{strings.Get(item.IsDiagnosed ? "bench.dirtyWorking" : "bench.dirty")}";
            if (item.IsDiagnosed)
            {
                var status = NeedsRepair(item, entry) ? "bench.broken" : "bench.working";
                return $"{visible}\n{strings.Get(status)}";
            }

            return atBench && entry.benchCheck == BenchCheck.Specialist
                ? $"{visible}\n{strings.Get("bench.specialist")}" : visible;
        }

        private void OpenDialogue()
        {
            mode = Mode.Dialogue;
            view.Hide();
            var window = hud.TraderDialogue;
            var topics = new List<(string Label, System.Action Choose)>
            {
                (strings.Get("dialogue.sale"), BeginSale)
            };
            AddLesson(TraderLesson.Selling, "dialogue.trade");
            AddLesson(TraderLesson.Carrying, "dialogue.backpack");
            topics.Add((strings.Get("dialogue.trader.turntable"), () => ShowTurntableReply()));
            foreach (var topic in dialogue.StoryTopics())
                topics.Add((strings.Get(topic.textKey), () => ShowStoryReply(topic)));
            window.Open(Title, strings.Get("dialogue.trader.end"), strings.Get("dialogue.trader.keys"),
                () => ShowStock(), topics, () => counter?.Hide());

            void AddLesson(TraderLesson lesson, string key)
            {
                if (state.HasReadTraderLesson(lesson))
                    return;

                var question = strings.Get(key + ".question");
                topics.Add((question, () =>
                {
                    var message = strings.Get(key + ".reply");
                    var saved = state.TryReadTraderLesson(lesson);
                    if (!saved)
                        message += $"\n\n{strings.Get("dialogue.lesson.saveFailed")}";
                    window.ShowReply(question, message, strings.Get("dialogue.trader.back"),
                        onBack: saved ? OpenDialogue : null);
                }));
            }
        }

        private void ShowTurntableReply(string failure = null)
        {
            counter?.Hide();
            var question = strings.Get("dialogue.trader.turntable");
            var back = strings.Get("dialogue.trader.back");
            var window = hud.TraderDialogue;
            var available = dialogue.FindVisibleTopic(TurntableOffer);
            if (available != null)
            {
                window.ShowReply(question, WithFailure(strings.Get(available.replyKey)), back,
                    (strings.Get("dialogue.turntable.accept"), () => Confirm(() => dialogue.TrySelect(available.id))));
            }
            else if (!state.Quests.TryGetProgress(QuestId, out var step))
                window.ShowReply(question, WithFailure(strings.Get("dialogue.turntable.beforeSale")), back);
            else if (string.IsNullOrEmpty(step))
                ShowRecognitionTraining();
            else if (TryGetTurntable(out var item, out var itemStep))
            {
                counter?.Show(item);
                var message = $"{ItemLabel(item)}\n{strings.Get("quest.presentDetail")}";
                window.ShowReply(question, WithFailure(message), back,
                    (strings.Get("dialogue.turntable.present"), () => Confirm(() => state.Trade.Present(QuestId, itemStep, item))));
            }
            else
                window.ShowReply(question, WithFailure(strings.Get("dialogue.turntable.active")), back);

            string WithFailure(string message) => failure == null ? message : $"{message}\n\n{strings.Get(failure)}";

            void Confirm(System.Func<bool> execute)
            {
                if (execute())
                    ShowTurntableReply();
                else
                    ShowTurntableReply(state.Error == null ? null : "dialogue.turntable.saveFailed");
            }
        }

        private void ShowRecognitionTraining(bool saveFailed = false)
        {
            var skill = SkillDefinition.TierRecognition;
            var result = strings.Get("quest.result");
            var question = strings.Get("dialogue.trader.turntable");
            var back = strings.Get("dialogue.trader.back");
            var window = hud.TraderDialogue;
            if (state.HasLearnedSkill(skill.Id))
            {
                window.ShowReply(question, $"{result}\n\n{strings.Get("skill.recognition.learned")}", back);
                return;
            }

            var offer = $"{result}\n\n{strings.Get("skill.recognition.offer")}";
            if (saveFailed)
                offer += $"\n\n{strings.Get("skill.recognition.saveFailed")}";
            window.ShowReply(question, offer, back, (strings.Get("skill.recognition.confirm"), () =>
            {
                var saved = state.TryLearnSkill(skill);
                ShowRecognitionTraining(!saved && state.Error != null);
            }));
        }

        private bool TryGetTurntable(out HomeItem item, out string step)
        {
            if (state.Home.Count > 0 &&
                state.Quests.TryGetPresentationStep(QuestId, state.Home[selection], out step))
            {
                item = state.Home[selection];
                return true;
            }

            foreach (var candidate in state.Home)
            {
                if (!state.Quests.TryGetPresentationStep(QuestId, candidate, out step))
                    continue;

                item = candidate;
                return true;
            }

            item = default;
            step = null;
            return false;
        }

        private void ShowJournal()
        {
            mode = Mode.Journal;
            view.Hide();
            hud.Journal.Open(state.ReadJournal(), strings, () => ShowStock());
        }

        private void ShowStoryReply(DialogueTopic topic, bool saveFailed = false)
        {
            var window = hud.TraderDialogue;
            var question = strings.Get(topic.textKey);
            var back = strings.Get("dialogue.trader.back");
            if (topic.IsComplete(state))
            {
                window.ShowReply(question, strings.Get(topic.replyKey), back);
                return;
            }

            var details = string.Join("\n", System.Array.ConvertAll(topic.Details, fact => strings.Get(fact.textKey)));
            if (saveFailed)
                details += $"\n\n{strings.Get(topic.failureKey)}";
            window.ShowReply(question, details, back,
                (strings.Get(topic.confirmKey), () =>
                {
                    var saved = dialogue.TrySelect(topic.id);
                    ShowStoryReply(topic, !saved && state.Error != null);
                }));
        }

        private void BeginStockInspection()
        {
            mode = Mode.Evidence;
            reverseEvidence = false;
            view.gameObject.SetActive(false);
            counter?.Show(state.Home[selection]);
            ShowEvidence();
        }

        private void ShowEvidence()
        {
            var item = state.Home[selection];
            var evidence = state.Story.Evidence(item.key);
            counter?.Inspect(viewCamera, evidence, reverseEvidence);
            state.ReadStockEvidence(item, reverseEvidence);
            var entry = catalog[item.key];
            var condition = item.IsRepaired ? Describe(item, entry, entry.condition, false) : null;
            hud.Inspection.ShowEvidence(state, strings, ItemLabel(item), item.key, evidence.FactOn(reverseEvidence), condition);
            var controls = evidence.Back != null ? strings.Get("story.stockTagControls") : strings.Get("story.stockInspect");
            if (state.AvailableStockRecording(item) != null)
                controls = $"{strings.Get("story.studyRecording")}     {controls}";
            hud.Show(string.Empty, controls, false);
        }

        private void StudyRecording()
        {
            var item = state.Home[selection];
            if (!state.TryStudyStockRecording(item, out var recording))
            {
                if (recording != null)
                    hud.ShowError(strings.Get("story.recordingSaveFailed"));
                return;
            }

            hud.ShowError(null);
            hud.Inspection.Show(ItemLabel(item), strings.Get(recording.textKey), twoLines: true);
            hud.Show(string.Empty, strings.Get("story.stockInspect"), false);
        }

        private void Travel(RunLocation destination)
        {
            if (!scenes.SaveAndTravel(() => state.TravelBetweenSettlements(destination)))
                ShowStock();
        }

        internal void ShowStock(string error = null)
        {
            CloseTableSale();
            hud.Journal.Hide();
            CloseBench();
            CloseDialogue();
            if (mode == Mode.Evidence)
            {
                hud.Inspection.Hide();
                hud.ShowError(null);
                hud.Show(string.Empty, string.Empty, false);
            }
            counter?.Hide();
            mode = AtTrader ? Mode.Trader : Mode.Home;
            var count = state.Home.Count;
            selection = Mathf.Clamp(selection, 0, Mathf.Max(0, count - 1));
            var first = Mathf.Clamp(selection - VisibleRows / 2, 0, Mathf.Max(0, count - VisibleRows));
            var rows = new StringBuilder();
            for (var i = first; i < Mathf.Min(first + VisibleRows, count); i++)
            {
                var label = StockLabel(state.Home[i]);
                rows.AppendLine(i == selection ? $"<color=#F0C776>›  {label}</color>" : $"    {label}");
            }

            var details = count == 0 ? strings.Get("home.empty") : rows.ToString().TrimEnd();
            var keys = strings.Get(AtTrader ? "trader.actions" : "home.actions");
            if (AtTrader && !state.HasBackpack)
                keys = $"{strings.Get("backpack.open")}     {keys}";
            keys = $"{strings.Get("journal.open")}     {keys}";
            if (state.AtHome)
            {
                keys = state.CanVisitSecondYard
                    ? $"{strings.Get("story.firstYardKey")}     {strings.Get("story.yardKey")}\n{keys}"
                    : $"{strings.Get("home.depart")}     {keys}";
            }
            if (AtTrader && count > 0)
            {
                var trade = strings.Get("trader.offer");
                if (state.Story.Evidence(state.Home[selection].key) != null)
                    trade += $"     {strings.Get("story.inspectKey")}";
                keys = $"{trade}\n{keys}";
            }
            else if (!AtTrader && count > 0)
            {
                var stockActions = count > 1 ? strings.Get("home.browse") : string.Empty;
                if (CanUseBench)
                    stockActions = string.IsNullOrEmpty(stockActions) ? strings.Get("bench.open")
                        : $"{stockActions}     {strings.Get("bench.open")}";
                if (!string.IsNullOrEmpty(stockActions))
                    keys = $"{stockActions}\n{keys}";
            }
            error ??= state.Error;
            view.Show(Title, BalanceLabel(), details, keys,
                error ?? receipt, error != null, homeStock: workbench != null || counter != null);
        }

        private string StockLabel(HomeItem item)
        {
            var label = ItemLabel(item);
            var entry = catalog[item.key];
            var feature = item.IsDirty ? "bench.stockDirty" : item.IsRepaired
                ? (entry.specialistFee > 0 ? $"item.{item.key}.repairStock" : "bench.stockRepaired")
                : entry.benchCheck == BenchCheck.LampHinge ? "bench.stockDamaged" : null;
            return feature == null ? label : $"{label} · {strings.Get(feature)}";
        }

        private string ItemLabel(HomeItem item)
        {
            var name = strings.ItemName(item.key, catalog[item.key].Definition.Name);
            if (item.IsRepaired)
                name = strings.Get($"item.{item.key}.repairedName", name);
            return string.Format(strings.Get("stock.item"), name, item.expedition);
        }

        private void BeginSale()
        {
            if (state.Home.Count == 0)
            {
                hud.TraderDialogue.ShowReply(strings.Get("dialogue.sale"), strings.Get("home.empty"),
                    strings.Get("dialogue.trader.back"));
                return;
            }

            CloseDialogue();
            mode = Mode.SaleTable;
            tableOffers.Clear();
            var items = new List<SaleTableView.Item>();
            foreach (var item in state.Home)
            {
                var quote = state.Trade.Quote(item);
                var block = state.Trade.SaleBlock(item);
                var info = block != null ? strings.Get(block)
                    : quote.Price <= 0 ? strings.Get("sale.table.unsellable")
                    : Describe(item, catalog[item.key], quote.Condition, false);
                items.Add(new SaleTableView.Item(quote, ItemLabel(item), info, block == null && quote.Price > 0));
            }

            hud.SaleTable.Open(strings, items, BalanceLabel(), MoveTableItem, ConfirmTableSale, CancelTableSale);
        }

        private void MoveTableItem(SaleOffer quote, bool toTable)
        {
            if (toTable)
                tableOffers.Add(quote);
            else
                tableOffers.Remove(quote);
            counter?.ShowTable(tableOffers);
        }

        private void ConfirmTableSale(long total)
        {
            if (mode != Mode.SaleTable || tableOffers.Count == 0)
                return;
            if (!state.Trade.SellTogether(tableOffers))
            {
                hud.SaleTable.ShowFailure();
                return;
            }

            receipt = string.Format(strings.Get("sale.table.receipt"), total);
            ShowStock();
        }

        private void CancelTableSale()
        {
            CloseTableSale();
            OpenDialogue();
        }

        private void CloseTableSale()
        {
            if (mode != Mode.SaleTable)
                return;
            hud.SaleTable.Hide();
            tableOffers.Clear();
            counter?.Hide();
        }

        private void ShowSale(string message = null)
        {
            mode = Mode.Sale;
            counter?.Show(offer.Item);
            var condition = Describe(offer.Item, catalog[offer.Item.key], offer.Condition, false);
            var saleBlock = state.Trade.SaleBlock(offer.Item);
            var keys = strings.Get(saleBlock == null ? "sale.actions" : "trade.cancel");
            if (state.Story.Evidence(offer.Item.key) != null)
                keys = $"{strings.Get("story.inspectKey")}     {keys}";
            if (state.Trade.RepairPrice(offer.Item) > 0)
                keys = $"{strings.Get("repair.open")}     {keys}";
            var price = saleBlock == null ? $"{offer.Price} ₽" : string.Empty;
            if (saleBlock != null)
                condition = offer.Item.IsRepaired ? $"{condition}\n{strings.Get(saleBlock)}" : strings.Get(saleBlock);
            view.Show(strings.Get("sale.title"), price, $"{ItemLabel(offer.Item)}\n{condition}",
                keys, state.Error ?? message, state.Error != null, homeStock: counter != null);
        }

        private void ShowRepair(bool saveFailed = false)
        {
            var price = state.Trade.RepairPrice(offer.Item);
            if (price <= 0)
            {
                ShowStock();
                return;
            }

            mode = Mode.Repair;
            var enough = state.Balance >= price;
            var message = saveFailed ? strings.Get("trade.saveFailed") :
                enough ? null : strings.Get("trade.insufficient");
            var item = offer.Item;
            view.Show(strings.Get($"item.{item.key}.repairTitle"), $"{price} ₽  ·  {BalanceLabel()}",
                $"{ItemLabel(item)}\n{strings.Get($"item.{item.key}.repairDetail")}",
                strings.Get(enough ? "repair.actions" : "trade.cancel"), message,
                message != null, homeStock: counter != null);
        }

        private void ShowBackpack(bool saveFailed = false)
        {
            mode = Mode.Backpack;
            var enough = state.Balance >= TradeCounter.BackpackPrice;
            var message = saveFailed ? strings.Get("trade.saveFailed") :
                enough ? null : strings.Get("trade.insufficient");
            view.Show(strings.Get("bag.backpack"), $"{TradeCounter.BackpackPrice} ₽  ·  {BalanceLabel()}",
                strings.Get("backpack.detail"), strings.Get(enough ? "backpack.actions" : "trade.cancel"),
                message, message != null, homeStock: counter != null);
        }

        private string BalanceLabel() => string.Format(strings.Get("home.balance"), state.Balance);

        private void CloseBench()
        {
            if (mode is not (Mode.Bench or Mode.BenchParts))
                return;

            mountFound = false;
            pointingAtMount = false;
            selectedRail = null;
            draggingRail = false;
            railFitsMount = false;
            railCandidates.Clear();
            workbench.Close();
            hud.Inspection.Hide();
            hud.Show(string.Empty, string.Empty, false);
            hud.ShowError(null);
        }

        private void CloseDialogue()
        {
            if (mode != Mode.Dialogue)
                return;

            hud.TraderDialogue.Hide();
            dialogueClosedFrame = Time.frameCount;
        }

        private void Pause()
        {
            CloseTableSale();
            hud.Journal.Hide();
            CloseBench();
            CloseDialogue();
            counter?.Hide();
            mode = Mode.Pause;
            view.Show(strings.Get("pause.title"), string.Empty,
                strings.Get(AtTrader ? "pause.trader" : "pause.home"), strings.Get("pause.actions"),
                state.Error, state.Error != null);
        }

        internal void ShowTransition(bool failed, bool departure)
        {
            hud.Journal.Hide();
            if (failed && departure)
                ShowStock(strings.Get("transition.failed"));
            else
                view.Show(strings.Get(failed ? "transition.failed" : "transition.loading"),
                    string.Empty, string.Empty, failed ? strings.Get("transition.actions") : string.Empty);
        }

        private bool SaveBeforeQuit()
        {
            if (quitting || mode == Mode.Continue || !scenes.HasControl)
                return true;

            if (!state.Save())
            {
                Pause();
                return false;
            }

            quitting = true;
            return true;
        }

        private void OnDestroy() => Application.wantsToQuit -= SaveBeforeQuit;
    }
}
