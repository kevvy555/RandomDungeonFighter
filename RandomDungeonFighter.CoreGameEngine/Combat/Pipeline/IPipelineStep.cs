using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;

/// <summary>
/// Contract for a single step in the 9-step damage pipeline.
/// Each step reads from the target and <see cref="DamageReport"/> (previous steps' output)
/// and writes its results into the report. No side effects.
/// </summary>
public interface IPipelineStep
{
    /// <summary>
    /// Executes this pipeline step, reading from <paramref name="context"/>
    /// and writing results into <paramref name="report"/>.
    /// </summary>
    /// <param name="context">Execution context containing target, attack, and configuration.</param>
    /// <param name="report">The damage report being built up across pipeline steps.</param>
    void Execute(PipelineContext context, DamageReport report);
}

/// <summary>
/// Shared execution context passed through all pipeline steps.
/// Contains the target creature, incoming damage, configuration, and shared services.
/// </summary>
public sealed class PipelineContext
{
    /// <summary>The creature being attacked.</summary>
    public CreatureEntity Target { get; init; } = null!;

    /// <summary>The incoming damage packet.</summary>
    public DamagePacket Damage { get; init; } = null!;

    /// <summary>Pipeline step configuration (which steps to skip).</summary>
    public PipelineStepConfig Config { get; init; } = PipelineStepConfig.CombatDefault;

    /// <summary>Random number generator for hit rolls and targeting.</summary>
    public System.Random Rng { get; init; } = new();
}
