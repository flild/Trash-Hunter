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
        private readonly struct Route
        {
            internal readonly RunLocation Location;
            internal readonly SearchYard Yard;

            internal Route(RunLocation location, SearchYard yard = default)
            {
                Location = location;
                Yard = yard;
            }

            internal bool IsResidential => Location == RunLocation.Search && Yard == SearchYard.Residential;
        }
        private const string TurntableOffer = "trader-turntable-offer";
        private enum Mode { HomeStock, TapeChoice, Trader, Sale, SaleTable, Pause, Continue, Journal, Bench, BenchInspect, BenchDiagnosis, BenchParts, Repair, Backpack, Evidence, Dialogue, Washer, Paint, ResidentialAccess, Cart, Departure, Supplies, Shop, ShopTickets, DebtNotice, DebtCall, Debt, DebtPayment, Defeat, NewGame, HomeWalk, HomePlace, HomeExpansion, BenchExtract, Toolbox, Routes, Workstation, WorkbenchOffer, TraderWalk, PawnshopWalk, RepairShopWalk, RepairShopStock, AppraiserWalk, AppraiserStock, Appraisal }

        [SerializeField] private Workbench workbench;
        [SerializeField] private GameObject[] workbenchFurniture = System.Array.Empty<GameObject>();
        [SerializeField] private BoxCollider workbenchFootprint;
        [SerializeField] private TextMesh workbenchNotice;
        [SerializeField] private HomeWater homeWater;
        [SerializeField] private CounterDisplay counter;
        [SerializeField] private GameObject[] paintCans;
        [SerializeField] private GameObject extinguisher;

        private GameState state;
        private LootCatalog catalog;
        private SceneCoordinator scenes;
        private DialogueExecutor dialogue;
        private ExpeditionView view;
        private SearchHud hud;
        private Camera viewCamera;
        private SearchPlayer player;
        private SprayPaintSurface paintSurface;
        private HomeFixture[] homeFixtures = System.Array.Empty<HomeFixture>();
        private HomeAppliance[] homeAppliances = System.Array.Empty<HomeAppliance>();
        private HomeAppliance aimedAppliance;
        private HomeFixture aimedFixture;
        private HomePlacement homePlacement;
        [SerializeField] private GameObject gasCan;
        [SerializeField] private GameObject lighter;
        private FuelTrail fuel;
        private FoamSpray foamSpray;
        private Transform foamOutlet;
        private SprayColor paintColor;
        private GameObject handCan;
        private PlayerPose freeWalkPose;
        private PlayerPose walkSpawn;
        private HomeWindowShadow windowShadow;
        private bool windowChecked;
        private Vector3 playerCameraOffset;
        private float receiptUntil;
        private HomeItem benchItem;
        private UiStrings strings;
        private RunLocation location;
        private Mode mode;
        private int selection;
        private int supplySelection;
        private int shopSelection;
        private readonly List<HomeItem> shopTickets = new();
        private int ticketSelection;
        private int menuSelection;
        private readonly List<Route> routes = new();
        private bool fullDebtPayment;
        private Route departure;
        private SaleOffer offer;
        private readonly List<SaleOffer> tableOffers = new();
        private bool confirmingOrder;
        private HomeItem repairItem;
        private readonly List<HomeItem> repairCandidates = new();
        private int repairSelection;
        private readonly List<HomeItem> radios = new();
        private int radioSelection;
        private string receipt;
        private bool reverseEvidence;
        private bool quitting;
        private int dialogueClosedFrame = -1;
        private bool waitForBenchClick;
        private BenchDiagnosticTool diagnosticTool;
        private bool pointingAtMount;
        private bool mountFound;
        private readonly List<HomeItem> partCandidates = new();
        private int partSelection;
        private HomeItem? selectedPart;
        private bool draggingPart;
        private bool holdingPartWithKey;
        private bool partFits;
        private readonly List<HomeItem> washerCandidates = new();
        private readonly HashSet<HomeItem> washerSelection = new();
        private int washerCursor;
        private bool washerReadyShown;

        [SerializeField] private Transform traderExit;
        [SerializeField] private Transform traderCounterTop;
        [SerializeField] private Transform traderCounterBase;
        [SerializeField] private Transform dealer;
        [SerializeField] private Transform pawnshopExit;
        [SerializeField] private Transform pawnshopCounter;
        [SerializeField] private Transform repairShopExit;
        [SerializeField] private Transform repairShopBench;
        [SerializeField] private Transform appraiserExit;
        [SerializeField] private Transform appraiserDesk;
        internal bool HasAppraiserSetup => appraiserExit != null && appraiserDesk != null;
        internal bool HasTraderSetup => counter && traderExit && traderCounterTop && traderCounterBase && dealer;
        internal bool HasPawnshopSetup => counter && pawnshopExit != null && pawnshopCounter != null;
        internal bool HasRepairShopSetup => repairShopExit != null && repairShopBench != null;

        internal Transform DealerVisitor
        {
            get
            {
                if (scenes == null || !scenes.HasControl) return null;
                var engaged = location switch
                {
                    RunLocation.Pawnshop => mode == Mode.SaleTable,
                    RunLocation.RepairShop => mode is Mode.RepairShopStock or Mode.Repair,
                    RunLocation.Appraiser => mode is Mode.AppraiserStock or Mode.Appraisal,
                    RunLocation.Home => mode is Mode.Shop or Mode.ShopTickets,
                    RunLocation.Trader => mode is Mode.Trader or Mode.Dialogue or Mode.SaleTable or Mode.Sale
                        or Mode.Repair or Mode.Backpack or Mode.Cart,
                    _ => false
                };
                return engaged ? viewCamera.transform : null;
            }
        }

        internal bool InspectingRadio => mode == Mode.Appraisal;
        internal bool ShowingPawnshopItem => location == RunLocation.Pawnshop && mode == Mode.SaleTable && tableOffers.Count > 0;

        private bool AtTrader => location == RunLocation.Trader;
        private bool AtAppraiser => location == RunLocation.Appraiser;
        private bool AtRepairShop => location == RunLocation.RepairShop;
        private string Title => strings.Get(location switch
        {
            RunLocation.Trader => "trader.title",
            RunLocation.Pawnshop => "pawnshop.title",
            RunLocation.RepairShop => "repairShop.title",
            RunLocation.Appraiser => "appraiser.title",
            _ => "home.title"
        });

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
            this.player = player;
            viewCamera = player.ViewCamera;
            BindIdolView(workbench);
            BindIdolView(counter);
            playerCameraOffset = viewCamera.transform.localPosition;
            freeWalkPose = sceneLocation == RunLocation.Home && state.HasHomePlayerPose ? state.Player : spawn;
            walkSpawn = spawn;
            strings = new UiStrings();
            if (workbenchNotice != null)
                workbenchNotice.text = $"{strings.Get("home.workbenchTitle")}\n{GameState.WorkbenchPrice} ₽";
            if (sceneLocation == RunLocation.Home)
            {
                var fixtures = new List<HomeFixture>();
                foreach (var root in gameObject.scene.GetRootGameObjects())
                    fixtures.AddRange(root.GetComponentsInChildren<HomeFixture>(true));
                homeFixtures = fixtures.ToArray();
                var appliances = new List<HomeAppliance>();
                foreach (var root in gameObject.scene.GetRootGameObjects())
                    appliances.AddRange(root.GetComponentsInChildren<HomeAppliance>());
                ApplyHomeFixtures();
                foreach (var root in gameObject.scene.GetRootGameObjects())
                    if (root.GetComponentInChildren<HomePlacement>() is { } placement) homePlacement = placement;
                homePlacement?.SetRepairedLamp(workbench?.RepairedLamp);
                homePlacement?.ApplyExpansion(state);
                paintSurface = gameObject.AddComponent<SprayPaintSurface>();
                paintSurface.RestoreHome(state, homeFixtures);
                homeAppliances = appliances.ToArray();
                ApplyHomeAppliances();
            }
            player.Restore(spawn);
            if (AtTrader) counter.Frame(viewCamera);
            hud.Show(string.Empty, string.Empty, false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Application.wantsToQuit += SaveBeforeQuit;

            if (state.Defeated)
                ShowDefeat();
            else if (state.ResumePending)
            {
                mode = Mode.Continue;
                view.Show(strings.Get("continue.title"), Title, string.Empty,
                    strings.Get("continue.actions"), state.RecoveryNotice);
            }
            else
            {
                ShowStock();
                if (!state.InDebtCall) ShowArrivalFeedback();
            }
        }

        private void ShowArrivalFeedback()
        {
            if (!state.AtHome) return;
            if (state.BeforeFirstDeparture)
                hud.ShowFeedback(strings.Get("intro.monologue"), false);
            else if (state.Snapshot.medicalAidExpedition == state.Expedition)
                hud.ShowFeedback(string.Format(strings.Get("survival.medicalAid"), state.Snapshot.medicalAidPaid), false);
            else
                hud.ShowFeedback(EventLeadLabel(), false);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (scenes == null || !scenes.HasControl)
            {
                homeWater?.StopJet();
                return;
            }

            if (mode is (Mode.HomeWalk or Mode.TraderWalk or Mode.PawnshopWalk or Mode.RepairShopWalk or Mode.AppraiserWalk) &&
                Cursor.lockState == CursorLockMode.Locked && homeCacheFraming == null && homeWater?.HoldingHose != true &&
                state.TickDebtCall(Time.deltaTime))
            {
                EndFreeWalk();
                state.Save();
                ShowDebtCall();
                return;
            }
            if (location == RunLocation.Home) UpdateWindowShadow();
            if (mode is not (Mode.Pause or Mode.Continue or Mode.DebtNotice or Mode.DebtCall or Mode.Defeat or Mode.NewGame)) state.TickSurvival(Time.deltaTime);
            if (keyboard == null || Time.frameCount == dialogueClosedFrame)
            {
                homeWater?.StopJet();
                return;
            }

            var confirm = keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame;
            var cancel = keyboard.escapeKey.wasPressedThisFrame;
            switch (mode)
            {
                case Mode.Defeat:
                    if (keyboard.nKey.wasPressedThisFrame)
                    {
                        mode = Mode.NewGame;
                        view.Show(strings.Get("debt.newTitle"), string.Empty, strings.Get("debt.newBody"), strings.Get("debt.confirm"));
                    }
                    else if (cancel) Application.Quit();
                    break;
                case Mode.NewGame:
                    if (cancel) ShowDefeat();
                    else if (confirm)
                    {
                        if (state.StartNewRun(replaceDefeated: true))
                        {
                            state.AcknowledgeResume();
                            receipt = null;
                            freeWalkPose = walkSpawn;
                            paintSurface?.ClearHomePaint();
                            homeWater?.ClearRinse();
                            ApplyHomeFixtures();
                            ShowStock();
                        }
                        else view.Show(strings.Get("debt.newTitle"), string.Empty, strings.Get("debt.newBody"), strings.Get("debt.confirm"), state.Error, true);
                    }
                    break;
                case Mode.DebtCall:
                    if (confirm)
                    {
                        state.AdvanceDebtCall();
                        if (state.InDebtCall) ShowDebtCall();
                        else
                        {
                            ShowStock();
                            if (state.Day == Debt.CollectorsReturn) ShowArrivalFeedback();
                        }
                    }
                    break;
                case Mode.DebtNotice:
                    if (cancel)
                        ShowStock();
                    else if (confirm)
                    {
                        if (state.ReadDebtNotice()) ShowDebt();
                        else ShowDebtNotice();
                    }
                    break;
                case Mode.Debt:
                    if (cancel) ShowStock();
                    else if (confirm || keyboard.fKey.wasPressedThisFrame)
                    {
                        fullDebtPayment = keyboard.fKey.wasPressedThisFrame;
                        var amount = fullDebtPayment ? state.Snapshot.debtRemaining : TrashHunter.Debt.Payment(state.Snapshot);
                        if (amount > 0 && state.Balance >= amount)
                        {
                            mode = Mode.DebtPayment;
                            view.Show(strings.Get("debt.payTitle"), BalanceLabel(), string.Format(strings.Get("debt.payBody"), amount), strings.Get("debt.confirm"));
                        }
                        else ShowDebt(strings.Get("debt.noCash"));
                    }
                    break;
                case Mode.DebtPayment:
                    if (cancel) ShowDebt();
                    else if (confirm)
                    {
                        var paid = state.PayDebt(fullDebtPayment);
                        ShowDebt(paid ? strings.Get("debt.paid") : state.Error ?? strings.Get("debt.noCash"));
                    }
                    break;
                case Mode.Paint:
                    UpdatePainting(keyboard);
                    break;
                case Mode.TapeChoice:
                    if (cancel) ShowStock();
                    else if (TryMoveSelection(keyboard, ref tapeSelection, tapes.Count)) ShowTapes();
                    else if (confirm && tapes.Count > 0)
                    {
                        if (state.ChangeTape(tapeDeck, tapes[tapeSelection])) ShowStock();
                        else ShowTapes();
                    }
                    break;
                case Mode.HomeWalk:
                    UpdateHomeWalk(keyboard);
                    break;
                case Mode.TraderWalk:
                case Mode.PawnshopWalk:
                case Mode.AppraiserWalk:
                case Mode.RepairShopWalk:
                    UpdateContactWalk(keyboard);
                    break;
                case Mode.AppraiserStock:
                    if (cancel) ShowStock();
                    else if (TryMoveSelection(keyboard, ref radioSelection, radios.Count)) ShowRadios();
                    else if (confirm && radios.Count > 0 && !radios[radioSelection].seriesChecked) ShowAppraisal();
                    break;
                case Mode.Appraisal:
                    if (cancel) ShowRadios();
                    else if (confirm)
                    {
                        var radio = radios[radioSelection];
                        var fee = state.Trade.SeriesFee(radio);
                        if (fee <= 0 || state.Balance < fee) break;
                        if (state.CheckSeries(radio)) ShowRadios();
                        else ShowAppraisal(true);
                    }
                    break;
                case Mode.RepairShopStock:
                    if (cancel)
                        ShowStock();
                    else if (keyboard.lKey.wasPressedThisFrame && state.CanLearnSkill(SkillDefinition.LampDiagnosis))
                    {
                        var saved = state.TryLearnSkill(SkillDefinition.LampDiagnosis);
                        ShowRepairShopStock(strings.Get(saved ? "skill.lamp.learned" : "skill.recognition.saveFailed"), !saved);
                    }
                    else if (TryMoveSelection(keyboard, ref repairSelection, repairCandidates.Count))
                        ShowRepairShopStock();
                    else if (confirm && repairCandidates.Count > 0)
                    {
                        repairItem = repairCandidates[repairSelection];
                        ShowRepair();
                    }
                    break;
                case Mode.HomeStock:
                    UpdateHomeStock(keyboard, cancel);
                    break;
                case Mode.Routes:
                    if (cancel) ShowStock();
                    else UpdateRoutes(keyboard, confirm);
                    break;
                case Mode.Workstation:
                    if (cancel) ShowStock();
                    else UpdateWorkstation(keyboard, confirm);
                    break;
                case Mode.WorkbenchOffer:
                    if (cancel) ShowStock();
                    else if (confirm && state.Balance >= GameState.WorkbenchPrice)
                        BuyWorkbench();
                    break;
                case Mode.HomePlace:
                    UpdateHomePlacement(keyboard);
                    break;
                case Mode.HomeExpansion:
                    if (cancel) ShowStock();
                    else if (confirm && state.BuyHomeExpansion()) ShowStock();
                    else if (confirm) ShowHomeExpansion();
                    break;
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
                    if (hud.HandleComfort(keyboard))
                        Pause();
                    else if (cancel || confirm)
                        ShowStock();
                    else if (keyboard.qKey.wasPressedThisFrame && SaveBeforeQuit())
                        Application.Quit();
                    break;
                case Mode.Washer:
                    if (cancel)
                        ShowStock();
                    else
                        UpdateWasher(keyboard, confirm);
                    break;
                case Mode.Dialogue:
                    if (cancel)
                        ShowStock();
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
                    else
                    {
                        var inspectionMouse = Mouse.current;
                        var delta = inspectionMouse?.rightButton.isPressed == true ? inspectionMouse.delta.ReadValue() : Vector2.zero;
                        var roll = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
                        counter?.MoveInspection(delta, roll, inspectionMouse?.scroll.ReadValue().y ?? 0f);
                    }
                    break;
                case Mode.Bench:
                    if (cancel && selectedPart.HasValue)
                    {
                        selectedPart = null;
                        draggingPart = false;
                        holdingPartWithKey = false;
                        partFits = false;
                        waitForBenchClick = Mouse.current?.leftButton.isPressed == true;
                        ShowBench();
                    }
                    else if (cancel)
                        ShowStock();
                    else
                        UpdateBench(keyboard);
                    break;
                case Mode.BenchInspect:
                    if (cancel || keyboard.qKey.wasPressedThisFrame)
                    {
                        workbench.EndInspection();
                        homeCacheHold = 0f;
                        ticketStroke = null;
                        waitForBenchClick = Mouse.current?.leftButton.isPressed == true;
                        mode = Mode.Bench;
                        ShowBench();
                    }
                    else
                        UpdateBenchInspection(keyboard);
                    break;
                case Mode.BenchDiagnosis:
                    if (cancel)
                    {
                        workbench.EndPowerDiagnosis();
                        mode = Mode.Bench;
                        waitForBenchClick = Mouse.current?.leftButton.isPressed == true;
                        ShowBench();
                    }
                    else
                        UpdatePowerDiagnosis(keyboard);
                    break;
                case Mode.BenchParts:
                    if (cancel)
                    {
                        mode = Mode.Bench;
                        ShowBench();
                    }
                    else
                        UpdatePartSelection(keyboard, confirm || keyboard.eKey.wasPressedThisFrame);
                    break;
                case Mode.BenchExtract:
                    if (cancel)
                    {
                        mode = Mode.Bench;
                        ShowBench();
                    }
                    else UpdateExtraction(keyboard);
                    break;
                case Mode.Toolbox:
                    if (cancel) ShowStock();
                    else if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
                    {
                        partSelection = Mathf.Clamp(partSelection + (keyboard.upArrowKey.wasPressedThisFrame ? -1 : 1), 0, Mathf.Max(0, partCandidates.Count - 1));
                        ShowToolbox();
                    }
                    break;
                case Mode.Repair:
                    if (cancel)
                    {
                        if (AtRepairShop) ShowRepairShopStock();
                        else ShowSale();
                    }
                    else if (confirm)
                    {
                        var price = state.Trade.RepairPrice(repairItem);
                        if (price <= 0 || state.Balance < price) break;
                        var alreadyUnlocked = state.HasRepairShopAccess;
                        if (state.Trade.Repair(repairItem))
                        {
                            var returned = strings.Get($"item.{repairItem.key}.repairReturned");
                            if (AtRepairShop)
                                ShowRepairShopStock(returned);
                            else
                            {
                                offer = state.Trade.Quote(repairItem);
                                if (!alreadyUnlocked && state.HasRepairShopAccess)
                                    returned += "\n" + strings.Get("repairShop.unlocked");
                                ShowSale(returned);
                            }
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
                case Mode.ResidentialAccess:
                    if (cancel)
                        ShowRoutes();
                    else if (confirm && state.Balance >= GameState.ResidentialAccessPrice)
                    {
                        if (state.BuyResidentialAccess())
                        {
                            receipt = strings.Get("yard.accessBought");
                            ShowRoutes(receipt);
                        }
                        else
                            ShowResidentialAccess(state.Error != null);
                    }
                    break;
                case Mode.Departure:
                    if (cancel) ShowRoutes();
                    else if (confirm) ConfirmDeparture();
                    break;
                case Mode.Supplies:
                    if (cancel) ShowStock();
                    else UpdateSupplies(keyboard, confirm);
                    break;
                case Mode.Shop:
                    if (cancel) ShowStock();
                    else UpdateShop(keyboard, confirm);
                    break;
                case Mode.ShopTickets:
                    if (cancel) ShowShop();
                    else UpdateShopTickets(keyboard, confirm);
                    break;
                case Mode.Cart:
                    if (cancel)
                        ShowStock();
                    else if (confirm && state.Balance >= TradeCounter.CartPrice)
                    {
                        if (state.BuyCart())
                        {
                            receipt = strings.Get("cart.bought");
                            ShowStock();
                        }
                        else
                            ShowCart(state.Error != null);
                    }
                    break;
                case Mode.SaleTable:
                    if (cancel)
                    {
                        if (AtTrader) ShowStock();
                        else CancelTableSale();
                    }
                    break;
                case Mode.Sale:
                    if (cancel)
                        ShowStock();
                    else if (confirm && offer.Price > 0 && state.Trade.SaleBlock(offer.Item) == null)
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
                    else if (keyboard.qKey.wasPressedThisFrame && CanInspectStock(offer.Item))
                        BeginStockInspection();
                    else if (keyboard.mKey.wasPressedThisFrame && state.Trade.RepairPrice(offer.Item) > 0)
                    {
                        repairItem = offer.Item;
                        ShowRepair();
                    }
                    break;
                default:
                    UpdateStock(keyboard, confirm, cancel);
                    break;
            }
        }

        private void LateUpdate()
        {
            if (hud != null)
            {
                hud.UpdateGoals(state, strings, scenes.HasControl &&
                    mode is Mode.HomeStock or Mode.HomeWalk or Mode.PawnshopWalk or Mode.RepairShopWalk or Mode.AppraiserWalk or Mode.TraderWalk or Mode.Evidence or Mode.Bench or Mode.BenchInspect or Mode.Supplies or Mode.Shop or Mode.ShopTickets,
                    showPanels: mode != Mode.TraderWalk);
                if (state.HasRun && player != null)
                    player.PresentSurvival(state.Snapshot, mode is not (Mode.Pause or Mode.DebtCall) && hud.SwayEnabled,
                        mode is not (Mode.Pause or Mode.DebtCall) && hud.VomitSceneEnabled);
                if (location == RunLocation.Pawnshop && mode == Mode.SaleTable)
                    counter.Frame(viewCamera);
                if (mode is Mode.Shop or Mode.ShopTickets)
                    FrameBesideMenu(aimedFixture.transform, new Vector3(-.35f, 1.64f, -1.86f), 10f, 12f);
                else if (mode is Mode.AppraiserStock or Mode.Appraisal)
                    FrameBesideMenu(appraiserDesk, new Vector3(.21f, 1.62f, -1.13f), 12f, -7f);
            }
        }

        private void FrameBesideMenu(Transform station, Vector3 offset, float pitch, float yaw)
        {
            // Centre the attendant in the right half of the view at the current FOV.
            var angle = Mathf.Atan(.48f * viewCamera.aspect * Mathf.Tan(viewCamera.fieldOfView * Mathf.Deg2Rad * .5f));
            viewCamera.transform.SetPositionAndRotation(station.TransformPoint(offset),
                station.rotation * Quaternion.Euler(pitch, yaw - angle * Mathf.Rad2Deg, 0f));
        }

        private void UpdateStock(Keyboard keyboard, bool confirm, bool cancel)
        {
            if (cancel)
                ShowStock();
            else if (keyboard.f5Key.wasPressedThisFrame)
            {
                if (!scenes.SaveAndTravel(state.Save))
                    ShowStock();
            }
            else if (keyboard.fKey.wasPressedThisFrame)
                OpenDialogue();
            else if (keyboard.jKey.wasPressedThisFrame)
                ShowJournal();
            else if (state.DebtAvailable && keyboard.lKey.wasPressedThisFrame)
                ShowDebt();
            else if (!state.HasBackpack && keyboard.kKey.wasPressedThisFrame)
                ShowBackpack();
            else if (!state.HasCart && keyboard.cKey.wasPressedThisFrame)
                ShowCart();
            else if (state.Home.Count > 0)
            {
                if (keyboard.rKey.wasPressedThisFrame && (SelectedPaint != SprayColor.None || SelectedExtinguisher || SelectedFuel != null))
                    BeginPainting();
                else if (keyboard.qKey.wasPressedThisFrame && CanInspectStock(state.Home[selection]))
                    BeginStockInspection();
                else if (confirm || ClickedCounter())
                {
                    offer = state.Trade.Quote(state.Home[selection]);
                    ShowSale();
                }
                else if (TryMoveSelection(keyboard, ref selection, state.Home.Count))
                    ShowTraderItems();
            }
        }

        private void UpdateHomeStock(Keyboard keyboard, bool cancel)
        {
            if (cancel)
                ShowStock();
            else if (keyboard.cKey.wasPressedThisFrame && (state.HasBackpack || state.HasCart))
                CycleCarrier();
            else if (state.Home.Count > 0)
            {
                if ((keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) && CanStageRinse)
                {
                    homeWater.StageRinse(state.Home[selection], homePlacement, catalog);
                    BeginHomeWalk(null);
                    hud.ShowFeedback(strings.Get("home.rinseStaged"), false);
                }
                else if (keyboard.iKey.wasPressedThisFrame && CanPlaceSelected)
                    BeginHomePlacement();
                else if (keyboard.xKey.wasPressedThisFrame && state.Home[selection].installed)
                {
                    if (state.RemoveHomePlacement(state.Home[selection])) ApplyHomeAppliances();
                    ShowHomeStock();
                }
                else if (keyboard.rKey.wasPressedThisFrame && (SelectedPaint != SprayColor.None || SelectedExtinguisher || SelectedFuel != null))
                    BeginPainting();
                else if (TryMoveSelection(keyboard, ref selection, state.Home.Count))
                    ShowHomeStock();
            }
        }

        private bool CanPlaceSelected => state.Home.Count > 0 && homePlacement != null &&
            !state.Home[selection].IsScrapped && !state.TapeLoaded(state.Home[selection]) &&
            homePlacement.Supports(state.Home[selection].key);

        private bool CanStageRinse => CanPlaceSelected && homeWater != null &&
            state.Home[selection] is { IsDirty: true, installed: false };

        private static bool TryMoveSelection(Keyboard keyboard, ref int index, int count)
        {
            var step = keyboard.upArrowKey.wasPressedThisFrame ? -1 : keyboard.downArrowKey.wasPressedThisFrame ? 1 : 0;
            if (step == 0) return false;
            index = Mathf.Clamp(index + step, 0, Mathf.Max(0, count - 1));
            return true;
        }

        private string SelectedFuel
        {
            get
            {
                var model = state.Home.Count > 0 ? catalog[state.Home[selection].key].modelId : null;
                return FuelTrail.Supports(model) ? model : null;
            }
        }

        private bool SelectedExtinguisher => state.Home.Count > 0 &&
            catalog[state.Home[selection].key].modelId == FoamSpray.ModelId;

        private SprayColor SelectedPaint => state.Home.Count > 0
            ? catalog[state.Home[selection].key].sprayColor
            : SprayColor.None;

        private void BeginPainting()
        {
            var key = state.Home[selection].key;
            var useFoam = SelectedExtinguisher;
            var tool = SelectedFuel;
            var prefab = tool == FuelTrail.Can ? gasCan : tool == FuelTrail.Lighter ? lighter :
                useFoam ? extinguisher : System.Array.Find(paintCans, candidate => candidate.GetComponent<SearchItem>().Id == key);
            if (prefab == null)
                return;

            if (tool != null)
                fuel ??= gameObject.AddComponent<FuelTrail>();
            else if (useFoam)
                foamSpray ??= gameObject.AddComponent<FoamSpray>();
            else
                paintSurface ??= gameObject.AddComponent<SprayPaintSurface>();
            paintColor = SelectedPaint;
            BeginFreeWalk();
            handCan = new GameObject(tool != null ? "Held " + tool : useFoam ? "Held extinguisher" : "Held spray paint");
            handCan.transform.SetParent(viewCamera.transform, false);
            var modelName = tool != null ? FuelTrail.ModelName(tool) : useFoam ? FoamSpray.ModelName : "SprayPaintModel";
            var model = Instantiate(prefab.transform.Find(modelName), handCan.transform, false);
            model.name = modelName;
            if (tool != null)
            {
                fuel.Equip(model, tool);
                handCan.transform.SetLocalPositionAndRotation(fuel.Offset, fuel.Rotation);
            }
            else if (useFoam)
            {
                handCan.transform.SetLocalPositionAndRotation(FoamSpray.HandOffset, FoamSpray.HandRotation);
                foamOutlet = model.Find("Outlet");
            }
            else
            {
                handCan.transform.SetLocalPositionAndRotation(SprayPaintSurface.HandOffset, SprayPaintSurface.HandRotation);
                SprayPaintSurface.OpenCan(handCan, true);
            }
            mode = Mode.Paint;
            hud.Show(string.Empty, strings.Get(tool != null ? tool + ".controls" : useFoam ? "foam.controls" : "paint.settlementControls"), true);
        }

        private void BeginFreeWalk()
        {
            player.Restore(freeWalkPose);
            viewCamera.transform.localPosition = playerCameraOffset;
            view.Hide();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void BeginHomeWalk(string error)
        {
            BeginFreeWalk();
            mode = Mode.HomeWalk;
            aimedAppliance = null;
            aimedFixture = null;
            hud.ShowError(error);
            hud.Show(string.Empty, strings.Get("home.walkControls"), true);
        }

        private void UpdateContactWalk(Keyboard keyboard)
        {
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                EndFreeWalk();
                Pause();
                return;
            }
            if (keyboard.f5Key.wasPressedThisFrame)
            {
                EndFreeWalk();
                if (!scenes.SaveAndTravel(state.Save)) ShowStock();
                return;
            }

            var mouse = Mouse.current;
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (mouse?.leftButton.wasPressedThisFrame == true)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
                return;
            }

            player.UpdateFlashlight(keyboard);
            player.Move(keyboard, mouse?.delta.ReadValue() ?? Vector2.zero);
            Transform target = null;
            if (Physics.Raycast(viewCamera.transform.position, viewCamera.transform.forward, out var hit,
                    2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                target = hit.collider.transform;

            if (AtTrader)
            {
                UpdateTraderTarget(target, keyboard.eKey.wasPressedThisFrame);
                return;
            }

            var atExit = target != null && target.IsChildOf(AtAppraiser ? appraiserExit : AtRepairShop ? repairShopExit : pawnshopExit);
            var atCounter = target != null && target.IsChildOf(AtAppraiser ? appraiserDesk : AtRepairShop ? repairShopBench : pawnshopCounter);
            var action = atExit ? strings.Get("pawnshop.return")
                : atCounter ? strings.Get(AtAppraiser ? "appraiser.desk" : AtRepairShop ? "repairShop.bench" : "pawnshop.counter") : string.Empty;
            hud.Show(action, strings.Get("home.walkControls"), true, worldTarget: atExit || atCounter);
            var clickedWindow = location == RunLocation.Pawnshop && atCounter && mouse?.leftButton.wasPressedThisFrame == true;
            if (!keyboard.eKey.wasPressedThisFrame && !clickedWindow) return;

            if (atExit)
            {
                EndFreeWalk();
                Travel(RunLocation.Home);
            }
            else if (atCounter)
            {
                EndFreeWalk();
                if (AtAppraiser) ShowRadios();
                else if (AtRepairShop) ShowRepairShopStock();
                else BeginSale();
            }
        }

        private void UpdateTraderTarget(Transform target, bool interact)
        {
            if (receiptUntil > 0 && Time.time >= receiptUntil)
            {
                hud.ShowError(null);
                receiptUntil = 0;
            }

            var exit = target && target.IsChildOf(traderExit);
            var talk = target && target.IsChildOf(dealer);
            var trade = target == traderCounterTop || target == traderCounterBase;
            var action = exit ? "pawnshop.return" : talk ? "trader.talk" : trade ? "trader.counter" : null;
            hud.Show(action == null ? string.Empty : strings.Get(action), string.Empty, true, worldTarget: action != null);
            if (!interact || action == null) return;

            EndFreeWalk();
            if (exit) Travel(RunLocation.Home);
            else if (talk) OpenDialogue();
            else ShowTraderItems();
        }

        private void BeginHomePlacement()
        {
            var item = state.Home[selection];
            BeginFreeWalk();
            mode = Mode.HomePlace;
            homePlacement.Begin(item, catalog);
            foreach (var appliance in homeAppliances)
                if (appliance.Item is { } installed && installed.Equals(item)) appliance.Apply(null, false, catalog);
            Physics.SyncTransforms();
        }

        private void UpdateHomePlacement(Keyboard keyboard)
        {
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                EndHomePlacement();
                return;
            }
            var mouse = Mouse.current;
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (mouse?.leftButton.wasPressedThisFrame == true)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
                return;
            }
            MoveInSettlement(keyboard, mouse);
            bool fits = homePlacement.Aim(viewCamera, keyboard.rKey.wasPressedThisFrame);
            hud.Show(strings.Get(fits ? "placement.fits" : "placement.blocked"), strings.Get("placement.controls"), true);
            if (fits && mouse?.leftButton.wasPressedThisFrame == true)
            {
                if (homePlacement.Commit(state)) EndHomePlacement();
                else hud.ShowError(state.Error);
            }
        }

        private void EndHomePlacement()
        {
            homePlacement.End();
            EndFreeWalk();
            ApplyHomeAppliances();
            ShowHomeStock();
        }

        private void ShowHomeExpansion()
        {
            mode = Mode.HomeExpansion;
            var price = state.HomeExpansionPrice;
            view.Show(strings.Get("placement.expand"), $"{price} ₽  ·  {BalanceLabel()}",
                strings.Get(state.Snapshot.homeExpansion == 0 ? "placement.firstSection" : "placement.secondSection"),
                strings.Get(state.Balance >= price ? "backpack.actions" : "trade.cancel"),
                state.Error ?? (state.Balance < price ? strings.Get("trade.insufficient") : null),
                state.Error != null || state.Balance < price, homeStock: true);
        }

        private void MoveInSettlement(Keyboard keyboard, Mouse mouse, bool look = true)
        {
            player.Move(keyboard, look ? mouse?.delta.ReadValue() ?? Vector2.zero : Vector2.zero);
            if (AtTrader) return;
            freeWalkPose = player.Capture(false);
            state.RecordHomePlayer(freeWalkPose);
        }

        private HomeAppliance inspectedCache;
        private CacheInspection homeCacheClues;
        private WorkbenchInspection homeCacheFraming;
        private SqueezableLoot homeCacheBear;
        private LotteryScratchStroke ticketStroke;
        private float homeCacheHold;
        private string homeCacheNotice;

        private void EndHomeCacheInspection()
        {
            if (inspectedCache == null) return;
            if (inspectedCache.Model.TryGetComponent<MechanicalFind>(out var mechanical)) mechanical.ResetTape();
            homeCacheFraming?.Restore();
            homeCacheFraming = null;
            if (homeCacheBear != null) homeCacheBear.enabled = false;
            homeCacheBear = null;
            homeCacheClues = null;
            homeCacheHold = 0f;
            homeCacheNotice = null;
            inspectedCache = null;
            if (ticketStroke != null)
            {
                ticketStroke = null;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            hud.Inspection.Hide();
        }

        private void UpdateWindowShadow()
        {
            if (windowChecked && windowShadow == null) return;
            bool walking = mode == Mode.HomeWalk && Cursor.lockState == CursorLockMode.Locked;
            if (!windowChecked)
            {
                if (!walking) return;
                windowChecked = true;
                // Commit even a comfort skip. A failed write must never start a replayable effect.
                if (!state.Snapshot.windowShadowPending || !state.ConsumeWindowShadow()) return;
            }
            if (hud.HallucinationImageEnabled && hud.HallucinationSoundEnabled)
            {
                if (mode == Mode.Pause) return;
                if (walking && homePlacement?.Window != null)
                {
                    windowShadow ??= new HomeWindowShadow(homePlacement.Window);
                    if (windowShadow.Advance(Time.deltaTime)) return;
                }
            }
            windowShadow?.Stop();
            windowShadow = null;
        }

        private void UpdateHomeWalk(Keyboard keyboard)
        {
            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                EndFreeWalk();
                Pause();
                return;
            }
            if (keyboard.f5Key.wasPressedThisFrame)
            {
                EndFreeWalk();
                if (!scenes.SaveAndTravel(state.Save)) ShowStock();
                return;
            }

            var mouse = Mouse.current;
            if (ticketStroke == null && Cursor.lockState != CursorLockMode.Locked)
            {
                homeWater?.StopJet();
                if (mouse?.leftButton.wasPressedThisFrame == true)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
                return;
            }
            player.UpdateFlashlight(keyboard);
            if (homeCacheFraming != null)
            {
                UpdateSmallCacheInspection(keyboard, mouse);
                return;
            }
            homeWater?.CheckRinseItem(state);
            homeWater?.CheckReach();
            var turning = homeWater?.CanTurnItem == true && mouse?.rightButton.isPressed == true;
            MoveInSettlement(keyboard, mouse, look: !turning);
            homeWater?.CheckReach();
            if (turning)
                homeWater.TurnItem(mouse.delta.ReadValue());

            var usingHose = homeWater?.HoldingHose == true;
            var controls = strings.Get(usingHose
                ? homeWater.CanTurnItem ? "home.rinseControls" : "home.jetControls"
                : "home.walkControls");
            var hasHit = Physics.Raycast(viewCamera.transform.position, viewCamera.transform.forward, out var hit,
                2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var appliance = hasHit ? hit.collider.GetComponentInParent<HomeAppliance>() : null;
            var fixture = hasHit ? hit.collider.GetComponentInParent<HomeFixture>() : null;
            if (aimedAppliance != appliance || aimedFixture != fixture)
            {
                if (aimedAppliance != null || aimedFixture != null) hud.ShowError(null);
                aimedAppliance = appliance;
                aimedFixture = fixture;
            }

            var interact = keyboard.eKey.wasPressedThisFrame;
            if (usingHose)
            {
                if (!turning && !interact && mouse?.leftButton.isPressed == true)
                {
                    if (state.Snapshot.homeWater != HomeWaterState.Open)
                        hud.ShowFeedback(strings.Get("home.washNeedsWater"), true);
                    if (homeWater.Spray(state, catalog))
                        hud.ShowFeedback(state.Error ?? strings.Get("home.rinseClean"), state.Error != null);
                }
                else
                    homeWater.StopJet();
            }

            if (inspectedCache != null && inspectedCache != appliance)
                EndHomeCacheInspection();

            if (appliance != null)
            {
                if (!usingHose && UpdateHomeCache(keyboard, appliance, controls))
                    return;

                hud.Show(appliance.Prompt(strings), appliance.HasLiquid && !usingHose ? strings.Get("appliance.walkLiquid") : controls,
                    true, nearby: appliance.VideoHint(strings), worldTarget: true);
                if (HomeAppliance.Supports(appliance.Key) && appliance.Item is { } item &&
                    (interact || appliance.HasLiquid && keyboard.xKey.wasPressedThisFrame))
                {
                    UseHomeAppliance(item, keyboard.xKey.wasPressedThisFrame);
                }
                return;
            }

            var key = fixture?.Kind switch
            {
                HomeFixtureKind.Bed => state.DebtNoticePending ? "home.readLetterFirst" :
                    state.CanSleep ? "home.sleep" : "home.sleepAfterExpedition",
                HomeFixtureKind.Expansion when state.HomeExpansionPrice <= 0 => string.Empty,
                HomeFixtureKind.Bench when !state.HasWorkbench => string.Empty,
                HomeFixtureKind.WorkbenchOffer when state.HasWorkbench => string.Empty,
                HomeFixtureKind.Tap => state.Snapshot.homeWater switch
                {
                    HomeWaterState.Broken => "home.tapRepair",
                    HomeWaterState.Closed => "home.tapOpen",
                    _ => "home.tapClose"
                },
                HomeFixtureKind.HoseDock => homeWater.HoldingHose ? "home.hoseReturn" :
                    state.Snapshot.homeWater == HomeWaterState.Broken ? "home.hoseNeedsRepair" : "home.hoseTake",
                _ => fixture?.Prompt(state.Snapshot.homeRoom) ?? string.Empty
            };
            hud.Show(key.Length == 0 ? string.Empty : strings.Get(key), controls, true,
                worldTarget: usingHose || key.Length > 0);
            if (!interact || fixture == null || key.Length == 0) return;

            if (fixture.Kind == HomeFixtureKind.Tap)
            {
                var previous = state.Snapshot.homeWater;
                var changed = state.UseHomeTap();
                if (changed) homeWater.Apply(state.Snapshot.homeWater);
                hud.ShowFeedback(changed && previous == HomeWaterState.Broken ? strings.Get("home.tapRepaired") : state.Error,
                    !changed);
                return;
            }
            if (fixture.Kind == HomeFixtureKind.HoseDock)
            {
                if (homeWater.HoldingHose) homeWater.Return();
                else if (state.Snapshot.homeWater != HomeWaterState.Broken) homeWater.Take(viewCamera);
                return;
            }

            if (fixture.Kind == HomeFixtureKind.Bed)
            {
                if (state.CanSleep)
                {
                    var slept = state.Sleep();
                    hud.ShowFeedback(slept ? strings.Get("home.slept") : state.Error, !slept);
                }
                return;
            }
            if (fixture.Flag != HomeRoomState.None)
            {
                if (state.ToggleHomeFixture(fixture.Flag)) ApplyHomeFixtures();
                hud.ShowError(state.Error);
                return;
            }

            EndFreeWalk();
            switch (fixture.Kind)
            {
                case HomeFixtureKind.Supplies:
                    supplySelection = 0;
                    ShowSupplies();
                    break;
                case HomeFixtureKind.Shop:
                    shopSelection = 0;
                    ShowShop();
                    break;
                case HomeFixtureKind.Bench:
                    menuSelection = 0;
                    ShowWorkstation();
                    break;
                case HomeFixtureKind.WorkbenchOffer:
                    ShowWorkbenchOffer();
                    break;
                case HomeFixtureKind.Exit:
                    menuSelection = 0;
                    ShowRoutes();
                    break;
                case HomeFixtureKind.Stock:
                    ShowHomeStock();
                    break;
                case HomeFixtureKind.Journal:
                    ShowJournal();
                    break;
                case HomeFixtureKind.Debt:
                    if (state.DebtNoticePending) ShowDebtNotice();
                    else ShowDebt();
                    break;
                case HomeFixtureKind.Expansion:
                    ShowHomeExpansion();
                    break;
            }
        }

        private readonly List<HomeItem> tapes = new();
        private int tapeSelection;
        private HomeItem tapeDeck;

        private void ShowTapes()
        {
            mode = Mode.TapeChoice;
            view.Show(strings.Get("appliance.chooseTape"), string.Empty,
                StockRows(tapes, tapeSelection, "appliance.noTapes"),
                strings.Get(tapes.Count == 0 ? "trade.cancel" : "appliance.insertControls"),
                state.Error, state.Error != null, homeStock: true);
        }

        private void UpdateRecorder(Keyboard keyboard, HomeAppliance appliance, HomeItem deck, string controls)
        {
            var loaded = deck.tapeExpedition != 0;
            var screen = homePlacement.ScreenFor(appliance);
            var prompt = strings.Get("appliance.chooseTape");
            if (loaded)
            {
                prompt = string.Format(strings.Get("stock.item"), "VHS", deck.tapeExpedition);
                if (appliance.ReadyForTape)
                    prompt += " · " + strings.Get(screen.RunningTape ? "appliance.pauseTape" : "appliance.playTape");
                prompt += " · " + strings.Get("appliance.eject");
            }
            hud.Show(prompt, controls, true, nearby: appliance.VideoHint(strings), worldTarget: true);
            if (loaded && keyboard.xKey.wasPressedThisFrame)
            {
                if (state.ChangeTape(deck, null)) ApplyHomeAppliances();
                else hud.ShowError(state.Error);
            }
            else if (keyboard.eKey.wasPressedThisFrame)
            {
                if (loaded)
                {
                    if (appliance.ReadyForTape && !screen.ToggleTape(state, deck))
                        hud.ShowError(state.Error ?? strings.Get("appliance.tapeError"));
                    return;
                }
                EndFreeWalk();
                tapeDeck = deck;
                tapeSelection = 0;
                tapes.Clear();
                foreach (var item in state.Home)
                    if (state.AvailableTape(item)) tapes.Add(item);
                ShowTapes();
            }
        }

        private void UseHomeAppliance(HomeItem item, bool discard)
        {
            var success = state.UseAppliance(item, discard, out var message);
            if (success) ApplyHomeFixtures();
            if (item.key == HomeAppliance.Television && homeCacheFraming != null)
            {
                homeCacheNotice = success ? null : state.Error ?? strings.Get(message);
                return;
            }
            hud.ShowFeedback(state.Error ?? strings.Get(message), !success);
        }

        private bool UpdateHomeCache(Keyboard keyboard, HomeAppliance appliance, string walkControls)
        {
            if (appliance.Item is not { } item) return false;
            var interact = keyboard.eKey.wasPressedThisFrame;
            if (item.key == HomeAppliance.Vcr && HomeAppliance.Working(item))
            {
                UpdateRecorder(keyboard, appliance, item, walkControls);
                return true;
            }
            if (state.IsHomeCacheFind(item))
            {
                hud.Show(appliance.Prompt(strings), strings.Get("cache.pickUp") + "\n" + walkControls, true, worldTarget: true);
                if (interact)
                {
                    if (state.PickUpHomeCacheFind(item, player.Capture(false)))
                    {
                        ApplyHomeFixtures();
                        if (item.key == ItemCache.Cash)
                            hud.ShowFeedback(string.Format(strings.Get("cache.cashTaken"), ItemCache.CashAmount), false);
                    }
                    else
                        hud.ShowError(state.Error);
                }
                return true;
            }

            if (item.key == LotteryTicket.Id)
            {
                hud.Show(appliance.Prompt(strings), strings.Get("story.inspectKey") + "\n" + walkControls,
                    true, worldTarget: true);
                if (keyboard.qKey.wasPressedThisFrame)
                {
                    inspectedCache = appliance;
                    homeCacheFraming = new WorkbenchInspection(appliance.Model.transform, viewCamera);
                    ticketStroke = new LotteryScratchStroke();
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                    var entry = catalog[item.key];
                    hud.Inspection.ShowItem(state, strings, entry, item.brandId, string.Empty);
                    ShowTicketInspection(item.ticket, "ticket.homeFinish");
                }
                return true;
            }

            if (item.key == HomeAppliance.Television || MechanicalFind.Supports(item.key))
            {
                bool television = item.key == HomeAppliance.Television;
                hud.Show(appliance.Prompt(strings), strings.Get("story.inspectKey") + "\n" + walkControls,
                    true, nearby: appliance.VideoHint(strings), worldTarget: true);
                if (keyboard.qKey.wasPressedThisFrame)
                {
                    inspectedCache = appliance;
                    homeCacheFraming = new WorkbenchInspection(appliance.Model.transform, viewCamera);
                    var entry = catalog[item.key];
                    hud.Inspection.ShowItem(state, strings, entry, item.brandId, Describe(item, entry, entry.condition, true));
                    if (television)
                    {
                        hud.ShowError(null);
                        homeCacheFraming.SetRotation(Quaternion.Euler(entry.inspectionEuler));
                        ShowTelevisionControls();
                    }
                    else ShowMechanicalControls(appliance.Model.GetComponent<MechanicalFind>(), false);
                }
                else if (television && interact) UseHomeAppliance(item, false);
                return true;
            }

            if (ItemCache.IsShell(item.key))
            {
                if (!keyboard.qKey.wasPressedThisFrame)
                {
                    hud.Show(appliance.Prompt(strings), strings.Get("story.inspectKey") + "\n" + walkControls,
                        true, worldTarget: true);
                    return true;
                }
                inspectedCache = appliance;
                homeCacheClues = new CacheInspection();
                homeCacheFraming = new WorkbenchInspection(appliance.Model.transform, viewCamera);
                homeCacheBear = appliance.Model.GetComponent<SqueezableLoot>();
                if (homeCacheBear != null) homeCacheBear.enabled = true;
                var entry = catalog[item.key];
                hud.Inspection.ShowItem(state, strings, entry, item.brandId, Describe(item, entry, entry.condition, true));
                hud.ShowError(null);
                return true;
            }

            if (appliance.Fridge is not { } fridge) return false;
            if (keyboard.qKey.wasPressedThisFrame)
            {
                if (inspectedCache == appliance)
                    EndHomeCacheInspection();
                else
                {
                    inspectedCache = appliance;
                    var entry = catalog[item.key];
                    hud.Inspection.ShowItem(state, strings, entry, item.brandId, Describe(item, entry, entry.condition, true));
                }
                hud.ShowError(null);
            }

            if (inspectedCache == null)
                hud.Show(appliance.Prompt(strings), strings.Get("story.inspectKey") + "\n" + walkControls, true, worldTarget: true);
            else
            {
                var point = fridge.FreezerPoint;
                if (interact)
                {
                    var hasContents = !string.IsNullOrEmpty(item.cache.contents);
                    var floor = Vector3.zero;
                    if (hasContents && !homePlacement.TryFindCacheDrop(item.cache.contents, viewCamera.transform, out floor))
                        hud.ShowError(strings.Get("search.blockedPlacement"));
                    else if (!item.cache.closed || state.OpenHomeCache(item, floor, player.Capture(false)))
                    {
                        fridge.Interact(point, true);
                        if (item.cache.closed) ApplyHomeFixtures();
                        hud.ShowFeedback(item.cache.closed && !hasContents ? strings.Get("cache.empty") : null, false);
                    }
                    else
                        hud.ShowError(state.Error);
                }
                hud.Show(string.Empty, "E  " + strings.Get(fridge.Interact(point, false)) + "\n" +
                    strings.Get("cache.finish"), false);
            }
            return true;
        }

        private void ShowTelevisionControls() =>
            hud.Show(homeCacheNotice ?? inspectedCache.Prompt(strings), strings.Get("cache.rotate") + "\n" + strings.Get("cache.finish"), false);

        private void UpdateSmallCacheInspection(Keyboard keyboard, Mouse mouse)
        {
            if (keyboard.qKey.wasPressedThisFrame || inspectedCache.Item is not { } item)
            {
                EndHomeCacheInspection();
                return;
            }

            var delta = mouse?.delta.ReadValue() ?? Vector2.zero;
            if (item.key == LotteryTicket.Id)
            {
                homeCacheFraming.Move(mouse?.rightButton.isPressed == true ? delta : Vector2.zero, false,
                    mouse?.scroll.ReadValue().y ?? 0f);
                if (ScratchHomeTicket(item, inspectedCache.Model, mouse, player.Capture(false), out var updated))
                {
                    inspectedCache.Apply(updated, power: false, catalog);
                    ShowTicketInspection(updated.ticket, "ticket.homeFinish");
                }
                return;
            }

            homeCacheFraming.Move(delta, false, mouse?.scroll.ReadValue().y ?? 0f);
            if (item.key == HomeAppliance.Television)
            {
                if (keyboard.eKey.wasPressedThisFrame) UseHomeAppliance(item, false);
                ShowTelevisionControls();
                return;
            }
            if (inspectedCache.Model.TryGetComponent<MechanicalFind>(out var mechanical))
            {
                if (UseMechanical(keyboard, mechanical, item, player.Capture(false), out var updated))
                    inspectedCache.ShowCount(updated, mechanical);
                ShowMechanicalControls(mechanical, false);
                return;
            }
            if (item.key == ItemCache.Tin && item.cache.closed)
                homeCacheClues.TurnTin(delta, inspectedCache.Model.transform.position);
            if (homeCacheBear != null)
                homeCacheClues.Squeeze(homeCacheBear, keyboard.rKey.isPressed, item.cache.closed);

            var action = homeCacheClues.OpenAction(item.key, item.cache);
            if (!keyboard.eKey.isPressed || action == null)
                homeCacheHold = 0f;
            else if (homeCacheHold >= 0f)
            {
                homeCacheHold += Time.unscaledDeltaTime;
                if (homeCacheHold >= .4f)
                {
                    homeCacheHold = -1f;
                    var hasContents = !string.IsNullOrEmpty(item.cache.contents);
                    var floor = Vector3.zero;
                    if (hasContents && !homePlacement.TryFindCacheDrop(item.cache.contents, viewCamera.transform, out floor))
                        homeCacheNotice = "search.blockedPlacement";
                    else if (state.OpenHomeCache(item, floor, player.Capture(false)))
                    {
                        ApplyHomeFixtures();
                        hud.ShowError(null);
                        homeCacheNotice = !hasContents ? "cache.empty" :
                            item.key == ItemCache.Bear ? "cache.seamOpen" : null;
                        homeCacheClues = new CacheInspection();
                        action = null;
                    }
                    else
                        hud.ShowError(state.Error);
                }
            }

            var hints = strings.Get("cache.rotate") + "\n" + strings.Get("cache.finish");
            if (homeCacheBear != null) hints += "\n" + strings.Get("cache.squeeze");
            if (action != null) hints += "\n" + string.Format(strings.Get("search.holdUse"), strings.Get(action));
            var notice = homeCacheNotice ?? homeCacheClues.Clue;
            hud.Show(notice == null ? string.Empty : strings.Get(notice), hints, false);
        }

        private void ApplyHomeFixtures()
        {
            if (!state.HasRun) return;
            homeWater?.Apply(state.Snapshot.homeWater);
            foreach (var furniture in workbenchFurniture)
                furniture.SetActive(state.HasWorkbench);
            if (workbenchFootprint != null)
                workbenchFootprint.isTrigger = !state.HasWorkbench;
            if (workbenchNotice != null)
                workbenchNotice.gameObject.SetActive(!state.HasWorkbench);
            foreach (var fixture in homeFixtures)
            {
                fixture.Apply(state.Snapshot.homeRoom);
                if (fixture.Kind == HomeFixtureKind.Debt)
                    fixture.gameObject.SetActive(state.DebtNoticePending || state.DebtAvailable);
            }
            ApplyHomeAppliances();
            Physics.SyncTransforms();
        }

        private void ApplyHomeAppliances()
        {
            if (!state.HasRun || !state.AtHome) return;
            bool power = !state.Snapshot.homeRoom.HasFlag(HomeRoomState.PowerOff);
            foreach (var appliance in homeAppliances)
            {
                HomeItem? installed = null;
                foreach (var item in state.Home)
                    if (item.installed && !item.placed && item.key == appliance.Key) { installed = item; break; }
                appliance.Apply(installed, power, catalog);
            }
            homePlacement?.Apply(state, catalog);
            Physics.SyncTransforms();
        }

        private void OpenBench()
        {
            benchItem = state.Home[selection];
            if (state.TapeLoaded(benchItem))
            {
                ShowStock(strings.Get("appliance.tapeLoaded"));
                return;
            }
            waitForBenchClick = Mouse.current?.leftButton.isPressed == true;
            mode = Mode.Bench;
            workbench.Focus(viewCamera);
            ShowBench();
        }

        private void UpdatePainting(Keyboard keyboard)
        {
            if (keyboard.escapeKey.wasPressedThisFrame || keyboard.rKey.wasPressedThisFrame)
            {
                EndPainting();
                if (state.HasUnsavedPaint)
                    state.Save();
                if (AtTrader) ShowStock();
                else ShowHomeStock();
                return;
            }
            if (keyboard.f5Key.wasPressedThisFrame)
            {
                EndPainting();
                if (!scenes.SaveAndTravel(state.Save))
                    ShowStock();
                return;
            }

            var mouse = Mouse.current;
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                paintSurface?.BreakStroke();
                fuel?.StopPour();
                if (mouse?.leftButton.wasPressedThisFrame == true)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
                return;
            }

            MoveInSettlement(keyboard, mouse);
            if (fuel?.Tool != null)
            {
                fuel.Use(viewCamera.transform, mouse);
                return;
            }
            if (foamOutlet != null)
            {
                if (mouse?.leftButton.isPressed == true)
                    foamSpray.Spray(viewCamera.transform, foamOutlet);
                return;
            }
            if (mouse?.leftButton.isPressed == true)
                paintSurface.Spray(viewCamera.transform, paintColor);
            else
            {
                paintSurface?.BreakStroke();
                if (mouse?.leftButton.wasReleasedThisFrame == true && state.HasUnsavedPaint)
                {
                    state.Save();
                    hud.ShowError(state.Error);
                }
            }
        }

        private void EndPainting()
        {
            paintSurface?.BreakStroke();
            fuel?.Unequip();
            foamOutlet = null;
            Destroy(handCan);
            EndFreeWalk();
        }

        private void EndFreeWalk()
        {
            EndHomeCacheInspection();
            homeWater?.Return();
            freeWalkPose = player.Capture(false);
            if (AtTrader)
                counter.Frame(viewCamera);
            else if (state.AtHome)
                state.RecordHomePlayer(freeWalkPose);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            hud.Show(string.Empty, string.Empty, false);
            hud.ShowError(null);
        }

        private bool ClickedCounter()
        {
            var mouse = Mouse.current;
            return counter != null && mouse != null && mouse.leftButton.wasPressedThisFrame &&
                counter.IsPointedAt(viewCamera, mouse.position.ReadValue());
        }

        private bool CanUseBench => state.HasWorkbench && workbench != null && state.Home.Count > 0;
        private bool CanWashAtBench => homeWater == null || state.Snapshot.homeWater == HomeWaterState.Open;



        private void UpdateBench(Keyboard keyboard)
        {
            var entry = catalog[benchItem.key];
            var interact = keyboard.eKey.wasPressedThisFrame;
            if (Mouse.current?.leftButton.isPressed != true)
                waitForBenchClick = false;
            if (draggingPart)
            {
                UpdatePartDrag(Mouse.current, interact);
                return;
            }
            if ((interact || keyboard.gKey.wasPressedThisFrame) && state.CanExtractPart(benchItem))
            {
                mode = Mode.BenchExtract;
                waitForBenchClick = Mouse.current?.leftButton.isPressed == true;
                ShowExtraction();
                return;
            }
            if (keyboard.qKey.wasPressedThisFrame && workbench.BeginInspection(viewCamera))
            {
                mode = Mode.BenchInspect;
                if (benchItem.key == LotteryTicket.Id)
                {
                    ticketStroke = new LotteryScratchStroke();
                    ShowTicketInspection(benchItem.ticket, "ticket.benchFinish");
                    return;
                }
                if (workbench.DisplayedMechanical is { } mechanical)
                {
                    homeCacheHold = 0f;
                    ShowMechanicalControls(mechanical, true);
                    return;
                }
                var controls = strings.Get("bench.inspectControls");
                if (workbench.CanTuneRadio)
                    controls += "     " + strings.Get("bench.tuneRadio");
                hud.Show(string.Empty, controls, false);
                return;
            }
            if (workbench.HasManualWash && UpdateManualWash())
                return;

            if (CanDiagnose(benchItem, entry) && (keyboard.dKey.wasPressedThisFrame ||
                interact && entry.benchCheck == BenchCheck.LampHinge))
            {
                if (entry.benchCheck != BenchCheck.LampPower)
                    ApplyWork(HomeWork.Diagnosed);
                else if (workbench.BeginPowerDiagnosis(viewCamera))
                {
                    mode = Mode.BenchDiagnosis;
                    diagnosticTool = BenchDiagnosticTool.None;
                    ShowPowerDiagnosis();
                }
            }
            else if (NeedsRepair(benchItem, entry))
                UpdateMountSearch(keyboard, entry, interact);
            else if (NeedsDial(benchItem, entry))
            {
                if (keyboard.rKey.wasPressedThisFrame || interact && !selectedPart.HasValue)
                    BeginPartSelection(entry, radio: true);
                else
                    TryGrabPart(interact);
            }
            else
                TuneRadio(keyboard);
        }

        private void ShowExtraction(string feedback = null) => hud.Show(
            strings.Get(feedback ?? "bench.extractWarning"), strings.Get("bench.extractControls"), false);

        private void UpdateExtraction(Keyboard keyboard)
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            if (mouse.rightButton.isPressed) workbench.RotateLamp(mouse.delta.ReadValue().x);
            if (!mouse.leftButton.isPressed) waitForBenchClick = false;
            if (mouse.rightButton.isPressed || (!keyboard.eKey.wasPressedThisFrame &&
                (waitForBenchClick || !mouse.leftButton.wasPressedThisFrame))) return;
            if (!workbench.PointsAtExtractablePart(viewCamera, mouse.position.ReadValue(), benchItem))
            {
                ShowExtraction("bench.extractMiss");
                return;
            }
            if (!state.ExtractPart(benchItem))
            {
                ShowExtraction("bench.saveFailed");
                return;
            }
            ApplyHomeAppliances();
            mode = Mode.Bench;
            waitForBenchClick = true;
            ShowBench("bench.extracted");
        }

        private void UpdatePowerDiagnosis(Keyboard keyboard)
        {
            var mouse = Mouse.current;
            var delta = mouse?.rightButton.isPressed == true ? mouse.delta.ReadValue() : Vector2.zero;
            workbench.MoveInspection(delta, keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed,
                mouse?.scroll.ReadValue().y ?? 0f);
            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.digit2Key.wasPressedThisFrame)
            {
                diagnosticTool = keyboard.digit1Key.wasPressedThisFrame
                    ? BenchDiagnosticTool.Screwdriver : BenchDiagnosticTool.Tester;
                ShowPowerDiagnosis();
            }
            if (mouse?.leftButton.wasPressedThisFrame != true || mouse.rightButton.isPressed)
                return;

            var feedback = workbench.DiagnosePower(viewCamera, mouse.position.ReadValue(), diagnosticTool);
            if (workbench.PowerStep == PowerDiagnosisStep.Complete)
            {
                workbench.EndPowerDiagnosis();
                mode = Mode.Bench;
                waitForBenchClick = true;
                ApplyWork(HomeWork.Diagnosed);
            }
            else
                ShowPowerDiagnosis(feedback);
        }

        private void ShowPowerDiagnosis(string feedback = null)
        {
            var step = workbench.PowerStep switch
            {
                PowerDiagnosisStep.Switch => "bench.powerSwitch",
                PowerDiagnosisStep.Cover => "bench.powerCover",
                PowerDiagnosisStep.FirstContact => "bench.powerContact",
                _ => "bench.powerSecondContact"
            };
            var tool = diagnosticTool switch
            {
                BenchDiagnosticTool.Screwdriver => "bench.powerScrewdriver",
                BenchDiagnosticTool.Tester => "bench.powerTester",
                _ => "bench.powerNoTool"
            };
            var controls = strings.Get("bench.powerControls");
            if (workbench.PowerStep != PowerDiagnosisStep.Switch)
                controls += "\n" + strings.Get("bench.powerTools") + " · " + strings.Get(tool);
            hud.Show(strings.Get(step), controls, false);
            hud.ShowError(feedback == null ? null : strings.Get(feedback));
        }

        private void UpdateBenchInspection(Keyboard keyboard)
        {
            var mouse = Mouse.current;
            var delta = mouse?.rightButton.isPressed == true ? mouse.delta.ReadValue() : Vector2.zero;
            var roll = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            workbench.MoveInspection(delta, roll, mouse?.scroll.ReadValue().y ?? 0f);
            if (workbench.DisplayedMechanical is { } mechanical)
            {
                if (UseMechanical(keyboard, mechanical, benchItem, null, out var updated))
                {
                    benchItem = updated;
                    mechanical.ShowCount(updated.tally);
                    if (updated.placed) ApplyHomeAppliances();
                }
                ShowMechanicalControls(mechanical, true);
                return;
            }
            if (ticketStroke != null)
            {
                var model = workbench.DisplayedTicket;
                if (ScratchHomeTicket(benchItem, model, mouse, null, out var updated))
                {
                    benchItem = updated;
                    updated.ticket.Show(model, updated.key, updated.expedition);
                    if (updated.placed) ApplyHomeAppliances();
                    ShowTicketInspection(updated.ticket, "ticket.benchFinish");
                }
                return;
            }
            TuneRadio(keyboard);
        }

        private bool UseMechanical(Keyboard keyboard, MechanicalFind find, HomeItem item, PlayerPose? pose, out HomeItem updated)
        {
            updated = item;
            if (!keyboard.eKey.isPressed)
            {
                homeCacheHold = 0f;
                return false;
            }
            if (homeCacheHold < 0f) return false;
            homeCacheHold += Time.unscaledDeltaTime;
            if (homeCacheHold < .4f) return false;
            homeCacheHold = -1f;
            if (find.IsTape)
            {
                find.ToggleTape();
                return false;
            }
            var saved = state.IncrementHomeCounter(item, pose, out updated);
            hud.ShowError(state.Error);
            return saved;
        }

        private void ShowMechanicalControls(MechanicalFind find, bool atBench)
        {
            var controls = atBench ? strings.Get("bench.inspectControls") : strings.Get("cache.rotate") + "\n" + strings.Get("cache.finish");
            hud.Show(string.Empty, controls + "\n" + string.Format(strings.Get("search.holdUse"), strings.Get(find.Hint)), false);
        }

        private bool ScratchHomeTicket(HomeItem item, GameObject model, Mouse mouse, PlayerPose? pose, out HomeItem updated)
        {
            updated = item;
            var scratch = ticketStroke.Read(item.ticket, model.transform, viewCamera, mouse);
            if (scratch.Equals(item.ticket.scratch)) return false;
            var saved = state.ScratchHomeTicket(item, scratch, pose, out updated);
            hud.ShowError(state.Error);
            return saved;
        }

        private void ShowTicketInspection(LotteryTicket ticket, string finish) =>
            hud.Show(ticket.ResultText is { } result ? strings.Get(result) : string.Empty,
                strings.Get("ticket.rotate") + "\n" +
                (ticket.CanScratch ? strings.Get("ticket.scratch") + "\n" : string.Empty) + strings.Get(finish), false);

        private void TuneRadio(Keyboard keyboard) =>
            workbench.TuneRadio((keyboard.rightArrowKey.wasPressedThisFrame ? 1 : 0) -
                (keyboard.leftArrowKey.wasPressedThisFrame ? 1 : 0));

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

            if (!CanWashAtBench || waitForBenchClick)
                return false;

            if (!workbench.Wash(viewCamera, mouse.position.ReadValue(), mouse.leftButton.wasPressedThisFrame))
                return false;

            if (!state.TreatHomeItem(benchItem, HomeWork.Dirty))
                workbench.RestoreFinalContact();
            ShowBench();
            return true;
        }

        private void UpdateMountSearch(Keyboard keyboard, LootCatalog.Entry entry, bool interact)
        {
            if (mountFound && (keyboard.rKey.wasPressedThisFrame || interact && !selectedPart.HasValue))
            {
                BeginPartSelection(entry, radio: false);
                return;
            }

            var mouse = Mouse.current;
            if (mouse?.rightButton.isPressed == true)
                workbench.RotateLamp(mouse.delta.ReadValue().x);
            else if (TryGrabPart(interact))
                return;

            var pointed = !mountFound && mouse != null && !mouse.rightButton.isPressed &&
                workbench.PointsAtDamagedMount(viewCamera, mouse.position.ReadValue());
            if (pointed && (interact || !waitForBenchClick && mouse.leftButton.wasPressedThisFrame))
            {
                mountFound = true;
                pointed = false;
            }
            else if (pointed == pointingAtMount)
                return;

            pointingAtMount = pointed;
            ShowBench();
        }

        private void BeginPartSelection(LootCatalog.Entry entry, bool radio)
        {
            partCandidates.Clear();
            foreach (var item in state.Home)
            {
                if (radio ? LootCatalog.IsRadioDial(item.key) : item.key == "strip-a" || item.key == entry.repairPart)
                    partCandidates.Add(item);
            }

            if (partCandidates.Count == 0)
            {
                ShowBench(radio ? "bench.noDials" : "bench.noRails");
                return;
            }

            partSelection = Mathf.Max(0, selectedPart.HasValue ? partCandidates.IndexOf(selectedPart.Value) : 0);
            mode = Mode.BenchParts;
            workbench.HideRepairPart();
            hud.Inspection.Hide();
            hud.Show(string.Empty, string.Empty, false);
            hud.ShowError(null);
            ShowParts();
        }

        private bool TryGrabPart(bool interact)
        {
            var mouse = Mouse.current;
            if (!selectedPart.HasValue || mouse == null || mouse.rightButton.isPressed ||
                (!interact && (waitForBenchClick || !mouse.leftButton.wasPressedThisFrame)) ||
                !workbench.GrabRepairPart(viewCamera, mouse.position.ReadValue()))
                return false;

            draggingPart = true;
            holdingPartWithKey = interact;
            ShowBench();
            return true;
        }

        private void UpdatePartDrag(Mouse mouse, bool interact)
        {
            var fits = mouse != null && workbench.MoveRepairPart(viewCamera, mouse.position.ReadValue());
            var radio = NeedsDial(benchItem, catalog[benchItem.key]);
            var released = holdingPartWithKey ? interact : mouse?.leftButton.wasReleasedThisFrame == true;
            if (mouse != null && !released && (holdingPartWithKey || mouse.leftButton.isPressed))
            {
                if (fits != partFits)
                {
                    partFits = fits;
                    ShowBench();
                }
                return;
            }

            draggingPart = false;
            holdingPartWithKey = false;
            partFits = false;
            workbench.ResetRepairPart();
            if (!released || !fits)
            {
                ShowBench(released ? (radio ? "bench.dialMiss" : "bench.railMiss") : null);
                return;
            }

            var part = selectedPart.Value;
            var installed = radio ? state.InstallRadioDial(benchItem, part) : state.InstallLampMount(benchItem, part);
            if (installed)
            {
                selectedPart = null;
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
            else if (!state.TryGetHomeItem(part, out _))
            {
                selectedPart = null;
                ShowBench(radio ? "bench.dialUnavailable" : "bench.railUnavailable");
            }
            else
                ShowBench();
        }

        private void UpdatePartSelection(Keyboard keyboard, bool confirm)
        {
            if (confirm)
            {
                var candidate = partCandidates[partSelection];
                var entry = catalog[benchItem.key];
                var radio = NeedsDial(benchItem, entry);
                var fits = radio ? LootCatalog.IsRadioDial(candidate.key) : candidate.key == entry.repairPart;
                if (!fits || !state.TryGetHomeItem(candidate, out _))
                {
                    ShowParts(radio ? "bench.dialUnavailable" : "bench.railRejected");
                    return;
                }

                selectedPart = candidate;
                waitForBenchClick = Mouse.current?.leftButton.isPressed == true;
                mode = Mode.Bench;
                ShowBench();
            }
            else if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
            {
                var step = keyboard.upArrowKey.wasPressedThisFrame ? -1 : 1;
                partSelection = Mathf.Clamp(partSelection + step, 0, partCandidates.Count - 1);
                ShowParts();
            }
        }

        private void ShowParts(string feedback = null)
        {
            var rows = new StringBuilder();
            var first = Mathf.Clamp(partSelection - VisibleRows / 2, 0, Mathf.Max(0, partCandidates.Count - VisibleRows));
            for (var i = first; i < Mathf.Min(first + VisibleRows, partCandidates.Count); i++)
            {
                var item = partCandidates[i];
                var condition = strings.Get($"item.{item.key}.saleCondition", catalog[item.key].condition);
                var label = $"{ItemLabel(item)} · {condition}";
                rows.AppendLine(i == partSelection ? $"<color=#F0C776>›  {label}</color>" : $"    {label}");
            }

            var radio = NeedsDial(benchItem, catalog[benchItem.key]);
            view.Show(strings.Get(radio ? "bench.chooseDial" : "bench.chooseRail"), ItemLabel(benchItem), rows.ToString().TrimEnd(),
                strings.Get(radio ? "bench.dialControls" : "bench.railControls"), feedback == null ? null : strings.Get(feedback),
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
            workbench.Show(benchItem, entry.brandMarkingUnreadable);
            var needsRail = NeedsRepair(benchItem, entry);
            var needsDial = NeedsDial(benchItem, entry);
            if (selectedPart is { } part && (needsRail || needsDial))
            {
                if (!(needsDial ? workbench.ShowRepairDial(part.key, viewCamera) : workbench.ShowRepairRail()))
                {
                    selectedPart = null;
                    workbench.HideRepairPart();
                    notice = needsDial ? "bench.dialUnavailable" : "bench.railUnavailable";
                }
            }
            else
                workbench.HideRepairPart();
            view.Hide();
            hud.Inspection.ShowItem(state, strings, entry, benchItem.brandId, Describe(benchItem, entry, entry.condition, true));
            var keys = new StringBuilder();
            if (state.CanExtractPart(benchItem)) keys.AppendLine(strings.Get("bench.extract"));
            if (benchItem.IsDirty && !workbench.HasManualWash)
                keys.AppendLine(strings.Get("bench.washAtSink"));
            else if (benchItem.IsDirty && !CanWashAtBench)
                keys.AppendLine(strings.Get(state.Snapshot.homeWater == HomeWaterState.Broken ? "home.hoseNeedsRepair" : "home.washNeedsWater"));
            else if (workbench.HasManualWash)
                keys.AppendLine(strings.Get("bench.manualWash"));
            if (CanDiagnose(benchItem, entry))
                keys.AppendLine(strings.Get(entry.benchCheck switch
                {
                    BenchCheck.LampHinge => "bench.hingeDiagnose",
                    BenchCheck.LampPower => "bench.powerDiagnose",
                    _ => "bench.diagnose"
                }));
            var hint = notice == null ? string.Empty : strings.Get(notice);
            if (needsRail)
            {
                if (selectedPart.HasValue)
                {
                    if (!draggingPart)
                        keys.AppendLine(strings.Get("bench.railOptions"));
                }
                else
                {
                    keys.AppendLine(strings.Get("bench.rotate"));
                    keys.AppendLine(strings.Get(mountFound ? "bench.pickRail" : "bench.findMount"));
                }
                if (notice != null)
                    hint = strings.Get(notice);
                else if (partFits)
                    hint = strings.Get("bench.railAligned");
                else if (selectedPart.HasValue)
                    hint = string.Format(strings.Get("bench.railSelected"), ItemLabel(selectedPart.Value));
                else if (mountFound)
                    hint = strings.Get("bench.mountFound");
                else if (pointingAtMount)
                    hint = strings.Get("bench.mountTarget");
            }
            if (needsDial)
            {
                if (!draggingPart)
                    keys.AppendLine(strings.Get(selectedPart.HasValue ? "bench.dialOptions" : "bench.pickDial"));
                if (notice != null)
                    hint = strings.Get(notice);
                else if (partFits)
                    hint = strings.Get("bench.dialAligned");
                else if (selectedPart.HasValue)
                    hint = string.Format(strings.Get("bench.railSelected"), ItemLabel(selectedPart.Value));
            }
            else if (workbench.CanTuneRadio)
                keys.AppendLine(strings.Get("bench.tuneRadio"));
            if (selectedPart.HasValue)
                keys.AppendLine(strings.Get(!draggingPart ? "bench.grabPart" :
                    holdingPartWithKey ? "bench.placePart" : "bench.releasePart"));
            keys.Append(strings.Get("bench.inspect")).Append("     ")
                .Append(strings.Get(selectedPart.HasValue ? "bench.cancelPart" : "bench.close"));
            hud.Show(hint, keys.ToString(), false);
            hud.ShowError(state.Error == null ? null : strings.Get("bench.saveFailed"));
        }

        private static bool CanDiagnose(HomeItem item, LootCatalog.Entry entry) =>
            !item.IsScrapped && !item.IsDiagnosed && entry.benchCheck is BenchCheck.Working or BenchCheck.LampHinge or BenchCheck.LampPower;

        private static bool NeedsRepair(HomeItem item, LootCatalog.Entry entry) =>
            !item.IsScrapped && item.IsDiagnosed && !item.IsRepaired && entry.benchCheck == BenchCheck.LampHinge;

        private static bool NeedsDial(HomeItem item, LootCatalog.Entry entry) =>
            !item.IsScrapped && !item.IsRepaired && entry.benchCheck == BenchCheck.RadioDial;

        private string Describe(HomeItem item, LootCatalog.Entry entry, string fallback, bool atBench)
        {
            if (item.IsScrapped) return strings.Get("bench.scrapCondition");
            if (item.IsRepaired && entry.specialistFee > 0)
                return strings.Get($"item.{item.key}.repairCondition", entry.specialistCondition);
            if (item.IsRepaired && entry.benchCheck == BenchCheck.RadioDial)
                return strings.Get("bench.radioRepaired", fallback);

            var visible = item.IsRepaired ? strings.Get("bench.repaired", fallback) : atBench
                ? ItemInspectionView.VisibleCondition(strings, entry)
                : strings.Get($"item.{item.key}.saleCondition", fallback);
            var statusKey = item.IsDirty ? (item.IsDiagnosed ? "bench.dirtyWorking" : "bench.dirty")
                : item.IsDiagnosed ? (NeedsRepair(item, entry) ? "bench.broken"
                    : entry.benchCheck == BenchCheck.LampPower && !item.IsRepaired ? "bench.powerBroken" : "bench.working")
                : atBench && entry.benchCheck == BenchCheck.Specialist ? "bench.specialist" : null;
            if (statusKey == null)
                return visible;

            var status = strings.Get(statusKey);
            return string.IsNullOrEmpty(visible) ? status : $"{visible}\n{status}";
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
            topics.Add((strings.Get("event.lead.question"), ShowEventLead));
            if (!state.HasAutoWasher)
                topics.Add((strings.Get("washer.title"), () => ShowWasherOffer()));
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

        private string EventLeadLabel()
        {
            var snapshot = state.Snapshot;
            if (snapshot.eventLead == ExpeditionEvent.None) return null;
            var yard = strings.Get(snapshot.eventLeadYard switch
            {
                SearchYard.Workshop => "story.yard",
                SearchYard.Residential => "yard.residential",
                _ => "event.yard.service"
            });
            return string.Format(strings.Get("event.lead.summary"), yard, strings.Get("event." + snapshot.eventLead));
        }

        private void ShowEventLead()
        {
            var saved = state.TryAskEventLead();
            var message = saved ? EventLeadLabel() ?? strings.Get("event.lead.none") : strings.Get("event.lead.saveFailed");
            if (saved && state.Snapshot.eventLead != ExpeditionEvent.None)
                message += "\n\n" + strings.Get("event.lead.expiry");
            hud.TraderDialogue.ShowReply(strings.Get("event.lead.question"), message, strings.Get("dialogue.trader.back"));
        }

        private void ShowWasherOffer(bool saveFailed = false)
        {
            var enough = state.Balance >= TradeCounter.AutoWasherPrice;
            var terms = $"{TradeCounter.AutoWasherPrice} ₽  ·  {BalanceLabel()}";
            var message = $"{terms}\n\n{strings.Get("washer.offer")}";
            if (!enough || saveFailed)
                message += $"\n\n{strings.Get(saveFailed ? "trade.saveFailed" : "trade.insufficient")}";

            hud.TraderDialogue.ShowReply(strings.Get("washer.title"), message, strings.Get("dialogue.trader.back"),
                enough ? (strings.Get("washer.buy"), BuyWasher) : null);
        }

        private void BuyWasher()
        {
            if (state.Trade.BuyAutoWasher())
            {
                receipt = strings.Get("washer.bought");
                ShowStock();
            }
            else
                ShowWasherOffer(state.Error != null);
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
                ShowAppraisalTraining();
            else if (TryGetTurntable(out var item, out var itemStep))
            {
                counter?.Show(item, catalog[item.key].brandMarkingUnreadable);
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

        private void ShowAppraisalTraining(bool saveFailed = false)
        {
            var skill = SkillDefinition.ItemAppraisal;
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
                ShowAppraisalTraining(!saved && state.Error != null);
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

        private void BindIdolView(Component display)
        {
            if (display != null && display.GetComponentInChildren<StoneIdol>(true) is { } idol)
                idol.SetDisplayViewer(viewCamera);
        }

        private bool CanInspectStock(HomeItem item) => item.key == StoneIdol.Id || state.Story.Evidence(item.key) != null;

        private void BeginStockInspection()
        {
            mode = Mode.Evidence;
            reverseEvidence = false;
            view.gameObject.SetActive(false);
            var item = state.Home[selection];
            counter?.Show(item, catalog[item.key].brandMarkingUnreadable);
            ShowEvidence();
        }

        private void ShowEvidence()
        {
            var item = state.Home[selection];
            var evidence = state.Story.Evidence(item.key);
            counter?.Inspect(viewCamera, evidence, reverseEvidence);
            state.ReadStockEvidence(item, reverseEvidence);
            var entry = catalog[item.key];
            var condition = Describe(item, entry, entry.condition, true);
            hud.Inspection.ShowEvidence(state, strings, entry, item.brandId, evidence?.FactOn(reverseEvidence), condition);
            var controls = evidence?.Back != null ? strings.Get("story.stockTagControls") : strings.Get("story.stockInspect");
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
            hud.Inspection.ShowItem(state, strings, catalog[item.key], item.brandId, strings.Get(recording.textKey));
            hud.Show(string.Empty, strings.Get("story.stockInspect"), false);
        }

        private string NeedsLabel() => string.Format(strings.Get("survival.needs"), state.Food, state.Water, Survival.Maximum);

        private void ShowRoutes(string message = null)
        {
            mode = Mode.Routes;
            routes.Clear();
            if (state.CanVisitYard(SearchYard.Service)) routes.Add(new Route(RunLocation.Search, SearchYard.Service));
            routes.Add(new Route(RunLocation.Search, SearchYard.Starter));
            if (state.CanVisitSecondYard) routes.Add(new Route(RunLocation.Search, SearchYard.Workshop));
            if (!state.BeforeFirstDeparture) routes.Add(new Route(RunLocation.Search, SearchYard.Residential));
            if (state.HasBag)
            {
                routes.Add(new Route(RunLocation.Trader));
                if (state.HasPawnshopReferral) routes.Add(new Route(RunLocation.Pawnshop));
                if (state.HasRepairShopAccess) routes.Add(new Route(RunLocation.RepairShop));
                if (state.HasAppraiserAccess) routes.Add(new Route(RunLocation.Appraiser));
            }
            menuSelection = Mathf.Clamp(menuSelection, 0, routes.Count - 1);

            var rows = new StringBuilder();
            for (var i = 0; i < routes.Count; i++)
            {
                var label = strings.Get(DestinationKey(routes[i]));
                if (routes[i].IsResidential && !state.HasResidentialAccess)
                    label = string.Format(strings.Get("home.routeUnlock"), label, GameState.ResidentialAccessPrice);
                AppendMenuRow(rows, i == menuSelection, label);
            }
            var block = RouteBlock(routes[menuSelection]);
            view.Show(strings.Get("home.routes"), NeedsLabel(), rows.ToString().TrimEnd(),
                strings.Get(block == null ? "home.menuChoose" : "home.menuBrowse"), message ?? block, block != null);
        }

        private string RouteBlock(Route route)
        {
            if (state.DebtNoticePending) return strings.Get("home.readLetterFirst");
            if (route.Location != RunLocation.Search) return state.CanVisitContact ? null : strings.Get(route.Location switch
            {
                RunLocation.Pawnshop => "pawnshop.block",
                RunLocation.RepairShop => "repairShop.block",
                RunLocation.Appraiser => "appraiser.block",
                _ => "survival.contactBlock"
            });
            if (route.Yard == SearchYard.Residential && !state.HasResidentialAccess) return null;
            return state.NeedsSleep ? strings.Get("home.sleepRequired") : null;
        }

        private void UpdateRoutes(Keyboard keyboard, bool confirm)
        {
            if (TryMoveSelection(keyboard, ref menuSelection, routes.Count))
                ShowRoutes();
            else if (confirm)
            {
                var route = routes[menuSelection];
                if (RouteBlock(route) != null) return;
                if (route.IsResidential && !state.HasResidentialAccess)
                    ShowResidentialAccess();
                else
                    ShowDeparture(route);
            }
        }

        private static string DestinationKey(Route route) => route switch
        {
            { Location: RunLocation.Trader } => "trader.title",
            { Location: RunLocation.Pawnshop } => "pawnshop.title",
            { Location: RunLocation.Appraiser } => "appraiser.title",
            { Location: RunLocation.RepairShop } => "repairShop.title",
            { Yard: SearchYard.Starter } => "yard.starter",
            { Yard: SearchYard.Residential } => "yard.residential",
            { Yard: SearchYard.Workshop } => "story.yard",
            _ => "event.yard.service"
        };

        private void ShowDeparture(Route route)
        {
            var goingToYard = route.Location == RunLocation.Search;
            if (goingToYard && state.HasSupplyOverflow)
            {
                supplySelection = 0;
                ShowSupplies(strings.Get("survival.overflowBlock"));
                return;
            }

            departure = route;
            mode = Mode.Departure;
            var contactCost = goingToYard ? 0 : state.ContactTripCost(route.Location);
            var food = goingToYard ? Survival.YardFoodCost : Mathf.Min(state.Food, contactCost);
            var water = goingToYard ? Survival.YardWaterCost : Mathf.Min(state.Water, contactCost);
            var exhausted = goingToYard && state.NextDepartureExhausted;
            var cost = !goingToYard && contactCost == 0 ? strings.Get("survival.contactPaid") :
                string.Format(strings.Get("survival.departCost"), food, water);
            if (goingToYard && state.DebtAvailable)
                cost += "\n\n" + DebtSummary() + "\n" + DebtWarning();
            view.Show(strings.Get(DestinationKey(route)), NeedsLabel(), cost, strings.Get("survival.departActions"),
                exhausted ? strings.Get("survival.exhaustedWarning") : state.Error,
                exhausted || state.Error != null, homeStock: true);
        }

        private static void AppendMenuRow(StringBuilder rows, bool selected, string label) =>
            rows.AppendLine(selected ? $"<color=#F0C776>›  {label}</color>" : $"    {label}");

        private void ConfirmDeparture()
        {
            if (departure.Location != RunLocation.Search)
            {
                Travel(departure.Location);
                return;
            }

            switch (departure.Yard)
            {
                case SearchYard.Starter: scenes.DepartStarter(); break;
                case SearchYard.Residential: scenes.DepartResidential(); break;
                case SearchYard.Workshop: scenes.Depart(secondYard: true); break;
                case SearchYard.Service: scenes.Depart(); break;
            }
        }

        private string DebtSummary()
        {
            var run = state.Snapshot;
            if (run.debtRemaining == 0) return strings.Get("debt.cleared");
            var summary = string.Format(strings.Get("debt.summary"), run.debtRemaining,
                strings.Get(run.debtCollectors ? "debt.collectors" : "debt.bank"),
                TrashHunter.Debt.Payment(run), TrashHunter.Debt.PaymentDue(run), TrashHunter.Debt.Overdue(run));
            if (run.debtPayment == 0 && run.debtArrears.Length == 0) summary += "\n" + strings.Get("debt.prepaid");
            if (state.AtHome && run.debtCollectors && state.Expedition == Debt.CollectorsReturn) summary += "\n" + strings.Get("debt.transfer");
            return summary;
        }

        private string DebtWarning()
        {
            var run = state.Snapshot;
            if (TrashHunter.Debt.Overdue(run) == 0) return strings.Get("debt.safe");
            if (!run.debtCollectors)
                return string.Format(strings.Get("debt.bankWarning"), Debt.CollectorsReturn);
            return strings.Get(run.debtStrikes == 0 ? "debt.beatingWarning" : "debt.defeatWarning");
        }

        private void ShowDebtCall()
        {
            mode = Mode.DebtCall;
            view.ShowDebtCall(state, strings);
        }

        private void ShowDebtNotice()
        {
            mode = Mode.DebtNotice;
            var notice = string.Format(strings.Get("debt.noticeTerms"), Debt.Principal, Debt.InitialInstallment, Debt.FirstDue);
            view.Show(strings.Get("debt.noticeTitle"), string.Empty, strings.Get("debt.noticeScene") + "\n\n" + notice,
                strings.Get("debt.noticeAction"), state.Error, state.Error != null);
        }

        private void ShowDebt(string message = null)
        {
            mode = Mode.Debt;
            view.Show(strings.Get("debt.title"), BalanceLabel(), DebtSummary() + "\n\n" + DebtWarning(),
                strings.Get("debt.actions"), message ?? state.Error, message != null || state.Error != null, homeStock: true);
        }

        private void ShowDefeat()
        {
            mode = Mode.Defeat;
            view.Show(strings.Get("debt.defeatTitle"), string.Empty, strings.Get("debt.defeatBody"), strings.Get("debt.defeatActions"), state.Error);
        }

        private void ShowSupplies(string message = null)
        {
            mode = Mode.Supplies;
            supplySelection = Mathf.Clamp(supplySelection, 0, Mathf.Max(0, state.Supplies.Count - 1));
            var rows = new StringBuilder();
            for (int i = 0; i < state.Supplies.Count; i++)
            {
                var portion = state.Supplies[i];
                var label = portion.id == Survival.Tea
                    ? strings.Get("appliance.teaStock")
                    : string.Format(strings.Get("survival.portionRow"), strings.ItemName(portion.id, catalog[portion.id].name),
                        Survival.Refill(portion.id), strings.Get(portion.inCarrier ? "survival.carrier" : "survival.stock"));
                label += " · " + strings.Get(Survival.RiskKey(portion.risk));
                rows.AppendLine(i == supplySelection ? $"<color=#F0C776>›  {label}</color>" : $"    {label}");
            }
            var summary = $"{NeedsLabel()} · {string.Format(strings.Get("survival.stockCount"), state.SupplyCount, Survival.StockLimit)}";
            foreach (var item in state.Home)
                if (item.HasLiquid) rows.AppendLine("    " + strings.ItemName(item.key, catalog[item.key].name) + " · " + strings.Get(HomeAppliance.StateLabel(item.use)));
            var actions = state.Supplies.Count == 0 ? strings.Get("survival.closeSupplies") :
                strings.Get(state.Supplies[supplySelection].id == Survival.Tea ? "appliance.teaActions" : "survival.supplyActions");
            view.Show(strings.Get("survival.supplies"), summary,
                rows.Length == 0 ? strings.Get("survival.empty") : rows.ToString().TrimEnd(), actions,
                message ?? state.Error, message != null || state.Error != null, homeStock: false);
        }

        private void UpdateSupplies(Keyboard keyboard, bool confirm)
        {
            if (state.Supplies.Count == 0) return;
            if (keyboard.upArrowKey.wasPressedThisFrame) supplySelection = Mathf.Max(0, supplySelection - 1);
            else if (keyboard.downArrowKey.wasPressedThisFrame) supplySelection = Mathf.Min(state.Supplies.Count - 1, supplySelection + 1);
            else if (confirm)
            {
                if (state.Supplies[supplySelection].id == Survival.Tea) { ShowSupplies(strings.Get("appliance.needBrewing")); return; }
                state.ResolveSupply(supplySelection, consume: true);
            }
            else if (keyboard.deleteKey.wasPressedThisFrame) state.ResolveSupply(supplySelection, consume: false);
            else if (keyboard.spaceKey.wasPressedThisFrame)
            {
                if (!state.ResolveSupply(supplySelection, consume: false, store: true))
                {
                    ShowSupplies(state.Error ?? strings.Get("survival.noRoom"));
                    return;
                }
            }
            else return;
            ShowSupplies();
        }

        private string ShopUnavailable(string id)
        {
            if (state.SupplyCount >= Survival.StockLimit) return strings.Get("shop.full");
            if (state.Balance < Survival.ShopPrice(id)) return strings.Get("shop.funds");
            return null;
        }

        private void ShowShop(string message = null, bool warning = false)
        {
            mode = Mode.Shop;
            shopTickets.Clear();
            foreach (var item in state.Home)
                if (LotteryTicket.CanPresent(item)) shopTickets.Add(item);

            var supplyRows = Survival.ShopIds.Length;
            if (shopTickets.Count == 0) shopSelection = Mathf.Min(shopSelection, supplyRows - 1);
            var ticketsSelected = shopSelection == supplyRows;
            var rows = new StringBuilder();
            for (var i = 0; i < supplyRows; i++)
            {
                var id = Survival.ShopIds[i];
                var label = id == Survival.Tea
                    ? string.Format(strings.Get("appliance.teaShop"), Survival.ShopPrice(id))
                    : string.Format(strings.Get("shop.row"), strings.ItemName(id, catalog[id].name),
                        Survival.Refill(id), Survival.ShopPrice(id));
                rows.AppendLine(i == shopSelection ? $"<color=#F0C776>›  {label}</color>" : $"    {label}");
            }
            if (shopTickets.Count > 0)
            {
                var label = strings.Get("shop.tickets");
                rows.AppendLine(ticketsSelected ? $"<color=#F0C776>›  {label}</color>" : $"    {label}");
            }
            var summary = $"{BalanceLabel()} · {string.Format(strings.Get("survival.stockCount"), state.SupplyCount, Survival.StockLimit)}";
            var unavailable = ticketsSelected ? null : ShopUnavailable(Survival.ShopIds[shopSelection]);
            var actions = ticketsSelected ? "shop.ticketChoose" : unavailable == null ? "shop.actions" : "shop.browse";
            view.Show(strings.Get("shop.title"), summary, rows.ToString().TrimEnd(),
                strings.Get(actions), message ?? unavailable, warning || message == null && unavailable != null, leftPanel: true);
        }

        private void UpdateShop(Keyboard keyboard, bool confirm)
        {
            if (keyboard.upArrowKey.wasPressedThisFrame) shopSelection = Mathf.Max(0, shopSelection - 1);
            else if (keyboard.downArrowKey.wasPressedThisFrame)
                shopSelection = Mathf.Min(Survival.ShopIds.Length - (shopTickets.Count == 0 ? 1 : 0), shopSelection + 1);
            else if (confirm)
            {
                if (shopSelection == Survival.ShopIds.Length)
                {
                    ticketSelection = 0;
                    ShowShopTickets();
                    return;
                }
                var id = Survival.ShopIds[shopSelection];
                var unavailable = ShopUnavailable(id);
                if (unavailable != null) ShowShop(unavailable, true);
                else if (state.BuySupply(id)) ShowShop(strings.Get("shop.bought"));
                else ShowShop(state.Error, true);
                return;
            }
            else return;
            ShowShop();
        }

        private void ShowShopTickets(string message = null, bool warning = false)
        {
            if (!state.TryGetHomeItem(shopTickets[ticketSelection], out var item))
            {
                ShowShop();
                return;
            }

            mode = Mode.ShopTickets;
            var number = string.Format(strings.Get("shop.ticketNumber"), item.expedition, ticketSelection + 1, shopTickets.Count);
            var prize = item.ticket.Prize(item.expedition);
            var status = strings.Get(item.ticket.ResultText ?? "ticket.incomplete");
            var payable = prize > 0 && !item.ticket.paid;
            var details = payable ? $"{number}\n{status} · {prize} ₽" : $"{number}\n{status}";
            view.Show(strings.Get("shop.tickets"), BalanceLabel(), details,
                strings.Get(payable ? "shop.ticketClaim" : "shop.browse"), message, warning, leftPanel: true);
        }

        private void UpdateShopTickets(Keyboard keyboard, bool confirm)
        {
            if (keyboard.upArrowKey.wasPressedThisFrame)
                ticketSelection = Mathf.Max(0, ticketSelection - 1);
            else if (keyboard.downArrowKey.wasPressedThisFrame)
                ticketSelection = Mathf.Min(shopTickets.Count - 1, ticketSelection + 1);
            else if (confirm)
            {
                if (!state.TryGetHomeItem(shopTickets[ticketSelection], out var item) ||
                    item.ticket.paid || item.ticket.Prize(item.expedition) <= 0) return;

                if (state.ClaimLotteryPrize(item, out var prize))
                    ShowShopTickets($"+{prize} ₽");
                else
                    ShowShopTickets(state.Error ?? strings.Get("shop.ticketUnavailable"), true);
                return;
            }
            else return;
            ShowShopTickets();
        }

        private void Travel(RunLocation destination)
        {
            if (!scenes.SaveAndTravel(() => state.TravelBetweenSettlements(destination)))
                ShowStock();
        }

        internal void ShowStock(string error = null)
        {
            if (state.Defeated) { ShowDefeat(); return; }
            if (state.InDebtCall) { ShowDebtCall(); return; }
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
            selection = Mathf.Clamp(selection, 0, Mathf.Max(0, state.Home.Count - 1));
            if (location is RunLocation.Pawnshop or RunLocation.RepairShop or RunLocation.Appraiser)
            {
                BeginFreeWalk();
                mode = AtAppraiser ? Mode.AppraiserWalk : AtRepairShop ? Mode.RepairShopWalk : Mode.PawnshopWalk;
                hud.ShowError(error ?? state.Error);
                hud.Show(string.Empty, strings.Get("home.walkControls"), true);
                return;
            }
            if (!AtTrader)
            {
                ApplyHomeFixtures();
                BeginHomeWalk(error ?? state.Error);
                return;
            }

            BeginFreeWalk();
            mode = Mode.TraderWalk;
            hud.Show(string.Empty, string.Empty, true);
            error ??= state.Error;
            hud.ShowFeedback(error ?? receipt, error != null);
            receiptUntil = error == null && receipt != null ? Time.time + 3f : 0f;
            receipt = null;
        }

        private void ShowTraderItems()
        {
            mode = Mode.Trader;
            var details = StockRows(state.Home, selection, "home.empty", 3);
            var keys = strings.Get("journal.open") + "     " + strings.Get("trader.actions");
            if (!state.HasBackpack) keys = strings.Get("backpack.open") + "     " + keys;
            if (!state.HasCart) keys = strings.Get("cart.buy") + "     " + keys;
            if (state.Home.Count > 0)
            {
                var trade = strings.Get("trader.offer");
                if (CanInspectStock(state.Home[selection]))
                    trade += "     " + strings.Get("story.inspectKey");
                keys = trade + "\n" + keys;
            }
            var tool = SelectedToolAction();
            if (tool != null) keys = tool + "     " + keys;
            if (state.DebtAvailable)
            {
                details += "\n" + DebtSummary();
                keys += "     " + strings.Get("debt.open");
            }
            view.Show(Title, BalanceLabel(), details, keys,
                state.Error ?? EventLeadLabel(), state.Error != null, homeStock: true);
        }

        private string StockRows() => StockRows(state.Home, selection, "home.empty");

        private string StockRows(IReadOnlyList<HomeItem> items, int selected, string emptyKey, int visible = VisibleRows)
        {
            var count = items.Count;
            var first = Mathf.Clamp(selected - visible / 2, 0, Mathf.Max(0, count - visible));
            var rows = new StringBuilder();
            for (var i = first; i < Mathf.Min(first + visible, count); i++)
                AppendMenuRow(rows, i == selected, StockLabel(items[i]));
            return count == 0 ? strings.Get(emptyKey) : rows.ToString().TrimEnd();
        }

        private string SelectedToolAction() => SelectedFuel != null ? strings.Get(SelectedFuel + ".equip") :
            SelectedExtinguisher ? strings.Get("foam.equip") :
            SelectedPaint != SprayColor.None ? strings.Get("paint.equip") : null;

        private void ShowHomeStock()
        {
            mode = Mode.HomeStock;
            var actions = new List<string>();
            if (state.Home.Count > 1) actions.Add(strings.Get("home.browse"));
            if (CanPlaceSelected) actions.Add(strings.Get("placement.place"));
            if (CanStageRinse) actions.Add(strings.Get("home.rinseStage"));
            if (state.Home.Count > 0 && state.Home[selection].installed) actions.Add(strings.Get("placement.remove"));
            var tool = SelectedToolAction();
            if (tool != null) actions.Add(tool);
            if (state.HasBackpack || state.HasCart)
                actions.Add(string.Format(strings.Get("cart.select"), strings.Get(CarrierName(state.SelectedCarrier))));
            actions.Add(strings.Get("trade.cancel"));
            view.Show(strings.Get("home.stockTitle"), BalanceLabel(), StockRows(), string.Join("     ", actions),
                state.Error, state.Error != null, homeStock: true);
        }

        private void BuyWorkbench()
        {
            var pose = freeWalkPose;
            var body = player.GetComponent<CharacterController>();
            if (workbenchFootprint != null && workbenchFootprint.bounds.Intersects(body.bounds))
            {
                // The bench faces the aisle on its negative Z side.
                pose.position.z += workbenchFootprint.bounds.min.z - body.bounds.max.z - body.skinWidth;
            }
            if (state.BuyWorkbench(pose))
            {
                freeWalkPose = pose;
                ShowStock();
                hud.ShowFeedback(strings.Get("home.workbenchBought"), false);
            }
            else ShowWorkbenchOffer();
        }

        private void ShowWorkbenchOffer()
        {
            mode = Mode.WorkbenchOffer;
            var enough = state.Balance >= GameState.WorkbenchPrice;
            var message = enough ? state.Error : strings.Get("trade.insufficient");
            view.Show(strings.Get("home.workbenchTitle"), $"{GameState.WorkbenchPrice} ₽  ·  {BalanceLabel()}",
                strings.Get("home.workbenchDetail"), strings.Get(enough ? "home.buyWorkbench" : "trade.cancel"),
                message, message != null, homeStock: true);
        }

        private void ShowWorkstation()
        {
            mode = Mode.Workstation;
            var rows = new StringBuilder();
            AppendMenuRow(rows, menuSelection == 0, strings.Get("bench.toolboxTitle"));
            var row = 1;
            if (CanUseBench) AppendMenuRow(rows, menuSelection == row++, strings.Get("home.repairStation"));
            if (state.HasAutoWasher) AppendMenuRow(rows, menuSelection == row, strings.Get("washer.title"));
            view.Show(strings.Get("home.workstation"), BalanceLabel(), rows.ToString().TrimEnd(),
                strings.Get("home.menuChoose"), homeStock: true);
        }

        private void UpdateWorkstation(Keyboard keyboard, bool confirm)
        {
            var count = 1 + (CanUseBench ? 1 : 0) + (state.HasAutoWasher ? 1 : 0);
            if (TryMoveSelection(keyboard, ref menuSelection, count))
                ShowWorkstation();
            else if (confirm)
            {
                if (menuSelection == 0) OpenToolbox();
                else if (menuSelection == 1 && CanUseBench) OpenBench();
                else OpenWasher();
            }
        }

        private void OpenWasher(string message = null)
        {
            mode = Mode.Washer;
            washerCursor = 0;
            washerSelection.Clear();
            washerCandidates.Clear();
            foreach (var item in state.Home)
                if (item.IsDirty && !item.HasLiquid && !state.TapeLoaded(item))
                    washerCandidates.Add(item);
            ShowWasher(message);
        }

        private void OpenToolbox()
        {
            partCandidates.Clear();
            foreach (var item in state.Home)
                if (LootCatalog.IsWorkbenchPart(item.key)) partCandidates.Add(item);
            partSelection = 0;
            mode = Mode.Toolbox;
            ShowToolbox();
        }

        private void ShowToolbox()
        {
            var rows = new StringBuilder();
            var first = Mathf.Clamp(partSelection - VisibleRows / 2, 0, Mathf.Max(0, partCandidates.Count - VisibleRows));
            for (var i = first; i < Mathf.Min(first + VisibleRows, partCandidates.Count); i++)
            {
                var part = partCandidates[i];
                var label = $"{ItemLabel(part)} · {strings.Get($"item.{part.key}.saleCondition", catalog[part.key].condition)}";
                rows.AppendLine(i == partSelection ? $"<color=#F0C776>›  {label}</color>" : $"    {label}");
            }
            view.Show(strings.Get("bench.toolboxTitle"), BalanceLabel(), partCandidates.Count == 0 ? strings.Get("bench.toolboxEmpty") : rows.ToString().TrimEnd(),
                strings.Get("home.browse") + "     " + strings.Get("trade.cancel"), homeStock: true);
        }

        private void UpdateWasher(Keyboard keyboard, bool confirm)
        {
            var loaded = state.WasherLoad.Count > 0;
            var ready = state.WasherReady;
            if (confirm && (loaded ? ready : washerSelection.Count > 0))
            {
                var committed = loaded ? state.UnloadWasher() : state.LoadWasher(washerSelection);
                if (committed)
                    OpenWasher(loaded ? strings.Get("washer.collected") : null);
                else
                    ShowWasher();
                return;
            }

            var items = WasherRows;
            if (items.Count > 0)
            {
                var cursor = washerCursor;
                if (keyboard.upArrowKey.wasPressedThisFrame)
                    washerCursor = Mathf.Max(0, washerCursor - 1);
                else if (keyboard.downArrowKey.wasPressedThisFrame)
                    washerCursor = Mathf.Min(items.Count - 1, washerCursor + 1);

                if (!loaded && keyboard.spaceKey.wasPressedThisFrame)
                {
                    var item = items[washerCursor];
                    if (!washerSelection.Add(item))
                        washerSelection.Remove(item);
                    ShowWasher();
                    return;
                }
                if (washerCursor != cursor)
                {
                    ShowWasher();
                    return;
                }
            }

            if (ready != washerReadyShown)
                ShowWasher();
        }

        private IReadOnlyList<HomeItem> WasherRows =>
            state.WasherLoad.Count > 0 ? state.WasherLoad : washerCandidates;

        private void ShowWasher(string message = null)
        {
            var loaded = state.WasherLoad.Count > 0;
            washerReadyShown = state.WasherReady;
            var items = WasherRows;
            var summary = loaded ? strings.Get(washerReadyShown ? "washer.ready" : "washer.running")
                : string.Format(strings.Get("washer.selected"), washerSelection.Count);
            var first = Mathf.Clamp(washerCursor - VisibleRows / 2, 0, Mathf.Max(0, items.Count - VisibleRows));
            var rows = new StringBuilder();
            for (var i = first; i < Mathf.Min(first + VisibleRows, items.Count); i++)
            {
                var item = items[i];
                var label = ItemLabel(item);
                if (!loaded)
                    label = $"{(washerSelection.Contains(item) ? "[x]" : "[ ]")}  {label}";
                rows.AppendLine(i == washerCursor ? $"<color=#F0C776>›  {label}</color>" : $"    {label}");
            }

            var actions = new List<string>(4);
            if (items.Count > 1)
                actions.Add(strings.Get("home.browse"));
            if (!loaded && items.Count > 0)
                actions.Add(strings.Get("washer.select"));
            if (washerSelection.Count > 0 || washerReadyShown)
                actions.Add(strings.Get(loaded ? "washer.collect" : "washer.load"));
            actions.Add(strings.Get("trade.cancel"));
            var details = items.Count == 0 ? strings.Get("washer.empty") : rows.ToString().TrimEnd();
            var error = state.Error == null ? null : strings.Get("trade.saveFailed");
            view.Show(strings.Get("washer.title"), summary, details, string.Join("     ", actions),
                error ?? message, error != null, homeStock: true);
        }

        private string StockLabel(HomeItem item)
        {
            var label = ItemLabel(item);
            var entry = catalog[item.key];
            var feature = item.IsScrapped ? null : item.IsDirty ? "bench.stockDirty" : item.IsRepaired
                ? (entry.specialistFee > 0 ? $"item.{item.key}.repairStock"
                    : entry.benchCheck == BenchCheck.RadioDial ? "bench.stockDialInstalled" : "bench.stockRepaired")
                : entry.benchCheck switch
                {
                    BenchCheck.LampHinge => "bench.stockDamaged",
                    BenchCheck.LampPower => item.IsDiagnosed ? "bench.stockDiagnosed" : "bench.stockUnknown",
                    BenchCheck.RadioDial => "bench.stockDialMissing",
                    _ => null
                };
            if (feature != null) label += $" · {strings.Get(feature)}";
            if (state.TapeLoaded(item)) label += " · " + strings.Get("appliance.tapeLoaded");
            if (item.installed) label += " · " + strings.Get(item.placed ? "placement.placed" : "appliance.installed");
            if (item.HasLiquid) label += " · " + strings.Get(HomeAppliance.StateLabel(item.use));
            return label;
        }

        private string ItemLabel(HomeItem item)
        {
            var name = strings.ItemName(item.key, catalog[item.key].Definition.Name);
            if (item.IsRepaired)
                name = strings.Get($"item.{item.key}.repairedName", name);
            if (item.IsScrapped) name = string.Format(strings.Get("bench.scrapName"), name);
            if (!string.IsNullOrEmpty(item.partSource))
                name = string.Format(strings.Get("bench.partOrigin"), name, catalog[item.partSource].ModelCode);
            if (!item.IsScrapped && catalog[item.key].modelId == "sv17" && (AtAppraiser || item.seriesChecked))
            {
                var brand = catalog[item.key].BrandFor(item.brandId);
                name = brand == null ? "SV-17" : $"SV-17 {strings.BrandName(brand)}";
                if (item.seriesChecked)
                    name += " · " + strings.Get(item.ConfirmedRare ? "appraiser.rare" : "appraiser.common");
            }
            return string.Format(strings.Get("stock.item"), name, item.expedition);
        }

        private void BeginSale()
        {
            var pawnshop = location == RunLocation.Pawnshop;
            if (!pawnshop && state.Home.Count == 0)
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
                var quote = state.Trade.Quote(item, location, out var block);
                var entry = catalog[item.key];
                var canSell = block == null && quote.Price > 0;
                var info = block != null ? strings.Get(block)
                    : !canSell ? strings.Get(pawnshop ? "pawnshop.unsellable" : "sale.table.unsellable")
                    : Describe(item, entry, quote.Condition, false);
                if (pawnshop && canSell)
                {
                    var discount = entry.BaseValueFor(item.brandId) - quote.Appraisal;
                    info += "\n" + (item.ConfirmedRare
                        ? string.Format(strings.Get("appraiser.bonus"), quote.Appraisal, SaleOffer.PawnshopBonusPercent, SaleOffer.RareSeriesBonus)
                        : string.Format(strings.Get("pawnshop.appraisal"), quote.Appraisal, discount, SaleOffer.PawnshopBonusPercent));
                }
                var label = ItemLabel(item);
                if (item.seriesChecked && !item.IsScrapped)
                {
                    label = string.Format(strings.Get("stock.item"), "SV-17", item.expedition);
                    info = strings.Get(item.ConfirmedRare ? "appraiser.rare" : "appraiser.common") + " · " + info;
                }
                items.Add(new SaleTableView.Item(quote, label, info, canSell));
            }

            hud.SaleTable.Open(strings, items, BalanceLabel(), MoveTableItem, ConfirmTableSale, CancelTableSale, pawnshop);
            if (pawnshop) RefreshOrder();
            if (pawnshop && !state.HasAppraiserAccess && items.Exists(item => item.CanSell))
            {
                if (state.UnlockAppraiser()) hud.SaleTable.ShowReferral();
                else hud.SaleTable.ShowFailure();
            }
        }

        private void MoveTableItem(SaleOffer quote, bool toTable)
        {
            if (toTable)
                tableOffers.Add(quote);
            else
                tableOffers.Remove(quote);
            counter?.ShowTable(tableOffers, catalog);
            if (location == RunLocation.Pawnshop) RefreshOrder();
        }

        private void RefreshOrder()
        {
            confirmingOrder = false;
            var order = state.Quests.CounterOrder();
            if (order == null) return;

            var description = state.Trade.DescribeOrder(order);
            var terms = description.Terms(strings) + "\n";
            var table = hud.SaleTable;
            if (!state.Quests.IsActive(order.id))
            {
                table.ShowOrder(terms + strings.Get("order.accept"), () =>
                {
                    if (state.Quests.Accept(order.id)) RefreshOrder();
                    else table.ShowFailure();
                });
                return;
            }

            if (tableOffers.Count != 1 || !state.Trade.MatchesOrder(order, tableOffers[0].Item))
            {
                table.ShowOrder(terms + (tableOffers.Count == 0 ? description.Progress(strings) :
                    strings.Get(tableOffers.Count > 1 ? "order.single" : "order.wrong")), null);
                return;
            }

            var item = tableOffers[0].Item;
            var price = order.OrderPrice(item.teaBonus);
            table.ShowOrder(terms + string.Format(strings.Get("order.submit"), price), () =>
            {
                confirmingOrder = true;
                var prompt = string.Format(strings.Get("order.confirm"), ItemLabel(item), price);
                table.ShowOrder(prompt, () => ConfirmOrder(order.id, item, price), price);
            });
        }

        private void ConfirmOrder(string id, HomeItem item, long price)
        {
            if (mode != Mode.SaleTable || !confirmingOrder || tableOffers.Count != 1 ||
                !tableOffers[0].Item.Equals(item)) return;
            if (!state.SubmitOrder(id, item, price))
            {
                hud.SaleTable.ShowFailure();
                return;
            }
            ShowStock();
            hud.ShowFeedback(string.Format(strings.Get("order.paid"), price), false);
        }

        private void ConfirmTableSale(long total)
        {
            if (mode != Mode.SaleTable || confirmingOrder || tableOffers.Count == 0)
                return;
            if (!state.Trade.SellTogether(tableOffers))
            {
                hud.SaleTable.ShowFailure();
                return;
            }

            receipt = string.Format(strings.Get("sale.table.receipt"), total);
            ShowStock();
            if (location == RunLocation.Pawnshop)
                hud.ShowFeedback(receipt, false);
        }

        private void CancelTableSale()
        {
            if (confirmingOrder)
            {
                RefreshOrder();
                return;
            }
            if (location == RunLocation.Pawnshop)
            {
                ShowStock();
                return;
            }

            CloseTableSale();
            OpenDialogue();
        }

        private void CloseTableSale()
        {
            if (mode != Mode.SaleTable)
                return;
            confirmingOrder = false;
            hud.SaleTable.Hide();
            tableOffers.Clear();
            counter?.Hide();
        }

        private void ShowSale(string message = null)
        {
            mode = Mode.Sale;
            counter?.Show(offer.Item, catalog[offer.Item.key].brandMarkingUnreadable);
            var condition = Describe(offer.Item, catalog[offer.Item.key], offer.Condition, false);
            var saleBlock = state.Trade.SaleBlock(offer.Item);
            var keys = strings.Get(saleBlock == null && offer.Price > 0 ? "sale.actions" : "trade.cancel");
            if (CanInspectStock(offer.Item))
                keys = $"{strings.Get("story.inspectKey")}     {keys}";
            if (state.Trade.RepairPrice(offer.Item) > 0)
                keys = $"{strings.Get("repair.open")}     {keys}";
            var price = saleBlock == null ? $"{offer.Price} ₽" : string.Empty;
            if (saleBlock != null)
                condition = offer.Item.IsRepaired ? $"{condition}\n{strings.Get(saleBlock)}" : strings.Get(saleBlock);
            else if (offer.Price <= 0)
                condition = strings.Get("sale.table.unsellable");
            else if (offer.HasTeaBonus)
                condition = $"{string.Format(strings.Get("sale.teaBonus"), SaleOffer.TeaBonusPercent)}\n{condition}";
            view.Show(strings.Get("sale.title"), price, $"{ItemLabel(offer.Item)}\n{condition}",
                keys, state.Error ?? message, state.Error != null, homeStock: counter != null);
        }

        private void ShowRadios()
        {
            mode = Mode.AppraiserStock;
            radios.Clear();
            foreach (var item in state.Home)
                if (catalog[item.key].modelId == "sv17" && !item.IsScrapped) radios.Add(item);
            radioSelection = Mathf.Clamp(radioSelection, 0, Mathf.Max(0, radios.Count - 1));
            var selected = radios.Count == 0 ? default : radios[radioSelection];
            var result = !selected.seriesChecked ? null : selected.ConfirmedRare
                ? string.Format(strings.Get("appraiser.confirmed"), SaleOffer.RareSeriesBonus)
                : strings.Get("appraiser.standard");
            view.Show(Title, BalanceLabel(), StockRows(radios, radioSelection, "appraiser.empty"),
                strings.Get(radios.Count == 0 ? "trade.cancel" : selected.seriesChecked ? "home.menuBrowse" : "home.menuChoose"),
                result, leftPanel: true);
        }

        private void ShowAppraisal(bool failed = false)
        {
            var item = radios[radioSelection];
            var fee = state.Trade.SeriesFee(item);
            var enough = state.Balance >= fee;
            var details = ItemLabel(item) + "\n" + string.Format(strings.Get("appraiser.offer"),
                state.Quote(item).Appraisal, SaleOffer.RareSeriesBonus);
            var warning = failed ? strings.Get("trade.saveFailed") : enough ? null : strings.Get("trade.insufficient");
            mode = Mode.Appraisal;
            view.Show(Title, $"{fee} ₽  ·  {BalanceLabel()}", details,
                strings.Get(enough ? "appraiser.pay" : "trade.cancel"), warning, warning != null, leftPanel: true);
        }

        private void ShowRepairShopStock(string message = null, bool warning = false)
        {
            mode = Mode.RepairShopStock;
            repairCandidates.Clear();
            foreach (var item in state.Home)
            {
                if (state.Trade.RepairPrice(item) > 0)
                    repairCandidates.Add(item);
            }
            repairSelection = Mathf.Clamp(repairSelection, 0, Mathf.Max(0, repairCandidates.Count - 1));
            var actions = strings.Get(repairCandidates.Count > 0 ? "home.menuChoose" : "trade.cancel");
            if (!state.HasLearnedSkill(SkillDefinition.LampDiagnosis.Id))
            {
                message ??= strings.Get("skill.lamp.offer");
                if (state.CanLearnSkill(SkillDefinition.LampDiagnosis))
                    actions = $"{strings.Get("skill.lamp.show")}\n{actions}";
            }
            view.Show(Title, BalanceLabel(), StockRows(repairCandidates, repairSelection, "repairShop.empty"),
                actions, message, warning, homeStock: true);
        }

        private void ShowRepair(bool saveFailed = false)
        {
            var price = state.Trade.RepairPrice(repairItem);
            if (price <= 0)
            {
                if (AtRepairShop) ShowRepairShopStock();
                else ShowStock();
                return;
            }

            mode = Mode.Repair;
            var enough = state.Balance >= price;
            var message = saveFailed ? strings.Get("trade.saveFailed") :
                enough ? null : strings.Get("trade.insufficient");
            var item = repairItem;
            var key = $"item.{item.key}";
            var work = strings.Get(key + ".repairDetail");
            var details = $"{ItemLabel(item)}\n{work}";
            if (AtRepairShop)
            {
                var defect = item.key == "lamp-power-open" ? strings.Get("repairShop.lampDefect")
                    : strings.Get(key + ".saleCondition", strings.Get(key + ".condition", catalog[item.key].condition));
                details = $"{ItemLabel(item)}\n{string.Format(strings.Get("repairShop.diagnosis"), defect)}\n{work}";
            }
            view.Show(strings.Get(key + ".repairTitle"), $"{price} ₽  ·  {BalanceLabel()}",
                details,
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

        private static string CarrierName(Carrier carrier) => carrier switch
        {
            Carrier.Cart => "bag.cart",
            Carrier.Backpack => "bag.backpack",
            _ => "bag.title"
        };

        private void CycleCarrier()
        {
            var next = state.SelectedCarrier switch
            {
                Carrier.WaistBag when state.HasBackpack => Carrier.Backpack,
                Carrier.WaistBag or Carrier.Backpack when state.HasCart => Carrier.Cart,
                _ => Carrier.WaistBag
            };
            if (!state.SelectCarrier(next) && state.HasSupplyOverflow)
                ShowSupplies(strings.Get("survival.overflowBlock"));
            else ShowHomeStock();
        }

        private void ShowCart(bool saveFailed = false)
        {
            mode = Mode.Cart;
            var enough = state.Balance >= TradeCounter.CartPrice;
            var message = saveFailed ? strings.Get("trade.saveFailed") :
                enough ? null : strings.Get("trade.insufficient");
            view.Show(strings.Get("bag.cart"), $"{TradeCounter.CartPrice} ₽  ·  {BalanceLabel()}",
                strings.Get("cart.detail"), strings.Get(enough ? "backpack.actions" : "trade.cancel"),
                message, message != null, homeStock: counter != null);
        }

        private void ShowResidentialAccess(bool saveFailed = false)
        {
            mode = Mode.ResidentialAccess;
            var enough = state.Balance >= GameState.ResidentialAccessPrice;
            var message = saveFailed ? strings.Get("trade.saveFailed") :
                enough ? null : strings.Get("trade.insufficient");
            view.Show(strings.Get("yard.residential"), $"{GameState.ResidentialAccessPrice} ₽  ·  {BalanceLabel()}",
                strings.Get("yard.accessDetail"), strings.Get(enough ? "backpack.actions" : "trade.cancel"),
                message, message != null, homeStock: workbench != null);
        }

        private string BalanceLabel() => string.Format(strings.Get("home.balance"), state.Balance);

        private void CloseBench()
        {
            if (mode is not (Mode.Bench or Mode.BenchInspect or Mode.BenchDiagnosis or Mode.BenchParts or Mode.BenchExtract))
                return;

            mountFound = false;
            pointingAtMount = false;
            selectedPart = null;
            draggingPart = false;
            holdingPartWithKey = false;
            partFits = false;
            partCandidates.Clear();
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
            homePlacement?.PauseTapes();
            mode = Mode.Pause;
            view.Show(strings.Get("pause.title"), string.Empty,
                strings.Get(location switch
                {
                    RunLocation.Trader => "pause.trader",
                    RunLocation.Pawnshop => "pause.pawnshop",
                    RunLocation.Appraiser => "pause.appraiser",
                    RunLocation.RepairShop => "pause.repairShop",
                    _ => "pause.home"
                }), strings.Get("pause.actions") + "\n" + hud.ComfortActions(strings),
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
                if (mode == Mode.DebtCall)
                    ShowDebtCall();
                else if (mode == Mode.Paint)
                {
                    EndPainting();
                    ShowStock();
                }
                else if (mode == Mode.HomePlace)
                {
                    EndHomePlacement();
                }
                else if (mode is Mode.HomeWalk or Mode.TraderWalk or Mode.PawnshopWalk or Mode.RepairShopWalk or Mode.AppraiserWalk)
                {
                    EndFreeWalk();
                    ShowStock();
                }
                else
                    Pause();
                return false;
            }

            quitting = true;
            return true;
        }

        private void OnDestroy()
        {
            windowShadow?.Stop();
            Application.wantsToQuit -= SaveBeforeQuit;
        }
    }
}
