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

    /// <summary>
    /// Species severance bleed stored on the part (litres/sec); same value as
    /// <see cref="Physical.Components.BodyPartComponent.AppliedSeveranceBleedLitresPerSec"/>. Zero if none.
    /// </summary>
    public double BleedRateApplied { get; init; }

    /// <summary>The placed object created for the severed limb on the floor.</summary>
    public PlacedObject? CreatedPlacedObject { get; init; }

    /// <summary>Blood volume removed from the creature when this limb was severed (litres).</summary>
    public double BloodVolumeRemovedLitres { get; init; }

    /// <summary>Packed RGBA blood colour of the creature at severance time.</summary>
    public uint BloodColorPacked { get; init; } = 0xFF0000FF;

    /// <summary>
    /// Bridges the pipeline's <see cref="SeveranceReport"/> to the rendering layer's
    /// <see cref="SeveredLimbInfo"/> record for limb-projectile VFX.
    /// </summary>
    /// <param name="damageDealt">Effective damage that caused the severing (drives arc intensity).</param>
    /// <param name="speciesId">Species identifier for per-species texture lookup.</param>
    public SeveredLimbInfo ToSeveredLimbInfo(double damageDealt, string speciesId = "") =>
        new(SeveredPart.PartType, SeveredPart.Mass, damageDealt, speciesId,
            BloodVolumeRemovedLitres, BloodColorPacked);
}
