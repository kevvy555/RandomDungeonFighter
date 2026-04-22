using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;

namespace RandomDungeonFighter.CoreGameEngine.Items.Simulation
{
    /// <summary>
    /// Thin wrapper that bridges <see cref="StressSolveContext"/> into the
    /// lower-level <see cref="IStructuralStressService.ApplyImpact"/> call.
    /// Keeps the combat resolution layer decoupled from impact model details.
    /// </summary>
    public sealed class StressSolver : IStressSolver
    {
        private readonly IStructuralStressService _stress;
        private readonly IValidationService _validation;

        public StressSolver(IStructuralStressService stress, IValidationService validation)
        {
            _stress = stress;
            _validation = validation;
        }

        public StressSolveResult Solve(StressSolveContext ctx, IDefinitionStore defs)
        {
            var validationCtx = new ValidationContext(
                GameMode.PvE,
                defs.DefinitionVersion,
                defs.Limits,
                ValidationScope.Runtime);

            var wielder = ctx.Wielder;

            var request = new ImpactRequest(
                AttackerCharacterId: wielder?.CharacterId ?? EntityId.New(),
                ItemId: ctx.Item.ItemId,
                LifeforceCurrent: wielder?.LifeforceCurrent ?? 0.0,
                LifeforceMax: wielder?.LifeforceMax ?? 100.0,
                LifeforceRegenPerSecond: wielder?.LifeforceRegenPerSecond ?? 0.0,
                StrikeIntensity: ctx.ImpactSeverity,
                TargetHardnessMultiplier: 1.0,
                ContactSelectionRoll: ctx.ContactPartId.GetHashCode(),
                IsHeavyStrike: ctx.ImpactSeverity >= 0.8);

            var result = _stress.ApplyImpact(ctx.Item, request, defs, _validation, validationCtx);

            var reinforcementNeeded = false;
            var deficit = 0.0;

            if (result.Resolution.JointFailed && ctx.Item.MagicState.IsMagicDependent)
            {
                reinforcementNeeded = true;
                deficit = result.Resolution.AppliedImpactStress - result.Resolution.JointTolerance;
                if (deficit < 0) deficit = 0;
            }

            return new StressSolveResult(
                ReinforcementRequired: reinforcementNeeded,
                ReinforcementDeficit: deficit,
                Events: result.Events);
        }
    }
}
