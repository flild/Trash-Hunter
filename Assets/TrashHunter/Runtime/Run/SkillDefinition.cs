namespace TrashHunter
{
    internal sealed class SkillDefinition
    {
        internal static readonly SkillDefinition ItemAppraisal =
            new("tier-recognition", RunLocation.Trader, state => state.Quests.IsComplete(QuestCatalog.TraderTurntable));

        internal static readonly SkillDefinition LampDiagnosis =
            new("sv04-diagnosis", RunLocation.RepairShop, state => state.HasStockLamp);

        internal string Id { get; }
        internal RunLocation TeacherLocation { get; }
        internal System.Predicate<GameState> Requirement { get; }

        private SkillDefinition(string id, RunLocation teacherLocation, System.Predicate<GameState> requirement)
        {
            Id = id;
            TeacherLocation = teacherLocation;
            Requirement = requirement;
        }
    }
}
