using RandomDungeonFighter.Core.Items.Common;
using RandomDungeonFighter.Core.Items.Crafting;
using RandomDungeonFighter.Core.Items.Definitions;
using RandomDungeonFighter.Core.Items.Instances;
using RandomDungeonFighter.Core.Items.Validation;

namespace RandomDungeonFighter.Core.Items.Combat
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
