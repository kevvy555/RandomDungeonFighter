using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Combat
{
    /// <summary>
    /// Universal contract for anything that can be attacked: tiles (mining), characters (monsters/players),
    /// dropped items on the ground, etc. The combat resolution layer uses this to determine impact results
    /// without knowing what the specific target is.
    /// </summary>
    public interface IDamageable
    {
        /// <summary>Stable identifier for this target.</summary>
        EntityId DamageableId { get; }

        /// <summary>
        /// Surface hardness that the attacker's weapon strikes against.
        /// Derived from material StructuralStrength (design decision D3).
        /// Higher hardness = more wear on the attacker's weapon.
        /// </summary>
        double SurfaceHardness { get; }

        /// <summary>
        /// Current health / hit-points remaining. Semantics vary by type:
        /// tiles use durability, characters use HP, dropped items use overall condition.
        /// </summary>
        double CurrentHealth { get; }

        /// <summary>Maximum health for this target.</summary>
        double MaxHealth { get; }

        /// <summary>Whether this target can currently receive damage.</summary>
        bool IsTargetable { get; }

        /// <summary>
        /// Apply raw damage after combat resolution. Returns the actual damage dealt
        /// (may be less than requested if the target dies mid-hit).
        /// Implementors are responsible for updating their own state.
        /// </summary>
        double ApplyDamage(double amount);

        /// <summary>
        /// Apply damage using a structured <see cref="DamagePacket"/> that carries attacker context,
        /// weapon properties, and strike metadata. Returns the actual damage dealt.
        /// <para>Default implementation delegates to <see cref="ApplyDamage(double)"/> for backward compatibility.
        /// Targets that need full pipeline context should override this.</para>
        /// </summary>
        double ApplyDamage(DamagePacket packet) => ApplyDamage(packet.RawDamage);

        /// <summary>
        /// The kind of damageable target, used for combat log categorization
        /// and any type-specific branching in the resolution layer.
        /// </summary>
        DamageableKind Kind { get; }
    }
}
