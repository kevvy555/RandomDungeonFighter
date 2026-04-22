using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Events;

namespace RandomDungeonFighter.CoreGameEngine.Combat
{
    /// <summary>
    /// Categorizes the type of damageable target for combat resolution branching.
    /// </summary>
    public enum DamageableKind
    {
        Tile,
        Character,
        DroppedItem,
        WorldEntity
    }

    /// <summary>
    /// Damage request issued by the combat resolution layer against any <see cref="IDamageable"/> target.
    /// </summary>
    public sealed record DamageRequest(
        EntityId AttackerId,
        EntityId TargetId,
        DamageableKind TargetKind,
        double RawDamage,
        double StrikeIntensity,
        double WeaponSurfaceHardness);

    /// <summary>
    /// Result of applying damage to a target through <see cref="IDamageable"/>.
    /// </summary>
    public sealed record DamageResult(
        EntityId TargetId,
        DamageableKind TargetKind,
        double DamageDealt,
        double HealthBefore,
        double HealthAfter,
        bool TargetDestroyed,
        IReadOnlyList<IGameEvent> Events);
}
