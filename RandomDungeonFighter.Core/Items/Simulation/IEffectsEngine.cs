using System.Collections.Generic;
using RandomDungeonFighter.Core.Items.Common;
using RandomDungeonFighter.Core.Items.Definitions;
using RandomDungeonFighter.Core.Items.Events;
using RandomDungeonFighter.Core.Items.Instances;

namespace RandomDungeonFighter.Core.Items.Simulation
{
    public sealed record EffectsContext(
        TriggerType Trigger,
        long Tick,
        ItemInstance SourceItem,
        CharacterInstance SourceCharacter,
        CharacterInstance TargetCharacter,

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
