using System;
using System.Collections.Generic;
using UnityEngine;

namespace TrashHunter
{
    internal enum QuestAction { Inspect = 1, Present, Deliver, Sell, PawnshopOrder }

    [Serializable]
    internal sealed class QuestStep
    {
        public string id;
        public QuestAction action;
        public string[] items;

        public bool Matches(QuestAction fact, string item) =>
            action == fact && Array.IndexOf(items, item) >= 0;
    }

    [Serializable]
    internal sealed class QuestDefinition
    {
        public string id;
        public bool requiresSale;
        public string requiresPaidOrder;
        public bool requiresRareSeries;
        public QuestStep[] steps;
        public string contact;
        public int reward;
        public string searchItem;
        public bool IsOrder => steps[0].action == QuestAction.PawnshopOrder;
        public long OrderPrice(bool tea) => SaleOffer.WithPercent(reward, 100 + (tea ? SaleOffer.TeaBonusPercent : 0));

        // Paid orders in format 13 retain the exact historical receipt, including tea.
        internal bool AcceptsReceipt(long payment) => payment == reward || payment == OrderPrice(true) ||
            (id, payment) is ("pawnshop-sv17", 430 or 450 or 473) or ("pawnshop-sv04", 640 or 650 or 670 or 683)
                or ("pawnshop-sv17-rare", 830 or 870 or 900 or 945);
    }

    internal sealed class QuestCatalog
    {
        internal const string TraderTurntable = "trader-turntable";

        [Serializable]
        private sealed class Data
        {
            public QuestDefinition[] quests;
        }

        private readonly Dictionary<string, QuestDefinition> definitions = new(StringComparer.Ordinal);

        public IEnumerable<QuestDefinition> Definitions => definitions.Values;

        private QuestCatalog(QuestDefinition[] quests, LootCatalog loot)
        {
            foreach (var quest in quests)
            {
                if (string.IsNullOrWhiteSpace(quest?.id) || quest.reward < 0 ||
                    quest.steps is not { Length: > 0 } || !definitions.TryAdd(quest.id, quest))
                    throw new InvalidOperationException("Invalid or duplicate quest definition.");

                if (!string.IsNullOrEmpty(quest.searchItem) && !loot.OptionalLayoutKeys.Contains(quest.searchItem))
                    throw new InvalidOperationException($"Invalid search item in quest '{quest.id}'.");

                // A prerequisite must precede its dependent order in the catalog.
                if (!string.IsNullOrEmpty(quest.requiresPaidOrder) &&
                    (!quest.IsOrder || quest.requiresPaidOrder == quest.id ||
                     !TryGet(quest.requiresPaidOrder, out var previous) || !previous.IsOrder))
                    throw new InvalidOperationException($"Invalid prerequisite for order '{quest.id}'.");

                if (quest.requiresRareSeries && !quest.IsOrder)
                    throw new InvalidOperationException($"Only pawnshop orders can require a rare series: '{quest.id}'.");

                var stepIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (var step in quest.steps)
                {
                    if (string.IsNullOrWhiteSpace(step?.id) || !stepIds.Add(step.id) ||
                        !Enum.IsDefined(typeof(QuestAction), step.action) || step.items is not { Length: > 0 })
                        throw new InvalidOperationException($"Invalid step in quest '{quest.id}'.");

                    if (step.action == QuestAction.PawnshopOrder &&
                        (quest.steps.Length != 1 || quest.reward <= 0 ||
                         !string.IsNullOrEmpty(quest.searchItem) || !string.IsNullOrEmpty(quest.contact)))
                        throw new InvalidOperationException($"Invalid pawnshop order '{quest.id}'.");

                    foreach (var item in step.items)
                    {
                        if (string.IsNullOrEmpty(item) || !loot.TryGetDefinition(item, out var definition) ||
                            loot.PackageKeys.Contains(item) || (step.action != QuestAction.Inspect && definition.Price <= 0))
                            throw new InvalidOperationException($"Invalid item '{item}' in quest '{quest.id}'.");
                        if (quest.requiresRareSeries && loot[item].modelId != "sv17")
                            throw new InvalidOperationException($"Series appraisal unavailable for '{item}' in '{quest.id}'.");
                        if (step.action == QuestAction.PawnshopOrder &&
                            (string.IsNullOrEmpty(loot[item].ModelCode) || loot[item].modelId != loot[step.items[0]].modelId))
                            throw new InvalidOperationException($"Expected one model in order '{quest.id}'.");
                    }
                }
            }
        }

        internal static QuestCatalog Load(LootCatalog loot)
        {
            var json = Resources.Load<TextAsset>("QuestCatalog")?.text;
#if UNITY_EDITOR
            // An isolated route can supply its own catalog across Play Mode reloads.
            var folder = GameState.ResolveExplicitSlotFolder();
            if (!string.IsNullOrEmpty(folder))
                json = UnityEditor.SessionState.GetString("TrashHunter.QuestCatalog." + folder, json);
#endif
            return Parse(json, loot);
        }

        internal static QuestCatalog Parse(string json, LootCatalog loot)
        {
            var data = json == null ? null : JsonUtility.FromJson<Data>(json);
            if (data?.quests == null)
                throw new InvalidOperationException("QuestCatalog is missing or invalid.");
            return new QuestCatalog(data.quests, loot);
        }

        public bool TryGet(string id, out QuestDefinition quest) =>
            definitions.TryGetValue(id ?? string.Empty, out quest);
    }
}
