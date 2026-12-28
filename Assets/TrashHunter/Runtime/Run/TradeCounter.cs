using System.Collections.Generic;

namespace TrashHunter
{
    public sealed class TradeCounter
    {
        internal const int BackpackPrice = EconomyPrices.Backpack;
        private const int RadioDialFee = EconomyPrices.RadioDial;
        internal const int CartPrice = EconomyPrices.Cart;
        internal const int AutoWasherPrice = EconomyPrices.Washer;
        internal const string RepairerContact = "repairer";
        private readonly GameState state;
        private readonly LootCatalog catalog;

        internal TradeCounter(GameState state, LootCatalog catalog)
        {
            this.state = state;
            this.catalog = catalog;
        }

        public SaleOffer Quote(HomeItem item) => Quote(item, RunLocation.Trader, out _);

        internal SaleOffer Quote(HomeItem item, RunLocation buyer, out string block)
        {
            block = "sale.table.unsellable";
            if (!state.TryGetHomeItem(item, out var stored))
                return default;

            var entry = catalog[stored.key];
            block = state.SaleBlock(stored);
            if (buyer == RunLocation.Pawnshop)
                block = block == "sale.table.unsellable" ? "pawnshop.unsellable" : block ?? PawnshopBlock(stored, entry);
            return new SaleOffer(stored, entry, buyer);
        }

        private static string PawnshopBlock(HomeItem item, LootCatalog.Entry entry)
        {
            if (entry.modelId is not ("rp07" or "sv17" or "sv04"))
                return "pawnshop.outsideProfile";
            if (item.IsScrapped)
                return "pawnshop.scrap";

            var needsRepair = entry.conditionDiscount > 0 && !item.IsRepaired;
            if (item.IsDirty)
                return needsRepair ? "pawnshop.washAndRepair" : "pawnshop.wash";
            return needsRepair ? "pawnshop.repair" : null;
        }

        internal bool MatchesOrder(QuestDefinition order, HomeItem item) =>
            order.steps[0].Matches(QuestAction.PawnshopOrder, item.key) &&
            (!order.requiresRareSeries || item.ConfirmedRare) &&
            Quote(item, RunLocation.Pawnshop, out var block).Price > 0 && block == null;

        internal JournalOrder DescribeOrder(QuestDefinition order, long payment = 0)
        {
            var progress = payment > 0 ? "order.paid" : "order.find";
            if (payment == 0)
                foreach (var item in state.Home)
                {
                    if (!order.steps[0].Matches(QuestAction.PawnshopOrder, item.key) || item.IsScrapped) continue;
                    if (order.requiresRareSeries && item.seriesChecked && !item.ConfirmedRare) continue;
                    progress = "order.prepare";
                    if (!MatchesOrder(order, item)) continue;
                    progress = "order.ready";
                    break;
                }
            return new JournalOrder(catalog[order.steps[0].items[0]].ModelCode, order, progress, payment);
        }

        public bool Present(string questId, string stepId, HomeItem item) =>
            state.Quests.Confirm(questId, stepId, QuestAction.Present, item);

        public bool Deliver(string questId, string stepId, HomeItem item) =>
            state.Quests.Confirm(questId, stepId, QuestAction.Deliver, item);

        internal int SeriesFee(HomeItem item)
        {
            if (state.Location != RunLocation.Appraiser || !state.HasAppraiserAccess ||
                !state.TryGetHomeItem(item, out var stored) || stored.seriesChecked || stored.IsScrapped ||
                catalog[stored.key].modelId != "sv17")
                return 0;

            return System.Math.Max(10, SaleOffer.WithPercent(Quote(stored).Appraisal, 10));
        }

        public int RepairPrice(HomeItem item)
        {
            if (state.Location is not (RunLocation.Trader or RunLocation.RepairShop) ||
                !state.Quests.HasContact(RepairerContact) ||
                !state.TryGetHomeItem(item, out var stored) || stored.IsRepaired || stored.IsScrapped)
                return 0;

            var entry = catalog[stored.key];
            if (state.Location == RunLocation.RepairShop &&
                (!state.HasRepairShopAccess || entry.modelId is "toolbox" or "wrench"))
                return 0;
            // A replacement knob is supplied only at the workshop. Home installation still uses a loose part.
            if (state.Location == RunLocation.RepairShop && entry.benchCheck == BenchCheck.RadioDial)
                return RadioDialFee;
            return entry.specialistFee;
        }

        public bool Repair(HomeItem item) => state.CompleteRepair(item, RepairPrice(item));

        public bool BuyBackpack() => state.CompleteBackpackPurchase(BackpackPrice);

        internal bool BuyAutoWasher() => state.CompleteAutoWasherPurchase(AutoWasherPrice);

        internal string SaleBlock(HomeItem item) => state.SaleBlock(item);

        public bool Sell(SaleOffer offer) => SellTogether(new[] { offer });

        internal bool SellTogether(IReadOnlyList<SaleOffer> offers)
        {
            var buyer = state.Location;
            foreach (var offer in offers)
            {
                if (offer.Buyer != buyer)
                    return false;

                var current = Quote(offer.Item, buyer, out var block);
                if (block != null || current.Price <= 0 || current.Price != offer.Price ||
                    current.Item.brandId != offer.Item.brandId || current.Item.work != offer.Item.work ||
                    current.Item.Dirt != offer.Item.Dirt)
                    return false;
            }

            return state.CompleteSale(offers);
        }
    }
}
