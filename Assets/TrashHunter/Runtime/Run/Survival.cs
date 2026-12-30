using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TrashHunter
{
    internal enum FoodRisk { Safe, Suspect, Spoiled }
    [Flags]
    internal enum FoodEffect { None = 0, Poison = 1, Hallucination = 2, Boost = 4 }

    [Serializable]
    internal struct SupplyPortion
    {
        public string id;
        public int expedition;
        public int purchase;
        public bool inCarrier;
        public int column;
        public int row;
        public int quarterTurns;
        public FoodRisk risk;
        public FoodEffect effect;
    }

    internal static class Survival
    {
        internal const int Maximum = 300;
        internal const int StockLimit = 2;
        internal const int YardFoodCost = 20;
        internal const int YardWaterCost = 25;
        internal const int ContactCost = 10;
        internal const int MedicalAidPrice = EconomyPrices.MedicalAid;
        internal const float PoisonDuration = 20f;
        internal const float VomitDuration = 2f;
        internal const float HallucinationDuration = 6f;
        internal const float BoostDuration = 15f;
        internal const float BoostMultiplier = 1.2f;
        internal const string Crackers = "supply-crackers";
        internal const string CannedFood = "supply-can";
        internal const string Water = "supply-water";
        internal const string Tea = "supply-tea";
        internal static readonly string[] Ids = { Crackers, CannedFood, Water };
        internal static readonly string[] ShopIds = { Crackers, CannedFood, Water, Tea };

        internal static int Refill(string id) => id switch
        {
            Crackers => 45,
            CannedFood => 25,
            Water => 50,
            _ => 0
        };

        internal static bool IsSupply(string id) => Refill(id) > 0;
        internal static int ShopPrice(string id) => id switch
        {
            Crackers => EconomyPrices.Crackers,
            CannedFood => EconomyPrices.Can,
            Water => EconomyPrices.Water,
            Tea => EconomyPrices.Tea,
            _ => 0
        };

        internal static void Purchase(RunSnapshot run, string id)
        {
            // Purchased portions can share a product and expedition. The two
            // stock positions bound the number of live purchase identifiers.
            var purchase = Array.Exists(run.supplies, p => p.purchase == 1) ? 2 : 1;
            run.supplies = run.supplies.Append(new SupplyPortion
            {
                id = id, expedition = run.expedition, purchase = purchase
            }).ToArray();
            run.cash -= ShopPrice(id);
        }
        internal static bool NeedsRecovery(RunSnapshot run) => run.food == 0 || run.water == 0;
        internal static int StockCount(RunSnapshot run) => run.supplies.Count(p => !p.inCarrier) +
            run.home.Count(item => item.HasLiquid);
        internal static bool HasOverflow(RunSnapshot run) => Array.Exists(run.supplies, p => p.inCarrier);

        internal static void InitializeLegacy(RunSnapshot run)
        {
            if (run.survivalInitialized) return;
            run.survivalInitialized = true;
            // Old slots had no need costs. Give existing trips a usable reserve,
            // including the meal already consumed during the GP-060 introduction.
            if (run.expedition == 0) return;
            if (!run.hasIntroduction || run.hasSold)
            {
                run.food = run.water = Maximum;
                return;
            }
            run.food = run.starterYard && !run.starterMealTaken && !run.introFoodFound ? 0 : Refill(Crackers);
            run.water = Refill(Water);
        }

        internal static void Depart(RunSnapshot run, bool exhausted)
        {
            run.exhaustedStart = exhausted;
            if (!run.exhaustedStart) run.exhaustedReturns = 0;
            Spend(run, YardFoodCost, YardWaterCost);
        }

        internal static void Spend(RunSnapshot run, int food, int water)
        {
            run.food = Mathf.Max(0, run.food - food);
            run.water = Mathf.Max(0, run.water - water);
        }

        internal static void Consume(RunSnapshot run, string id, FoodEffect effect = FoodEffect.None)
        {
            if (id == Water) run.water = Mathf.Min(Maximum, run.water + Refill(id));
            else
            {
                run.food = Mathf.Min(Maximum, run.food + Refill(id));
                if (run.hasIntroduction) run.introFoodFound = true;
            }
            if (!NeedsRecovery(run))
            {
                run.exhaustedStart = false;
                run.exhaustedReturns = 0;
            }
            if ((effect & FoodEffect.Poison) != 0)
            {
                run.poisonSeconds = PoisonDuration;
                run.vomitSeconds = VomitDuration;
            }
            if ((effect & FoodEffect.Hallucination) != 0) run.hallucinationSeconds = HallucinationDuration;
            if ((effect & FoodEffect.Boost) != 0) run.boostSeconds = BoostDuration;
        }

        internal static void CompleteExpedition(RunSnapshot run)
        {
            if (run.exhaustedStart && NeedsRecovery(run))
            {
                run.exhaustedReturns++;
                if (run.exhaustedReturns >= 2)
                {
                    var paid = Math.Min(run.cash, MedicalAidPrice);
                    var recovered = Math.Max(Maximum * 30 / 100, (int)((Maximum * paid + MedicalAidPrice - 1) / MedicalAidPrice));
                    run.cash -= paid;
                    run.food = Math.Max(run.food, recovered);
                    run.water = Math.Max(run.water, recovered);
                    run.medicalAidExpedition = run.expedition;
                    run.medicalAidPaid = paid;
                    run.exhaustedReturns = 0;
                }
            }
            else run.exhaustedReturns = 0;
            run.exhaustedStart = false;
        }

        internal static WorldItem[] AssignFoodRisks(RunSnapshot run, WorldItem[] world)
        {
            if (run.pileGeneratorVersion < SearchPile.FoodRiskVersion || run.recoverySupplies) return world;
            var random = new System.Random(unchecked(run.pileSeed ^ 0x19082026));
            for (var i = 0; i < world.Length; i++)
            {
                var item = world[i];
                if (!IsSupply(item.key) || item.key == Water) continue;
                var risk = run.expedition == 1 ? 0 : random.Next(100);
                item.foodRisk = risk < 70 ? FoodRisk.Safe : risk < 90 ? FoodRisk.Suspect : FoodRisk.Spoiled;
                item.foodEffect = FoodEffect.None;
                var chance = item.foodRisk == FoodRisk.Suspect ? 30 : item.foodRisk == FoodRisk.Spoiled ? 80 : 0;
                if (random.Next(100) < chance)
                {
                    item.foodEffect = FoodEffect.Poison;
                    if (random.Next(3) == 0) item.foodEffect |= FoodEffect.Hallucination;
                }
                else if (item.foodRisk == FoodRisk.Safe && item.key == Crackers && random.Next(5) == 0)
                    item.foodEffect = FoodEffect.Boost;
                world[i] = item;
            }
            return world;
        }

        internal static bool ValidFood(string id, FoodRisk risk, FoodEffect effect)
        {
            if (!IsSupply(id) || id == Water) return risk == FoodRisk.Safe && effect == FoodEffect.None;
            return risk switch
            {
                FoodRisk.Safe => effect == FoodEffect.None || id == Crackers && effect == FoodEffect.Boost,
                FoodRisk.Suspect or FoodRisk.Spoiled => effect is FoodEffect.None or FoodEffect.Poison or (FoodEffect.Poison | FoodEffect.Hallucination),
                _ => false
            };
        }

        internal static string SignsKey(FoodRisk risk) => risk == FoodRisk.Spoiled ? "survival.signsSpoiled" : "survival.signsIntact";
        internal static string RiskKey(FoodRisk risk) => risk switch
        {
            FoodRisk.Safe => "survival.riskSafe",
            FoodRisk.Suspect => "survival.riskSuspect",
            _ => "survival.riskSpoiled"
        };

        internal static void Tick(RunSnapshot run, float seconds)
        {
            run.poisonSeconds = Mathf.Max(0, run.poisonSeconds - seconds);
            run.vomitSeconds = Mathf.Max(0, run.vomitSeconds - seconds);
            run.hallucinationSeconds = Mathf.Max(0, run.hallucinationSeconds - seconds);
            run.boostSeconds = Mathf.Max(0, run.boostSeconds - seconds);
        }

        internal static IEnumerable<string> Draw(RunSnapshot run)
        {
            var random = new System.Random(unchecked(run.pileSeed ^ 0x531CA19));
            yield return run.expedition == 1 || random.Next(2) == 0 ? Crackers : CannedFood;
            if (run.recoverySupplies || run.starterYard && (run.expedition == 1 || run.water == 0) || random.Next(3) == 0)
                yield return Water;
        }

        internal static void Collect(RunSnapshot run, WorldItem item)
        {
            var overflow = StockCount(run) >= StockLimit;
            var portion = new SupplyPortion
            {
                id = item.key, expedition = run.expedition, inCarrier = overflow,
                risk = item.foodRisk, effect = item.foodEffect,
                column = overflow ? item.column : 0, row = overflow ? item.row : 0,
                quarterTurns = overflow ? item.quarterTurns : 0
            };
            run.supplies = run.supplies.Append(portion).ToArray();
        }

        internal static bool Validate(RunSnapshot run, LootCatalog catalog)
        {
            bool ValidTimer(float value, float limit) => float.IsFinite(value) && value >= 0 && value <= limit;
            if (run.supplies == null || run.food is < 0 or > Maximum || run.water is < 0 or > Maximum ||
                run.exhaustedReturns is < 0 or > 1 || run.exhaustedReturns > 0 && !NeedsRecovery(run) ||
                run.medicalAidExpedition < 0 || run.medicalAidExpedition > run.expedition || run.medicalAidPaid < 0 ||
                run.medicalAidExpedition == 0 && run.medicalAidPaid != 0 ||
                run.medicalAidPaid > MedicalAidPrice ||
                !ValidTimer(run.poisonSeconds, PoisonDuration) || !ValidTimer(run.vomitSeconds, VomitDuration) ||
                !ValidTimer(run.hallucinationSeconds, HallucinationDuration) || !ValidTimer(run.boostSeconds, BoostDuration) ||
                run.vomitSeconds > run.poisonSeconds || run.hallucinationSeconds > run.poisonSeconds ||
                run.exhaustedStart && (run.location != RunLocation.Search || !NeedsRecovery(run)) ||
                StockCount(run) > StockLimit || !run.survivalInitialized &&
                    (run.food != 0 || run.water != 0 || run.exhaustedStart || run.supplies.Length != 0))
                return false;
            var keys = new HashSet<(string, int, int)>();
            var purchases = new HashSet<int>();
            var carrier = new BagInventory(GameState.ResolveCarrier(run));
            foreach (var portion in run.supplies)
            {
                if ((!IsSupply(portion.id) && (portion.id != Tea || portion.purchase == 0)) || portion.expedition <= 0 || portion.expedition > run.expedition ||
                    portion.purchase is < 0 or > StockLimit ||
                    portion.purchase != 0 && (portion.inCarrier || portion.risk != FoodRisk.Safe ||
                        portion.effect != FoodEffect.None || !purchases.Add(portion.purchase)) ||
                    !ValidFood(portion.id, portion.risk, portion.effect) ||
                    portion.expedition == 1 && portion.risk != FoodRisk.Safe ||
                    !keys.Add((portion.id, portion.expedition, portion.purchase)) || portion.quarterTurns is < 0 or > 3)
                    return false;
                if (portion.inCarrier)
                {
                    if (run.location == RunLocation.Search || portion.expedition != run.expedition ||
                        !carrier.TryPack(portion.id, catalog[portion.id].Definition.Placement(portion.column, portion.row, portion.quarterTurns)))
                        return false;
                }
                else if (portion.column != 0 || portion.row != 0 || portion.quarterTurns != 0) return false;
            }
            return true;
        }
    }
}
