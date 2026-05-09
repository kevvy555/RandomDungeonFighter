namespace RandomDungeonFighter.CoreGameEngine.Creatures.Persistence.Dto
{
    public sealed class LifeforceDto
    {
        public double Current { get; set; }
        public double Max { get; set; }
        public double RegenPerSecond { get; set; }
        public bool IsExhausted { get; set; }
        public double ExhaustionCooldownSecondsRemaining { get; set; }
    }
}
