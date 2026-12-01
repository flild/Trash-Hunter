namespace TrashHunter
{
    internal sealed class SkillDefinition
    {
        internal static readonly SkillDefinition TierRecognition =
            new("tier-recognition", RunLocation.Trader, QuestCatalog.TraderTurntable);

        internal string Id { get; }
        internal RunLocation TeacherLocation { get; }
        internal string RequiredQuestId { get; }

        private SkillDefinition(string id, RunLocation teacherLocation, string requiredQuestId)
        {
            Id = id;
            TeacherLocation = teacherLocation;
            RequiredQuestId = requiredQuestId;
        }
    }
}
