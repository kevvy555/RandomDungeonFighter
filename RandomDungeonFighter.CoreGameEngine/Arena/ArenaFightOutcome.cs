using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Monsters;

namespace RandomDungeonFighter.CoreGameEngine.Arena;

/// <summary>Shared arena end-condition policy; the presentation decides how to display the result.</summary>
public static class ArenaFightOutcome
{
    public static string? Evaluate(Character? player, IEnumerable<MonsterInstance>? opponents)
    {
        if (player is not null && (player.IsDead || player.Health <= 0f))
            return "DEFEAT";

        if (opponents is null)
            return null;

        return opponents.All(monster => monster.State == MonsterState.Dead || monster.IsDead)
            ? "VICTORY" : null;
    }
}
