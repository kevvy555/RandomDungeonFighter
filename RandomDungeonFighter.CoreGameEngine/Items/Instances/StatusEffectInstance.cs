using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Items.Instances
{
    public sealed record StatusEffectInstance(
        DefinitionId StatusId,
        EntityId SourceItemId,
        EntityId TargetId,
        int Stacks,
        double RemainingSeconds);
}
