namespace RandomDungeonFighter.CoreGameEngine.Sound;

/// <summary>
/// Identifies a group of related sound-effect variants.
/// Each value maps to one or more WAV files that are randomly selected at playback time.
/// </summary>
public enum GameSoundId
{
    /// <summary>Door panel swinging open.</summary>
    DoorOpen,

    /// <summary>Door panel swinging closed.</summary>
    DoorClose,

    /// <summary>Player swings a melee weapon.</summary>
    PlayerSwing,

    /// <summary>Player takes damage from a monster attack.</summary>
    PlayerDamage,

    /// <summary>Player footstep on stone / dungeon floor.</summary>
    PlayerFootstep,

    /// <summary>Monster swings a melee weapon at the player.</summary>
    MonsterSwing,

    /// <summary>Monster takes damage from a player attack.</summary>
    MonsterDamage,

    /// <summary>Monster footstep on stone / dungeon floor.</summary>
    MonsterFootstep,

    /// <summary>A melee weapon connects with a target (player or monster).</summary>
    WeaponHit,

    /// <summary>A melee swing that misses all targets.</summary>
    WeaponMiss,
}
