using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Combat.Swing;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Services;

/// <summary>
/// Groups the scene's player-attack and swing-animation runtime fields so they
/// can be passed and reasoned about as a single unit.
/// </summary>
internal sealed class DungeonPlayerAttackState
{
    /// <summary>Drives the visible swing arc overlay on the player sprite.</summary>
    internal SwingAnimState SwingAnim { get; } = new();

    /// <summary>Mining vs combat swing mode (key 5 cycles <see cref="PlayerSwingCatalog.CycleOrder"/>).</summary>
    internal PlayerSwingKind SelectedSwing { get; set; } = PlayerSwingCatalog.FirstInCycle;

    /// <summary>RNG used to pick random monster attack types; shared to avoid per-monster seeding overhead.</summary>
    internal System.Random MonsterSwingRng { get; } = new();

    /// <summary>Non-null while a player attack motion is executing.</summary>
    internal AttackMotionRunner? AttackRunner { get; set; }

    /// <summary>Most recent tick sample from the active attack runner (default when no runner is active).</summary>
    internal AttackMotionTickResult MotionSample { get; set; }

    /// <summary>
    /// Countdown in seconds before the player can begin a new free-roam melee swing.
    /// Decremented each frame; clamped to zero.
    /// </summary>
    internal float RecoveryRemaining { get; set; }
}
