using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Value object capturing all outcomes of a severance cascade.
/// Consumed by <see cref="CombatOutcomeProcessor"/> for side effects
/// and UI event consolidation.
/// </summary>
public sealed class SeveranceReport
{
    /// <summary>The body part that was severed.</summary>
    public BodyPartComponent SeveredPart { get; init; } = null!;

    /// <summary>Organs destroyed during the severance cascade.</summary>
    public List<OrganDestroyedEntry> OrgansDestroyed { get; init; } = new();

    /// <summary>Armour items converted to scrap on the severed limb.</summary>
    public List<ScrapEntry> WornItemsAsScrap { get; init; } = new();

    /// <summary>Non-armour items that survived severance intact.</summary>
    public List<WornItemSurvivedEntry> SurvivingItems { get; init; } = new();

    /// <summary>Bleed rate spike magnitude applied. Zero if species has no bleed for this part.</summary>
    public double BleedRateApplied { get; init; }

    /// <summary>The placed object created for the severed limb on the floor.</summary>
    public PlacedObject? CreatedPlacedObject { get; init; }
}
