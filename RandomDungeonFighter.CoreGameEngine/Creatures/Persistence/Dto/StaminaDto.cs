namespace RandomDungeonFighter.CoreGameEngine.Creatures.Persistence.Dto
{
    public sealed class StaminaDto
    {
        public double Current { get; set; }
        public double Max { get; set; }
        public double RegenPerSecond { get; set; }
        public double ExhaustionDebt { get; set; }
    }
}
