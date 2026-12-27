using System;
using UnityEngine;

namespace TrashHunter
{
    internal enum TicketCondition { None, Intact, Used, TornEdge, TornField, TornNumber }
    internal enum TicketResult { Pending, Loss, Win, Jackpot }

    [Serializable]
    internal struct LotteryTicket
    {
        internal const string Id = "lottery-ticket";
        internal const int FirstExpedition = 2;
        internal static readonly Quaternion InspectionFront = Quaternion.Euler(-90f, 0f, 0f);

        public TicketCondition condition;
        public int outcomeCode;
        public LotteryScratch scratch;
        public bool paid;

        internal bool CanPlay => condition is TicketCondition.Intact or TicketCondition.TornEdge;
        internal bool CanScratch => CanPlay && !scratch.Complete;
        internal TicketResult Result => CanPlay && scratch.Complete ? Outcome : TicketResult.Pending;
        internal string ResultText => Result switch
        {
            _ when paid => "ticket.paid",
            TicketResult.Loss => "ticket.loss",
            TicketResult.Win => "ticket.win",
            TicketResult.Jackpot => "ticket.jackpot",
            _ => CanPlay ? null : "ticket.unplayable"
        };

        internal static bool CanPresent(HomeItem item) => item.key == Id && !item.placed && !item.installed;

        internal long Prize(int foundDay) => Result switch
        {
            TicketResult.Win => foundDay * 3L,
            TicketResult.Jackpot => foundDay * 10L,
            _ => 0L
        };

        private const int OutcomeBuckets = 1000;
        private const int WinningBuckets = 100;
        private const int SymbolCount = 6;
        private TicketResult Outcome => (outcomeCode % OutcomeBuckets) switch
        {
            0 => TicketResult.Jackpot,
            < WinningBuckets => TicketResult.Win,
            _ => TicketResult.Loss
        };

        internal int SymbolAt(int slot)
        {
            // The first three glyphs form the ordered jackpot sequence.
            if (Outcome == TicketResult.Jackpot) return slot;

            var combination = outcomeCode / OutcomeBuckets;
            var first = combination % SymbolCount;
            if (Outcome == TicketResult.Win || slot == 0) return first;
            var second = combination / SymbolCount % SymbolCount;
            if (slot == 1) return second;
            var third = combination / (SymbolCount * SymbolCount) % SymbolCount;
            return (first == second && second == third || first == 0 && second == 1 && third == 2)
                ? (third + 1) % SymbolCount : third;
        }

        internal static GameObject Prefab() => Resources.Load<GameObject>("LotteryTicket/lottery-ticket");

        internal static LotteryTicket Draw(RunSnapshot run)
        {
            if (run.expedition < FirstExpedition || run.starterYard || run.pileEvent != ExpeditionEvent.None ||
                run.pileGeneratorVersion < SearchPile.TicketVersion)
                return default;

            var random = new System.Random(unchecked(run.pileSeed ^ 0x346F5A27));
            if (random.Next(10) != 0) return default;

            var condition = random.Next(3) switch
            {
                0 => TicketCondition.Intact,
                1 => TicketCondition.Used,
                _ => TicketCondition.TornEdge + random.Next(3)
            };
            // Store the draw itself. Inspection and future reveal rules consume this value without rerolling.
            return new LotteryTicket { condition = condition, outcomeCode = random.Next(1, int.MaxValue) };
        }

        internal bool ValidFor(string key) => key == Id
            ? condition is >= TicketCondition.Intact and <= TicketCondition.TornNumber && outcomeCode > 0 &&
                scratch.Valid && (CanPlay || scratch.Empty) && (!paid || Result is TicketResult.Win or TicketResult.Jackpot)
            : condition == TicketCondition.None && outcomeCode == 0 && scratch.Empty && !paid;

        internal void Show(GameObject model, string key, int expedition)
        {
            if (key != Id) return;

            var artwork = model.transform.Find("Ticket artwork");
            var face = condition.ToString();
            foreach (Transform variant in artwork)
                variant.gameObject.SetActive(variant.name == face);

            var number = artwork.Find(face)?.GetComponentInChildren<TextMesh>();
            if (number != null)
            {
                var serial = expedition.ToString("D6", System.Globalization.CultureInfo.InvariantCulture);
                number.text = condition == TicketCondition.TornNumber ? serial[..3] : serial;
            }

            var print = model.GetComponent<LotteryTicketPrint>();
            if (!scratch.Empty && print == null)
                print = model.AddComponent<LotteryTicketPrint>();
            if (print != null)
                print.Show(artwork.Find(face).GetComponent<MeshRenderer>().sharedMaterial, this);
        }
    }
}
