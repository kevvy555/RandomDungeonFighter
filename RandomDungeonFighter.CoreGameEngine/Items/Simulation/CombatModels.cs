using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Items.Simulation
{
    public sealed record HostRandomness(
        EntityId SelectedContactPartId,
        double TargetResistanceRoll01);

    public sealed record AttackContext(
        GameMode Mode,
        long Tick,
        CharacterInstance Attacker,
        CharacterInstance Defender,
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
        CharacterInstance UpdatedAttacker,
        CharacterInstance UpdatedDefender,
        ItemInstance UpdatedWeapon,
        IReadOnlyList<ItemInstance> UpdatedDefenderArmor,
        bool DefenderDefeated);
}
