using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Injuries;

/// <summary>
/// Applies immediate gameplay reactions to injury special effects reported by the
/// damage pipeline (e.g. forced weapon drop). Stat multipliers are consumed elsewhere
/// via <see cref="InjuryEffectService.ComputeEffects"/>.
/// </summary>
public static class InjuryReactiveEffects
{
    public static bool TryApplyDropHeldFromOutcome<T>(
        IReadOnlyList<T> injuryEffectsTriggered,
        CreatureEntity victim,
        ICollection<DroppedItemEntity> droppedItemSink,
        float dropAtX,
        float dropAtY,
        int depthLevel,
        string sourceSpeciesId)
        where T : IInjurySpecialEffectView
    {
        var wantsDrop = false;
        for (var i = 0; i < injuryEffectsTriggered.Count; i++)
        {
            if (injuryEffectsTriggered[i].SpecialEffect == InjurySpecialEffectIds.DropHeldItem)
            {
                wantsDrop = true;
                break;
            }
        }

        if (!wantsDrop)
            return false;

        return TryDropFirstHeldItem(victim, droppedItemSink, dropAtX, dropAtY, depthLevel, sourceSpeciesId);
    }

    /// <summary>
    /// When <see cref="InjurySpecialEffectIds.DropHeldItem"/> is present in the outcome,
    /// releases the victim's first held item (if any) and registers a floor drop.
    /// Multiple drop effects in one outcome only release at most one item.
    /// </summary>
    public static bool TryApplyDropHeldFromOutcome<T>(
        IReadOnlyList<T> injuryEffectsTriggered,
        CreatureEntity victim,
        WorldDropService worldDropService,
        DropActorContext dropContext)
        where T : IInjurySpecialEffectView
    {
        var wantsDrop = false;
        for (var i = 0; i < injuryEffectsTriggered.Count; i++)
        {
            if (injuryEffectsTriggered[i].SpecialEffect == InjurySpecialEffectIds.DropHeldItem)
            {
                wantsDrop = true;
                break;
            }
        }

        if (!wantsDrop)
            return false;

        return TryDropFirstHeldItem(victim, worldDropService, dropContext);
    }

    /// <summary>
    /// Releases the first held item on any <see cref="Physical.Components.BodyPartType.Hand"/>
    /// and appends a <see cref="DroppedItemEntity"/> to <paramref name="droppedItemSink"/>.
    /// </summary>
    public static bool TryDropFirstHeldItem(
        CreatureEntity victim,
        ICollection<DroppedItemEntity> droppedItemSink,
        float dropAtX,
        float dropAtY,
        int depthLevel,
        string sourceSpeciesId)
    {
        var heldId = victim.MainHandItemId;
        if (!heldId.HasValue)
            return false;

        if (!victim.TryReleaseItem(heldId.Value))
            return false;

        droppedItemSink.Add(new DroppedItemEntity
        {
            X = dropAtX,
            Y = dropAtY,
            DepthLevel = depthLevel,
            ItemId = heldId.Value,
            SourceSpeciesId = sourceSpeciesId
        });
        return true;
    }

    public static bool TryDropFirstHeldItem(
        CreatureEntity victim,
        WorldDropService worldDropService,
        DropActorContext dropContext)
    {
        var heldId = victim.MainHandItemId;
        if (!heldId.HasValue)
            return false;

        if (!victim.TryReleaseItem(heldId.Value))
            return false;

        worldDropService.DropItemById(heldId.Value, dropContext);
        return true;
    }
}
