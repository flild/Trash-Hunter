using System.Collections.Generic;

namespace TrashHunter
{
    internal readonly struct JournalState
    {
        public JournalRequest? Request { get; }
        public string StoryGoalKey { get; }
        public IReadOnlyList<JournalClue> Clues { get; }

        internal JournalState(JournalRequest? request, string storyGoalKey, IReadOnlyList<JournalClue> clues)
        {
            Request = request;
            StoryGoalKey = storyGoalKey;
            Clues = clues;
        }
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
