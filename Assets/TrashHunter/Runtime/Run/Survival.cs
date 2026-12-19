using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TrashHunter
{
    [Serializable]
    internal struct SupplyPortion
    {
        public string id;
        public int expedition;
        public bool inCarrier;
        public int column;
        public int row;
        public int quarterTurns;
    }

    internal static class Survival
    {
        internal const int Maximum = 100;
        internal const int StockLimit = 2;
        internal const int YardFoodCost = 20;
        internal const int YardWaterCost = 25;
        internal const int ContactCost = 10;
        internal const string Crackers = "supply-crackers";
        internal const string CannedFood = "supply-can";
        internal const string Water = "supply-water";
        internal static readonly string[] Ids = { Crackers, CannedFood, Water };

        internal static int Refill(string id) => id switch
        {
            Crackers => 45,
            CannedFood => 25,
            Water => 50,
            _ => 0
        };

        internal static bool IsSupply(string id) => Refill(id) > 0;
        internal static bool NeedsRecovery(RunSnapshot run) => run.food == 0 || run.water == 0;
        internal static int StockCount(RunSnapshot run) => run.supplies.Count(p => !p.inCarrier);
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

        internal static void Depart(RunSnapshot run)
        {
            run.exhaustedStart = NeedsRecovery(run);
            Spend(run, YardFoodCost, YardWaterCost);
        }

        internal static void Spend(RunSnapshot run, int food, int water)
        {
            run.food = Mathf.Max(0, run.food - food);
            run.water = Mathf.Max(0, run.water - water);
        }

        internal static void Consume(RunSnapshot run, string id)
        {
            if (id == Water) run.water = Mathf.Min(Maximum, run.water + Refill(id));
            else
            {
                run.food = Mathf.Min(Maximum, run.food + Refill(id));
                if (run.hasIntroduction) run.introFoodFound = true;
            }
            if (!NeedsRecovery(run)) run.exhaustedStart = false;
        }

        internal static IEnumerable<string> Draw(RunSnapshot run)
        {
            var random = new System.Random(unchecked(run.pileSeed ^ 0x531CA19));
            yield return run.expedition == 1 || random.Next(2) == 0 ? Crackers : CannedFood;
            if (run.starterYard && (run.expedition == 1 || run.water == 0) || random.Next(3) == 0)
                yield return Water;
        }

        internal static void Collect(RunSnapshot run, WorldItem item)
        {
            var overflow = StockCount(run) >= StockLimit;
            var portion = new SupplyPortion
            {
                id = item.key, expedition = run.expedition, inCarrier = overflow,
                column = overflow ? item.column : 0, row = overflow ? item.row : 0,
                quarterTurns = overflow ? item.quarterTurns : 0
            };
            run.supplies = run.supplies.Append(portion).ToArray();
        }

        internal static bool Validate(RunSnapshot run, LootCatalog catalog)
        {
            if (run.supplies == null || run.food is < 0 or > Maximum || run.water is < 0 or > Maximum ||
                run.exhaustedStart && (run.location != RunLocation.Search || !NeedsRecovery(run)) ||
                StockCount(run) > StockLimit || !run.survivalInitialized &&
                    (run.food != 0 || run.water != 0 || run.exhaustedStart || run.supplies.Length != 0))
                return false;
            var keys = new HashSet<(string, int)>();
            var carrier = new BagInventory(GameState.ResolveCarrier(run));
            foreach (var portion in run.supplies)
            {
                if (!IsSupply(portion.id) || portion.expedition <= 0 || portion.expedition > run.expedition ||
                    !keys.Add((portion.id, portion.expedition)) || portion.quarterTurns is < 0 or > 3)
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
