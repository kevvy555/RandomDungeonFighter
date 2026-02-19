namespace RandomDungeonFighter.CoreGameEngine.Items.Magic
{
    public sealed record LifeforceDrainResult(
        double Drained,
        double Remaining,
        bool Depleted);

    public sealed record LifeforceRegenResult(
        double Regenerated,
        double Current);
}
