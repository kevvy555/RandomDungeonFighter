using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;

namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence.Snapshots
{
    /// <summary>
    /// Canonical host-authoritative snapshot used for PvP combat synchronization.
    /// </summary>
    public sealed record PvPCombatSnapshotDto(
        long Tick,
        CharacterSnapshotDto Attacker,
        CharacterSnapshotDto Defender,
        ItemInstanceDto AttackerItem,
        ItemInstanceDto DefenderItem,
        List<StatusEffectInstanceDto> ActiveStatuses);
}
