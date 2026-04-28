using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Physical;

/// <summary>
/// Describes a body part that was just severed from a creature during combat.
/// Used to trigger limb-projectile visual effects and blood drain in the rendering layer.
/// </summary>
/// <param name="PartType">The anatomical type of the severed part.</param>
/// <param name="Mass">Mass of the severed part in kg (drives projectile sprite size).</param>
/// <param name="DamageDealt">Effective damage that caused the severing (drives arc intensity).</param>
/// <param name="SpeciesId">Species identifier for per-species texture lookup in the rendering layer.</param>
/// <param name="BloodVolumeLitres">Blood contained in the severed limb (litres), drives drain effect duration and pool size.</param>
/// <param name="BloodColorPacked">Packed RGBA colour of the blood (0xRRGGBBAA) for species-specific drain visuals.</param>
public readonly record struct SeveredLimbInfo(
    BodyPartType PartType,
    double Mass,
    double DamageDealt,
    string SpeciesId = "",
    double BloodVolumeLitres = 0.0,
    uint BloodColorPacked = 0xFF0000FF);
