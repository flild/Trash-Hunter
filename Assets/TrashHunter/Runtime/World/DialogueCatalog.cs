using System;
using System.Collections.Generic;
using UnityEngine;

namespace TrashHunter
{
    internal enum DialogueAction { AcceptQuest = 1, RecordStoryFact = 2 }

    [Serializable]
    internal sealed class DialogueTopic
    {
        public string id;
        public string textKey;
        public string replyKey;
        public string availableQuestId;
        public StoryCondition condition;
        public string grantsFact;
        public string[] detailFacts;
        public string confirmKey;
        public string failureKey;
        public DialogueAction action;

        internal StoryFact GrantedFact { get; private set; }
        internal StoryFact[] Details { get; private set; } = Array.Empty<StoryFact>();

        internal void Bind(StoryCatalog story)
        {
            condition?.Bind(story);
            if (action != DialogueAction.RecordStoryFact)
                return;

            GrantedFact = story.Fact(grantsFact);
            if (detailFacts != null)
                Details = Array.ConvertAll(detailFacts, story.Fact);
        }

        internal bool IsComplete(GameState state) => GrantedFact != null && state.Knows(GrantedFact);

        internal bool IsAvailable(GameState state) =>
            (string.IsNullOrEmpty(availableQuestId) || state.Quests.IsAvailable(availableQuestId)) &&
            condition?.Allows(state.Snapshot) != false && !IsComplete(state);
    }

    internal sealed class DialogueCatalog
    {
        [Serializable]
        private sealed class Data
        {
            public DialogueTopic[] topics;
        }

        private readonly DialogueTopic[] topics;

        private DialogueCatalog(DialogueTopic[] topics, QuestCatalog quests, StoryCatalog story)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < topics.Length; i++)
            {
                var topic = topics[i];
                var record = $"topics[{i}] ('{topic?.id}')";
                if (string.IsNullOrWhiteSpace(topic?.id) ||
                    string.IsNullOrWhiteSpace(topic.textKey) || string.IsNullOrWhiteSpace(topic.replyKey) ||
                    !Enum.IsDefined(typeof(DialogueAction), topic.action))
                    throw new InvalidOperationException($"{record}: invalid ID, text key or action.");
                if (!ids.Add(topic.id))
                    throw new InvalidOperationException($"{record}: duplicate ID.");

                if ((!string.IsNullOrEmpty(topic.availableQuestId) || topic.action == DialogueAction.AcceptQuest) &&
                    !quests.TryGet(topic.availableQuestId, out _))
                    throw new InvalidOperationException($"{record}: unknown quest '{topic.availableQuestId}'.");

                if (topic.action == DialogueAction.RecordStoryFact &&
                    (string.IsNullOrWhiteSpace(topic.confirmKey) || string.IsNullOrWhiteSpace(topic.failureKey)))
                    throw new InvalidOperationException($"{record}: missing story confirmation text.");

                try
                {
                    topic.Bind(story);
                }
                catch (InvalidOperationException error)
                {
                    throw new InvalidOperationException($"{record}: {error.Message}", error);
                }
            }

            this.topics = topics;
        }

        internal static DialogueCatalog Load(QuestCatalog quests, StoryCatalog story) =>
            Parse(Resources.Load<TextAsset>("TraderDialogue")?.text, quests, story);

        internal static DialogueCatalog Parse(string json, QuestCatalog quests, StoryCatalog story)
        {
            var data = json == null ? null : JsonUtility.FromJson<Data>(json);
            if (data?.topics is not { Length: > 0 })
                throw new InvalidOperationException("topics: missing dialogue topics.");

            return new DialogueCatalog(data.topics, quests, story);
        }

        internal IReadOnlyList<DialogueTopic> Topics => topics;

        internal IEnumerable<DialogueTopic> VisibleTopics(GameState state)
        {
            if (state.Location != RunLocation.Trader)
                yield break;

            foreach (var topic in topics)
                if (topic.IsAvailable(state))
                    yield return topic;
        }

        internal IEnumerable<DialogueTopic> StoryTopics(GameState state)
        {
            if (state.Location != RunLocation.Trader)
                yield break;

            foreach (var topic in topics)
                if (topic.action == DialogueAction.RecordStoryFact && (topic.IsAvailable(state) || topic.IsComplete(state)))
                    yield return topic;
        }
    }
}
