namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto
{
    public sealed record StatusEffectInstanceDto(
        string StatusId,
        string SourceItemId,
        string TargetId,
        int Stacks,
        double RemainingSeconds);
}
