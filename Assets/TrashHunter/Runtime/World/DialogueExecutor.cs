using System.Collections.Generic;

namespace TrashHunter
{
    internal sealed class DialogueExecutor
    {
        private readonly GameState state;
        private readonly DialogueCatalog catalog;

        internal DialogueExecutor(GameState state, DialogueCatalog catalog)
        {
            this.state = state;
            this.catalog = catalog;
        }

        internal IEnumerable<DialogueTopic> StoryTopics() => catalog.StoryTopics(state);

        internal DialogueTopic FindVisibleTopic(string topicId)
        {
            foreach (var topic in catalog.VisibleTopics(state))
                if (topic.id == topicId)
                    return topic;

            return null;
        }

        internal bool TrySelect(string topicId)
        {
            var topic = FindVisibleTopic(topicId);
            return topic?.action switch
            {
                DialogueAction.AcceptQuest => state.Quests.Accept(topic.availableQuestId),
                DialogueAction.RecordStoryFact => state.RecordDialogueFact(topic),
                _ => false
            };
        }
    }
}
