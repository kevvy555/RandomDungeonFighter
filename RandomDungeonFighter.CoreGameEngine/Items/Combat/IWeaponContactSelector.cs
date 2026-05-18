using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Items.Combat
{
    public enum WeaponContactSelectionStrategy
    {
        Forced = 0,
        WeightedRandom = 1,
        HitboxOverlap = 2,
    }

    public sealed record WeaponContactSelectionRequest(
        ItemInstance Weapon,
        WeaponContactSelectionStrategy Strategy,
        int ContactSelectionRoll,
        EntityId? ForcedContactPartId = null,
        IReadOnlyList<WeaponHitboxContactCandidate>? HitboxCandidates = null);

    /// <summary>
    /// Engine-agnostic hitbox sample for melee contact (built in Graphics from melee hitboxes).
    /// </summary>
    public sealed record WeaponHitboxContactCandidate(
        EntityId PartId,
        double OverlapDepth);

    public interface IWeaponContactSelector
    {
        EntityId Select(WeaponContactSelectionRequest request, IDefinitionStore defs);
    }
}
