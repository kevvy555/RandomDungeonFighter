using System;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;

namespace RandomDungeonFighter.CoreGameEngine.Items.Combat
{
    /// <summary>
    /// Computes per-joint capacity from assembly quality, material bond, and geometry.
    /// Single source of truth for stress tolerance and cascade checks.
    /// </summary>
    public sealed class JointCapacityCalculator
    {
        private readonly IMaterialAggregationService _materials;
        private readonly CombatTuning _tuning;

        public JointCapacityCalculator(IMaterialAggregationService materials, CombatTuning? tuning = null)
        {
            _materials = materials;
            _tuning = tuning ?? CombatTuning.Default;
        }

        public double ComputeCapacity(ItemInstance item, ConnectionInstance joint, IDefinitionStore defs)
        {
            if (!item.Parts.TryGetValue(joint.ParentPartId, out var parent) ||
                !item.Parts.TryGetValue(joint.ChildPartId, out var child))
            {
                return 0.0;
            }

            var pEff = _materials.AggregateForPart(parent, null, defs).Effective;
            var cEff = _materials.AggregateForPart(child, null, defs).Effective;

            var bondStrength = (pEff.StructuralStrength + cEff.StructuralStrength) * 0.5;

            var pGeo = Math.Max(0.05, Math.Abs(parent.Transform.ScaleX * parent.Transform.ScaleY));
            var cGeo = Math.Max(0.05, Math.Abs(child.Transform.ScaleX * child.Transform.ScaleY));
            var geo = (pGeo + cGeo) * 0.5;

            var avgAq = (parent.AQ + child.AQ) * 0.5;
            var aqMax = Math.Max(1.0, defs.Limits.AQMax);
            var aqNorm = Math.Clamp(avgAq / aqMax, _tuning.MinJointAqNorm, 1.0);

            var capacity = _tuning.JointCapacityScale * aqNorm * bondStrength * geo;
            capacity = Math.Max(1e-6, capacity);
            return Math.Min(capacity, defs.Limits.MaxStress);
        }

        public bool IsJointOverCapacity(
            ItemInstance item,
            ConnectionInstance joint,
            IDefinitionStore defs,
            double effectiveCapacity)
        {
            var key = Utilities.ConnectionKey.Of(joint);
            if (!item.StressState.ConnectionStress.TryGetValue(key, out var accumulated) || accumulated <= 0.0)
                return false;

            return accumulated >= effectiveCapacity;
        }
    }
}
