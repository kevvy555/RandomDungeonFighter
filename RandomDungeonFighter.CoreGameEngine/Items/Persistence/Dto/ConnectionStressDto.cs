namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto
{
    public sealed class ConnectionStressDto
    {
        public string JointKey { get; set; } = string.Empty;
        public double AccumulatedDamage { get; set; }
    }
}
