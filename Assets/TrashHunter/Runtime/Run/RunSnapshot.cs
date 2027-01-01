using System;
using UnityEngine;

namespace TrashHunter
{
    [Serializable]
    internal sealed class RunSnapshot
    {
        public const int CurrentFormat = 13;

        public int format;
        public string runId;
        public long revision;
        public long utcTicks;
        public int expedition;
        public bool needsSleep;
        // Armed at brewing, consumed on return from the next expedition.
        public bool teaBonusPending;
        public bool nextTapeBirthday;
        public bool traderTripPaid;
        public bool pawnshopTripPaid;
        public bool repairShopTripPaid;
        public bool repairShopUnlocked;
        public bool appraiserUnlocked;
        public bool appraiserTripPaid;
        public int pileSeed;
        public int pileGeneratorVersion;
        public string pileStage;
        public int pileClass;
        public int goodsCount;
        public bool hasParcel;
        public ExpeditionEvent pileEvent;
        public bool eventLeadChecked;
        public ExpeditionEvent eventLead;
        public SearchYard eventLeadYard;
        public RunLocation location;
        public bool hasBag;
        public bool hasBackpack;
        public bool hasCart;
        public Carrier carrier;
        public CartPose cart;
        public bool hasAutoWasher;
        public bool hasWorkbench;
        public WorldItem[] world;
        public string held;
        public int heldQuarterTurns;
        public bool heldInWorld;
        public PlayerPose player;
        public bool hasHomePlayerPose;
        public HomeItem[] home;
        public HomeItem[] homeCacheFinds = Array.Empty<HomeItem>();
        public PaintMark[] homePaint = Array.Empty<PaintMark>();
        public HomeRoomState homeRoom;
        public HomeWaterState homeWater;
        public int homeExpansion;
        public HomeItem[] washerLoad = Array.Empty<HomeItem>();
        public long washerReadyUtcTicks;
        public long cash;
        public DebtNotice debtNotice;
        public long debtRemaining = Debt.Principal;
        public long debtRate = Debt.InitialInstallment;
        public long debtPayment = Debt.InitialInstallment;
        public long debtNextDue = Debt.FirstDue;
        public long debtRevenue;
        public DebtInstallment[] debtArrears = Array.Empty<DebtInstallment>();
        public bool debtCollectors;
        public float debtCallSeconds;
        public DebtCall debtCall;
        public int debtStrikes;
        public bool debtBeaten;
        public bool debtEncounterPending;
        public bool debtDefeated;
        public bool hasSold;
        public bool stoneIdolSeen;
        public bool windowShadowPending;
        public bool secondYard;
        public bool residentialYard;
        public bool starterYard;
        public bool hasIntroduction;
        public bool introFoodFound;
        public bool introRadioInspected;
        public bool starterMealTaken;
        public bool survivalInitialized;
        public bool recoverySupplies;
        public int food;
        public int water;
        public bool exhaustedStart;
        public int exhaustedReturns;
        public int medicalAidExpedition;
        public long medicalAidPaid;
        public float poisonSeconds;
        public float vomitSeconds;
        public float hallucinationSeconds;
        public float boostSeconds;
        public SupplyPortion[] supplies = Array.Empty<SupplyPortion>();
        public bool hasResidentialAccess;
        public int story;
        public QuestProgress[] quests = Array.Empty<QuestProgress>();
        public string[] contacts = Array.Empty<string>();
        public string[] learnedSkills = Array.Empty<string>();
        public TraderLesson readTraderLessons;

        internal SearchYard Yard => starterYard ? SearchYard.Starter : residentialYard ? SearchYard.Residential :
            secondYard ? SearchYard.Workshop : SearchYard.Service;

        public RunSnapshot Copy()
        {
            var copy = (RunSnapshot)MemberwiseClone();
            copy.world = (WorldItem[])world.Clone();
            copy.quests = (QuestProgress[])quests.Clone();
            copy.supplies = (SupplyPortion[])supplies.Clone();
            copy.debtArrears = (DebtInstallment[])debtArrears.Clone();
            return copy;
        }

        public void SetHomeItem(int index, HomeItem item)
        {
            home = (HomeItem[])home.Clone();
            home[index] = item;
        }

        public void RemoveHomeItem(int index)
        {
            var remaining = new HomeItem[home.Length - 1];
            Array.Copy(home, 0, remaining, 0, index);
            Array.Copy(home, index + 1, remaining, index, home.Length - index - 1);
            home = remaining;
        }
    }

    internal enum ExpeditionEvent { None, Move, WorkshopClosed, PickedOver }
    internal enum Carrier { Legacy, WaistBag, Backpack, Cart }

    [Serializable]
    internal struct CartPose
    {
        public Vector3 position;
        public float yaw;
        public bool placed;
    }

    // Missing in older slots, including trips that were already in progress.
    internal enum TapeRecording { Legacy, RainYard, Birthday }

    [Serializable]
    internal struct WorldItem
    {
        public string key;
        public string brandId;
        public TapeRecording recording;
        public bool rareSeries;
        public DirtLevel dirt;
        public Vector3 position;
        public Quaternion rotation;
        public string package;
        public string originalPackage;
        public ItemCache cache;
        public LotteryTicket ticket;
        public int tally;
        public string cacheSource;
        public bool opened;
        public bool crushed;
        public bool lampOn;
        public bool antennaFolded;
        public bool consumed;
        public FoodRisk foodRisk;
        public FoodEffect foodEffect;
        public bool packed;
        public int column;
        public int row;
        public int quarterTurns;
    }

    [Serializable]
    internal struct PlayerPose
    {
        public Vector3 position;
        public float yaw;
        public float pitch;
        public bool inside;
    }

    [Flags]
    internal enum TraderLesson { None = 0, Selling = 1, Carrying = 2 }

    [Flags]
    internal enum HomeWork { None = 0, Dirty = 1, Diagnosed = 2, Repaired = 4, Scrapped = 8 }

    [Serializable]
    public struct HomeItem : IEquatable<HomeItem>
    {
        public int expedition;
        public string key;
        [SerializeField] internal string partSource;
        [SerializeField] internal ItemCache cache;
        [SerializeField] internal LotteryTicket ticket;
        [SerializeField] internal int tally;
        [SerializeField] internal string brandId;
        [SerializeField] internal bool rareSeries;
        [SerializeField] internal bool seriesChecked;

        internal bool ConfirmedRare => seriesChecked && rareSeries && !IsScrapped;
        [SerializeField] internal HomeWork work;
        [SerializeField] internal DirtLevel dirt;
        [SerializeField] internal bool teaBonus;
        [SerializeField] internal bool installed;
        [SerializeField] internal bool placed;
        [SerializeField] internal Vector3 homePosition;
        [SerializeField] internal int homeQuarterTurns;
        [SerializeField] internal ApplianceUse use;
        [SerializeField] internal TapeRecording recording;
        // A recorder references the original stock item. Zero is an empty deck.
        [SerializeField] internal int tapeExpedition;
        [SerializeField] internal int tapeFrame;

        internal bool HasLiquid => use is ApplianceUse.Water or ApplianceUse.Tea;

        // Older stock used a single dirty flag and the heavy tint.
        internal DirtLevel Dirt => dirt == DirtLevel.Clean && (work & HomeWork.Dirty) != 0 ? DirtLevel.Heavy : dirt;
        internal bool IsDirty => Dirt != DirtLevel.Clean;
        internal bool IsDiagnosed => (work & HomeWork.Diagnosed) != 0;
        internal bool IsRepaired => (work & HomeWork.Repaired) != 0;
        internal bool IsScrapped => (work & HomeWork.Scrapped) != 0;

        internal HomeItem Washed()
        {
            var clean = this;
            clean.work &= ~HomeWork.Dirty;
            clean.dirt = DirtLevel.Clean;
            return clean;
        }

        public bool Equals(HomeItem other) => expedition == other.expedition && key == other.key &&
            (partSource ?? string.Empty) == (other.partSource ?? string.Empty);
        public override bool Equals(object other) => other is HomeItem item && Equals(item);
        public override int GetHashCode() => HashCode.Combine(expedition, key, partSource ?? string.Empty);
    }

    public readonly struct SaleOffer
    {
        internal const int TeaBonusPercent = 5;
        internal const int PawnshopBonusPercent = 25;
        internal const int RareSeriesBonus = EconomyPrices.Rare;

        internal static int WithPercent(int value, int percent) =>
            (int)((value * (long)percent + 500) / 1000 * 10);

        public HomeItem Item { get; }
        public string Name { get; }
        public int Price { get; }
        public string Condition { get; }
        internal RunLocation Buyer { get; }
        internal int Appraisal { get; }
        internal bool HasTeaBonus => Price > 0 && Buyer == RunLocation.Trader && Item.teaBonus;

        internal SaleOffer(HomeItem item, LootCatalog.Entry entry, RunLocation buyer)
        {
            Buyer = buyer;
            Item = item;
            Name = entry.name;
            var baseValue = entry.BaseValueFor(item.brandId);
            var conditionDiscount = entry.conditionDiscount;
            var condition = entry.condition;
            if (item.IsRepaired)
            {
                if (entry.specialistFee > 0)
                {
                    if (entry.specialistSaleValue > 0)
                        conditionDiscount = entry.ReferenceValue - entry.specialistSaleValue;
                    condition = entry.specialistCondition ?? condition;
                }
                else
                {
                    conditionDiscount = 0;
                    condition = entry.benchCheck == BenchCheck.RadioDial
                        ? "Ручка установлена. Настройка работает."
                        : "Крепление заменено. Плафон держится.";
                }
            }

            Appraisal = item.IsScrapped ? entry.scrapValue : Mathf.Max(0, baseValue - conditionDiscount - entry.DirtDiscount(item.Dirt));
            var bonusPercent = buyer == RunLocation.Pawnshop ? PawnshopBonusPercent : item.teaBonus ? TeaBonusPercent : 0;
            Price = WithPercent(Appraisal, 100 + bonusPercent);
            if (buyer == RunLocation.Pawnshop && item.ConfirmedRare && entry.modelId == "sv17")
                Price += RareSeriesBonus;
            Condition = item.IsScrapped ? "Корпус на лом." : condition;
        }
    }

    internal readonly struct LootDefinition
    {
        public string Name { get; }
        public int Tier { get; }
        public int BaseValue { get; }
        public int Price { get; }
        public string Condition { get; }
        public Vector2Int Size { get; }
        public BagFootprint PackingFootprint { get; }

        public LootDefinition(string name, int tier, int baseValue, int conditionDiscount, string condition, Vector2Int size,
            BagFootprint? packingFootprint = null)
        {
            Name = name;
            Tier = tier;
            BaseValue = baseValue;
            Price = Mathf.Max(0, baseValue - conditionDiscount);
            Condition = condition;
            Size = size;
            PackingFootprint = packingFootprint ?? new BagFootprint(
                size.x * BagInventory.CellSubdivision, size.y * BagInventory.CellSubdivision);
        }

        public BagPlacement Placement(int column, int row, int quarterTurns) =>
            new(column, row, PackingFootprint, quarterTurns);

        public BagPlacement Placement(WorldItem item) => Placement(item.column, item.row, item.quarterTurns);
    }
}
