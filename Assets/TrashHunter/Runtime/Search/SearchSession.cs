using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TrashHunter
{
    public sealed class SearchSession : MonoBehaviour
    {
        private enum Mode { Search, Paint, Return, Pause, Continue, LoadError, Journal, DebtImpact, DebtEncounter, DebtCall }
        private enum YardAction { None, Food, Item, OpenPackage, ResumeGrip, DropItem, FuseBox, GripCart, ReleaseCart, Exit, CartMissing, HandsBusy, Climb, InspectItem }
        private enum ItemUse { None, Consume, Television, Lamp, Door, Antenna, Squeeze, Crush, Inspect, TuneRadio, FlipEvidence, Tool, Cache, Mechanical }
        // Contact frames in the two 30 fps Encounter clips.
        private const float FirstBlow = 50f / 30f;
        private const float SecondBlow = 68f / 30f;
        private const float DebtImpactDuration = 3.5f;
        private const float HandTapDuration = .4f;

        [SerializeField] private Transform outside;
        [SerializeField] private Transform yardEntry;
        [SerializeField] private Transform inside;
        [SerializeField] private BoxCollider containerFloor;
        [SerializeField] private Transform exit;
        [SerializeField] private SearchItem[] items = Array.Empty<SearchItem>();
        [SerializeField] private Collider starterBag;
        [SerializeField] private Collider starterFood;
        [SerializeField] private GameObject legacyStarterBin;
        [SerializeField] private BoxCollider compactStarterFloor;
        [SerializeField] private Collider compactStarterBag;
        [SerializeField] private GameObject radioInspectionPrefab;
        [SerializeField] private bool naturalYardLighting;
        [SerializeField] private MeshRenderer[] yardDetails = Array.Empty<MeshRenderer>();
        [SerializeField] private GameObject balconyResident;
        [SerializeField] private GameObject arguingNeighbours;
        [SerializeField] private BoxCollider porchGrille;
        [SerializeField] private float rimReach = 1.15f;
        [SerializeField] private float itemReach = 3f;

        private readonly RaycastHit[] aimHits = new RaycastHit[12];
        private readonly Collider[] placementHits = new Collider[2];
        private GameState state;
        private LootCatalog catalog;
        private SearchPile pile;
        private SearchPlayer player;
        internal bool CrowsWatchPlayer { get; private set; }
        internal SearchPlayer ActivePlayer => player && scenes.HasControl && mode == Mode.Search ? player : null;
        private SearchCart cart;
        private SearchHud hud;
        private SearchItem held;
        private SearchItem idolItem;
        private StoneIdol stoneIdol;
        private VintageCRTDisplay playingTelevision;
        private float retryIdolSaveAt;
        private SprayPaintSurface paintSurface;
        private FoamSpray foamSpray;
        private Transform foamOutlet;
        private FuelTrail fuel;
        private string SprayControls => strings.Get(fuel?.Tool != null ? "search." + fuel.Tool + "Controls" :
            foamOutlet != null ? "search.foamControls" : "paint.searchControls");
        private SqueezableLoot inspectedSqueeze;
        private RetroMobileAntenna inspectedAntenna;
        private SearchItem aimedItem;
        private SearchItem highlightedItem;
        private SearchFeedback feedback;
        private MaterialPropertyBlock aimProperties;
        private SearchItem movingInBag;
        private readonly Dictionary<string, Vector3> drops = new();
        private readonly Dictionary<SearchItem, string> aimLabels = new();
        private int moveQuarterTurns;
        private bool draggingInBag;
        private bool crossedDragThreshold;
        private Vector2 dragStart;
        private Vector2Int grabOffset;
        private string rejectedDrop;
        private UiStrings strings;
        private Quaternion inspectRotation;
        private InspectionFraming inspectionFraming;
        private Vector3 inspectionRestPosition;
        private Quaternion inspectionRestRotation;
        private Vector3 inspectionRestScale;
        private Vector3 inspectionExitPosition;
        private Quaternion inspectionExitRotation;
        private Vector3 inspectionExitScale;
        private const float InspectionExitDuration = .18f;
        private float inspectionExitStarted = -1f;
        private RadioInspection radioInspection;
        private string cacheInspectionNotice;
        private CacheInspection cacheInspection;
        private LotteryScratchStroke ticketStroke;
        private float cashPickedUpUntil;
        private StoryEvidence inspectedEvidence;
        private StoryFact visibleEvidence;
        private Mode mode;
        private bool inspecting;
        private bool bagOpen;
        private bool awaitingGrip;
        private bool latchedGrip;
        private YardAction pendingHandAction;
        private SearchItem pendingHandItem;
        private float handPressStarted;
        private string pendingUseHint;
        private bool handUseTriggered;
        private SqueezableLoot activeSqueeze;
        private SceneCoordinator scenes;
        private PlayerPose entryPose;
        private bool searchPrepared;
        private bool compactStarter;
        private bool quitting;
        private float blockedUntil;
        private float cartHintUntil;
        private float holdDistance;
        private Vector3? localGrip;
        private bool movingGrip;
        private int returnExpedition;
        private float debtImpactStarted;
        private GameObject collectors;
        private Animation[] collectorAnimations;
        private Vector3 preEncounterCameraPosition;

        internal Transform SearchEntry => yardEntry != null ? yardEntry : outside;
        private Collider StarterBag => compactStarter ? compactStarterBag : starterBag;

        internal bool HasSearchSetup =>
            outside != null && inside != null && containerFloor != null && exit != null &&
            starterBag != null && items.Length > 0 && items.All(item => item != null);

#if UNITY_EDITOR
        internal IEnumerable<SearchItem> TestItems => items;
#endif

        internal void StageSearch()
        {
            if (!HasSearchSetup)
                return;

            if (gameObject.scene.name == "ItemTest")
            {
                AddSupplyViews(displayOnTable: true);
                AddPowerFaultView(displayOnTable: true);
                AddMechanicalViews(displayOnTable: true);
            }
            foreach (var item in items)
            {
                item.CacheLayout();
                item.gameObject.SetActive(false);
            }
        }

        internal SearchPile PreparePile(LootCatalog catalog)
        {
            SelectStarterBin(SearchPile.GeneratorVersion);
            BindSearchItems(catalog);
            if (starterFood != null) starterFood.gameObject.SetActive(false);
            Physics.SyncTransforms();
            return Pile();
        }

        internal void Initialize(GameState gameState, LootCatalog catalog, SceneCoordinator coordinator,
            PlayerPose spawn, SearchPlayer scenePlayer, SearchHud sceneHud)
        {
            state = gameState;
            this.catalog = catalog;
            scenes = coordinator;
            entryPose = spawn;
            player = scenePlayer;
            if (naturalYardLighting)
                player.ViewCamera.clearFlags = CameraClearFlags.Skybox;
            hud = sceneHud;
            SelectStarterBin(state.Snapshot?.pileGeneratorVersion ?? SearchPile.GeneratorVersion);
            strings = new UiStrings();
            hud.Bag.SetStrings(strings);
            BindSearchItems(catalog);
            if (!naturalYardLighting)
                aimProperties = new MaterialPropertyBlock();
            idolItem = Array.Find(items, item => item.Id == StoneIdol.Id);
            if (idolItem != null)
                stoneIdol = idolItem.GetComponent<StoneIdol>();
            feedback = gameObject.AddComponent<SearchFeedback>();
            feedback.Initialize(player.ViewCamera.transform);
            foreach (var item in items)
            {
                item.SetFeedback(feedback);
                var name = ItemName(item);
                aimLabels.Add(item, item.IsPackage ? string.Format(strings.Get("package.openAim"), name)
                    : string.Format(strings.Get("search.takeAim"), strings.Get($"item.{item.Id}.aim", name)));
            }
            player.Restore(entryPose);
            Application.wantsToQuit += SaveBeforeQuit;
            Open();
        }

        private void AddSupplyViews(bool displayOnTable)
        {
            var tin = items.First(item => item.Id == "tin-a");
            var supplies = Survival.Ids.Select(id => SearchItem.CreateSupply(id, tin, transform)).ToArray();
            if (displayOnTable)
            {
                var height = tin.GetComponent<BoxCollider>().bounds.min.y;
                for (int i = 0; i < supplies.Length; i++)
                {
                    var portion = supplies[i];
                    var size = portion.GetComponent<BoxCollider>().size;
                    var position = tin.transform.position;
                    portion.transform.position = new Vector3(position.x + (i - 1) * .27f,
                        height + size.y * .5f + .012f, position.z - .36f);
                }
            }
            items = items.Concat(supplies).ToArray();
        }

        private void BindSearchItems(LootCatalog catalog)
        {
            if (searchPrepared)
                return;

            if (!items.Any(item => Survival.IsSupply(item.Id))) AddSupplyViews(displayOnTable: false);
            if (!items.Any(item => item.Id == "lamp-power-open")) AddPowerFaultView(displayOnTable: false);
            if (!items.Any(item => item.Id == MechanicalFind.Tape)) AddMechanicalViews(displayOnTable: false);
            if (gameObject.scene.name != "ItemTest")
            {
                items = items.Concat(new[] { ItemCache.Cash, ItemCache.Jewelry }.Select(id =>
                    Instantiate(ItemCache.FindPrefab(id), transform, false).GetComponent<SearchItem>()))
                    .Append(Instantiate(LotteryTicket.Prefab(), transform, false).GetComponent<SearchItem>()).ToArray();
            }
            // The workshop evidence shares one ledge, one item per visit.
            if (gameObject.scene.name == "SecondYard")
            {
                var recorder = items.First(item => item.Id == "batch-recorder");
                foreach (var id in new[] { SearchItem.ShiftSheet, SearchItem.ChildhoodPhoto })
                {
                    var paper = Instantiate(SearchItem.DisplayPrefab(id), transform, false).GetComponent<SearchItem>();
                    var drop = (recorder.GetComponent<BoxCollider>().size.y - paper.GetComponent<BoxCollider>().size.y) * .5f;
                    paper.transform.SetPositionAndRotation(recorder.transform.position - Vector3.up * drop, recorder.transform.rotation);
                    paper.CacheLayout();
                    items = items.Append(paper).ToArray();
                }
            }
            var views = items.ToDictionary(item => item.Id, StringComparer.Ordinal);
            foreach (var item in items)
            {
                item.Bind(catalog[item.Id], views);
                if (ItemCache.IsFind(item.Id) || item.Id == LotteryTicket.Id || MechanicalFind.Supports(item.Id)) item.CacheLayout();
            }
            searchPrepared = true;
        }

        private void AddMechanicalViews(bool displayOnTable)
        {
            var tape = Instantiate(MechanicalFind.Prefab(MechanicalFind.Tape), transform, false).GetComponent<SearchItem>();
            var counter = Instantiate(MechanicalFind.Prefab(MechanicalFind.Counter), transform, false).GetComponent<SearchItem>();
            if (displayOnTable)
            {
                var reference = items.First(item => item.Id == "dial-a");
                var tableY = reference.GetComponent<BoxCollider>().bounds.min.y;
                tape.transform.position = reference.transform.position + new Vector3(.24f, 0f, .29f);
                counter.transform.position = reference.transform.position + new Vector3(.44f, 0f, .29f);
                foreach (var item in new[] { tape, counter })
                {
                    var box = item.GetComponent<BoxCollider>();
                    var position = item.transform.position;
                    position.y = tableY + box.size.y * .5f - box.center.y + .008f;
                    item.transform.position = position;
                }
            }
            items = items.Append(tape).Append(counter).ToArray();
        }

        private void AddPowerFaultView(bool displayOnTable)
        {
            var lamp = SearchItem.CreatePowerFault(items.First(item => item.Id == "lamp-intact"));
            if (displayOnTable)
            {
                // The 11.25 m worktop has a clear gap between the dial and plug.
                var dial = items.First(item => item.Id == "dial-a").transform.position;
                var plug = items.First(item => item.Id == "plug-a").transform.position;
                var gap = (dial + plug) * .5f;
                lamp.transform.position = new Vector3(gap.x, lamp.transform.position.y, gap.z);
            }
            items = items.Append(lamp).ToArray();
        }

        private void Open()
        {
            if (!state.HasRun)
            {
                ShowLoadError();
                return;
            }

            ApplySnapshot();
            if (stoneIdol != null)
                stoneIdol.Restore(state.Snapshot.stoneIdolSeen);
            if (!state.ResumePending)
            {
                if (state.Snapshot.debtEncounterPending)
                {
                    StartDebtEncounter();
                    return;
                }
                CloseOverlay();
                return;
            }

            mode = Mode.Continue;
            foreach (var item in items)
                item.FreezeWorld(true);
            var summary = state.Yard switch
            {
                SearchYard.Workshop => strings.Get("story.yard"),
                SearchYard.Residential => strings.Get("yard.residential"),
                SearchYard.Starter => strings.Get("yard.starter"),
                _ => string.Format(strings.Get("continue.expedition"), state.Expedition)
            };
            ShowOverlay(strings.Get("continue.title"), summary, EventLabel,
                strings.Get("continue.actions"), state.RecoveryNotice);
        }

        private string EventLabel => state.Snapshot.pileEvent == ExpeditionEvent.None
            ? string.Empty : strings.Get("event." + state.Snapshot.pileEvent);

        private SearchPile Pile() =>
            pile ??= new SearchPile(items, compactStarter ? compactStarterFloor : containerFloor);

        private void SelectStarterBin(int version)
        {
            if (compactStarterFloor == null) return;
            compactStarter = version >= SearchPile.CompactStarterVersion;
            legacyStarterBin.SetActive(!compactStarter);
            compactStarterFloor.gameObject.SetActive(compactStarter);
        }

        private void DressYard(int seed)
        {
            if (yardDetails.Length == 0) return;

            // Separate from the pile and events. Keep at least one piece on display.
            var random = new System.Random(seed ^ 0x37B1C54D);
            int visible = random.Next(yardDetails.Length);
            for (int i = 0; i < yardDetails.Length; i++)
                yardDetails[i].enabled = i == visible || random.Next(2) == 1;
        }

        internal static bool RollResident(int seed, int expedition, SearchYard yard) =>
            yard == SearchYard.Residential && PileRules.AllowsEvent(expedition, yard) &&
            new System.Random(seed ^ 0x5F6153A8).Next(10) == 0;

        internal static bool RollArgument(int seed, int expedition, SearchYard yard) =>
            yard == SearchYard.Residential && PileRules.AllowsEvent(expedition, yard) &&
            !RollResident(seed, expedition, yard) && !StairwellLights.Roll(seed, expedition, yard) &&
            new System.Random(seed ^ 0x37A5C819).Next(10) == 0;

        private System.Collections.IEnumerator ShowResidents(GameObject actors)
        {
            // Start the one-shot only when the yard is playable, including after Continue.
            while (!ActivePlayer) yield return null;
            actors.SetActive(true);
        }

        private void ApplySnapshot()
        {
            DressYard(state.Snapshot.pileSeed);
            CrowsWatchPlayer = CrowFlight.Roll(state.Snapshot.pileSeed, state.Yard, state.Snapshot.stoneIdolSeen);
            if (balconyResident && RollResident(state.Snapshot.pileSeed, state.Expedition, state.Yard))
                StartCoroutine(ShowResidents(balconyResident));
            else if (arguingNeighbours && RollArgument(state.Snapshot.pileSeed, state.Expedition, state.Yard))
                StartCoroutine(ShowResidents(arguingNeighbours));
            if (StairwellLights.Roll(state.Snapshot.pileSeed, state.Expedition, state.Yard) &&
                TryGetComponent<StairwellLights>(out var lights))
                lights.Begin(this);
            if (state.Yard != SearchYard.Starter && state.Snapshot.pileGeneratorVersion >= SearchPile.ProfileVersion)
                PileSupport.Install(containerFloor, state.Snapshot.hasParcel, state.Snapshot.pileSeed);
            held = null;
            localGrip = null;
            StarterBag.gameObject.SetActive(!state.HasBag);
            if (starterFood != null)
                starterFood.gameObject.SetActive(state.CanEatStarterFood ||
                    !state.HasBag && state.Snapshot.pileGeneratorVersion < SearchPile.SurvivalVersion && !state.Snapshot.starterMealTaken);
            foreach (var item in items)
            {
                item.Restore(state);
                if (item.IsHeld)
                    held = item;
            }
            awaitingGrip = held != null;
            latchedGrip = false;
            CancelHandPress();
            var pose = state.Player;
            // A save from before the grille could place the player on the enclosed step.
            if (porchGrille && porchGrille.bounds.Contains(pose.position))
            {
                var body = player.GetComponent<CharacterController>();
                pose.position.z = porchGrille.bounds.min.z - body.radius - body.skinWidth;
            }
            player.Restore(pose);
            if (state.UsingCart)
            {
                cart = SearchCart.Create(transform, state.Snapshot.cart, player);
                cart.ShowCargo(state.Bag, items);
            }
            if (held != null)
            {
                var view = player.ViewCamera.transform;
                var savedDepth = Vector3.Dot(held.BodyPosition - view.position, view.forward);
                holdDistance = held.HeldInWorld
                    ? Mathf.Clamp(savedDepth, held.MinimumHoldDistance, itemReach)
                    : held.MinimumHoldDistance;
            }
            Physics.SyncTransforms();
            PresentHand();
        }

        private void Update()
        {
            aimedItem = null;
            if (player == null || !scenes.HasControl)
            {
                CancelHandPress();
                return;
            }

            if (mode == Mode.Search && !bagOpen && !inspecting && held == null && cart?.Pushing != true &&
                pendingHandAction == YardAction.None && Cursor.lockState == CursorLockMode.Locked &&
                state.TickDebtCall(Time.deltaTime))
            {
                SaveWorld();
                ShowDebtCall();
                return;
            }

            if (mode is Mode.Search or Mode.Paint or Mode.Return or Mode.Journal)
                state.TickSurvival(Time.deltaTime);

            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (mode != Mode.Search || bagOpen || Cursor.lockState != CursorLockMode.Locked ||
                keyboard == null || !keyboard.eKey.isPressed && !keyboard.eKey.wasReleasedThisFrame)
                CancelHandPress();
            if (mode == Mode.Paint)
            {
                UpdatePainting(keyboard, mouse);
                return;
            }
            if (mode != Mode.Search)
            {
                UpdateOverlay(keyboard);
                return;
            }

            if (keyboard?.f5Key.wasPressedThisFrame == true)
            {
                CancelHandPress();
                if (!scenes.SaveAndTravel(SaveWorld))
                    UpdateError();
                return;
            }

            if (inspectionExitStarted >= 0f)
            {
                var interrupt = keyboard?.anyKey.wasPressedThisFrame == true || keyboard?.eKey.wasPressedThisFrame == true ||
                    keyboard?.tabKey.wasPressedThisFrame == true || mouse?.leftButton.wasPressedThisFrame == true ||
                    mouse?.rightButton.wasPressedThisFrame == true || (mouse?.scroll.ReadValue().y ?? 0f) != 0f;
                if (Time.unscaledTime - inspectionExitStarted >= InspectionExitDuration || interrupt)
                    EndInspection();
                else
                    return;
            }

            var cancel = keyboard?.escapeKey.wasPressedThisFrame == true;
            if (!bagOpen && keyboard?.hKey.wasPressedThisFrame == true)
                hud.ToggleControls();
            var toggleBag = keyboard?.tabKey.wasPressedThisFrame == true;
            if (bagOpen)
            {
                if (toggleBag || (cancel && movingInBag == null))
                    CloseBag();
                else if (cancel)
                    CancelBagMove();
                else if (keyboard?.qKey.wasPressedThisFrame == true && held != null && movingInBag == null)
                {
                    CloseBag();
                    BeginInspection();
                }
                else
                    UpdateBag(keyboard, mouse);
                UpdateError();
                return;
            }

            if (keyboard?.jKey.wasPressedThisFrame == true)
            {
                CancelHandPress();
                ShowJournal();
                return;
            }

            if (cancel)
            {
                CancelHandPress();
                if (inspecting)
                    BeginInspectionExit();
                else
                    Pause();
                return;
            }
            if (ticketStroke == null && Cursor.lockState != CursorLockMode.Locked)
            {
                CancelHandPress();
                inspectedSqueeze?.Hold(false);
                hud.Show(strings.Get("search.returnFocus"), strings.Get("search.pauseControls"), false);
                if (mouse?.leftButton.wasPressedThisFrame == true)
                    LockCursor();
                return;
            }

            player.UpdateFlashlight(keyboard);
            var canAccessCart = cart == null || !IsInContainer() && cart.WithinReach(player.transform.position);
            if (toggleBag && !canAccessCart)
                cartHintUntil = Time.unscaledTime + 2f;
            if (toggleBag && canAccessCart && state.HasBag && held?.IsPackage != true)
            {
                CancelHandPress();
                cart?.Release();
                EndInspection();
                bagOpen = true;
                held?.FreezeWorld(true);
                hud.Show(string.Empty, string.Empty, false);
                hud.Bag.gameObject.SetActive(true);
                hud.Bag.ShowContents(state.Bag, items);
                UpdateBag(null, null);
                UnlockCursor();
                return;
            }

            Vector2 delta = mouse == null ? Vector2.zero : mouse.delta.ReadValue();
            if (keyboard?.qKey.wasPressedThisFrame == true && held != null && !held.IsPackage)
            {
                CancelHandPress();
                if (inspecting)
                {
                    BeginInspectionExit();
                    return;
                }
                BeginInspection();
                delta = Vector2.zero;
            }
            if (inspecting)
            {
                if (ticketStroke != null)
                {
                    InspectTicket(mouse, delta);
                    return;
                }
                if (Survival.IsSupply(held.Id) && keyboard?.uKey.wasPressedThisFrame == true)
                {
                    EatSupply(held);
                    return;
                }
                inspectRotation = Quaternion.Euler(delta.y * 0.55f, -delta.x * 0.55f, 0f) * inspectRotation;
                inspectionFraming.Zoom(mouse?.scroll.ReadValue().y ?? 0f);
                var squeezePressed = keyboard?.rKey.isPressed == true || activeSqueeze != null && activeSqueeze == inspectedSqueeze;
                if (cacheInspection != null && state.TryGetWorldItem(held.Id, out var cacheShell))
                {
                    if (held.Id == ItemCache.Tin && cacheShell.cache.closed)
                        cacheInspection.TurnTin(delta, held.transform.position);
                    if (held.Id == ItemCache.Bear)
                        cacheInspection.Squeeze(inspectedSqueeze, squeezePressed, cacheShell.cache.closed);
                }
                else
                    inspectedSqueeze?.Hold(squeezePressed);
                if (radioInspection != null && keyboard != null)
                    radioInspection.Tune((keyboard.rightArrowKey.wasPressedThisFrame ? 1 : 0) -
                        (keyboard.leftArrowKey.wasPressedThisFrame ? 1 : 0));
                if (inspectedEvidence?.Back != null && keyboard?.rKey.wasPressedThisFrame == true)
                    inspectRotation = Vector3.Dot(inspectRotation * Vector3.forward, Vector3.forward) >= 0
                        ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
                if (held.TryGetComponent<DeskLamp>(out var inspectedLamp) && keyboard?.rKey.wasPressedThisFrame == true)
                {
                    ToggleLamp(inspectedLamp);
                    ShowInspectionControls();
                }
                if (inspectedAntenna != null && keyboard?.rKey.wasPressedThisFrame == true)
                {
                    CaptureWorld();
                    var folded = !inspectedAntenna.IsFolded;
                    if (state.SetHeldAntenna(folded))
                        inspectedAntenna.SetFolded(folded);
                    UpdateError();
                }
                var inspectionPoint = ItemUsePoint(held, default);
                var inspectionUse = ResolveItemUse(held, inspectionPoint);
                if (UpdateHandPress(keyboard, YardAction.InspectItem, held, default, inspectionUse, inspectionPoint))
                {
                    UpdateError();
                    return;
                }
                ShowInspectionControls();
                InspectEvidence();
                return;
            }

            var canPaint = held != null && catalog[held.Id].sprayColor != SprayColor.None;
            var canFoam = held != null && catalog[held.Id].modelId == FoamSpray.ModelId;
            var fuelModel = held != null ? catalog[held.Id].modelId : null;
            var canUseFuel = FuelTrail.Supports(fuelModel);
            if ((canPaint || canFoam || canUseFuel) && keyboard?.rKey.wasPressedThisFrame == true)
            {
                CancelHandPress();
                BeginToolUse();
                return;
            }

            var pushing = cart?.Pushing == true;
            var beforeMove = pushing ? player.Capture(false) : default;
            player.Move(keyboard, delta, pushing);
            if (pushing && !cart.FollowGrip(player))
                player.Restore(beforeMove);
            var actionPressed = keyboard?.eKey.wasPressedThisFrame == true;
            var hit = AimHit();
            if (!state.HasBag)
            {
                var canPickUp = hit.collider == StarterBag;
                if (canPickUp && actionPressed)
                {
                    CaptureWorld();
                    if (state.EquipBag())
                    {
                        StarterBag.gameObject.SetActive(false);
                        hud.Show(string.Empty, strings.Get("search.controlsWithBag"), true);
                        UpdateError();
                        return;
                    }
                }

                hud.Show(strings.Get(canPickUp ? "search.pickUpBag" : "search.findBag"),
                    strings.Get("search.controlsWithoutBag"), true);
                UpdateError();
                return;
            }

            var inContainer = IsInContainer();
            var foodAimed = held == null && !pushing && starterFood != null && hit.collider == starterFood && state.CanEatStarterFood;
            var target = !pushing && held == null && hit.collider != null ? hit.collider.GetComponent<SearchItem>() : null;
            var fuseBox = !pushing && held == null && target == null && hit.collider != null
                ? hit.collider.GetComponentInParent<WorkshopFuseBox>() : null;
            var emptyPackage = target != null && target.IsPackage && state.IsPackageEmpty(target.Id);
            if (target != null && (!target.IsPackage || emptyPackage) && player.IsSupportedBy(hit.collider))
                target = null;
            if (held != null && mouse?.leftButton.wasPressedThisFrame == true)
            {
                latchedGrip = false;
                awaitingGrip = false;
            }
            var useItem = held ?? target;
            var usePoint = ItemUsePoint(useItem, hit);
            var itemUse = ResolveItemUse(useItem, usePoint);
            var yardAction = ResolveYardAction(hit, target, emptyPackage, foodAimed, fuseBox, inContainer, pushing,
                itemUse.Kind != ItemUse.None);
            string washHint = null;
#if UNITY_EDITOR
            if (state.IsItemTest && hit.collider != null &&
                hit.collider.GetComponentInParent<ItemTestWashStation>() is { } station)
            {
                CancelHandPress();
                washHint = station.Hint(awaitingGrip ? null : held, hit.point, keyboard, strings);
            }
            else
#endif
            if (UpdateHandPress(keyboard, yardAction, useItem, hit, itemUse, usePoint))
            {
                UpdateError();
                return;
            }
            if (actionPressed)
            {
                switch (yardAction)
                {
                    case YardAction.Food:
                        CaptureWorld();
                        if (state.EatStarterFood()) starterFood.gameObject.SetActive(false);
                        UpdateError();
                        return;
                    case YardAction.FuseBox:
                        fuseBox.Toggle();
                        return;
                    case YardAction.GripCart:
                        cart.Grip(player);
                        return;
                    case YardAction.ReleaseCart:
                        cart.Release();
                        return;
                    case YardAction.Exit:
                        returnExpedition = state.Expedition;
                        mode = Mode.Return;
                        ShowReturn();
                        return;
                    case YardAction.Climb:
                        player.Place(inContainer ? outside : inside);
                        return;
                    case YardAction.OpenPackage:
                        SpillPackage(target);
                        UpdateError();
                        return;
                }
            }
            var doors = target != null ? target.GetComponent<ApplianceDoors>() : null;
            var supply = held ?? target;
            if (supply != null && Survival.IsSupply(supply.Id) && keyboard?.uKey.wasPressedThisFrame == true)
            {
                EatSupply(supply);
                return;
            }

            if (held != null && mouse != null)
            {
                var scroll = mouse.scroll.ReadValue().y;
                if (scroll != 0f)
                    holdDistance = Mathf.Clamp(holdDistance + Mathf.Sign(scroll) * 0.35f,
                        held.MinimumHoldDistance, itemReach);
            }
            if (held != null)
            {
                if (mouse?.rightButton.wasPressedThisFrame == true)
                    ReleaseHand(true);
                else if (mouse?.leftButton.isPressed == true)
                    awaitingGrip = false;
                else if (!latchedGrip && !awaitingGrip && held.HeldInWorld && Time.unscaledTime >= blockedUntil)
                    ReleaseHand(false);
            }
            else if (target != null)
            {
                if (emptyPackage && target.IsCarton && !target.IsCrushed && keyboard?.rKey.wasPressedThisFrame == true)
                {
                    CaptureWorld();
                    if (state.CrushCarton(target.Id))
                    {
                        target.SetCrushed(true);
                        feedback.Impact(target, hit.point, hit.normal, 2f);
                    }
                }
                else if (mouse?.leftButton.wasPressedThisFrame == true)
                {
                    if (target.IsPackage && !emptyPackage)
                        SpillPackage(target);
                    else
                        GrabWorldItem(target, hit, false);
                }
            }
            else if (fuseBox != null && mouse?.leftButton.wasPressedThisFrame == true)
                fuseBox.Toggle();

            aimedItem = held == null ? target : null;
            var action = aimedItem != null ? AimLabel(aimedItem, emptyPackage) : string.Empty;
            if (yardAction == YardAction.Food) action = strings.Get("intro.eatFood");
            var television = aimedItem?.GetComponent<VintageCRTDisplay>();
            if (television != null && keyboard?.rKey.wasPressedThisFrame == true)
                ToggleTelevision(television);
            if (aimedItem != null && doors != null && keyboard?.rKey.wasPressedThisFrame == true)
                doors.Interact(hit.point, true);
            var lamp = (held != null ? held : aimedItem)?.GetComponent<DeskLamp>();
            if (lamp != null && keyboard?.rKey.wasPressedThisFrame == true)
                ToggleLamp(lamp);
            if (yardAction == YardAction.FuseBox)
                action = strings.Get(fuseBox.IsOpen ? "search.closeFuseBox" : "search.openFuseBox");
            if (action.Length == 0)
                action = YardActionLabel(yardAction, inContainer);
            var visibleSupply = held ?? aimedItem;
            if (visibleSupply != null && Survival.IsSupply(visibleSupply.Id))
            {
                state.TryGetWorldItem(visibleSupply.Id, out var portion);
                if (held != null)
                    action += $" · {ItemName(held)}";
                action += $" · {strings.Get(Survival.SignsKey(portion.foodRisk))}";
            }
            var nearby = Time.unscaledTime < blockedUntil ? strings.Get("search.blockedPlacement") :
                Time.unscaledTime < cashPickedUpUntil ? string.Format(strings.Get("cache.cashTaken"), ItemCache.CashAmount) :
                Time.unscaledTime < cartHintUntil ? strings.Get("cart.approach") : EventLabel;
            var controlsKey = "search.controlsWithBag";
            if (held != null)
                controlsKey = held.IsPackage
                    ? (awaitingGrip ? "package.resumeGrip" : "package.holdControls")
                    : (awaitingGrip ? "search.storedHandControls" : "search.holdControls");
            if (cart != null && held?.IsPackage != true)
                controlsKey = pushing ? "cart.pushControls" : held == null ? "cart.searchControls" :
                    awaitingGrip ? "cart.storedHandControls" : "cart.holdControls";
            if (held != null && latchedGrip)
                controlsKey = held.IsPackage ? "package.latchedGripControls" :
                    cart != null ? "cart.latchedHandControls" : "search.latchedHandControls";
            var controls = strings.Get(controlsKey);
            var visibleItem = held ?? aimedItem;
            var visibleUse = ResolveItemUse(visibleItem, ItemUsePoint(visibleItem, hit));
            if (visibleUse.Kind != ItemUse.None)
                action = string.IsNullOrEmpty(action) ? UseLabel(visibleUse.Hint) : action + "  ·  " + UseLabel(visibleUse.Hint);
            hud.Show(washHint ?? action, controls, true, aimedItem, nearby, worldTarget: washHint != null);
            UpdateError();
        }

        private YardAction ResolveYardAction(RaycastHit hit, SearchItem target, bool emptyPackage, bool foodAimed,
            WorkshopFuseBox fuseBox, bool inContainer, bool pushing, bool heldCanUse)
        {
            if (pushing) return YardAction.ReleaseCart;
            if (held != null && awaitingGrip) return YardAction.ResumeGrip;
            if (held != null && latchedGrip) return YardAction.DropItem;
            if (foodAimed) return YardAction.Food;
            if (target != null) return target.IsPackage && !emptyPackage ? YardAction.OpenPackage : YardAction.Item;
            if (fuseBox != null) return YardAction.FuseBox;

            var canGripCart = held == null && !inContainer && cart != null && cart.CanGrip(player.transform.position);
            if (canGripCart && hit.collider != null && hit.collider.GetComponentInParent<SearchCart>() == cart)
                return YardAction.GripCart;
            if (!inContainer && Near(exit, 1.1f))
                return held != null ? (heldCanUse ? YardAction.DropItem : YardAction.HandsBusy) :
                    cart != null && !cart.WithinReach(exit.position) ? YardAction.CartMissing : YardAction.Exit;
            if (!compactStarter && Near(inContainer ? inside : outside, rimReach)) return YardAction.Climb;
            if (held != null) return YardAction.DropItem;
            return canGripCart ? YardAction.GripCart : YardAction.None;
        }

        private string YardActionLabel(YardAction action, bool inContainer) => action switch
        {
            YardAction.GripCart => strings.Get("cart.grip"),
            YardAction.ReleaseCart => strings.Get("cart.release"),
            YardAction.ResumeGrip => strings.Get("search.resumeGrip"),
            YardAction.DropItem => strings.Get("search.dropAim"),
            YardAction.Exit => strings.Get("search.goHome"),
            YardAction.CartMissing => strings.Get("cart.bringToExit"),
            YardAction.HandsBusy => strings.Get("search.exitHandsBusy"),
            YardAction.Climb => strings.Get(inContainer ? "search.climbOut" : "search.climbIn"),
            _ => string.Empty
        };

        private bool UpdateHandPress(Keyboard keyboard, YardAction action, SearchItem item, RaycastHit hit,
            (ItemUse Kind, string Hint) use, Vector3 usePoint)
        {
            var deferredClimb = action == YardAction.Climb && held != null && use.Kind != ItemUse.None;
            if (keyboard?.eKey.wasPressedThisFrame == true &&
                (deferredClimb || action is YardAction.Item or YardAction.ResumeGrip or YardAction.DropItem or YardAction.InspectItem))
            {
                CancelHandPress();
                pendingHandAction = action;
                pendingHandItem = item;
                pendingUseHint = use.Hint;
                handPressStarted = Time.unscaledTime;
            }

            if (pendingHandAction == YardAction.None)
                return false;
            if (pendingHandAction != action || pendingHandItem != item ||
                !handUseTriggered && use.Kind == ItemUse.Door && pendingUseHint != use.Hint)
            {
                CancelHandPress();
                return false;
            }
            if (Time.unscaledTime - handPressStarted >= HandTapDuration)
            {
                if (!handUseTriggered && keyboard?.eKey.isPressed == true)
                {
                    handUseTriggered = true;
                    UseItem(item, use.Kind, usePoint, hit);
                    return use.Kind != ItemUse.None;
                }
                if (keyboard?.eKey.wasReleasedThisFrame == true)
                    CancelHandPress();
                return false;
            }
            if (keyboard?.eKey.wasReleasedThisFrame != true)
                return deferredClimb && keyboard?.eKey.wasPressedThisFrame == true;

            CancelHandPress();
            switch (action)
            {
                case YardAction.Item:
                    GrabWorldItem(item, hit, true);
                    break;
                case YardAction.ResumeGrip:
                    awaitingGrip = false;
                    latchedGrip = true;
                    break;
                case YardAction.DropItem:
                    ReleaseHand(false);
                    break;
                case YardAction.Climb:
                    player.Place(IsInContainer() ? outside : inside);
                    break;
            }
            return true;
        }

        private void CancelHandPress()
        {
            activeSqueeze?.Hold(false);
            activeSqueeze = null;
            pendingHandAction = YardAction.None;
            pendingHandItem = null;
            pendingUseHint = null;
            handUseTriggered = false;
        }

        // A held or inspected appliance chooses its compartment using the same local box as its world collider.
        private Vector3 ItemUsePoint(SearchItem item, RaycastHit hit)
        {
            if (item == null || item != held)
                return hit.point;
            if (inspecting && item.TryGetComponent<FridgeDoors>(out var fridge) &&
                state.TryGetWorldItem(item.Id, out var stored) && stored.cache.closed)
                return fridge.FreezerPoint;
            if (item.Shape is not BoxCollider box)
                return item.transform.position;
            var view = player.ViewCamera.transform;
            var ray = new Ray(box.transform.InverseTransformPoint(view.position),
                box.transform.InverseTransformVector(view.forward));
            var bounds = new Bounds(box.center, box.size);
            return box.transform.TransformPoint(bounds.IntersectRay(ray, out var distance)
                ? ray.GetPoint(distance) : box.center);
        }

        private (ItemUse Kind, string Hint) ResolveItemUse(SearchItem item, Vector3 point)
        {
            if (item == null) return default;
            if (inspecting && cacheInspection != null && state.TryGetWorldItem(item.Id, out var shell) &&
                cacheInspection.OpenAction(item.Id, shell.cache) is { } cacheAction)
                return (ItemUse.Cache, cacheAction);
            if (Survival.IsSupply(item.Id)) return (ItemUse.Consume, "search.useConsume");
            if (item.TryGetComponent<VintageCRTDisplay>(out var tv))
                return (ItemUse.Television, tv.IsPlaying ? "search.useStopFilm" : "search.usePlayFilm");
            if (item.TryGetComponent<DeskLamp>(out var lamp))
                return (ItemUse.Lamp, lamp.IsOn ? "search.useLampOff" : "search.useLampOn");
            if (item.TryGetComponent<ApplianceDoors>(out var doors))
                return (ItemUse.Door, doors.Interact(point, false));
            if (item.TryGetComponent<RetroMobileAntenna>(out _))
                return (ItemUse.Antenna, "search.useAntenna");
            if (item.TryGetComponent<SqueezableLoot>(out var squeeze))
                return (ItemUse.Squeeze, squeeze.ControlsKey);
            if (item.IsCarton && !item.IsCrushed && state.IsPackageEmpty(item.Id))
                return (ItemUse.Crush, "search.useCrush");
            if (inspecting)
            {
                if (item.TryGetComponent<MechanicalFind>(out var mechanical)) return (ItemUse.Mechanical, mechanical.Hint);
                if (radioInspection?.CanTune == true) return (ItemUse.TuneRadio, "search.useTune");
                if (inspectedEvidence?.Back != null) return (ItemUse.FlipEvidence, "search.useFlip");
            }
            else if (RadioInspection.AppliesTo(item.Id) || state.Story.Evidence(item.Id)?.Back != null)
                return (ItemUse.Inspect, "search.useInspect");
            var entry = catalog[item.Id];
            if (FuelTrail.Supports(entry.modelId)) return (ItemUse.Tool, "search.use." + entry.modelId);
            if (entry.modelId == FoamSpray.ModelId) return (ItemUse.Tool, "search.useFoam");
            if (entry.sprayColor != SprayColor.None) return (ItemUse.Tool, "search.usePaint");
            return default;
        }

        private string UseLabel(string hint) => string.Format(strings.Get("search.holdUse"), strings.Get(hint));

        private void ToggleTelevision(VintageCRTDisplay television)
        {
            television.Toggle(state.Snapshot.stoneIdolSeen);
            playingTelevision = television.IsPlaying ? television : null;
        }

        private void UseItem(SearchItem item, ItemUse use, Vector3 point, RaycastHit hit)
        {
            switch (use)
            {
                case ItemUse.Consume:
                    EatSupply(item);
                    break;
                case ItemUse.Television:
                    ToggleTelevision(item.GetComponent<VintageCRTDisplay>());
                    break;
                case ItemUse.Lamp:
                    ToggleLamp(item.GetComponent<DeskLamp>());
                    break;
                case ItemUse.Door:
                    var doors = item.GetComponent<ApplianceDoors>();
                    if (inspecting && doors is FridgeDoors && state.TryGetWorldItem(item.Id, out var shell) && shell.cache.closed &&
                        !OpenInspectedCache(shell.cache))
                        break;
                    doors.Interact(point, true);
                    break;
                case ItemUse.Antenna:
                    var antenna = item.GetComponent<RetroMobileAntenna>();
                    CaptureWorld();
                    if (state.SetWorldAntenna(item.Id, !antenna.IsFolded))
                        antenna.SetFolded(!antenna.IsFolded);
                    break;
                case ItemUse.Squeeze:
                    activeSqueeze = item.GetComponent<SqueezableLoot>();
                    activeSqueeze.Hold(true);
                    break;
                case ItemUse.Cache:
                    if (state.TryGetWorldItem(item.Id, out var shellItem) && OpenInspectedCache(shellItem.cache))
                    {
                        ItemCache.ShowOpened(item.gameObject, item.Id, true);
                        cacheInspectionNotice ??= item.Id == ItemCache.Bear ? "cache.seamOpen" : null;
                        cacheInspection = new CacheInspection();
                        ShowInspectionControls();
                    }
                    break;
                case ItemUse.Crush:
                    CaptureWorld();
                    if (state.CrushCarton(item.Id))
                    {
                        item.SetCrushed(true);
                        feedback.Impact(item, point, hit.normal, 2f);
                    }
                    break;
                case ItemUse.Inspect:
                case ItemUse.Tool:
                    if (held == null)
                        GrabWorldItem(item, hit, true);
                    if (held != item) break;
                    if (use == ItemUse.Inspect)
                        BeginInspection();
                    else
                        BeginToolUse();
                    break;
                case ItemUse.TuneRadio:
                    radioInspection.Step();
                    break;
                case ItemUse.Mechanical:
                    var find = item.GetComponent<MechanicalFind>();
                    if (find.IsTape)
                        find.ToggleTape();
                    else
                    {
                        CaptureWorld();
                        if (state.IncrementHeldCounter(out var tally)) find.ShowCount(tally);
                        UpdateError();
                    }
                    ShowInspectionControls();
                    break;
                case ItemUse.FlipEvidence:
                    inspectRotation = Vector3.Dot(inspectRotation * Vector3.forward, Vector3.forward) >= 0
                        ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
                    break;
            }
        }

        private bool OpenInspectedCache(ItemCache cache)
        {
            cacheInspectionNotice = null;
            var drop = string.IsNullOrEmpty(cache.contents) ? null : Array.Find(items, view => view.Id == cache.contents);
            var position = Vector3.zero;
            if (!string.IsNullOrEmpty(cache.contents))
            {
                if (drop == null || !ItemCache.TryFindDrop(player.ViewCamera.transform, drop.HalfSize, _ => true, out var floor))
                {
                    cacheInspectionNotice = "search.blockedPlacement";
                    return false;
                }
                position = floor + Vector3.up * (drop.HalfSize.y + .04f);
            }

            CaptureWorld();
            if (!state.OpenHeldCache(position))
                return false;

            drop?.Restore(state);
            if (drop == null)
                cacheInspectionNotice = "cache.empty";
            return true;
        }

        private void BeginToolUse()
        {
            EndInspection();
            var entry = catalog[held.Id];
            held.TakeInHand(false);
            if (FuelTrail.Supports(entry.modelId))
            {
                fuel ??= gameObject.AddComponent<FuelTrail>();
                fuel.Equip(held.transform.Find(FuelTrail.ModelName(entry.modelId)), entry.modelId);
            }
            else if (entry.modelId == FoamSpray.ModelId)
            {
                foamSpray ??= gameObject.AddComponent<FoamSpray>();
                foamOutlet = held.transform.Find(FoamSpray.ModelName + "/Outlet");
            }
            else
            {
                paintSurface ??= gameObject.AddComponent<SprayPaintSurface>();
                SprayPaintSurface.OpenCan(held.gameObject, true);
            }
            mode = Mode.Paint;
            hud.Show(string.Empty, SprayControls, true);
        }

        private void GrabWorldItem(SearchItem target, RaycastHit hit, bool latch)
        {
            if (target.Id == ItemCache.Cash)
            {
                CaptureWorld();
                if (state.Take(target.Id))
                {
                    target.Store();
                    cashPickedUpUntil = Time.unscaledTime + 2.5f;
                }
                return;
            }
            if (!TakeInHand(target)) return;
            target.GetComponent<ApplianceDoors>()?.CloseForPickup();
            localGrip = target.transform.InverseTransformPoint(hit.point);
            holdDistance = Mathf.Clamp(hit.distance, target.MinimumHoldDistance, itemReach);
            latchedGrip = latch;
        }

        private void UpdatePainting(Keyboard keyboard, Mouse mouse)
        {
            if (keyboard?.f5Key.wasPressedThisFrame == true)
            {
                if (!scenes.SaveAndTravel(SaveWorld))
                    UpdateError();
                return;
            }
            if (keyboard?.escapeKey.wasPressedThisFrame == true || keyboard?.rKey.wasPressedThisFrame == true ||
                keyboard?.eKey.wasPressedThisFrame == true)
            {
                paintSurface?.BreakStroke();
                if (fuel?.Tool != null)
                    fuel.Unequip();
                else if (foamOutlet == null)
                    SprayPaintSurface.OpenCan(held.gameObject, false);
                foamOutlet = null;
                awaitingGrip = true;
                latchedGrip = false;
                mode = Mode.Search;
                return;
            }
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                paintSurface?.BreakStroke();
                fuel?.StopPour();
                hud.Show(strings.Get("search.returnFocus"), SprayControls, false);
                if (mouse?.leftButton.wasPressedThisFrame == true)
                    LockCursor();
                return;
            }

            player.UpdateFlashlight(keyboard);
            player.Move(keyboard, mouse?.delta.ReadValue() ?? Vector2.zero);
            if (fuel?.Tool != null)
            {
                PresentHand();
                fuel.Use(player.ViewCamera.transform, mouse);
            }
            else if (foamOutlet != null)
            {
                if (mouse?.leftButton.isPressed == true)
                {
                    PresentHand();
                    foamSpray.Spray(player.ViewCamera.transform, foamOutlet);
                }
            }
            else if (mouse?.leftButton.isPressed == true)
                paintSurface.Spray(player.ViewCamera.transform, catalog[held.Id].sprayColor);
            else
                paintSurface?.BreakStroke();
            hud.Show(string.Empty, SprayControls, true);
        }

        private bool EatSupply(SearchItem portion)
        {
            CaptureWorld();
            if (!state.ConsumeWorldSupply(portion.Id))
            {
                UpdateError();
                return false;
            }
            if (held == portion)
            {
                EndInspection();
                ClearHand();
            }
            portion.Store();
            UpdateError();
            return true;
        }

        private void ToggleLamp(DeskLamp lamp)
        {
            CaptureWorld();
            var on = !lamp.IsOn;
            if (state.SetDeskLamp(on))
                lamp.SetLight(on);
            UpdateError();
        }

        private void BeginInspection()
        {
            if (state.IntroductionActive && held.Id == "radio-b" && !state.Snapshot.introRadioInspected)
            {
                CaptureWorld();
                state.InspectIntroRadio();
                UpdateError();
            }
            if (state.Quests.HasInspectionStep(state.HeldItemId))
            {
                CaptureWorld();
                state.Quests.RecordInspection(state.HeldItemId);
                UpdateError();
            }

            inspecting = true;
            cacheInspectionNotice = null;
            cacheInspection = ItemCache.IsShell(held.Id) ? new CacheInspection() : null;
            inspectedEvidence = state.Story.Evidence(held.Id);
            visibleEvidence = null;
            inspectRotation = held == idolItem ? stoneIdol.InspectionFront :
                inspectedEvidence != null ? Quaternion.identity : held.InspectionStartRotation();
            var view = player.ViewCamera.transform;
            inspectionRestPosition = held.HeldInWorld ? held.BodyPosition : view.TransformPoint(new Vector3(.37f, -.27f, .82f));
            inspectionRestRotation = held.HeldInWorld ? held.BodyRotation : view.rotation;
            inspectionRestScale = held.transform.localScale;
            inspectionExitStarted = -1f;
            held.BeginInspection();
            inspectedSqueeze = held.GetComponent<SqueezableLoot>();
            inspectedAntenna = held.GetComponent<RetroMobileAntenna>();
            if (held.Id == LotteryTicket.Id)
            {
                ticketStroke = new LotteryScratchStroke();
                UnlockCursor();
            }
            if (radioInspectionPrefab != null && RadioInspection.AppliesTo(held.Id))
            {
                radioInspection = new RadioInspection(radioInspectionPrefab, held);
                inspectRotation = Quaternion.identity;
            }
            inspectionFraming = new InspectionFraming(held.transform, player.ViewCamera, .46f,
                held == idolItem ? StoneIdol.InspectionFit : .45f);
            ShowInspection(null);
            ShowInspectionControls();
            InspectEvidence();
        }

        private void ShowInspectionControls()
        {
            if (ticketStroke != null)
            {
                if (state.TryGetWorldItem(held.Id, out var item))
                    hud.Show(item.ticket.ResultText is { } result ? strings.Get(result) : string.Empty,
                        strings.Get("ticket.rotate") + "\n" +
                        (item.ticket.CanScratch ? strings.Get("ticket.scratch") + "\n" : string.Empty) +
                        strings.Get("ticket.yardFinish"), false);
                return;
            }
            var controls = radioInspection?.CanTune == true ? "search.radioControls" :
                inspectedEvidence?.Back != null ? "story.tagControls" : "search.inspectControls";
            var hints = strings.Get(controls);
            var use = ResolveItemUse(held, ItemUsePoint(held, default));
            if (held.Id == ItemCache.Bear)
                hints += "\n" + strings.Get("cache.squeeze");
            if (use.Kind != ItemUse.None)
                hints += "\n" + UseLabel(use.Hint);
            var notice = cacheInspectionNotice ?? cacheInspection?.Clue;
            hud.Show(notice == null ? string.Empty : strings.Get(notice), hints, false);
        }

        private void InspectTicket(Mouse mouse, Vector2 delta)
        {
            if (!state.TryGetWorldItem(held.Id, out var item)) return;
            if (mouse?.rightButton.isPressed == true)
                inspectRotation = Quaternion.Euler(delta.y * .55f, -delta.x * .55f, 0f) * inspectRotation;
            inspectionFraming.Zoom(mouse?.scroll.ReadValue().y ?? 0f);
            var scratch = ticketStroke.Read(item.ticket, held.transform, player.ViewCamera, mouse);
            if (scratch.Equals(item.ticket.scratch)) return;

            CaptureWorld();
            if (state.ScratchHeldTicket(scratch))
            {
                item.ticket.scratch = scratch;
                item.ticket.Show(held.gameObject, held.Id, state.Expedition);
                ShowInspectionControls();
            }
            UpdateError();
        }

        private void InspectEvidence()
        {
            if (inspectedEvidence == null)
                return;

            var facing = Vector3.Dot(inspectRotation * Vector3.forward, Vector3.forward);
            var reverse = facing <= -0.82f;
            var face = facing >= 0.82f || reverse ? inspectedEvidence.FactOn(reverse) : null;
            if (visibleEvidence == face)
                return;

            visibleEvidence = face;
            if (face != null && !state.Knows(face))
            {
                CaptureWorld();
                state.ReadHeldEvidence(reverse);
                UpdateError();
            }
            ShowInspection(face);
        }

        private void ShowInspection(StoryFact face)
        {
            if (!state.TryGetWorldItem(held.Id, out var item))
                return;

            var entry = catalog[item.key];
            var condition = ItemInspectionView.ExpeditionCondition(state, strings, entry);
            if (Survival.IsSupply(item.key))
                condition = strings.Get(Survival.SignsKey(item.foodRisk));
            if (item.dirt != DirtLevel.Clean)
            {
                var dirt = strings.Get("bench.dirty");
                condition = string.IsNullOrEmpty(condition) ? dirt : $"{condition}\n{dirt}";
            }
            hud.Inspection.ShowEvidence(state, strings, entry, item.brandId, face, condition);
        }

        private void BeginInspectionExit()
        {
            CancelHandPress();
            inspectionExitPosition = held.transform.position;
            inspectionExitRotation = held.transform.rotation;
            inspectionExitScale = held.transform.localScale;
            inspectionExitStarted = Time.unscaledTime;
        }

        private void EndInspection()
        {
            if (!inspecting)
                return;
            CancelHandPress();
            inspecting = false;
            inspectionExitStarted = -1f;
            inspectionFraming?.RestoreScale();
            inspectionFraming = null;
            CloseRadioInspection();
            inspectedSqueeze?.ResetCompression();
            inspectedSqueeze = null;
            inspectedAntenna = null;
            if (held.TryGetComponent<MechanicalFind>(out var mechanical)) mechanical.ResetTape();
            if (ticketStroke != null)
            {
                ticketStroke = null;
                LockCursor();
            }
            held.EndInspection();
            hud.Inspection.Hide();
        }

        private string ItemName(SearchItem item) =>
            strings.ItemName(item.Id, item.DisplayName);

        private string AimLabel(SearchItem item, bool emptyPackage)
        {
            if (emptyPackage)
                return string.Format(strings.Get(item.IsCarton && !item.IsCrushed ? "package.emptyCartonAim" :
                    "package.emptyAim"), ItemName(item));
            return aimLabels[item];
        }

        private void SpillPackage(SearchItem package)
        {
            drops.Clear();
            var mouth = package.Shape.bounds;
            var towardsPlayer = Vector3.ProjectOnPlane(player.transform.position - mouth.center, Vector3.up).normalized;
            if (towardsPlayer == Vector3.zero)
                towardsPlayer = Vector3.forward;
            var bottom = mouth.max.y + 0.04f;
            foreach (var item in items)
            {
                if (!state.IsInPackage(item.Id, package.Id))
                    continue;
                // Separate spawn volumes keep the contents clear of each other and the shell.
                var position = new Vector3(mouth.center.x, bottom + item.HalfSize.y, mouth.center.z);
                if (Physics.CheckBox(position, item.HalfSize, Quaternion.identity,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    blockedUntil = Time.unscaledTime + 1.25f;
                    return;
                }
                drops.Add(item.Id, position);
                bottom = position.y + item.HalfSize.y + 0.04f;
            }
            if (drops.Count == 0 && state.IsPackageOpen(package.Id))
                return;
            CaptureWorld();
            if (!state.OpenPackage(package.Id, drops))
                return;
            package.ShowPackageOpened(true);
            var i = 0;
            foreach (var item in items)
            {
                if (drops.TryGetValue(item.Id, out var position))
                    item.Spill(position, Quaternion.AngleAxis(i++ % 2 == 0 ? -34f : 34f, Vector3.up) * towardsPlayer);
            }
        }

        private void UpdateOverlay(Keyboard keyboard)
        {
            if (mode == Mode.DebtImpact)
            {
                var elapsed = Time.unscaledTime - debtImpactStarted;
                if (elapsed >= DebtImpactDuration || keyboard?.escapeKey.wasPressedThisFrame == true)
                    ShowDebtEncounter();
                else if (elapsed >= FirstBlow)
                    hud.Show(strings.Get("debt.impact"), strings.Get("debt.skipImpact"), false);
                return;
            }
            if (keyboard == null)
                return;

            var confirm = keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame;
            var cancel = keyboard.escapeKey.wasPressedThisFrame;
            switch (mode)
            {
                case Mode.DebtCall:
                    if (confirm)
                    {
                        state.AdvanceDebtCall();
                        if (state.InDebtCall) hud.Expedition.ShowDebtCall(state, strings);
                        else
                        {
                            foreach (var item in items) item.FreezeWorld(false);
                            CloseOverlay();
                        }
                    }
                    break;
                case Mode.DebtEncounter:
                    if (confirm)
                    {
                        if (state.CompleteDebtEncounter())
                        {
                            foreach (var item in items) item.FreezeWorld(false);
                            CloseOverlay();
                        }
                        else ShowDebtEncounter();
                    }
                    break;
                case Mode.Continue:
                    if (confirm)
                    {
                        state.AcknowledgeResume();
                        if (state.InDebtCall)
                        {
                            ShowDebtCall();
                            break;
                        }
                        if (state.Snapshot.debtEncounterPending)
                        {
                            StartDebtEncounter();
                            break;
                        }
                        foreach (var item in items)
                            item.FreezeWorld(false);
                        CloseOverlay();
                    }
                    else if (cancel)
                        Application.Quit();
                    break;
                case Mode.LoadError:
                    if (confirm)
                    {
                        if (scenes.RetrySlot())
                            Open();
                    }
                    else if (cancel)
                        Application.Quit();
                    break;
                case Mode.Return:
                    if (cancel)
                        CloseOverlay();
                    else if (confirm)
                    {
                        if (!scenes.SaveAndTravel(() =>
                        {
                            CaptureWorld();
                            return state.ReturnHome(returnExpedition);
                        }))
                            ShowReturn();
                    }
                    break;
                case Mode.Journal:
                    hud.Journal.HandleKeys(keyboard);
                    break;
                case Mode.Pause:
                    if (hud.HandleComfort(keyboard))
                    {
                        Pause();
                    }
                    else if (keyboard.jKey.wasPressedThisFrame)
                        ShowJournal();
                    else if (cancel || confirm)
                        CloseOverlay();
                    else if (keyboard.qKey.wasPressedThisFrame && SaveBeforeQuit())
                        Application.Quit();
                    break;
            }
        }

        private void ShowDebtCall()
        {
            mode = Mode.DebtCall;
            foreach (var item in items) item.FreezeWorld(true);
            hud.Show(string.Empty, string.Empty, false);
            hud.ShowError(null);
            hud.Expedition.ShowDebtCall(state, strings);
            UnlockCursor();
        }

        private void StartDebtEncounter()
        {
            foreach (var item in items) item.FreezeWorld(true);
            if (!hud.SwayEnabled && !hud.ExhaustionDimEnabled)
            {
                ShowDebtEncounter();
                return;
            }
            collectors = Instantiate(Resources.Load<GameObject>("Collectors"), player.transform, false);
            collectorAnimations = collectors.GetComponentsInChildren<Animation>();
            // Stage the pair on the clear spawn area, away from the bin step.
            var camera = player.ViewCamera.transform;
            preEncounterCameraPosition = camera.localPosition;
            collectors.transform.localPosition = Vector3.back * .93f;
            camera.localPosition = preEncounterCameraPosition + collectors.transform.localPosition;
            mode = Mode.DebtImpact;
            debtImpactStarted = Time.unscaledTime;
            hud.Expedition.Hide();
            hud.ShowError(null);
            hud.Show(strings.Get("debt.approach"), strings.Get("debt.skipImpact"), false);
            LockCursor();
        }

        private void ShowDebtEncounter()
        {
            if (collectors)
            {
                player.ViewCamera.transform.localPosition = preEncounterCameraPosition;
                collectors.SetActive(false);
                Destroy(collectors);
                collectors = null;
                collectorAnimations = null;
            }
            player.PresentDebtImpact(0f, 0f, false);
            mode = Mode.DebtEncounter;
            ShowOverlay(strings.Get("debt.encounterTitle"), string.Empty, strings.Get("debt.encounterBody"),
                strings.Get("debt.encounterActions"), state.Error, state.Error != null);
        }

        private void ShowJournal()
        {
            EndInspection();
            mode = Mode.Journal;
            hud.Show(string.Empty, string.Empty, false);
            hud.ShowError(null);
            hud.Expedition.Hide();
            hud.Journal.Open(state.ReadJournal(), strings, CloseOverlay);
            UnlockCursor();
        }

        private void ShowReturn()
        {
            var warning = strings.Get("return.warning");
            var summary = string.Format(strings.Get(cart != null ? "cart.return" : "return.bag"), state.Bag.Count);
            var details = $"{strings.Get(cart != null ? "cart.returnDetails" : "return.details")}\n<color=#FFAA95>{warning}</color>";
            ShowOverlay(strings.Get("return.title"), summary, details, strings.Get("return.actions"), state.Error, true);
        }

        private void ShowLoadError()
        {
            mode = Mode.LoadError;
            ShowOverlay("Автосохранение недоступно", string.Empty, state.Error,
                "Enter  Повторить чтение     Esc  Выйти", null, true);
        }

        private void Pause()
        {
            if (bagOpen)
                CloseBag();
            EndInspection();
            mode = Mode.Pause;
            var actions = $"{strings.Get("pause.actions")}    {strings.Get("journal.open")}\n{hud.ComfortActions(strings)}";
            ShowOverlay(strings.Get("pause.title"), EventLabel,
                strings.Get("pause.expedition"), actions, state.Error, state.Error != null);
        }

        private void ShowOverlay(string title, string summary, string details, string keys, string message,
            bool warning = false)
        {
            hud.Show(string.Empty, string.Empty, false);
            hud.ShowError(null);
            hud.Expedition.Show(title, summary, details, keys, message, warning);
            UnlockCursor();
        }

        private void CloseOverlay()
        {
            mode = Mode.Search;
            hud.Journal.Hide();
            hud.Expedition.Hide();
            LockCursor();
        }

        private void CloseBag()
        {
            bagOpen = false;
            held?.FreezeWorld(false);
            CancelBagMove();
            hud.Bag.gameObject.SetActive(false);
            LockCursor();
        }

        private void CancelBagMove()
        {
            movingInBag = null;
            draggingInBag = false;
            rejectedDrop = null;
            hud.Bag.ShowContents(state.Bag, items);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && bagOpen && movingInBag != null)
                CancelBagMove();
        }

        private void UpdateError() => hud.ShowError(state.Error);

        private bool SaveWorld()
        {
            CaptureWorld();
            return state.Save();
        }

        private bool SaveBeforeQuit()
        {
            if (quitting || mode is Mode.LoadError or Mode.Continue or Mode.DebtImpact or Mode.DebtEncounter || !scenes.HasControl)
                return true;

            if (!SaveWorld())
            {
                if (mode == Mode.DebtCall) ShowDebtCall();
                else Pause();
                return false;
            }

            quitting = true;
            return true;
        }

        private void UpdateBag(Keyboard keyboard, Mouse mouse)
        {
            var pointer = mouse?.position.ReadValue() ?? Vector2.zero;
            var cell = mouse == null ? new Vector2Int(-1, -1) : hud.Bag.CellAt(pointer);
            var overGrid = cell.x >= 0;
            var overHand = mouse != null && hud.Bag.IsOverHand(pointer);
            var outsidePanel = mouse != null && !hud.Bag.IsOverPanel(pointer);
            var hovered = PackedAt(cell, out var hoveredPlacement);
            var selected = movingInBag != null ? movingInBag : overHand ? held : hovered;
            if (keyboard?.uKey.wasPressedThisFrame == true && movingInBag == null)
            {
                var portion = overHand ? held : selected ?? held;
                if (portion != null && Survival.IsSupply(portion.Id) && EatSupply(portion))
                {
                    hud.Bag.ShowContents(state.Bag, items);
                    return;
                }
            }
            if (selected != null && keyboard?.gKey.wasPressedThisFrame == true)
            {
                if (PlaceFromBag(selected))
                {
                    CloseBag();
                    return;
                }
                var rejection = rejectedDrop;
                CancelBagMove();
                rejectedDrop = rejection;
            }

            var left = mouse?.leftButton;
            var rightPressed = mouse?.rightButton.wasPressedThisFrame == true;
            var rotate = keyboard?.rKey.wasPressedThisFrame == true;
            if (left?.wasPressedThisFrame == true || rightPressed || rotate)
                rejectedDrop = null;

            if (rightPressed)
            {
                if (movingInBag != null)
                    CancelBagMove();
                else if (hovered != null)
                    BeginBagMove(hovered, hoveredPlacement.QuarterTurns, false,
                        cell - new Vector2Int(hoveredPlacement.Column, hoveredPlacement.Row), pointer);
            }
            else if (left?.wasPressedThisFrame == true && movingInBag == null)
            {
                if (overHand && held != null)
                    BeginBagMove(held, state.HeldItemQuarterTurns, true, Vector2Int.zero, pointer);
                else if (hovered != null)
                    BeginBagMove(hovered, hoveredPlacement.QuarterTurns, true,
                        cell - new Vector2Int(hoveredPlacement.Column, hoveredPlacement.Row), pointer);
            }

            if (rotate)
            {
                if (movingInBag != null)
                {
                    if (movingInBag != held)
                    {
                        var size = movingInBag.Placement(0, 0, moveQuarterTurns);
                        grabOffset = new Vector2Int(size.Height - 1 - grabOffset.y, grabOffset.x);
                    }
                    moveQuarterTurns = (moveQuarterTurns + 1) % 4;
                    crossedDragThreshold = true;
                }
                else if (held != null)
                    state.HeldItemQuarterTurns = (state.HeldItemQuarterTurns + 1) % 4;
            }

            var placement = PreviewPlacement(cell, out var fit);
            if (draggingInBag)
            {
                crossedDragThreshold |= (pointer - dragStart).sqrMagnitude >= 25f;
                if (left?.wasReleasedThisFrame == true)
                {
                    string rejection;
                    if (outsidePanel && !overGrid && !overHand && crossedDragThreshold)
                    {
                        if (PlaceFromBag(movingInBag))
                        {
                            CloseBag();
                            return;
                        }
                        rejection = rejectedDrop;
                    }
                    else
                        rejection = DropInBag(overGrid, overHand, hovered, placement, fit);
                    CancelBagMove();
                    rejectedDrop = rejection;
                    hovered = PackedAt(cell, out _);
                    placement = PreviewPlacement(cell, out fit);
                }
                else if (left?.isPressed != true)
                    CancelBagMove();
            }
            else if (!rightPressed && overGrid && fit == BagFit.Fits && left?.wasPressedThisFrame == true)
            {
                if (ApplyBagPlacement(placement))
                    CancelBagMove();
            }

            hud.Bag.ShowSelection(state.Bag, state.HeldItemQuarterTurns, held, hovered, movingInBag, placement, fit, overGrid, overHand, outsidePanel, pointer,
                draggingInBag, rejectedDrop);
        }

        private SearchItem PackedAt(Vector2Int cell, out BagPlacement placement)
        {
            if (cell.x >= 0)
            {
                foreach (var item in items)
                    if (state.Bag.TryGetPlacement(item.Id, out placement) && placement.Contains(cell.x, cell.y))
                        return item;
            }

            placement = default;
            return null;
        }

        private void BeginBagMove(SearchItem item, int quarterTurns, bool drag, Vector2Int offset, Vector2 pointer)
        {
            movingInBag = item;
            moveQuarterTurns = quarterTurns;
            draggingInBag = drag;
            crossedDragThreshold = false;
            grabOffset = offset;
            dragStart = pointer;
            hud.Bag.ShowContents(state.Bag, items, item);
        }

        private BagPlacement PreviewPlacement(Vector2Int cell, out BagFit fit)
        {
            var item = movingInBag != null ? movingInBag : held;
            if (item == null)
            {
                fit = BagFit.Fits;
                return default;
            }

            var anchor = movingInBag == null ? cell : cell - grabOffset;
            var placement = item.Placement(anchor.x, anchor.y, movingInBag == null ? state.HeldItemQuarterTurns : moveQuarterTurns);
            fit = state.Bag.Check(placement, item == held ? null : item.Id);
            return placement;
        }

        private string DropInBag(bool overGrid, bool overHand, SearchItem hovered, BagPlacement placement, BagFit fit)
        {
            if (overHand)
            {
                if (movingInBag == held)
                    return null;
                if (held != null)
                    return "bag.handOccupied";
                TakeInHand(movingInBag);
                return null;
            }

            if (!crossedDragThreshold && hovered == movingInBag)
            {
                if (held == null)
                    TakeInHand(movingInBag);
                return null;
            }

            if (!overGrid)
                return "bag.invalidDropTarget";
            if (fit != BagFit.Fits)
                return BagView.FitMessage(fit);
            ApplyBagPlacement(placement);
            return null;
        }

        private bool ApplyBagPlacement(BagPlacement placement)
        {
            var item = movingInBag != null ? movingInBag : held;
            if (item == null)
                return false;
            if (item != held)
            {
                if (state.Bag.TryGetPlacement(item.Id, out var original) &&
                    original.Column == placement.Column && original.Row == placement.Row &&
                    original.QuarterTurns == placement.QuarterTurns)
                    return true;

                CaptureWorld();
                return state.MovePacked(item.Id, placement);
            }

            CaptureWorld();
            if (!state.Pack(placement))
                return false;
            if (held.TryGetComponent<DeskLamp>(out var lamp))
                lamp.SetLight(false);
            held.Store();
            ClearHand();
            return true;
        }

        private bool PlaceFromBag(SearchItem item)
        {
            var view = player.ViewCamera.transform;
            var position = HoldTarget(view, item.MinimumHoldDistance);
            if (!CanMaterialize(item, view, position))
            {
                rejectedDrop = "search.blockedPlacement";
                return false;
            }

            rejectedDrop = null;
            CaptureWorld();
            if (!(item == held ? state.Place(position, view.rotation) : state.PlacePacked(item.Id, position, view.rotation)))
            {
                rejectedDrop = "bag.dropFailed";
                return false;
            }

            item.Place(position, view.rotation);
            item.Throw(view.forward, .25f);
            if (item == held)
                ClearHand();
            return true;
        }

        private bool TakeInHand(SearchItem item)
        {
            CaptureWorld();
            if (!state.Take(item.Id))
                return false;
            item.TakeInHand(state.HeldInWorld);
            held = item;
            localGrip = null;
            awaitingGrip = !held.HeldInWorld;
            latchedGrip = false;
            holdDistance = item.MinimumHoldDistance;
            blockedUntil = 0f;
            return true;
        }

        private void ClearHand()
        {
            held = null;
            localGrip = null;
            awaitingGrip = false;
            latchedGrip = false;
            CancelHandPress();
            blockedUntil = 0f;
        }

        private RaycastHit AimHit()
        {
            var view = player.ViewCamera.transform;
            Physics.Raycast(view.position, view.forward, out var hit, itemReach,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (held == null || hit.collider != held.Shape)
                return hit;

            var hits = aimHits;
            var count = Physics.RaycastNonAlloc(view.position, view.forward, hits, itemReach,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (count == hits.Length)
            {
                hits = Physics.RaycastAll(view.position, view.forward, itemReach,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                count = hits.Length;
            }

            var nearest = default(RaycastHit);
            var distance = float.PositiveInfinity;
            for (var i = 0; i < count; i++)
            {
                if (hits[i].collider == held.Shape || hits[i].distance >= distance)
                    continue;
                nearest = hits[i];
                distance = nearest.distance;
            }
            return nearest;
        }

        private void CaptureWorld()
        {
            state.RecordPlayer(player.Capture(IsInContainer()));
            if (cart != null)
                state.RecordCart(cart.Pose);
            state.RecordHeldInWorld(held != null && held.HeldInWorld);
            foreach (var item in items)
                item.Record(state);
        }

        private void UpdateStoneIdol()
        {
            if (stoneIdol == null || !idolItem.gameObject.activeInHierarchy || mode != Mode.Search ||
                !scenes.HasControl || bagOpen || Cursor.lockState != CursorLockMode.Locked ||
                !stoneIdol.Follow(player.ViewCamera.transform, idolItem.Shape, Time.deltaTime, held == idolItem) ||
                state.Snapshot.stoneIdolSeen || Time.unscaledTime < retryIdolSaveAt)
                return;

            CaptureWorld();
            if (!state.ObserveStoneIdol())
            {
                retryIdolSaveAt = Time.unscaledTime + 1f;
                UpdateError();
            }
        }

        private void FixedUpdate()
        {
            movingGrip = false;
            if (held == null || awaitingGrip || mode != Mode.Search || inspecting || bagOpen || !scenes.HasControl ||
                Cursor.lockState != CursorLockMode.Locked ||
                (!held.HeldInWorld && !latchedGrip && Mouse.current?.leftButton.isPressed != true))
                return;

            var view = player.ViewCamera.transform;
            var target = localGrip.HasValue ? view.position + view.forward * holdDistance : HoldTarget(view, holdDistance);
            if (TryMaterializeHand(view, target) && !player.IsSupportedBy(held.Shape))
            {
                var grip = localGrip.HasValue ? held.transform.TransformPoint(localGrip.Value) : held.transform.position;
                movingGrip = (target - grip).sqrMagnitude > 0.04f;
                held.PullTo(target, localGrip, state.ExhaustedStart ? 0.72f : 1f);
            }
        }

        private static Vector3 HoldTarget(Transform view, float distance) =>
            view.TransformPoint(new Vector3(0.24f, -0.12f, distance));

        private bool TryMaterializeHand(Transform view, Vector3 position)
        {
            if (held.HeldInWorld)
                return true;

            // A bag extraction or older save has no physical hand pose yet.
            if (!CanMaterialize(held, view, position))
                return false;

            held.MaterializeHand(position, view.rotation);
            return true;
        }

        private bool CanMaterialize(SearchItem item, Transform view, Vector3 position)
        {
            var offset = position - view.position;
            if (Physics.Raycast(view.position, offset.normalized, out var hit, offset.magnitude, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore))
            {
                if (hit.collider != item.Shape)
                    return false;
                foreach (var blocker in Physics.RaycastAll(view.position, offset.normalized, offset.magnitude,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    if (blocker.collider != item.Shape)
                        return false;
            }

            var count = Physics.OverlapBoxNonAlloc(position, item.HalfSize, placementHits, view.rotation,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            return count == 0 || (count == 1 && placementHits[0] == item.Shape);
        }

        private void LateUpdate()
        {
            if (cart != null)
                cart.ShowCargo(state.Bag, items);
            if (hud != null)
            {
                hud.UpdateGoals(state, strings, mode == Mode.Search && scenes.HasControl);
                if (state.HasRun && player != null)
                {
                    player.PresentSurvival(state.Snapshot, mode == Mode.Search && hud.SwayEnabled, mode == Mode.Search && hud.VomitSceneEnabled);
                    var active = state.ExhaustedStart && mode == Mode.Search && scenes.HasControl && !inspecting && !bagOpen &&
                        Cursor.lockState == CursorLockMode.Locked;
                    feedback.PresentExertion(active, player.Sprinting || movingGrip);
                }
                if (mode == Mode.DebtImpact)
                {
                    var elapsed = Time.unscaledTime - debtImpactStarted;
                    // Sample both actors on the camera clock, including after a slot reload.
                    foreach (var actor in collectorAnimations)
                        actor.clip.SampleAnimation(actor.gameObject, elapsed);
                    var first = Mathf.Clamp01(1f - Mathf.Abs(elapsed - FirstBlow) / .16f);
                    var second = Mathf.Clamp01(1f - Mathf.Abs(elapsed - SecondBlow) / .18f);
                    var impact = Mathf.Max(first, second);
                    var fall = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(SecondBlow, 2.9f, elapsed));
                    player.PresentDebtImpact(impact, fall, hud.SwayEnabled);
                    hud.PresentDebtImpact(impact, fall);
                }
            }

            if (!naturalYardLighting)
                SetAimHighlight(aimedItem);
            PresentHand();
            UpdateStoneIdol();
            if (playingTelevision != null && mode == Mode.Search && scenes.HasControl)
                playingTelevision.AdvanceBroadcast(Time.deltaTime);
        }

        private void SetAimHighlight(SearchItem item)
        {
            if (highlightedItem == item)
                return;

            if (highlightedItem != null)
                highlightedItem.SetAimHighlight(false, aimProperties);
            highlightedItem = item;
            if (highlightedItem != null)
                highlightedItem.SetAimHighlight(true, aimProperties);
        }

        private void OnDisable()
        {
            CancelHandPress();
            // The inspected object may already be gone during scene teardown.
            if (held != null) inspectionFraming?.RestoreScale();
            CloseRadioInspection();
            SetAimHighlight(null);
        }

        private void CloseRadioInspection()
        {
            radioInspection?.Close();
            radioInspection = null;
        }

        private void PresentHand()
        {
            if (held == null || !scenes.HasControl)
                return;

            var view = player.ViewCamera.transform;
            if (mode == Mode.Paint)
            {
                if (fuel?.Tool != null)
                    held.Present(view.TransformPoint(fuel.Offset), view.rotation * fuel.Rotation);
                else if (foamOutlet != null)
                    held.Present(view.TransformPoint(FoamSpray.HandOffset), view.rotation * FoamSpray.HandRotation);
                else
                    held.Present(view.TransformPoint(SprayPaintSurface.HandOffset), view.rotation * SprayPaintSurface.HandRotation);
                return;
            }
            if (held.HeldInWorld && !inspecting)
                return;
            if (inspecting)
            {
                if (inspectionExitStarted >= 0f)
                {
                    var t = Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - inspectionExitStarted) / InspectionExitDuration);
                    held.transform.localScale = Vector3.Lerp(inspectionExitScale, inspectionRestScale, t);
                    held.Present(Vector3.Lerp(inspectionExitPosition, inspectionRestPosition, t),
                        Quaternion.Slerp(inspectionExitRotation, inspectionRestRotation, t));
                }
                else
                {
                    held.transform.rotation = view.rotation * ItemInspectionView.EvidenceRotation(inspectedEvidence, inspectRotation);
                    inspectionFraming.Frame();
                }
                return;
            }
            var handRotation = held == idolItem ? stoneIdol.InspectionFront : Quaternion.identity;
            held.Present(view.TransformPoint(new Vector3(.37f, -.27f, .82f)), view.rotation * handRotation);
        }

        private bool Near(Transform marker, float reach) =>
            Vector3.ProjectOnPlane(player.transform.position - marker.position, Vector3.up).sqrMagnitude <= reach * reach;

        private bool IsInContainer()
        {
            if (compactStarter) return false;
            var bounds = containerFloor.bounds;
            var feet = player.transform.position;
            feet.y = bounds.center.y;
            return bounds.Contains(feet);
        }

        private void ReleaseHand(bool throwing)
        {
            var view = player.ViewCamera.transform;
            if (!TryMaterializeHand(view, HoldTarget(view, holdDistance)))
            {
                blockedUntil = Time.unscaledTime + 1.25f;
                return;
            }

            CaptureWorld();
            if (state.Place(held.BodyPosition, held.BodyRotation))
            {
                if (throwing)
                    held.Throw(view.forward);
                else
                    held.Release();
                ClearHand();
            }
            else
                blockedUntil = Time.unscaledTime + 1.25f;
        }

        internal void ShowTransition(bool failed)
        {
            hud.Journal.Hide();
            ShowOverlay(strings.Get(failed ? "transition.failed" : "transition.loading"),
                string.Empty, string.Empty, failed ? strings.Get("transition.actions") : string.Empty, null);
        }

        private static void LockCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private static void UnlockCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnDestroy()
        {
            Application.wantsToQuit -= SaveBeforeQuit;
            if (state != null)
                UnlockCursor();
        }
    }
}
