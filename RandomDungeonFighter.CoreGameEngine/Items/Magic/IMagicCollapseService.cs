using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;
using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.Items.Magic
{
    public sealed record PassiveMagicTickRequest(
        double DeltaSeconds,
        bool IsResting);

    public sealed record PassiveMagicTickResult(
        ItemInstance Item,
        double LifeforceDrained,
        bool LifeforceDepleted,
        bool Collapsed,
        IReadOnlyList<Events.IGameEvent> Events);

    public interface IMagicCollapseService
    {
        PassiveMagicTickResult TickPassiveMagic(
            ItemInstance item,
            ICreatureStats wielder,
            PassiveMagicTickRequest request,
            IDefinitionStore defs,
            IValidationService validation,
            ValidationContext ctx);
    }
}
