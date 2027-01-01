using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace TrashHunter
{
    public enum RunLocation { Search = 0, Home = 1, Trader = 2, Pawnshop = 3, RepairShop = 4, Appraiser = 5 }
    internal enum SearchYard { Service, Workshop, Residential, Starter }

    public sealed partial class GameState : IDisposable
    {
        private const string CabinetId = "cabinet-a";
        internal const int ResidentialAccessPrice = EconomyPrices.Residential;
        internal const int WorkbenchPrice = EconomyPrices.Workbench;
        private static readonly string[] LegacyLayout = { "crate-a", "lamp-a", "radio-a", "strip-a", "dial-a" };
        private readonly LootCatalog catalog;
        private PileRules pileRules;
        private RunSnapshot current;
        private SaveSlot slot;
        private BagInventory bag = new();
        private readonly List<PaintMark> pendingPaint = new();

        internal GameState(LootCatalog catalog, QuestCatalog quests, StoryCatalog story)
        {
            this.catalog = catalog;
            Story = story;
            Trade = new TradeCounter(this, catalog);
            Quests = new QuestJournal(this, quests);
        }

        internal bool SlotLoaded => slot != null;
        internal bool HasRun => current != null;
        internal bool Defeated => current?.debtDefeated == true;
        internal RunSnapshot Snapshot => current;
        internal bool ResumePending { get; private set; }
        public BagInventory Bag => bag;
        public bool HasBag => current.hasBag;
        public bool HasBackpack => current.hasBackpack;
        internal bool HasCart => current.hasCart;
        internal Carrier SelectedCarrier => ResolveCarrier(current);
        internal bool UsingCart => SelectedCarrier == Carrier.Cart;
        internal static Carrier ResolveCarrier(RunSnapshot data) => data.carrier == Carrier.Legacy
            ? (data.hasBackpack ? Carrier.Backpack : Carrier.WaistBag) : data.carrier;
        internal bool HasAutoWasher => current?.hasAutoWasher == true;
        internal bool HasWorkbench => current?.hasWorkbench == true;
        internal IReadOnlyList<HomeItem> WasherLoad => current.washerLoad;
        internal bool WasherReady => WasherLoad.Count > 0 && current.washerReadyUtcTicks <= DateTime.UtcNow.Ticks;
        public string HeldItemId => string.IsNullOrEmpty(current.held) ? null : current.held;
        internal bool HeldInWorld => current.heldInWorld;
        internal bool AtSecondYard => current?.secondYard == true;
        internal SearchYard Yard => current?.Yard ?? SearchYard.Service;
        internal bool HasResidentialAccess => current?.hasResidentialAccess == true;
        internal StoryCatalog Story { get; }
        internal bool Knows(StoryFact fact) => HasRun && (current.story & fact.saveBit) != 0;
        internal bool HasLearnedSkill(string id) => HasRun && Array.IndexOf(current.learnedSkills, id) >= 0;
        internal bool CanVisitSecondYard => Story.CanVisitSecondYard(current);
        public int HeldItemQuarterTurns { get; set; }
        public int Expedition => current.expedition;
        internal long Day => (long)Expedition + (Location == RunLocation.Search || NeedsSleep || Defeated ? 0 : 1);
        public RunLocation Location => current?.location ?? RunLocation.Search;
        public bool AtHome => Location == RunLocation.Home;
        internal bool BeforeFirstDeparture => HasRun && Expedition == 0;
        internal bool NeedsSleep => current?.needsSleep == true;
        internal bool DebtNoticePending => current?.debtNotice == DebtNotice.Pending;
        internal bool DebtAvailable => current?.debtNotice == DebtNotice.Read;
        internal bool InDebtCall => HasRun && current.debtCall != DebtCall.None;
        internal bool CanSleep => AtHome && NeedsSleep && !Defeated && !DebtNoticePending && !InDebtCall;
        internal bool CanDepart(SearchYard yard) => AtHome && !Defeated && !NeedsSleep && !DebtNoticePending && !InDebtCall &&
            Expedition < int.MaxValue && CanVisitYard(yard) && !HasSupplyOverflow;
        internal bool CanEatStarterFood => HasBag && Yard == SearchYard.Starter &&
            current.pileGeneratorVersion < SearchPile.SurvivalVersion && !current.starterMealTaken;
        internal int Food => current.food;
        internal int Water => current.water;
        internal bool ExhaustedStart => current.exhaustedStart;
        internal void TickSurvival(float seconds)
        {
            if (HasRun) Survival.Tick(current, seconds);
        }
        internal bool CanVisitContact => HasRun && !Survival.NeedsRecovery(current);
        internal bool HasPawnshopReferral => Quests.HasContact(QuestJournal.PawnshopOwnerContact);
        internal bool HasAppraiserAccess => current?.appraiserUnlocked == true;
        internal bool HasRepairShopAccess => current?.repairShopUnlocked == true;

        internal int ContactTripCost(RunLocation contact)
        {
            var paid = contact switch
            {
                RunLocation.Pawnshop => current.pawnshopTripPaid,
                RunLocation.RepairShop => current.repairShopTripPaid,
                RunLocation.Appraiser => current.appraiserTripPaid,
                _ => current.traderTripPaid
            };
            return paid ? 0 : Survival.ContactCost;
        }
        internal bool NextDepartureExhausted => !BeforeFirstDeparture && Survival.NeedsRecovery(current);
        internal bool HasSupplyOverflow => Survival.HasOverflow(current);
        internal IReadOnlyList<SupplyPortion> Supplies => current.supplies;
        internal int SupplyCount => Survival.StockCount(current);
        internal bool IntroductionActive => current?.hasIntroduction == true && !current.hasSold;
        public long Balance => current.cash;
        public IReadOnlyList<HomeItem> Home => current.home;
        internal IReadOnlyList<HomeItem> HomeCacheFinds => current.homeCacheFinds;
        public TradeCounter Trade { get; }
        public QuestJournal Quests { get; }
        public string Error { get; private set; }
        public string RecoveryNotice => slot?.RecoveryNotice;
        internal PlayerPose Player => current.player;
        internal bool HasHomePlayerPose => current?.hasHomePlayerPose == true;
        internal double LastWriteMs { get; private set; }

        internal JournalState ReadJournal() => new(Quests.ReadRequest(), Quests.ReadOrders(), IntroductionGoal() ?? Story.JournalGoal(current), ReadJournalClues());

        internal string IntroductionGoal()
        {
            if (!IntroductionActive) return null;
            if (Location != RunLocation.Search && Home.Count > 0)
                return "intro.sellRadio";
            if (!current.introFoodFound) return "intro.findFood";
            if (Location != RunLocation.Search) return "intro.fetchRadio";
            if (!current.introRadioInspected) return "intro.inspectRadio";
            return Bag.TryGetPlacement("radio-b", out _) ? "intro.returnRadio" : "intro.packRadio";
        }

        private IReadOnlyList<JournalClue> ReadJournalClues()
        {
            if (!HasRun)
                return Array.Empty<JournalClue>();

            var clues = new List<JournalClue>();
            foreach (var fact in Story.Facts)
                if (Knows(fact))
                    clues.Add(new JournalClue(fact.id, fact.textKey));

            return clues.AsReadOnly();
        }

#if UNITY_EDITOR
        internal bool IsItemTest { get; private set; }

        internal void StartItemTest(IEnumerable<SearchItem> items, PlayerPose spawn)
        {
            if (SlotLoaded || HasRun)
                throw new InvalidOperationException("A test layout requires an unused session.");
            var layout = new List<WorldItem>();
            foreach (var item in items)
            {
                var pose = item.LayoutPose(0);
                pose.brandId = catalog.DefaultBrandFor(item.Id);
                layout.Add(pose);
            }
            IsItemTest = true;
            current = new RunSnapshot
            {
                expedition = 1, hasBag = true, player = spawn, survivalInitialized = true, food = Survival.Maximum, water = Survival.Maximum,
                home = Array.Empty<HomeItem>(), world = layout.ToArray()
            };
        }
#endif

        internal bool LoadSlot()
        {
            if (SlotLoaded)
                return true;

            try
            {
                slot = OpenSlot(ResolveSlotFolder());
                current = slot.Load();
                ResumePending = HasRun;
                if (HasRun)
                {
                    Survival.InitializeLegacy(current);
                    // A resumed visit to the trader has already been paid for.
                    if (Location == RunLocation.Trader) current.traderTripPaid = true;
                    if (!HasRepairShopAccess && Quests.HasContact(TradeCounter.RepairerContact))
                    {
                        // Older slots can attest a paid repair while the repaired item remains in stock.
                        current.repairShopUnlocked = Array.Exists(current.home,
                            item => item.IsRepaired && catalog[item.key].specialistFee > 0);
                    }
                    if (Expedition == 1)
                    {
                        current.exhaustedStart = false;
                        current.exhaustedReturns = 0;
                    }
                    RestoreBag();
                }
                Error = null;
                return true;
            }
            catch (Exception exception) when (SaveSlot.IsReadError(exception))
            {
                Dispose();
                Error = $"Не удалось открыть автосохранение. {SaveSlot.Describe(exception)}";
                return false;
            }
        }

        internal SaveSlot OpenSlot(string folder) => new(folder, Validate);

        internal bool StartNewRun(bool replaceDefeated = false)
        {
            if (!SlotLoaded || HasRun && !(replaceDefeated && Defeated))
                return false;

            var snapshot = new RunSnapshot
            {
                format = RunSnapshot.CurrentFormat,
                runId = Guid.NewGuid().ToString("N"),
                location = RunLocation.Home,
                hasIntroduction = true,
                survivalInitialized = true,
                world = Array.Empty<WorldItem>(),
                home = Array.Empty<HomeItem>()
            };
            return Publish(snapshot);
        }

        internal bool ReadDebtNotice()
        {
            if (!AtHome || !DebtNoticePending) return false;
            var next = current.Copy();
            next.debtNotice = DebtNotice.Read;
            return Publish(next);
        }

        internal bool TickDebtCall(float seconds)
        {
            if (InDebtCall) return true;
            if (current.debtCallSeconds <= 0) return false;
            current.debtCallSeconds = Mathf.Max(0, current.debtCallSeconds - seconds);
            if (current.debtCallSeconds > 0) return false;
            current.debtCall = DebtCall.Incoming;
            return true;
        }

        internal bool AdvanceDebtCall()
        {
            if (!InDebtCall) return false;
            var next = current.Copy();
            next.debtCall = current.debtCall == DebtCall.Incoming ? DebtCall.Answered : DebtCall.None;
            return Publish(next);
        }

        internal bool PayDebt(bool full)
        {
            if (!DebtAvailable || Defeated || InDebtCall || Location == RunLocation.Search) return false;
            var amount = full ? current.debtRemaining : Debt.Payment(current);
            if (amount <= 0 || Balance < amount) return false;
            var next = current.Copy();
            Debt.Pay(next, full);
            return Publish(next);
        }

        internal bool ConfirmDebtDefeat()
        {
            if (!AtHome || Defeated || NeedsSleep || Expedition == int.MaxValue || !current.debtCollectors || current.debtStrikes != 1 || Debt.Overdue(current) == 0)
                return false;
            var next = current.Copy();
            next.expedition++;
            Debt.Depart(next);
            return Publish(next);
        }

        internal bool CompleteDebtEncounter()
        {
            if (!HasRun || Location != RunLocation.Search || !current.debtEncounterPending)
                return false;
            var next = current.Copy();
            next.debtEncounterPending = false;
            return Publish(next);
        }

        internal void AcknowledgeResume() => ResumePending = false;

        public bool TryGetPose(string id, out (Vector3 Position, Quaternion Rotation) pose)
        {
            if (!TryGetWorldItem(id, out var item))
            {
                pose = default;
                return false;
            }

            pose = (item.position, item.rotation);
            return true;
        }

        internal bool TryGetWorldItem(string id, out WorldItem item)
        {
            var index = FindWorldItem(id);
            item = index < 0 ? default : current.world[index];
            return index >= 0;
        }

        internal void RecordPose(string id, Vector3 position, Quaternion rotation)
        {
            var index = FindWorldItem(id);
            if (index < 0)
                return;

            current.world[index].position = position;
            current.world[index].rotation = rotation;
        }

        internal void RecordPlayer(PlayerPose pose) => current.player = pose;

        internal void RecordHomePlayer(PlayerPose pose)
        {
            current.player = pose;
            current.hasHomePlayerPose = true;
        }
        internal void RecordCart(CartPose pose) => current.cart = pose;
        internal void RecordHeldInWorld(bool inWorld) => current.heldInWorld = inWorld;

        internal bool EquipBag()
        {
            if (Location != RunLocation.Search || HasBag)
                return false;

            var next = current.Copy();
            next.hasBag = true;
            return Publish(next);
        }

        internal bool EatStarterFood()
        {
            if (!CanEatStarterFood) return false;
            var next = current.Copy();
            next.starterMealTaken = true;
            Survival.Consume(next, Survival.Crackers);
            return Publish(next);
        }

        internal bool ConsumeWorldSupply(string id)
        {
            var index = FindWorldItem(id);
            if (Location != RunLocation.Search || !HasBag || !Survival.IsSupply(id) || index < 0 ||
                current.world[index].consumed || !string.IsNullOrEmpty(current.world[index].package) ||
                HeldItemId != null && HeldItemId != id && !current.world[index].packed)
                return false;
            var next = current.Copy();
            next.heldQuarterTurns = HeldItemQuarterTurns;
            next.world[index].consumed = true;
            next.world[index].packed = false;
            next.world[index].quarterTurns = 0;
            if (next.held == id)
            {
                next.held = null;
                next.heldQuarterTurns = 0;
                next.heldInWorld = false;
            }
            Survival.Consume(next, id, next.world[index].foodEffect);
            if (next.starterYard && id != Survival.Water) next.starterMealTaken = true;
            return Publish(next);
        }

        internal bool BuySupply(string id)
        {
            var price = Survival.ShopPrice(id);
            if (!AtHome || price == 0 || Balance < price || SupplyCount >= Survival.StockLimit)
                return false;
            var next = current.Copy();
            Survival.Purchase(next, id);
            return Publish(next);
        }

        internal bool ClaimLotteryPrize(HomeItem selected, out long prize)
        {
            prize = 0;
            if (!AtHome || Defeated) return false;
            var index = Array.IndexOf(current.home, selected);
            if (index < 0) return false;
            var stored = current.home[index];
            var amount = stored.ticket.Prize(stored.expedition);
            if (!LotteryTicket.CanPresent(stored) || stored.ticket.paid || amount <= 0 || Balance > long.MaxValue - amount)
                return false;

            var next = current.Copy();
            stored.ticket.paid = true;
            next.SetHomeItem(index, stored);
            next.cash += amount;
            if (!Publish(next)) return false;
            prize = amount;
            return true;
        }

        internal bool ResolveSupply(int index, bool consume, bool store = false)
        {
            if (!AtHome || index < 0 || index >= current.supplies.Length ||
                consume && current.supplies[index].id == Survival.Tea) return false;
            var next = current.Copy();
            var portion = next.supplies[index];
            if (store)
            {
                if (!portion.inCarrier || SupplyCount >= Survival.StockLimit) return false;
                portion.inCarrier = false;
                portion.column = portion.row = portion.quarterTurns = 0;
                next.supplies[index] = portion;
            }
            else
            {
                if (consume) Survival.Consume(next, portion.id, portion.effect);
                next.supplies = next.supplies.Where((_, i) => i != index).ToArray();
            }
            return Publish(next);
        }

        internal bool InspectIntroRadio()
        {
            if (!IntroductionActive || current.introRadioInspected || HeldItemId != "radio-b") return false;
            var next = current.Copy();
            next.introRadioInspected = true;
            return Publish(next);
        }

        internal bool IsPackageOpen(string id)
        {
            var index = FindWorldItem(id);
            return index >= 0 && current.world[index].opened;
        }

        internal bool IsInPackage(string id, string package)
        {
            var index = FindWorldItem(id);
            return index >= 0 && current.world[index].package == package;
        }

        internal bool IsPackageEmpty(string id) =>
            IsPackageOpen(id) && !HasPackageContents(current.world, id);

        private static bool HasPackageContents(WorldItem[] world, string id)
        {
            foreach (var item in world)
                if (item.package == id)
                    return true;
            return false;
        }

        internal bool SetDeskLamp(bool on)
        {
            var index = FindWorldItem(DeskLamp.Id);
            if (!HasBag || index < 0 || current.world[index].packed ||
                !string.IsNullOrEmpty(current.world[index].package) ||
                HeldItemId != null && HeldItemId != DeskLamp.Id)
                return false;

            var next = current.Copy();
            next.world[index].lampOn = on;
            return Publish(next);
        }

        internal bool SetHeldAntenna(bool folded)
        {
            return SetWorldAntenna(HeldItemId, folded);
        }

        internal bool SetWorldAntenna(string id, bool folded)
        {
            var index = FindWorldItem(id);
            if (!HasBag || id != RetroMobileAntenna.ItemId || index < 0 || current.world[index].packed ||
                !string.IsNullOrEmpty(current.world[index].package) || HeldItemId != null && HeldItemId != id)
                return false;

            var next = current.Copy();
            next.world[index].antennaFolded = folded;
            return Publish(next);
        }

        internal bool CrushCarton(string id)
        {
            var index = FindWorldItem(id);
            if (id != "parcel-a" || !HasBag || HeldItemId != null && HeldItemId != id || index < 0 ||
                current.world[index].crushed || !IsPackageEmpty(id))
                return false;

            var next = current.Copy();
            next.world[index].crushed = true;
            return Publish(next);
        }

        internal bool OpenPackage(string id, IReadOnlyDictionary<string, Vector3> drops)
        {
            var index = FindWorldItem(id);
            if (!HasBag || HeldItemId != null || index < 0 || !catalog.PackageKeys.Contains(id))
                return false;
            var next = current.Copy();
            var released = 0;
            for (var i = 0; i < next.world.Length; i++)
            {
                if (next.world[i].package != id)
                    continue;
                if (!drops.TryGetValue(next.world[i].key, out var position))
                    return false;
                next.world[i].package = null;
                next.world[i].position = position;
                next.world[i].rotation = Quaternion.identity;
                released++;
            }
            if (released != drops.Count || (released == 0 && next.world[index].opened))
                return false;
            next.world[index].opened = true;
            return Publish(next);
        }

        internal bool ScratchHeldTicket(LotteryScratch scratch)
        {
            if (Location != RunLocation.Search || HeldItemId != LotteryTicket.Id) return false;
            var index = FindWorldItem(LotteryTicket.Id);
            if (index < 0 || !current.world[index].ticket.CanScratch ||
                !scratch.Extends(current.world[index].ticket.scratch)) return false;

            var next = current.Copy();
            next.world[index].ticket.scratch = scratch;
            return Publish(next);
        }

        internal bool ScratchHomeTicket(HomeItem selected, LotteryScratch scratch, PlayerPose? pose, out HomeItem updated)
        {
            updated = selected;
            if (!AtHome || Defeated || selected.key != LotteryTicket.Id) return false;
            var index = Array.IndexOf(current.home, selected);
            if (index < 0 || !selected.ticket.CanScratch || !scratch.Extends(selected.ticket.scratch)) return false;

            var next = current.Copy();
            selected.ticket.scratch = scratch;
            next.SetHomeItem(index, selected);
            if (pose is { } playerPose)
            {
                next.player = playerPose;
                next.hasHomePlayerPose = true;
            }
            if (!Publish(next)) return false;
            updated = selected;
            return true;
        }

        internal bool IncrementHeldCounter(out int tally)
        {
            tally = 0;
            if (Location != RunLocation.Search || HeldItemId != MechanicalFind.Counter) return false;
            var index = FindWorldItem(MechanicalFind.Counter);
            if (index < 0) return false;

            var next = current.Copy();
            tally = (next.world[index].tally + 1) % MechanicalFind.CounterCapacity;
            next.world[index].tally = tally;
            return Publish(next);
        }

        internal bool IncrementHomeCounter(HomeItem selected, PlayerPose? pose, out HomeItem updated)
        {
            updated = selected;
            if (!AtHome || Defeated || selected.key != MechanicalFind.Counter) return false;
            var index = Array.IndexOf(current.home, selected);
            if (index < 0 || current.home[index].IsScrapped) return false;

            var next = current.Copy();
            selected = current.home[index];
            selected.tally = (selected.tally + 1) % MechanicalFind.CounterCapacity;
            next.SetHomeItem(index, selected);
            if (pose is { } playerPose)
            {
                next.player = playerPose;
                next.hasHomePlayerPose = true;
            }
            if (!Publish(next)) return false;
            updated = selected;
            return true;
        }

        internal bool OpenHeldCache(Vector3 dropPosition)
        {
            var id = HeldItemId;
            var index = FindWorldItem(id);
            if (Location != RunLocation.Search || index < 0 || !CanOpenCache(id, current.world[index].cache))
                return false;

            var contents = current.world[index].cache.contents;
            if (!string.IsNullOrEmpty(contents) && (FindWorldItem(contents) >= 0 || !Finite(dropPosition)))
                return false;

            var next = current.Copy();
            next.world[index].cache = new ItemCache { opened = ItemCache.IsShell(id) };
            if (!string.IsNullOrEmpty(contents))
            {
                Array.Resize(ref next.world, next.world.Length + 1);
                next.world[^1] = new WorldItem
                {
                    key = contents,
                    cacheSource = id,
                    position = dropPosition,
                    rotation = Quaternion.identity
                };
            }
            return Publish(next);
        }

        internal bool OpenHomeCache(HomeItem selected, Vector3 dropPosition, PlayerPose pose)
        {
            if (!AtHome || Defeated) return false;
            var index = Array.IndexOf(current.home, selected);
            if (index < 0 || !current.home[index].placed ||
                !CanOpenCache(current.home[index].key, current.home[index].cache))
                return false;

            var shell = current.home[index];
            var drop = new HomeItem
            {
                key = shell.cache.contents,
                expedition = shell.expedition,
                placed = true,
                installed = true,
                homePosition = dropPosition
            };
            var hasContents = !string.IsNullOrEmpty(drop.key);
            if (hasContents && (!ValidHomePlacement(drop, current.homeExpansion) || HomeContains(drop)))
                return false;

            var next = current.Copy();
            shell.cache = new ItemCache { opened = ItemCache.IsShell(shell.key) };
            next.SetHomeItem(index, shell);
            next.player = pose;
            next.hasHomePlayerPose = true;
            if (hasContents)
                next.homeCacheFinds = current.homeCacheFinds.Append(drop).ToArray();
            return Publish(next);
        }

        internal bool IsHomeCacheFind(HomeItem item) => Array.IndexOf(current.homeCacheFinds, item) >= 0;

        internal bool PickUpHomeCacheFind(HomeItem item, PlayerPose pose)
        {
            if (!AtHome || Defeated || !IsHomeCacheFind(item)) return false;
            var next = current.Copy();
            next.homeCacheFinds = Array.FindAll(current.homeCacheFinds, drop => !drop.Equals(item));
            if (item.key == ItemCache.Cash)
            {
                if (!CreditCacheCash(next)) return false;
            }
            else
            {
                item.placed = item.installed = false;
                item.homePosition = default;
                item.homeQuarterTurns = 0;
                next.home = current.home.Append(item).ToArray();
            }
            next.player = pose;
            next.hasHomePlayerPose = true;
            return Publish(next);
        }

        private bool HomeContains(HomeItem item) => Array.IndexOf(current.home, item) >= 0 ||
            Array.IndexOf(current.washerLoad, item) >= 0 || IsHomeCacheFind(item);

        private static bool CanOpenCache(string id, ItemCache cache) =>
            cache.closed || id == ItemCache.Tin && !cache.opened;

        private bool ValidCache(string host, ItemCache cache) => cache.closed
            ? !cache.opened && (host == FridgeDoors.ItemId && string.IsNullOrEmpty(cache.contents) ||
                ValidCacheContents(host, cache.contents))
            : (!cache.opened || ItemCache.IsShell(host)) && string.IsNullOrEmpty(cache.contents);

        private bool ValidCacheContents(string host, string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (ItemCache.IsShell(host)) return id == ItemCache.ContentFor(host);
            return host == FridgeDoors.ItemId && !ItemCache.IsFind(id) && id != host && id != LotteryTicket.Id &&
                catalog.TryGetDefinition(id, out _) && CanStore(id) &&
                !catalog.PackageKeys.Contains(id) && !Survival.IsSupply(id) && Story.Evidence(id) == null;
        }

        private static bool CreditCacheCash(RunSnapshot next)
        {
            if (next.cash > long.MaxValue - ItemCache.CashAmount) return false;
            next.cash += ItemCache.CashAmount;
            return true;
        }

        internal bool Take(string id)
        {
            var index = FindWorldItem(id);
            if (!HasBag || HeldItemId != null || index < 0 || current.world[index].consumed ||
                catalog.PackageKeys.Contains(id) && !IsPackageEmpty(id))
                return false;

            if (!string.IsNullOrEmpty(current.world[index].package))
                return false;

            var next = current.Copy();
            if (id == ItemCache.Cash)
            {
                if (next.world[index].cacheSource != ItemCache.Tin || !CreditCacheCash(next)) return false;
                next.world = Array.FindAll(current.world, item => item.key != id);
                return Publish(next);
            }
            next.held = id;
            next.heldQuarterTurns = next.world[index].quarterTurns;
            next.heldInWorld = !next.world[index].packed;
            next.world[index].packed = false;
            next.world[index].quarterTurns = 0;
            return Publish(next);
        }

        internal bool Pack(BagPlacement placement)
        {
            var index = FindWorldItem(HeldItemId);
            if (index < 0 || catalog.PackageKeys.Contains(HeldItemId) || !CanStore(HeldItemId) || placement.Width <= 0 || placement.Height <= 0 ||
                bag.Check(catalog[HeldItemId].Definition.Placement(placement.Column, placement.Row, placement.QuarterTurns)) != BagFit.Fits)
                return false;

            var next = current.Copy();
            next.world[index].packed = true;
            next.world[index].lampOn = false;
            next.world[index].column = placement.Column;
            next.world[index].row = placement.Row;
            next.world[index].quarterTurns = placement.QuarterTurns;
            next.held = null;
            next.heldQuarterTurns = 0;
            next.heldInWorld = false;
            return Publish(next);
        }

        internal bool MovePacked(string id, BagPlacement placement)
        {
            var index = FindWorldItem(id);
            if (index < 0 || !current.world[index].packed)
                return false;

            var item = current.world[index];
            item.column = placement.Column;
            item.row = placement.Row;
            item.quarterTurns = placement.QuarterTurns;
            if (bag.Check(catalog[id].Definition.Placement(item), id) != BagFit.Fits)
                return false;

            var next = current.Copy();
            next.world[index] = item;
            next.heldQuarterTurns = HeldItemQuarterTurns;
            return Publish(next);
        }

        internal bool Place(Vector3 position, Quaternion rotation)
        {
            var index = FindWorldItem(HeldItemId);
            if (index < 0)
                return false;

            return PlaceWorldItem(index, position, rotation);
        }

        internal bool PlacePacked(string id, Vector3 position, Quaternion rotation)
        {
            var index = FindWorldItem(id);
            if (index < 0 || !current.world[index].packed)
                return false;

            return PlaceWorldItem(index, position, rotation);
        }

        private bool PlaceWorldItem(int index, Vector3 position, Quaternion rotation)
        {
            var next = current.Copy();
            next.world[index].position = position;
            next.world[index].rotation = rotation;
            next.world[index].packed = false;
            next.world[index].quarterTurns = 0;
            next.heldQuarterTurns = HeldItemQuarterTurns;
            if (next.held == next.world[index].key)
            {
                next.held = null;
                next.heldQuarterTurns = 0;
                next.heldInWorld = false;
            }
            return Publish(next);
        }

        internal bool ReturnHome(int expedition)
        {
            if (Location != RunLocation.Search || !HasBag || Expedition != expedition || HeldItemId != null)
                return false;

            var next = current.Copy();
            var unpacked = new List<HomeItem>(current.home);
            foreach (var item in current.world)
            {
                if (item.packed)
                {
                    if (Survival.IsSupply(item.key))
                    {
                        Survival.Collect(next, item);
                        continue;
                    }
                    if (item.key == HomeAppliance.Tape && item.recording != TapeRecording.Legacy)
                        next.nextTapeBirthday = item.recording == TapeRecording.RainYard;
                    unpacked.Add(new HomeItem
                    {
                        expedition = Expedition,
                        key = item.key,
                        recording = item.recording,
                        brandId = item.brandId,
                        dirt = item.dirt,
                        cache = item.cache,
                        ticket = item.ticket,
                        tally = item.tally,
                        rareSeries = item.rareSeries,
                        teaBonus = current.teaBonusPending && item.key != LotteryTicket.Id
                    });
                }
            }

            next.home = unpacked.ToArray();
            next.teaBonusPending = false;
            next.world = Array.Empty<WorldItem>();
            next.held = null;
            next.heldQuarterTurns = 0;
            next.heldInWorld = false;
            next.location = RunLocation.Home;
            next.needsSleep = true;
            next.windowShadowPending = RollWindowShadow(next.pileSeed, next.stoneIdolSeen);
            next.recoverySupplies = false;
            next.secondYard = false;
            next.residentialYard = false;
            next.starterYard = false;
            next.starterMealTaken = false;
            Survival.CompleteExpedition(next);
            Debt.ReturnHome(next);
            next.pileEvent = ExpeditionEvent.None;
            next.player = default;
            next.hasHomePlayerPose = false;
            next.cart = default;
            return Publish(next);
        }

        internal static bool RollWindowShadow(int seed, bool idolSeen) =>
            idolSeen && new System.Random(seed ^ 0x57494E44).Next(20) == 0;

        internal bool ConsumeWindowShadow()
        {
            if (!AtHome || !current.windowShadowPending || InDebtCall) return false;
            var next = current.Copy();
            next.windowShadowPending = false;
            return Publish(next);
        }

        internal bool Sleep()
        {
            if (!CanSleep) return false;
            var next = current.Copy();
            next.needsSleep = false;
            next.windowShadowPending = false;
            if (next.debtCollectors)
                next.debtCallSeconds = Debt.CallDelay(SeedForExpedition(next.runId, next.expedition + 1));
            next.traderTripPaid = false;
            next.pawnshopTripPaid = false;
            next.repairShopTripPaid = false;
            next.appraiserTripPaid = false;
            return Publish(next);
        }

        internal bool TravelBetweenSettlements(RunLocation destination)
        {
            var outbound = Location == RunLocation.Home && (destination is RunLocation.Trader or RunLocation.Pawnshop or RunLocation.RepairShop or RunLocation.Appraiser);
            var returning = (Location is RunLocation.Trader or RunLocation.Pawnshop or RunLocation.RepairShop or RunLocation.Appraiser) && destination == RunLocation.Home;
            if (DebtNoticePending || !HasBag || (!outbound && !returning)) return false;
            if (outbound && (!CanVisitContact || destination == RunLocation.Pawnshop && !HasPawnshopReferral ||
                destination == RunLocation.RepairShop && !HasRepairShopAccess ||
                destination == RunLocation.Appraiser && !HasAppraiserAccess))
                return false;

            var next = current.Copy();
            if (outbound)
            {
                var cost = ContactTripCost(destination);
                if (cost > 0) Survival.Spend(next, cost, cost);
                if (destination == RunLocation.Pawnshop) next.pawnshopTripPaid = true;
                else if (destination == RunLocation.RepairShop) next.repairShopTripPaid = true;
                else if (destination == RunLocation.Appraiser) next.appraiserTripPaid = true;
                else next.traderTripPaid = true;
            }
            next.location = destination;
            next.windowShadowPending = false;
            next.player = default;
            next.hasHomePlayerPose = false;
            return Publish(next);
        }

        public SaleOffer Quote(HomeItem item) => Trade.Quote(item);
        public bool Sell(SaleOffer offer) => Trade.Sell(offer);

        internal bool TryGetHomeItem(HomeItem item, out HomeItem stored)
        {
            var index = Array.IndexOf(current.home, item);
            stored = index < 0 ? default : current.home[index];
            return index >= 0;
        }

        internal bool TreatHomeItem(HomeItem item, HomeWork operation)
        {
            if (!AtHome)
                return false;

            var index = Array.IndexOf(current.home, item);
            if (index < 0)
                return false;

            var stored = current.home[index];
            var entry = catalog[stored.key];
            if (stored.IsScrapped) return false;
            switch (operation)
            {
                case HomeWork.Dirty when stored.IsDirty:
                    stored = stored.Washed();
                    break;
                case HomeWork.Diagnosed when !stored.IsDiagnosed &&
                    entry.benchCheck is BenchCheck.Working or BenchCheck.LampHinge or BenchCheck.LampPower:
                    stored.work |= HomeWork.Diagnosed;
                    break;
                default:
                    return false;
            }

            var next = current.Copy();
            next.SetHomeItem(index, stored);
            return Publish(next);
        }

        internal bool InstallLampMount(HomeItem lamp, HomeItem rail)
        {
            if (!AtHome)
                return false;

            var lampIndex = Array.IndexOf(current.home, lamp);
            if (lampIndex < 0)
                return false;

            var stored = current.home[lampIndex];
            var entry = catalog[stored.key];
            if (stored.IsScrapped || !stored.IsDiagnosed || stored.IsRepaired || entry.benchCheck != BenchCheck.LampHinge ||
                rail.key != entry.repairPart)
                return false;

            var railIndex = Array.IndexOf(current.home, rail);
            if (railIndex < 0 || railIndex == lampIndex)
                return false;

            return PublishBenchRepair(lampIndex, railIndex);
        }

        internal bool InstallRadioDial(HomeItem radio, HomeItem dial)
        {
            if (!AtHome || !LootCatalog.IsRadioDial(dial.key))
                return false;

            var radioIndex = Array.IndexOf(current.home, radio);
            var dialIndex = Array.IndexOf(current.home, dial);
            if (radioIndex < 0 || dialIndex < 0)
                return false;

            var stored = current.home[radioIndex];
            return catalog[stored.key].benchCheck == BenchCheck.RadioDial && !stored.IsRepaired && !stored.IsScrapped &&
                PublishBenchRepair(radioIndex, dialIndex);
        }

        internal bool CanExtractPart(HomeItem item) => AtHome && !Defeated && TryGetHomeItem(item, out var stored) &&
            !stored.IsScrapped && !string.IsNullOrEmpty(catalog[stored.key].salvagePart) && Story.Evidence(stored.key) == null &&
            (catalog[stored.key].benchCheck is not (BenchCheck.LampHinge or BenchCheck.RadioDial) || stored.IsRepaired);

        internal bool ExtractPart(HomeItem donor)
        {
            if (!CanExtractPart(donor)) return false;
            var index = Array.IndexOf(current.home, donor);
            var stored = current.home[index];
            var key = catalog[stored.key].salvagePart;
            var part = new HomeItem
            {
                expedition = stored.expedition, key = key, partSource = stored.key,
                brandId = catalog[key].DefaultBrandId
            };
            if (Array.IndexOf(current.home, part) >= 0 || Array.IndexOf(current.washerLoad, part) >= 0) return false;
            stored.work = HomeWork.Scrapped;
            stored.dirt = DirtLevel.Clean;
            stored.teaBonus = false;
            stored.placed = stored.installed = false;
            stored.homePosition = default;
            stored.homeQuarterTurns = 0;
            stored.use = ApplianceUse.Idle;
            var next = current.Copy();
            next.SetHomeItem(index, stored);
            Array.Resize(ref next.home, next.home.Length + 1);
            next.home[^1] = part;
            return Publish(next);
        }

        private bool PublishBenchRepair(int itemIndex, int partIndex)
        {
            var stored = current.home[itemIndex];
            stored.work |= HomeWork.Diagnosed | HomeWork.Repaired;
            var next = current.Copy();
            next.SetHomeItem(itemIndex, stored);
            next.RemoveHomeItem(partIndex);
            return Publish(next);
        }

        internal bool UnlockAppraiser()
        {
            if (Location != RunLocation.Pawnshop || !HasPawnshopReferral || HasAppraiserAccess ||
                !Array.Exists(current.home, item => Trade.Quote(item, Location, out var block).Price > 0 && block == null))
                return false;
            var next = current.Copy();
            next.appraiserUnlocked = true;
            return Publish(next);
        }

        internal bool CheckSeries(HomeItem item)
        {
            var price = Trade.SeriesFee(item);
            if (price <= 0 || Balance < price) return false;
            var index = Array.IndexOf(current.home, item);
            var stored = current.home[index];
            stored.seriesChecked = true;
            var next = current.Copy();
            next.SetHomeItem(index, stored);
            next.cash -= price;
            return Publish(next);
        }

        internal bool CompleteRepair(HomeItem item, int price)
        {
            if (price <= 0 || Balance < price || price != Trade.RepairPrice(item))
                return false;

            var index = Array.IndexOf(current.home, item);
            if (index < 0)
                return false;

            var repaired = current.home[index];
            repaired.work |= HomeWork.Diagnosed | HomeWork.Repaired;
            var next = current.Copy();
            next.SetHomeItem(index, repaired);
            next.cash -= price;
            if (Location == RunLocation.Trader)
                next.repairShopUnlocked = true;
            return Publish(next);
        }

        internal bool CompleteBackpackPurchase(int price)
        {
            if (Location != RunLocation.Trader || HasBackpack || Balance < price)
                return false;

            var next = current.Copy();
            next.cash -= price;
            next.hasBackpack = true;
            if (SelectedCarrier == Carrier.WaistBag)
                next.carrier = Carrier.Backpack;
            return Publish(next);
        }

        internal bool BuyCart()
        {
            if (Location != RunLocation.Trader || HasCart || Balance < TradeCounter.CartPrice)
                return false;

            var next = current.Copy();
            next.cash -= TradeCounter.CartPrice;
            next.hasCart = true;
            return Publish(next);
        }

        internal bool SelectCarrier(Carrier carrier)
        {
            if (HasSupplyOverflow) return false;
            if (!AtHome || carrier == Carrier.Legacy || !CarrierAvailable(current, carrier))
                return false;
            if (SelectedCarrier == carrier)
                return true;

            var next = current.Copy();
            next.carrier = carrier;
            return Publish(next);
        }

        private static bool CarrierAvailable(RunSnapshot data, Carrier carrier) => carrier switch
        {
            Carrier.Legacy or Carrier.WaistBag => true,
            Carrier.Backpack => data.hasBackpack,
            Carrier.Cart => data.hasCart,
            _ => false
        };

        private bool CanStore(string id) => id is CabinetId or "crate-a" or StoneIdol.Id or LotteryTicket.Id ||
            Survival.IsSupply(id) || catalog[id].Definition.Price > 0;

        internal bool BuyWorkbench(PlayerPose pose)
        {
            if (!AtHome || Defeated || HasWorkbench || Balance < WorkbenchPrice)
                return false;

            var next = current.Copy();
            next.cash -= WorkbenchPrice;
            next.hasWorkbench = true;
            next.player = pose;
            next.hasHomePlayerPose = true;
            return Publish(next);
        }

        internal bool CompleteAutoWasherPurchase(int price)
        {
            if (Location != RunLocation.Trader || HasAutoWasher || price <= 0 || Balance < price)
                return false;

            var next = current.Copy();
            next.cash -= price;
            next.hasAutoWasher = true;
            return Publish(next);
        }

        internal bool BuyResidentialAccess()
        {
            if (!AtHome || HasResidentialAccess || Balance < ResidentialAccessPrice)
                return false;

            var next = current.Copy();
            next.cash -= ResidentialAccessPrice;
            next.hasResidentialAccess = true;
            return Publish(next);
        }

        internal bool CanVisitYard(SearchYard yard) => yard switch
        {
            SearchYard.Service => !BeforeFirstDeparture,
            SearchYard.Workshop => CanVisitSecondYard,
            SearchYard.Residential => HasResidentialAccess,
            SearchYard.Starter => true,
            _ => false
        };

        internal bool TryAskEventLead()
        {
            if (Location != RunLocation.Trader) return false;
            if (current.eventLeadChecked || Expedition == int.MaxValue) return true;

            var next = current.Copy();
            next.eventLeadChecked = true;
            try
            {
                pileRules ??= PileRules.Load(Story, catalog);
                var expedition = Expedition + 1;
                var seed = SeedForExpedition(next.runId, expedition);
                var random = new System.Random(unchecked(seed ^ 0x375AE921));
                if (random.Next(100) < pileRules.leadChancePercent)
                {
                    var leads = new List<(SearchYard Yard, ExpeditionEvent Event)>();
                    foreach (SearchYard yard in Enum.GetValues(typeof(SearchYard)))
                    {
                        if (!CanVisitYard(yard)) continue;
                        var kind = pileRules.RollEvent(seed, expedition, yard);
                        if (kind != ExpeditionEvent.None) leads.Add((yard, kind));
                    }
                    if (leads.Count > 0)
                    {
                        var lead = leads[random.Next(leads.Count)];
                        next.eventLead = lead.Event;
                        next.eventLeadYard = lead.Yard;
                    }
                }
                return Publish(next);
            }
            catch (Exception exception) when (exception is InvalidDataException or ArgumentException or InvalidOperationException)
            {
                Error = exception.Message;
                return false;
            }
        }

        internal bool LoadWasher(HashSet<HomeItem> selection)
        {
            if (!AtHome || !HasAutoWasher || WasherLoad.Count > 0 || selection.Count == 0)
                return false;

            var load = new List<HomeItem>(selection.Count);
            var remaining = new List<HomeItem>(current.home.Length);
            foreach (var item in current.home)
            {
                if (item.IsDirty && !item.HasLiquid && !TapeLoaded(item) && selection.Contains(item))
                {
                    var stored = item;
                    stored.installed = false;
                    stored.tapeExpedition = stored.tapeFrame = 0;
                    stored.placed = false;
                    stored.homePosition = default;
                    stored.homeQuarterTurns = 0;
                    stored.use = ApplianceUse.Idle;
                    load.Add(stored);
                }
                else
                    remaining.Add(item);
            }
            if (load.Count != selection.Count)
                return false;

            var next = current.Copy();
            next.home = remaining.ToArray();
            next.washerLoad = load.ToArray();
            next.washerReadyUtcTicks = DateTime.UtcNow.AddSeconds(2).Ticks;
            return Publish(next);
        }

        internal bool UnloadWasher()
        {
            if (!AtHome || !WasherReady)
                return false;

            var next = current.Copy();
            next.home = new HomeItem[current.home.Length + WasherLoad.Count];
            current.home.CopyTo(next.home, 0);
            for (var i = 0; i < WasherLoad.Count; i++)
                next.home[current.home.Length + i] = WasherLoad[i].Washed();
            next.washerLoad = Array.Empty<HomeItem>();
            next.washerReadyUtcTicks = 0;
            return Publish(next);
        }

        internal bool CompleteSale(IReadOnlyList<SaleOffer> offers)
        {
            if (offers.Count == 0 || Location is not (RunLocation.Trader or RunLocation.Pawnshop) ||
                Location == RunLocation.Pawnshop && !HasPawnshopReferral)
                return false;

            var sold = new HashSet<HomeItem>();
            long total = 0;
            foreach (var offer in offers)
            {
                if (offer.Price <= 0 || SaleBlock(offer.Item) != null || !sold.Add(offer.Item))
                    return false;
                total += offer.Price;
            }

            return PublishSale(sold, total);
        }

        internal bool SubmitOrder(string id, HomeItem item, long expectedPrice)
        {
            var order = Quests.CounterOrder();
            if (order == null || order.id != id || !Quests.IsActive(id) ||
                !TryGetHomeItem(item, out var stored) || !Trade.MatchesOrder(order, stored) ||
                order.OrderPrice(stored.teaBonus) != expectedPrice)
                return false;

            return PublishSale(new HashSet<HomeItem> { stored }, expectedPrice, order);
        }

        private bool PublishSale(HashSet<HomeItem> sold, long total, QuestDefinition order = null)
        {
            if (Balance > long.MaxValue - total)
                return false;

            var remaining = Array.FindAll(current.home, item => !sold.Contains(item));
            if (current.home.Length - remaining.Length != sold.Count)
                return false;

            var next = current.Copy();
            next.home = remaining;
            next.cash += total;
            if (DebtAvailable && next.debtRemaining > 0)
                next.debtRevenue = total > long.MaxValue - next.debtRevenue ? long.MaxValue : next.debtRevenue + total;
            next.hasSold = true;
            if (Location == RunLocation.Pawnshop) next.appraiserUnlocked = true;
            if (order != null && !Quests.CompleteOrder(next, order, total))
                return false;
            foreach (var item in sold)
                if (!item.IsScrapped && !Quests.ApplyFact(next, QuestAction.Sell, item.key))
                    return false;
            return Publish(next);
        }

        internal string SaleBlock(HomeItem item)
        {
            if (item.key is StoneIdol.Id or LotteryTicket.Id)
                return "sale.table.unsellable";

            if (TapeLoaded(item)) return "appliance.tapeLoaded";
            return TryGetHomeItem(item, out var stored) && stored.HasLiquid
                ? "appliance.emptyBeforeSale" : Story.SaleBlock(current, item.key);
        }

        internal bool ReadHeldEvidence(bool reverse) => HasRun && Location == RunLocation.Search &&
            SaveStoryFact(Story.Evidence(HeldItemId)?.FactOn(reverse), HeldItemQuarterTurns);

        internal bool ReadStockEvidence(HomeItem item, bool reverse) => HasRun &&
            Location == RunLocation.Trader && TryGetHomeItem(item, out _) &&
            SaveStoryFact(Story.Evidence(item.key)?.FactOn(reverse), 0);

        internal StoryFact AvailableStockRecording(HomeItem item) =>
            Location == RunLocation.Trader && TryGetHomeItem(item, out var stored) && stored.IsRepaired &&
            Story.Evidence(stored.key) is { } evidence && Knows(evidence.Front) ? evidence.Recording : null;

        internal bool TryStudyStockRecording(HomeItem item, out StoryFact recording)
        {
            recording = AvailableStockRecording(item);
            return SaveStoryFact(recording, 0);
        }

        internal bool RecordDialogueFact(DialogueTopic topic) =>
            Location == RunLocation.Trader && topic.IsAvailable(this) &&
            SaveStoryFact(topic.GrantedFact, 0);

        internal bool HasReadTraderLesson(TraderLesson lesson) => (current.readTraderLessons & lesson) != 0;

        internal bool TryReadTraderLesson(TraderLesson lesson)
        {
            if (Location != RunLocation.Trader || HasReadTraderLesson(lesson))
                return false;

            var next = current.Copy();
            next.readTraderLessons |= lesson;
            return Publish(next);
        }

        internal bool HasStockLamp => HasRun && Array.Exists(current.home,
            item => !item.IsScrapped && catalog[item.key].modelId == "sv04");

        internal bool CanLearnSkill(SkillDefinition skill) =>
            Location == skill.TeacherLocation && !HasLearnedSkill(skill.Id) && skill.Requirement(this);

        internal bool TryLearnSkill(SkillDefinition skill)
        {
            if (!CanLearnSkill(skill))
                return false;

            var next = current.Copy();
            Array.Resize(ref next.learnedSkills, next.learnedSkills.Length + 1);
            next.learnedSkills[^1] = skill.Id;
            return Publish(next);
        }

        private bool SaveStoryFact(StoryFact fact, int heldQuarterTurns)
        {
            if (fact == null)
                return false;
            if (Knows(fact))
                return true;

            var next = current.Copy();
            next.story |= fact.saveBit;
            next.heldQuarterTurns = heldQuarterTurns;
            return Publish(next);
        }

        internal RunSnapshot PrepareDeparture(int previousExpedition, SearchPile pile, PlayerPose spawn, SearchYard yard)
        {
            if (!CanDepart(yard) || Expedition != previousExpedition)
                return null;

            var next = current.Copy();
            next.expedition++;
            Debt.Depart(next);
            if (next.debtDefeated) return null;
            next.location = RunLocation.Search;
            next.secondYard = yard == SearchYard.Workshop;
            next.residentialYard = yard == SearchYard.Residential;
            next.starterYard = yard == SearchYard.Starter;
            next.starterMealTaken = false;
            next.recoverySupplies = Expedition > 0 && Food == 0 && Water == 0 && Balance == 0 &&
                Supplies.Count == 0 && SupplyCount == 0;
            Survival.Depart(next, NextDepartureExhausted);
            if (!TryGeneratePile(next, pile))
                return null;
            next.player = spawn;
            next.hasHomePlayerPose = false;
            next.cart = ResolveCarrier(next) == Carrier.Cart ? new CartPose
            {
                position = spawn.position + Quaternion.Euler(0, spawn.yaw, 0) * Vector3.forward * 1.8f,
                yaw = spawn.yaw
            } : default;
            return next;
        }

        internal void RecordPaint(PaintMark mark) => pendingPaint.Add(mark);

        internal bool ToggleHomeFixture(HomeRoomState flag)
        {
            if (!AtHome || Defeated || flag == HomeRoomState.None)
                return false;
            var next = current.Copy();
            next.homeRoom ^= flag;
            return Publish(next);
        }

        internal bool UseHomeTap()
        {
            if (!AtHome || Defeated)
                return false;
            var next = current.Copy();
            next.homeWater = current.homeWater == HomeWaterState.Closed ? HomeWaterState.Open : HomeWaterState.Closed;
            return Publish(next);
        }

        internal bool HasUnsavedPaint => pendingPaint.Count > 0;

        internal bool ObserveStoneIdol()
        {
            var next = current.Copy();
            next.stoneIdolSeen = true;
            next.heldQuarterTurns = HeldItemQuarterTurns;
            return Publish(next);
        }

        internal bool Save()
        {
            var next = current.Copy();
            next.heldQuarterTurns = HeldItemQuarterTurns;
            return Publish(next);
        }

        public void Dispose()
        {
            slot?.Dispose();
            slot = null;
        }

        internal bool Publish(RunSnapshot next)
        {
            if (HasUnsavedPaint)
            {
                var previous = current.homePaint;
                next.homePaint = new PaintMark[previous.Length + pendingPaint.Count];
                previous.CopyTo(next.homePaint, 0);
                pendingPaint.CopyTo(next.homePaint, previous.Length);
            }

            next.revision = (current?.revision ?? 0) + 1;
            next.utcTicks = DateTime.UtcNow.Ticks;
#if UNITY_EDITOR
            if (!IsItemTest)
#endif
            {
                var writeStart = Time.realtimeSinceStartupAsDouble;
                var saved = slot.TryWrite(next, out var error);
                LastWriteMs = (Time.realtimeSinceStartupAsDouble - writeStart) * 1000;
                Error = error;
                if (!saved)
                    return false;
            }

            current = next;
            pendingPaint.Clear();
            RestoreBag();
            return true;
        }

        private void RestoreBag()
        {
            bag = new BagInventory(SelectedCarrier);
            foreach (var item in current.world)
            {
                if (item.packed)
                    bag.TryPack(item.key, catalog[item.key].Definition.Placement(item));
            }
            HeldItemQuarterTurns = current.heldQuarterTurns;
        }

        private int FindWorldItem(string id) => Array.FindIndex(current.world, item => item.key == id);

        internal bool Validate(RunSnapshot data)
        {
            if (data.format != RunSnapshot.CurrentFormat || !Guid.TryParseExact(data.runId, "N", out _) ||
                data.revision <= 0 || data.utcTicks <= 0 || data.utcTicks > DateTime.MaxValue.Ticks ||
                data.location is not (RunLocation.Search or RunLocation.Home or RunLocation.Trader or RunLocation.Pawnshop or RunLocation.RepairShop or RunLocation.Appraiser) ||
                data.appraiserTripPaid && !data.appraiserUnlocked ||
                data.location == RunLocation.Appraiser && !data.appraiserTripPaid ||
                data.location == RunLocation.RepairShop && (!data.repairShopUnlocked || !data.repairShopTripPaid) ||
                data.heldQuarterTurns is < 0 or > 3 || data.expedition < 0 || data.cash < 0 || data.home == null || data.world == null ||
                data.needsSleep && (data.expedition == 0 || data.location == RunLocation.Search) ||
                data.stoneIdolSeen && (!data.hasSold || data.expedition < StoneIdol.FirstDay) ||
                data.windowShadowPending && (!data.stoneIdolSeen || !data.needsSleep || data.location != RunLocation.Home) ||
                data.recoverySupplies && (data.expedition <= 1 || data.location != RunLocation.Search ||
                    data.pileGeneratorVersion < SearchPile.SurvivalVersion) ||
                !CarrierAvailable(data, data.carrier) || !Finite(data.cart.position) || !float.IsFinite(data.cart.yaw) ||
                (data.location != RunLocation.Search || ResolveCarrier(data) != Carrier.Cart) &&
                    (data.cart.position != Vector3.zero || data.cart.yaw != 0f || data.cart.placed) ||
                data.pileGeneratorVersion is < 0 or > SearchPile.GeneratorVersion ||
                data.pileGeneratorVersion >= SearchPile.SurvivalVersion && !data.survivalInitialized ||
                data.residentialYard && (data.secondYard || !data.hasResidentialAccess ||
                    data.location != RunLocation.Search || data.pileGeneratorVersion < SearchPile.ProfileVersion) ||
                data.starterYard && (data.secondYard || data.residentialYard || data.location != RunLocation.Search ||
                    data.pileGeneratorVersion < SearchPile.ProfileVersion) ||
                data.starterMealTaken && (!data.starterYard || !data.hasBag) ||
                (data.introFoodFound || data.introRadioInspected) && !data.hasIntroduction ||
                !Finite(data.player.position) || !float.IsFinite(data.player.yaw) ||
                !float.IsFinite(data.player.pitch) || Mathf.Abs(data.player.pitch) > 82f ||
                data.hasHomePlayerPose && (data.location != RunLocation.Home || data.player.inside) ||
                data.learnedSkills == null || data.homePaint == null ||
                (data.homeRoom & ~(HomeRoomState.LightOff | HomeRoomState.PowerOff | HomeRoomState.DoorOpen | HomeRoomState.DrawerOpen)) != HomeRoomState.None ||
                data.homeWater is < HomeWaterState.Broken or > HomeWaterState.Open ||
                Array.Exists(data.homePaint, mark => !mark.IsValid) ||
                (data.readTraderLessons & ~(TraderLesson.Selling | TraderLesson.Carrying)) != TraderLesson.None ||
                !Quests.Validate(data) || !Story.ValidateSnapshot(data) || !ValidEvent(data) || !Survival.Validate(data, catalog) || !Debt.Validate(data))
                return false;

            var skills = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in data.learnedSkills)
            {
                if (!skills.Add(id)) return false;
                if (id == SkillDefinition.ItemAppraisal.Id) continue;
                if (id != SkillDefinition.LampDiagnosis.Id || !data.repairShopUnlocked) return false;
            }

            if (data.washerLoad == null || (data.washerLoad.Length == 0
                    ? data.washerReadyUtcTicks != 0
                    : !data.hasAutoWasher || data.washerReadyUtcTicks <= 0 ||
                        data.washerReadyUtcTicks > DateTime.MaxValue.Ticks))
                return false;

            var stored = new HashSet<HomeItem>();
            data.homeCacheFinds ??= Array.Empty<HomeItem>();
            if (data.homeExpansion is < 0 or > 2) return false;
            if (!ValidTapes(data.home)) return false;
            var installed = new HashSet<string>();
            foreach (var item in data.home)
                if (!ValidStoredItem(item) || item.installed && !item.placed && !installed.Add(item.key))
                    return false;
            foreach (var item in data.washerLoad)
                if (!item.IsDirty || item.installed || item.placed || item.tapeExpedition != 0 || item.tapeFrame != 0 ||
                    item.use != ApplianceUse.Idle || !ValidStoredItem(item))
                    return false;
            foreach (var item in data.homeCacheFinds)
                if (!item.placed || !item.installed || item.cache.closed || item.tapeExpedition != 0 || item.tapeFrame != 0 ||
                    !ItemCache.IsFind(item.key) && !ValidCacheContents(FridgeDoors.ItemId, item.key) ||
                    !ValidStoredItem(item, cacheDrop: true))
                    return false;
            foreach (var item in stored)
                if (!string.IsNullOrEmpty(item.partSource) &&
                    stored.TryGetValue(new HomeItem { expedition = item.expedition, key = item.partSource }, out var donor) && !donor.IsScrapped)
                    return false;

            bool ValidStoredItem(HomeItem item, bool cacheDrop = false) =>
                !string.IsNullOrEmpty(item.key) && catalog.TryGetDefinition(item.key, out var definition) &&
                (CanStore(item.key) || cacheDrop && item.key == ItemCache.Cash) &&
                !Survival.IsSupply(item.key) && item.expedition > 0 && item.expedition <= data.expedition &&
                (data.location != RunLocation.Search || item.expedition != data.expedition) && stored.Add(item) &&
                (!item.teaBonus || !item.IsScrapped && string.IsNullOrEmpty(item.partSource)) &&
                (!(item.rareSeries || item.seriesChecked) || catalog[item.key].modelId == "sv17") &&
                (!item.seriesChecked || data.appraiserUnlocked) &&
                ValidRecording(item.key, item.recording) &&
                MechanicalFind.ValidTally(item.key, item.tally) &&
                item.ticket.ValidFor(item.key) && (item.key != LotteryTicket.Id || item.expedition >= LotteryTicket.FirstExpedition) &&
                ValidCache(item.key, item.cache) && catalog[item.key].AcceptsBrand(item.brandId) && ValidPartSource(item) && ValidHomeWork(item, catalog[item.key]) && HomeAppliance.Valid(item) && ValidHomePlacement(item, data.homeExpansion);

            var hasHand = !string.IsNullOrEmpty(data.held);
            if (data.expedition == 0)
                return data.hasIntroduction && data.location == RunLocation.Home && !data.hasBag && !data.hasBackpack && !data.hasCart &&
                    !data.hasSold && data.cash == 0 && data.homeExpansion == 0 && data.home.Length == 0 && data.world.Length == 0 &&
                    !data.introFoodFound && !data.introRadioInspected && !data.hasResidentialAccess && !data.hasAutoWasher &&
                    !data.hasWorkbench &&
                    data.story == 0 && data.quests.Length == 0 && data.learnedSkills.Length == 0 && !data.eventLeadChecked &&
                    !hasHand && data.heldQuarterTurns == 0 && !data.heldInWorld && data.pileGeneratorVersion == 0;
            if (data.location != RunLocation.Search)
                return data.hasBag && data.world.Length == 0 && !hasHand && data.heldQuarterTurns == 0 && !data.heldInWorld;
            if ((!data.hasBag && (hasHand || data.player.inside || data.hasBackpack || data.hasCart)) ||
                (!hasHand && (data.heldQuarterTurns != 0 || data.heldInWorld)))
                return false;

            var hasPackages = data.pileGeneratorVersion >= 2;
            var keys = new HashSet<string>();
            var opened = new HashSet<string>();
            var extracted = new HashSet<string>();
            var packed = new BagInventory(ResolveCarrier(data));
            var cacheFinds = new HashSet<string>();
            var cacheSources = new HashSet<string>();
            foreach (var item in data.world)
            {
                var r = item.rotation;
                if (string.IsNullOrEmpty(item.key) || !catalog.TryGetDefinition(item.key, out var definition) ||
                    item.quarterTurns is < 0 or > 3 || (!item.packed && item.quarterTurns != 0) ||
                    !keys.Add(item.key) || !Finite(item.position) || !float.IsFinite(Quaternion.Dot(r, r)) ||
                    Mathf.Abs(Quaternion.Dot(r, r) - 1f) > 0.02f || !catalog[item.key].AcceptsBrand(item.brandId) ||
                    !ValidDirt(item.dirt, catalog[item.key]) || !ValidCache(item.key, item.cache) || !item.ticket.ValidFor(item.key) ||
                    item.rareSeries && catalog[item.key].modelId != "sv17" ||
                    !ValidRecording(item.key, item.recording) ||
                    !MechanicalFind.ValidTally(item.key, item.tally))
                    return false;
                var isPackage = catalog.PackageKeys.Contains(item.key);
                var nested = !string.IsNullOrEmpty(item.package);
                if (item.key == LotteryTicket.Id &&
                    (data.expedition < LotteryTicket.FirstExpedition || data.pileGeneratorVersion < SearchPile.TicketVersion ||
                        data.starterYard || data.pileEvent != ExpeditionEvent.None || nested || item.ticket.paid ||
                        !string.IsNullOrEmpty(item.originalPackage) || !string.IsNullOrEmpty(item.cacheSource)))
                    return false;
                if (!string.IsNullOrEmpty(item.cacheSource))
                {
                    if (nested || !string.IsNullOrEmpty(item.originalPackage) || !ValidCacheContents(item.cacheSource, item.key) ||
                        !cacheSources.Add(item.cacheSource) || !Array.Exists(data.world,
                            host => host.key == item.cacheSource && !host.cache.closed &&
                                (!ItemCache.IsFind(item.key) || host.cache.opened)))
                        return false;
                    cacheFinds.Add(item.key);
                }
                else if (ItemCache.IsFind(item.key))
                    return false;
                var heldPackage = isPackage && item.key == data.held;
                if (item.key == ItemCache.Cash && item.key == data.held ||
                    item.consumed && (!Survival.IsSupply(item.key) || item.packed || nested || item.key == data.held || !data.hasBag) ||
                    !Survival.ValidFood(item.key, item.foodRisk, item.foodEffect) ||
                    data.expedition == 1 && item.foodRisk != FoodRisk.Safe ||
                    data.pileGeneratorVersion < SearchPile.FoodRiskVersion && (item.foodRisk != FoodRisk.Safe || item.foodEffect != FoodEffect.None) ||
                    Survival.IsSupply(item.key) && (data.pileGeneratorVersion < SearchPile.SurvivalVersion ||
                        nested || !string.IsNullOrEmpty(item.originalPackage)) ||
                    isPackage && (item.packed || nested) ||
                    heldPackage && (!item.opened || !data.heldInWorld || data.heldQuarterTurns != 0 ||
                                    HasPackageContents(data.world, item.key)) ||
                    item.lampOn && (item.key != DeskLamp.Id || item.packed || nested || !data.hasBag) ||
                    item.antennaFolded && (item.key != RetroMobileAntenna.ItemId || nested || !data.hasBag) ||
                    item.crushed && (item.key != "parcel-a" || !item.opened || HasPackageContents(data.world, item.key)) ||
                    item.opened && (!isPackage || !data.hasBag))
                    return false;
                if (item.opened)
                    opened.Add(item.key);
                if (data.pileGeneratorVersion >= SearchPile.ProfileVersion)
                {
                    if (nested && (item.packed || item.key == data.held || item.package != item.originalPackage))
                        return false;
                }
                else if (nested && (!hasPackages || item.packed || item.key == data.held ||
                    !catalog.InitialPackages.TryGetValue(item.key, out var owner) || item.package != owner))
                    return false;
                if (hasPackages && data.pileGeneratorVersion < SearchPile.ProfileVersion &&
                    !nested && catalog.InitialPackages.TryGetValue(item.key, out var originalPackage))
                    extracted.Add(originalPackage);
                if (item.packed && (!data.hasBag || item.key == data.held || !CanStore(item.key) ||
                    !packed.TryPack(item.key, definition.Placement(item))))
                    return false;
            }
            foreach (var item in data.world)
                if (item.cache.closed && !string.IsNullOrEmpty(item.cache.contents) && keys.Contains(item.cache.contents))
                    return false;
            keys.ExceptWith(cacheFinds);
            if (hasHand && !keys.Contains(data.held) && !cacheFinds.Contains(data.held))
                return false;
            if (data.pileGeneratorVersion >= SearchPile.SurvivalVersion)
            {
                var foodCount = keys.Count(id => id is Survival.Crackers or Survival.CannedFood);
                if (foodCount != 1 || (data.recoverySupplies || data.expedition == 1 && data.starterYard) &&
                    !keys.Contains(Survival.Water) || data.recoverySupplies && data.world.Any(item =>
                        Survival.IsSupply(item.key) && (item.foodRisk != FoodRisk.Safe || item.foodEffect != FoodEffect.None)))
                    return false;
                keys.RemoveWhere(Survival.IsSupply);
            }
            if (data.starterYard)
                return data.pileStage == "starter" && data.pileClass == 0 && !data.hasParcel &&
                    data.goodsCount is >= 1 and <= 16 && keys.Count == data.goodsCount &&
                    keys.All(id => catalog.LayoutKeys.Contains(id) && catalog[id].Definition.Price > 0) &&
                    (data.hasSold || keys.Contains("radio-b")) &&
                    data.world.All(item => string.IsNullOrEmpty(item.package) && string.IsNullOrEmpty(item.originalPackage));
            if (data.pileGeneratorVersion >= SearchPile.ProfileVersion)
                return ValidProfile(data, keys, opened);
            if (hasPackages)
            {
                if (!extracted.IsSubsetOf(opened) || !catalog.PackageKeys.IsSubsetOf(keys))
                    return false;
                keys.ExceptWith(catalog.PackageKeys);
                if (data.pileGeneratorVersion >= 3)
                    keys.ExceptWith(catalog.OptionalLayoutKeys);
                IEnumerable<string> expectedKeys;
                if (data.secondYard)
                {
                    var storyKeys = new HashSet<string>(StringComparer.Ordinal);
                    foreach (var id in catalog.SecondYardKeys)
                        if (catalog[id].introducedInStoryPile <= data.pileGeneratorVersion)
                            storyKeys.Add(id);
                    expectedKeys = storyKeys;
                }
                else
                    expectedKeys = catalog.FirstYardKeys(data.pileGeneratorVersion);
                return keys.SetEquals(expectedKeys);
            }

            // I-040 expeditions predate the cabinet. Preserve their exact set of finds.
            var layoutKeys = new HashSet<string>(catalog.FirstYardKeys(data.pileGeneratorVersion), StringComparer.Ordinal);
            var beforeCabinet = keys.Count + 1 == layoutKeys.Count && layoutKeys.Contains(CabinetId) &&
                !keys.Contains(CabinetId) && keys.IsSubsetOf(layoutKeys);
            return keys.SetEquals(layoutKeys) || keys.SetEquals(LegacyLayout) || beforeCabinet;
        }

        private bool ValidProfile(RunSnapshot data, HashSet<string> keys, HashSet<string> opened)
        {
            // The saved manifest is authoritative, even if a stage was renamed or rebalanced.
            if (string.IsNullOrWhiteSpace(data.pileStage) || data.pileClass is < 0 or > 2 ||
                data.goodsCount < (data.hasParcel ? 5 : 4) || data.goodsCount > 16 ||
                !keys.Contains(CabinetId) || !keys.Contains("crate-a") || !keys.Contains("sack-a") ||
                keys.Contains(StoneIdol.Id) && (data.pileGeneratorVersion < SearchPile.StoneIdolVersion ||
                    data.Yard != SearchYard.Service || !data.hasSold || data.expedition < StoneIdol.FirstDay) ||
                keys.Contains("parcel-a") != data.hasParcel || data.Yard != SearchYard.Service && keys.Contains("turntable-rp07"))
                return false;
            int goods = 0, sack = 0, parcel = 0;
            foreach (var item in data.world)
            {
                if (!string.IsNullOrEmpty(item.cacheSource)) continue;
                var cargo = catalog.LayoutKeys.Contains(item.key) && item.key is not ("crate-a" or CabinetId);
                if (cargo) goods++;
                else if (!catalog.OptionalLayoutKeys.Contains(item.key) &&
                    item.key is not ("crate-a" or CabinetId or "sack-a" or "parcel-a")) return false;
                if (string.IsNullOrEmpty(item.originalPackage)) continue;
                var size = catalog[item.key].size;
                if (!cargo || size.x * size.y > 2 ||
                    opened.Contains(item.originalPackage) != string.IsNullOrEmpty(item.package)) return false;
                if (item.originalPackage == "sack-a") sack++;
                else if (item.originalPackage == "parcel-a") parcel++;
                else return false;
            }
            return goods == data.goodsCount && sack == 2 && parcel == (data.hasParcel ? 1 : 0);
        }

        private bool ValidEvent(RunSnapshot data)
        {
            if (!Enum.IsDefined(typeof(ExpeditionEvent), data.pileEvent) ||
                !Enum.IsDefined(typeof(ExpeditionEvent), data.eventLead)) return false;
            if (data.pileEvent != ExpeditionEvent.None && (data.location != RunLocation.Search ||
                data.expedition == 1 || data.starterYard || data.pileGeneratorVersion < 43)) return false;
            if (data.eventLeadChecked && data.location == RunLocation.Search) return false;
            if (data.eventLead == ExpeditionEvent.None) return data.eventLeadYard == SearchYard.Service;
            return data.eventLeadChecked && data.expedition < int.MaxValue && (data.eventLeadYard switch
            {
                SearchYard.Service => true,
                SearchYard.Workshop => Story.CanVisitSecondYard(data),
                SearchYard.Residential => data.hasResidentialAccess,
                _ => false
            });
        }

        private static bool Finite(Vector3 value) =>
            float.IsFinite(value.x) && float.IsFinite(value.y) && float.IsFinite(value.z);

        private static bool ValidDirt(DirtLevel dirt, LootCatalog.Entry entry) =>
            dirt == DirtLevel.Clean || entry.DirtDiscount(dirt) > 0;

        private bool ValidPartSource(HomeItem item) => string.IsNullOrEmpty(item.partSource) ||
            catalog.TryGetDefinition(item.partSource, out _) && catalog[item.partSource].salvagePart == item.key;

        private static bool ValidHomeWork(HomeItem item, LootCatalog.Entry entry)
        {
            if (item.IsScrapped)
                return entry.scrapValue > 0 && item.work == HomeWork.Scrapped && !item.IsDirty && !item.installed && !item.placed && item.use == ApplianceUse.Idle;
            return (item.work & ~(HomeWork.Dirty | HomeWork.Diagnosed | HomeWork.Repaired)) == 0 &&
                ValidDirt(item.Dirt, entry) &&
                (!item.IsDiagnosed || entry.benchCheck is BenchCheck.Working or BenchCheck.LampHinge or BenchCheck.LampPower ||
                    item.IsRepaired && (entry.benchCheck == BenchCheck.RadioDial || entry.specialistFee > 0)) &&
                (!item.IsRepaired || item.IsDiagnosed &&
                    (entry.benchCheck is BenchCheck.LampHinge or BenchCheck.RadioDial || entry.specialistFee > 0));
        }

        private bool TryGeneratePile(RunSnapshot snapshot, SearchPile pile)
        {
            // A failed write and retry for the same expedition must produce the same pile.
            snapshot.pileSeed = SeedForExpedition(snapshot.runId, snapshot.expedition);
            var questFind = snapshot.Yard == SearchYard.Service ? Quests.ExpeditionFind(snapshot) : null;
            var evidence = Story.ExpeditionEvidence(snapshot);
            snapshot.pileGeneratorVersion = SearchPile.GeneratorVersion;
            try
            {
                pileRules ??= PileRules.Load(Story, catalog);
                snapshot.pileEvent = PileRules.AllowsEvent(snapshot.expedition, snapshot.Yard) &&
                    snapshot.eventLead != ExpeditionEvent.None && snapshot.eventLeadYard == snapshot.Yard
                    ? snapshot.eventLead : pileRules.RollEvent(snapshot.pileSeed, snapshot.expedition, snapshot.Yard);
                snapshot.eventLead = ExpeditionEvent.None;
                snapshot.eventLeadYard = SearchYard.Service;
                snapshot.eventLeadChecked = false;
                snapshot.world = pile.Generate(snapshot, pileRules, questFind, evidence);
                Error = null;
                return true;
            }
            catch (Exception exception) when (exception is InvalidDataException or ArgumentException or InvalidOperationException)
            {
                Error = exception.Message;
                return false;
            }
        }

        private static int SeedForExpedition(string runId, int expedition)
        {
            var runSeed = BitConverter.ToInt32(Guid.ParseExact(runId, "N").ToByteArray(), 0);
            return unchecked(runSeed + expedition * 1009);
        }

        internal static int LayoutIndex(int expedition) => (expedition - 1) % 3;

        internal static string ResolveSlotFolder()
        {
            var explicitFolder = ResolveExplicitSlotFolder();
            if (explicitFolder != null)
                return explicitFolder;

#if UNITY_EDITOR
            var selected = UnityEditor.SessionState.GetString(EditorSaveProfileKey, string.Empty);
            return string.IsNullOrEmpty(selected) ? DefaultEditorSlotFolder : selected;
#else
            return Path.Combine(Application.persistentDataPath, "prototype");
#endif
        }

#if UNITY_EDITOR
        internal const string EditorSaveProfileKey = "TrashHunter.SaveEditor.ActiveProfile";
        internal static string DefaultEditorSlotFolder => Path.Combine(Application.persistentDataPath, "prototype-editor");
#endif

        internal static string ResolveExplicitSlotFolder()
        {
            var args = Environment.GetCommandLineArgs();
            var index = Array.IndexOf(args, "-trash-hunter-save-dir");
            if (index >= 0 && index + 1 < args.Length && Path.IsPathRooted(args[index + 1]))
                return args[index + 1];

#if UNITY_EDITOR
            var editorSlot = Environment.GetEnvironmentVariable("TRASH_HUNTER_EDITOR_SAVE_DIR");
            if (!string.IsNullOrEmpty(editorSlot) && Path.IsPathRooted(editorSlot))
                return editorSlot;
#endif
            return null;
        }
    }
}
