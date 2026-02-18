using RandomDungeonFighter.Core.Items.Common;

namespace RandomDungeonFighter.Core.Items.Instances
{
    public sealed record StatusEffectInstance(
        DefinitionId StatusId,
        EntityId SourceItemId,
        EntityId TargetId,
        int Stacks,
        double RemainingSeconds);
}
