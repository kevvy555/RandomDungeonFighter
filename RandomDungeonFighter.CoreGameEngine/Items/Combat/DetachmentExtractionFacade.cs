using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;

namespace RandomDungeonFighter.CoreGameEngine.Items.Combat
{
    public sealed record StressDetachOutcome(
        ItemInstance UpdatedWeapon,
        ItemInstance? DroppedItem);

    /// <summary>
    /// Optional helper used by combat systems: after a joint fails, you may want an actual dropped item.
    /// </summary>
    public sealed class DetachmentExtractionFacade
    {
        private readonly DetachmentExtractionService _extract;

        public DetachmentExtractionFacade(DetachmentExtractionService extract)
        {
            _extract = extract;
        }

        public StressDetachOutcome ExtractDroppedItem(ItemInstance weapon, EntityId detachedRootPartId)
        {
            var res = _extract.ExtractComponentAsNewItem(weapon, detachedRootPartId);
            return new StressDetachOutcome(res.UpdatedOriginal, res.NewDetachedItem);
        }
    }
}
