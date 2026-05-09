using System;

using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
namespace RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;

public sealed class RunEndPolicyResolver : IRunEndPolicyResolver
{
    private static readonly IRunEndPolicy CampaignPolicy = new CampaignRunEndPolicy();
    private static readonly IRunEndPolicy ArenaPolicy = new ArenaRunEndPolicy();

    public IRunEndPolicy Resolve(GameRunMode runMode)
    {
        return runMode switch
        {
            GameRunMode.Campaign => CampaignPolicy,
            GameRunMode.Arena => ArenaPolicy,
            _ => throw new ArgumentOutOfRangeException(nameof(runMode), runMode, "Unsupported run mode.")
        };
    }
}