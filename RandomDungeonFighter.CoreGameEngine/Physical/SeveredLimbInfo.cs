using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Physical;

/// <summary>
/// Describes a body part that was just severed from a creature during combat.
/// Used to trigger limb-projectile visual effects in the rendering layer.
/// </summary>
/// <param name="PartType">The anatomical type of the severed part.</param>
/// <param name="Mass">Mass of the severed part in kg (drives projectile sprite size).</param>
/// <param name="DamageDealt">Effective damage that caused the severing (drives arc intensity).</param>
/// <param name="SpeciesId">Species identifier for per-species texture lookup in the rendering layer.</param>
public readonly record struct SeveredLimbInfo(
    BodyPartType PartType,
    double Mass,
    double DamageDealt,
    string SpeciesId = "");
