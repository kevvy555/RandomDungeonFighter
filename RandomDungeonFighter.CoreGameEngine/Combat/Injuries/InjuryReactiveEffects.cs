using System;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Injuries;

/// <summary>
/// Applies immediate gameplay reactions to injury special effects reported by the
/// damage pipeline (e.g. forced weapon drop). Stat multipliers are consumed elsewhere
/// via <see cref="InjuryEffectService.ComputeEffects"/>.
/// </summary>
public static class InjuryReactiveEffects
{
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

        var drop = worldDropService.DropItemById(heldId.Value, dropContext);
        drop.Rotation = Random.Shared.NextSingle() * MathF.PI * 2f;
        return true;
    }
}
