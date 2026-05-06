using System;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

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