using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Monsters;

namespace RandomDungeonFighter.CoreGameEngine.Arena;

/// <summary>Single terminal outcome for a temporary physical fight.</summary>
public sealed class ArenaFightLifecycle(ArenaConfig config,Character player,IReadOnlyList<MonsterInstance> opponents)
{
    public ArenaConfig Config {get;}=config;
    public string? Outcome {get;private set;}
    public string? Evaluate()
    {
        Outcome??=ArenaFightOutcome.Evaluate(player,opponents);
        return Outcome;
    }
    public string Abandon()=>Outcome??="ABANDONED";
    public ArenaConfig NextConfig()=>Config.SeedMode==ArenaSeedMode.Increment
        ?Config with {Seed=unchecked(Config.Seed+1)}:Config;
}
