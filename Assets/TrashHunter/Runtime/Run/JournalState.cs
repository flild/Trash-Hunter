using System.Collections.Generic;

namespace TrashHunter
{
    internal readonly struct JournalState
    {
        public JournalRequest? Request { get; }
        public IReadOnlyList<JournalOrder> Orders { get; }
        public string StoryGoalKey { get; }
        public IReadOnlyList<JournalClue> Clues { get; }

        internal JournalState(JournalRequest? request, IReadOnlyList<JournalOrder> orders, string storyGoalKey, IReadOnlyList<JournalClue> clues)
        {
            Request = request;
            Orders = orders;
            StoryGoalKey = storyGoalKey;
            Clues = clues;
        }
    }

    internal readonly struct JournalOrder
    {
        private readonly string model;
        private readonly int price;
        private readonly string progress;
        private readonly long payment;

        internal JournalOrder(string model, int price, string progress, long payment)
        {
            this.model = model;
            this.price = price;
            this.progress = progress;
            this.payment = payment;
        }

        internal string Terms(UiStrings strings) =>
            string.Format(strings.Get($"order.terms.{model}", strings.Get("order.terms")),
                model, price, SaleOffer.TeaBonusPercent);

        internal string Progress(UiStrings strings) => string.Format(strings.Get(progress), payment);
    }

    internal readonly struct JournalRequest
    {
        public string Id { get; }
        public string StepId { get; }
        public bool IsCompleted => StepId == null;
        public string TitleKey { get; }
        public string TextKey { get; }
        public string GoalKey { get; }

        internal JournalRequest(string id, string stepId, string titleKey, string textKey, string goalKey = null)
        {
            Id = id;
            StepId = stepId;
            TitleKey = titleKey;
            TextKey = textKey;
            GoalKey = goalKey;
        }
    }

    internal readonly struct JournalClue
    {
        public string Id { get; }
        public string TextKey { get; }

        internal JournalClue(string id, string textKey)
        {
            Id = id;
            TextKey = textKey;
        }
    }
}
