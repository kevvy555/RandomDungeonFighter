namespace RandomDungeonFighter.CoreGameEngine.Creatures.Persistance.Dto
{
    public sealed class DungeonCompletionRecordDto
    {
        public string DungeonName { get; set; } = "";
        public string CompletedAtUtc { get; set; } = "";
        public int Difficulty { get; set; }
        public string BossName { get; set; } = "";
        public double BossStrength { get; set; }
    }
}
