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

        internal bool TrySelect(string topicId)
        {
            foreach (var topic in catalog.VisibleTopics(state))
            {
                if (topic.id != topicId)
                    continue;

                return topic.action switch
                {
                    DialogueAction.AcceptQuest => state.Quests.Accept(topic.availableQuestId),
                    DialogueAction.AskAboutBatch => state.AskAboutBatch(),
                    _ => false
                };
            }

            return false;
        }
    }
}
