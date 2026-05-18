using System;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Items.Combat
{
    public sealed class WeaponContactSelector : IWeaponContactSelector
    {
        private readonly IImpactResolver _weightedResolver;

        public WeaponContactSelector(IImpactResolver weightedResolver)
        {
            _weightedResolver = weightedResolver;
        }

        public EntityId Select(WeaponContactSelectionRequest request, IDefinitionStore defs)
        {
            return request.Strategy switch
            {
                WeaponContactSelectionStrategy.Forced when request.ForcedContactPartId.HasValue
                    => request.ForcedContactPartId.Value,
                WeaponContactSelectionStrategy.HitboxOverlap
                    => SelectFromHitbox(request) ?? SelectWeighted(request, defs),
                _ => SelectWeighted(request, defs),
            };
        }

        private EntityId SelectWeighted(WeaponContactSelectionRequest request, IDefinitionStore defs)
            => _weightedResolver.SelectActiveContactPart(
                request.Weapon, defs, request.ContactSelectionRoll);

        private static EntityId? SelectFromHitbox(WeaponContactSelectionRequest request)
        {
            var candidates = request.HitboxCandidates;
            if (candidates is null || candidates.Count == 0)
                return null;

            var best = candidates
                .OrderByDescending(c => c.OverlapDepth)
                .ThenBy(c => c.PartId.Value)
                .First();

            return best.PartId;
        }
    }
}
