using System;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Body;

/// <summary>
/// Tracks the blood draining from a severed limb resting on the floor.
/// Uses exponential decay so draining starts fast and slows as the limb empties.
/// </summary>
public sealed class SeveredLimbBloodDrain
{
    /// <summary>Seconds per litre used to scale the decay constant so larger limbs drain proportionally longer.</summary>
    public const double BaseDrainSecondsPerLitre = 15.0;

    /// <summary>Volume below which the drain is considered complete (litres).</summary>
    public const double ExhaustedThresholdLitres = 0.001;

    /// <summary>Links this drain to the <see cref="WorldObjects.PlacedObject.ObjectId"/> on the floor.</summary>
    public Guid LimbObjectId { get; init; }

    /// <summary>Blood volume at the moment of severance (litres).</summary>
    public double InitialBloodLitres { get; init; }

    /// <summary>Blood remaining in the severed limb (litres). Decreases each tick.</summary>
    public double RemainingBloodLitres { get; set; }

    /// <summary>Cumulative blood that has drained out so far (litres). Drives pool area growth.</summary>
    public double TotalDrainedLitres { get; set; }

    /// <summary>World-space X position (tiles) for rendering.</summary>
    public float WorldX { get; init; }

    /// <summary>World-space Y position (tiles) for rendering.</summary>
    public float WorldY { get; init; }

    /// <summary>Dungeon depth level the limb rests on.</summary>
    public int DepthLevel { get; init; }

    /// <summary>Dungeon index the limb belongs to.</summary>
    public int DungeonIndex { get; init; }

    /// <summary>Packed RGBA blood colour (0xRRGGBBAA) for species-specific visuals.</summary>
    public uint BloodColorPacked { get; init; } = 0xFF0000FF;

    /// <summary>Species-tunable multiplier on the drain rate (default 1.0).</summary>
    public double DrainRateMultiplier { get; init; } = 1.0;

    /// <summary>True when all blood has drained out.</summary>
    public bool IsExhausted => RemainingBloodLitres <= ExhaustedThresholdLitres;

    /// <summary>
    /// Decay constant <c>k</c> chosen so ~95% of blood drains in
    /// <c>InitialBloodLitres * BaseDrainSecondsPerLitre</c> seconds.
    /// <c>e^(-3) ~ 0.05</c>, so <c>k = 3 / totalDrainTime</c>.
    /// </summary>
    public double DecayConstant
    {
        get
        {
            var totalTime = InitialBloodLitres * BaseDrainSecondsPerLitre * (1.0 / Math.Max(DrainRateMultiplier, 0.01));
            return totalTime > 0.0 ? 3.0 / totalTime : 1.0;
        }
    }
}
