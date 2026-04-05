using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.Items.Simulation
{
    public sealed record EffectsContext(
        TriggerType Trigger,
        long Tick,
        ItemInstance SourceItem,
        ICreatureStats SourceCharacter,
        ICreatureStats TargetCharacter,

        // Deterministic selection / contact
        EntityId ContactPartId,

        // Base physical damage before effects (edge mass + leverage already applied externally)
        double BaseDamage,

        // Combat / magic inputs
        double StrikeIntensity,
        double AmplificationMagnitude,

        // Approved scaling axes (precomputed by caller or derived subsystem)
        double EdgeMass,
        double Leverage,
        double InstabilityLevel,
        double HandlingRatio,
        double ComplexityScore,
        double MaterialQuality,
        double AssemblyQuality);

    public sealed record EffectsResult(
        double DamageModifierDelta,
        IReadOnlyList<StatusEffectInstance> StatusChanges,
        double LifeforceDelta,
        double StaminaDelta,
        IReadOnlyList<IGameEvent> Events);

    public interface IEffectsEngine
    {
        EffectsResult ApplyEffects(EffectsContext ctx, IDefinitionStore defs);
    }
}
