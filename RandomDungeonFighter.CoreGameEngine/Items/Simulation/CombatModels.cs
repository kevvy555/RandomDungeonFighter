using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.Items.Simulation
{
    public sealed record HostRandomness(
        EntityId SelectedContactPartId,
        double TargetResistanceRoll01);

    // ── Character-vs-Character context (existing) ──────────────────────

    public sealed record AttackContext(
        GameMode Mode,
        long Tick,
        ICreatureStats Attacker,
        ICreatureStats Defender,
        ItemInstance AttackerWeapon,
        IReadOnlyList<ItemInstance> DefenderArmor,
        double StrikeIntensity,
        HostRandomness? HostRandomness);

    public sealed record DamageBreakdown(
        double Physical,
        double Amplification,
        double Effects,
        double Total);

    public sealed record AttackResult(
        DamageBreakdown Damage,
        IReadOnlyList<StatusEffectInstance> StatusAppliedOrUpdated,
        IReadOnlyList<IGameEvent> Events,
        ICreatureStats UpdatedAttacker,
        ICreatureStats UpdatedDefender,
        ItemInstance UpdatedWeapon,
        IReadOnlyList<ItemInstance> UpdatedDefenderArmor,
        bool DefenderDefeated);

    // ── Universal target context (Phase 3 — IDamageable) ───────────────

    /// <summary>
    /// Attack context that targets any <see cref="IDamageable"/> entity
    /// (tile, character, dropped item, etc.) instead of requiring a full
    /// CharacterInstance defender.
    /// </summary>
    public sealed record UniversalAttackContext(
        GameMode Mode,
        long Tick,
        ICreatureStats Attacker,
        IDamageable Target,
        ItemInstance AttackerWeapon,
        double StrikeIntensity,
        HostRandomness? HostRandomness);

    /// <summary>
    /// Result of a universal attack against any <see cref="IDamageable"/> target.
    /// </summary>
    public sealed record UniversalAttackResult(
        DamageBreakdown Damage,
        IReadOnlyList<IGameEvent> Events,
        ICreatureStats UpdatedAttacker,
        ItemInstance UpdatedWeapon,
        bool TargetDestroyed);
}
