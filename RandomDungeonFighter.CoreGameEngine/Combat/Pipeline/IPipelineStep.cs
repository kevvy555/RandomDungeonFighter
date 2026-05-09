using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;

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

    /// <summary>
    /// Item storage for looking up equipped armour items during armour resolution.
    /// <see langword="null"/> when item storage is not available (unit tests, environmental damage).
    /// </summary>
    public ItemStorageService? ItemStorage { get; init; }

    /// <summary>
    /// Signature keys of injury effects that were already active on the target <em>before</em>
    /// this hit's wound was applied. Populated by <see cref="DamagePipelineService"/> before
    /// any steps run so that <see cref="Steps.InjuryEffectStep"/> can report only
    /// the effects newly triggered by this hit.
    /// </summary>
    public HashSet<string> PreHitEffectKeys { get; init; } = new();

    /// <summary>
    /// ComponentIds of organs that were already at OrganHealth &lt;= 0 <em>before</em>
    /// this hit's wound was applied. Populated by <see cref="DamagePipelineService"/> before
    /// any steps run so that <see cref="Steps.BleedStep"/> only adds destruction bleed for
    /// organs that are <em>newly</em> destroyed by this hit.
    /// </summary>
    public HashSet<System.Guid> PreHitDestroyedOrganIds { get; init; } = new();

    /// <summary>
    /// The total active bleed rate of the hit body part <em>before</em> this hit's wound
    /// was applied. Populated by <see cref="DamagePipelineService"/> before any steps run
    /// so that <see cref="Steps.BleedStep"/> can compute a true per-hit delta.
    /// </summary>
    public double PreHitPartBleedRate { get; set; }
}
