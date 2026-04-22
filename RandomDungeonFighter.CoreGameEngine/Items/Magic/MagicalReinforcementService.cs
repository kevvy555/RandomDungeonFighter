using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.Items.Magic
{
    /// <summary>
    /// Implements: Magic increases tolerance (never reduces stress).
    /// If lifeforce cannot pay reinforcement cost, reinforcement fails and physical tolerance is used.
    /// No partial reinforcement.
    /// </summary>
    public sealed class MagicalReinforcementService : IMagicalReinforcementService
    {
        private readonly IMaterialAggregationService _materials;
        private readonly ILifeforceService _lifeforce;

        public MagicalReinforcementService(IMaterialAggregationService materials, ILifeforceService lifeforce)
        {
            _materials = materials;
            _lifeforce = lifeforce;
        }

        public ReinforcementDecision ReinforceJointIfNeeded(
            ItemInstance item,
            ConnectionInstance joint,
            double stressTotalOnJoint,
            double physicalTolerance,
            ICreatureStats wielder,
            IDefinitionStore defs)
        {
            var notes = new List<string>();

            if (stressTotalOnJoint <= physicalTolerance)
            {
                return new ReinforcementDecision(
                    PhysicalTolerance: physicalTolerance,
                    EffectiveTolerance: physicalTolerance,
                    ReinforcementProvided: 0.0,
                    LifeforceCost: 0.0,
                    LifeforceDrained: 0.0,
                    ReinforcementApplied: false,
                    ReinforcementFailed: false,
                    LifeforceDepleted: wielder.LifeforceCurrent <= 0.0,
                    Notes: notes);
            }

            var maxTol = physicalTolerance * defs.Limits.MaxReinforcementMultiplierPerJoint;
            var effectiveTol = Math.Min(stressTotalOnJoint, maxTol);
            var provided = Math.Max(0.0, effectiveTol - physicalTolerance);

            if (provided <= 0.0)
            {
                // Cannot reinforce beyond physical tolerance under limits.
                notes.Add("Reinforcement capped at physical tolerance due to limits.");
                return new ReinforcementDecision(
                    PhysicalTolerance: physicalTolerance,
                    EffectiveTolerance: physicalTolerance,
                    ReinforcementProvided: 0.0,
                    LifeforceCost: 0.0,
                    LifeforceDrained: 0.0,
                    ReinforcementApplied: false,
                    ReinforcementFailed: true,
                    LifeforceDepleted: wielder.LifeforceCurrent <= 0.0,
                    Notes: notes);
            }

            // Conductivity affects efficiency: higher conductivity reduces cost.
            var parent = item.Parts[joint.ParentPartId];
            var child = item.Parts[joint.ChildPartId];

            var pEff = _materials.AggregateForPart(parent, null, defs).Effective;
            var cEff = _materials.AggregateForPart(child, null, defs).Effective;

            var conductivity = Math.Max(1e-6, (pEff.MagicalConductivity + cEff.MagicalConductivity) * 0.5);
            var affinity = Math.Max(0.0, (pEff.MagicalAffinity + cEff.MagicalAffinity) * 0.5);

            // Base cost (bounded and deterministic)
            var baseCost = provided * Math.Max(0.0, defs.Limits.ReinforcementLifeforceCostPerStress);

            // Efficiency curve: conductivity helps a lot; affinity helps a little.
            var efficiency = (1.0 + (conductivity * 0.75) + (affinity * 0.25));
            var cost = baseCost / efficiency;

            if (wielder.LifeforceCurrent <= 0.0)
            {
                notes.Add("Lifeforce depleted; reinforcement cannot activate.");
                return new ReinforcementDecision(
                    PhysicalTolerance: physicalTolerance,
                    EffectiveTolerance: physicalTolerance,
                    ReinforcementProvided: 0.0,
                    LifeforceCost: cost,
                    LifeforceDrained: 0.0,
                    ReinforcementApplied: false,
                    ReinforcementFailed: true,
                    LifeforceDepleted: true,
                    Notes: notes);
            }

            if (wielder.LifeforceCurrent < cost)
            {
                // No partial reinforcement: drain remaining, fail.
                var drained = _lifeforce.Drain(wielder, wielder.LifeforceCurrent);
                notes.Add("Insufficient lifeforce; reinforcement fails (no partial reinforcement).");
                return new ReinforcementDecision(
                    PhysicalTolerance: physicalTolerance,
                    EffectiveTolerance: physicalTolerance,
                    ReinforcementProvided: 0.0,
                    LifeforceCost: cost,
                    LifeforceDrained: drained.Drained,
                    ReinforcementApplied: false,
                    ReinforcementFailed: true,
                    LifeforceDepleted: true,
                    Notes: notes);
            }

            var dres = _lifeforce.Drain(wielder, cost);
            notes.Add("Reinforcement applied; tolerance increased.");
            return new ReinforcementDecision(
                PhysicalTolerance: physicalTolerance,
                EffectiveTolerance: physicalTolerance + provided,
                ReinforcementProvided: provided,
                LifeforceCost: cost,
                LifeforceDrained: dres.Drained,
                ReinforcementApplied: true,
                ReinforcementFailed: false,
                LifeforceDepleted: dres.Depleted,
                Notes: notes);
        }
    }
}
