using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;

/// <summary>
/// Controls which pipeline steps are executed during damage resolution.
/// Use static factories for standard configurations.
/// </summary>
public sealed class PipelineStepConfig
{
    /// <summary>When true, the HitLocation step is skipped and <see cref="TargetPart"/> is used instead.</summary>
    public bool SkipHitLocation { get; init; }

    /// <summary>When true, the ArmourResolution step is skipped (e.g. environmental damage).</summary>
    public bool SkipArmourResolution { get; init; }

    /// <summary>
    /// Explicit target body part when <see cref="SkipHitLocation"/> is true.
    /// Required when HitLocation is skipped; ignored otherwise.
    /// </summary>
    public BodyPartComponent? TargetPart { get; init; }

    /// <summary>
    /// Standard combat configuration: all 9 pipeline steps enabled.
    /// </summary>
    public static PipelineStepConfig CombatDefault { get; } = new()
    {
        SkipHitLocation = false,
        SkipArmourResolution = false,
        TargetPart = null
    };

    /// <summary>
    /// Environmental damage configuration: skips HitLocation and ArmourResolution.
    /// Requires an explicit target part.
    /// </summary>
    public static PipelineStepConfig Environmental(BodyPartComponent targetPart) => new()
    {
        SkipHitLocation = true,
        SkipArmourResolution = true,
        TargetPart = targetPart
    };
}
