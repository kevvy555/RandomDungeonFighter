using RandomDungeonFighter.Core.Items.Definitions;
using RandomDungeonFighter.Core.Items.Instances;
using RandomDungeonFighter.Core.Items.Validation;

namespace RandomDungeonFighter.Core.Items.Magic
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
            CharacterInstance wielder,
            PassiveMagicTickRequest request,
            IDefinitionStore defs,
            IValidationService validation,
            ValidationContext ctx);
    }
}
