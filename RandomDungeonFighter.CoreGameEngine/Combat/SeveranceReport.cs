using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Physical;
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

    /// <summary>Original worn component references removed by the severance cascade.</summary>
    public List<Physical.Equipment.WornItemEntry> DetachedWornItems { get; init; } = new();

    /// <summary>Bleed rate spike magnitude applied. Zero if species has no bleed for this part.</summary>
    public double BleedRateApplied { get; init; }

    /// <summary>The placed object created for the severed limb on the floor.</summary>
    public PlacedObject? CreatedPlacedObject { get; init; }

    // A report is an accepted domain outcome. Re-delivery must not spawn a second
    // limb even after the first has been picked up or moved out of this body.
    internal bool PhysicalConsequencesApplied {get;set;}

    /// <summary>
    /// Bridges the pipeline's <see cref="SeveranceReport"/> to the rendering layer's
    /// <see cref="SeveredLimbInfo"/> record for limb-projectile VFX.
    /// </summary>
    /// <param name="damageDealt">Effective damage that caused the severing (drives arc intensity).</param>
    /// <param name="speciesId">Species identifier for per-species texture lookup.</param>
    public SeveredLimbInfo ToSeveredLimbInfo(double damageDealt, string speciesId = "") =>
        new(SeveredPart.PartType, SeveredPart.Mass, damageDealt, speciesId);
}
