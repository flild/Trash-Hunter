using System;
using System.Collections.Generic;

namespace TrashHunter
{
    [Serializable]
    internal struct QuestProgress
    {
        public string id;
        public string step;
        public int acceptedExpedition;
        public long orderPayment;
    }

    public sealed class QuestJournal
    {
        internal const string PawnshopOwnerContact = "pawnshop-owner";

        private readonly GameState state;
        private readonly QuestCatalog catalog;

        internal QuestJournal(GameState state, QuestCatalog catalog)
        {
            this.state = state;
            this.catalog = catalog;
        }

        public bool IsAvailable(string id) =>
            state.HasRun && catalog.TryGet(id, out var quest) &&
            (!quest.requiresSale || state.Snapshot.hasSold) && (!quest.IsOrder || state.HasPawnshopReferral) &&
            HasRequiredPayment(state.Snapshot, quest) && Find(state.Snapshot, id) < 0;

        private static bool HasRequiredPayment(RunSnapshot snapshot, QuestDefinition quest) =>
            string.IsNullOrEmpty(quest.requiresPaidOrder) || Array.Exists(snapshot.quests, q =>
                q.id == quest.requiresPaidOrder && string.IsNullOrEmpty(q.step) && q.orderPayment > 0);

        public bool TryGetProgress(string id, out string nextStep)
        {
            var index = state.HasRun ? Find(state.Snapshot, id) : -1;
            nextStep = index < 0 ? null : state.Snapshot.quests[index].step;
            return index >= 0;
        }

        internal JournalRequest? ReadRequest()
        {
            const string id = QuestCatalog.TraderTurntable;
            if (!TryGetProgress(id, out var step))
                return null;

            if (string.IsNullOrEmpty(step))
                return new JournalRequest(id, null, "quest.title", "quest.result");

            var item = catalog.TryGet(id, out var quest) ? quest.searchItem : null;
            var hasItem = !string.IsNullOrEmpty(item) &&
                (Array.Exists(state.Snapshot.home, stored => stored.key == item) ||
                    state.Bag.TryGetPlacement(item, out _));
            return new JournalRequest(id, step, "quest.title", "quest.condition",
                hasItem ? "quest.goal.present" : "quest.goal.find");
        }

        // The RP-07 completion also records the referral in slots saved before SO-070.
        public bool HasContact(string id) =>
            state.HasRun && !string.IsNullOrWhiteSpace(id) &&
            (id == PawnshopOwnerContact ? IsComplete(QuestCatalog.TraderTurntable) :
                Array.IndexOf(state.Snapshot.contacts, id) >= 0);

        public bool Accept(string id)
        {
            if (!IsAvailable(id) || !catalog.TryGet(id, out var quest) ||
                state.Location != (quest.IsOrder ? RunLocation.Pawnshop : RunLocation.Trader))
                return false;

            var next = state.Snapshot.Copy();
            var progress = new List<QuestProgress>(next.quests)
            {
                new() { id = id, step = quest.steps[0].id, acceptedExpedition = next.expedition }
            };
            next.quests = progress.ToArray();
            return state.Publish(next);
        }

        internal QuestDefinition CounterOrder()
        {
            if (state.Location != RunLocation.Pawnshop || !state.HasPawnshopReferral) return null;
            QuestDefinition available = null;
            foreach (var quest in catalog.Definitions)
            {
                if (!quest.IsOrder) continue;
                if (IsActive(quest.id)) return quest;
                if (IsAvailable(quest.id)) available ??= quest;
            }
            return available;
        }

        internal IReadOnlyList<JournalOrder> ReadOrders()
        {
            if (!state.HasRun || state.Snapshot.quests.Length == 0) return Array.Empty<JournalOrder>();
            var result = new List<JournalOrder>();
            foreach (var progress in state.Snapshot.quests)
                if (catalog.TryGet(progress.id, out var quest) && quest.IsOrder)
                    result.Add(state.Trade.DescribeOrder(quest, progress.orderPayment));
            return result;
        }

        internal bool CompleteOrder(RunSnapshot next, QuestDefinition order, long payment)
        {
            var index = Find(next, order.id);
            if (index < 0 || !order.IsOrder || next.quests[index].step != order.steps[0].id) return false;
            next.quests[index].step = string.Empty;
            next.quests[index].orderPayment = payment;
            return true;
        }

        internal bool IsActive(string id) =>
            TryGetProgress(id, out var step) && !string.IsNullOrEmpty(step);

        internal bool IsComplete(string id) =>
            TryGetProgress(id, out var step) && string.IsNullOrEmpty(step);

        internal bool TryGetPresentationStep(string id, HomeItem item, out string step)
        {
            TryGetProgress(id, out step);
            return !item.IsScrapped && Match(new QuestProgress { id = id, step = step }, QuestAction.Present, item.key, out _, out _);
        }

        internal string ExpeditionFind(RunSnapshot next)
        {
            var index = Find(next, QuestCatalog.TraderTurntable);
            if (index < 0 || !catalog.TryGet(QuestCatalog.TraderTurntable, out var quest) ||
                string.IsNullOrEmpty(quest.searchItem))
                return null;

            var progress = next.quests[index];
            var attempt = next.expedition - progress.acceptedExpedition;
            if (string.IsNullOrEmpty(progress.step) || attempt <= 0 ||
                Array.Exists(next.home, item => item.key == quest.searchItem))
                return null;

            // Use a separate seeded roll so eligibility does not depend on placement.
            return attempt >= 3 || new Random(next.pileSeed ^ 0x4DA33B51).Next(3) == 0
                ? quest.searchItem : null;
        }

        internal bool HasInspectionStep(string item) =>
            Array.Exists(state.Snapshot.quests,
                progress => Match(progress, QuestAction.Inspect, item, out _, out _));

        internal bool RecordInspection(string item)
        {
            if (state.Location != RunLocation.Search || state.HeldItemId != item || !HasInspectionStep(item))
                return false;

            var next = state.Snapshot.Copy();
            next.heldQuarterTurns = state.HeldItemQuarterTurns;
            return ApplyFact(next, QuestAction.Inspect, item) && state.Publish(next);
        }

        internal bool Confirm(string id, string step, QuestAction action, HomeItem item)
        {
            if (state.Location != RunLocation.Trader || !state.HasRun ||
                action == QuestAction.Deliver && state.SaleBlock(item) != null)
                return false;

            var itemIndex = Array.IndexOf(state.Snapshot.home, item);
            var questIndex = Find(state.Snapshot, id);
            if (itemIndex < 0 || questIndex < 0 || state.Snapshot.home[itemIndex].IsScrapped)
                return false;

            var progress = state.Snapshot.quests[questIndex];
            if (progress.step != step || !Match(progress, action, item.key, out var quest, out var stepIndex))
                return false;

            var next = state.Snapshot.Copy();
            if (!Advance(next, questIndex, quest, stepIndex))
                return false;
            if (action == QuestAction.Deliver)
                next.RemoveHomeItem(itemIndex);
            return state.Publish(next);
        }

        // An observation or ordinary sale can satisfy one current step per accepted quest.
        internal bool ApplyFact(RunSnapshot next, QuestAction action, string item)
        {
            for (var index = 0; index < next.quests.Length; index++)
                if (Match(next.quests[index], action, item, out var quest, out var stepIndex) &&
                    !Advance(next, index, quest, stepIndex))
                    return false;

            return true;
        }

        internal bool Validate(RunSnapshot snapshot)
        {
            if (snapshot.quests == null || snapshot.contacts == null)
                return false;

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var contacts = new HashSet<string>(StringComparer.Ordinal);
            foreach (var progress in snapshot.quests)
            {
                if (!catalog.TryGet(progress.id, out var quest) || !ids.Add(progress.id) ||
                    (quest.requiresSale && !snapshot.hasSold) || !HasRequiredPayment(snapshot, quest) ||
                    progress.acceptedExpedition < 0 ||
                    progress.acceptedExpedition > snapshot.expedition ||
                    (!string.IsNullOrEmpty(quest.searchItem) && progress.acceptedExpedition == 0))
                    return false;
                if (quest.IsOrder && !Array.Exists(snapshot.quests, q =>
                        q.id == QuestCatalog.TraderTurntable && string.IsNullOrEmpty(q.step)))
                    return false;
                if (quest.IsOrder && string.IsNullOrEmpty(progress.step))
                {
                    if (progress.orderPayment != quest.reward && progress.orderPayment != quest.OrderPrice(true))
                        return false;
                }
                else if (progress.orderPayment != 0) return false;
                if (string.IsNullOrEmpty(progress.step))
                {
                    if (!string.IsNullOrWhiteSpace(quest.contact))
                        contacts.Add(quest.contact);
                }
                else if (Array.FindIndex(quest.steps, step => step.id == progress.step) < 0)
                    return false;
            }
            return contacts.Count == snapshot.contacts.Length && contacts.SetEquals(snapshot.contacts);
        }

        private static int Find(RunSnapshot snapshot, string id) =>
            Array.FindIndex(snapshot.quests, progress => progress.id == id);

        private bool Match(QuestProgress progress, QuestAction action, string item,
            out QuestDefinition quest, out int stepIndex)
        {
            stepIndex = -1;
            if (!catalog.TryGet(progress.id, out quest) || string.IsNullOrEmpty(progress.step))
                return false;

            stepIndex = Array.FindIndex(quest.steps, step => step.id == progress.step);
            return stepIndex >= 0 && quest.steps[stepIndex].Matches(action, item);
        }

        private static bool Advance(RunSnapshot next, int index, QuestDefinition quest, int stepIndex)
        {
            var finished = stepIndex + 1 == quest.steps.Length;
            if (finished && next.cash > long.MaxValue - quest.reward)
                return false;

            next.quests[index].step = finished ? string.Empty : quest.steps[stepIndex + 1].id;
            if (finished)
            {
                next.cash += quest.reward;
                if (!string.IsNullOrWhiteSpace(quest.contact) && Array.IndexOf(next.contacts, quest.contact) < 0)
                {
                    Array.Resize(ref next.contacts, next.contacts.Length + 1);
                    next.contacts[^1] = quest.contact;
                }
            }
            return true;
        }
    }
}
