using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Animation.Strategies;

/// <summary>
/// Maps a <see cref="BodyPlan"/> to the ordered list of foreshortening strategies
/// that should run after base pose application.
/// </summary>
public static class ForeshorteningStrategyFactory
{
    /// <summary>
    /// Returns the foreshortening strategies for the given body plan.
    /// Each body plan defines an ordered list of strategies. Strategies that are
    /// shared across plans (torso, head, tail, wing) are reused directly.
    /// To support mixed body plans (e.g. centaur = humanoid torso + quadruped legs),
    /// compose a custom list from the individual strategy classes.
    /// </summary>
    public static IReadOnlyList<IForeshorteningStrategy> Create(BodyPlan bodyPlan)
    {
        return bodyPlan switch
        {
            BodyPlan.Humanoid => [new TorsoForeshorteningStrategy(), new HeadForeshorteningStrategy(), new ArmForeshorteningStrategy(), new LegForeshorteningStrategy(), new WingForeshorteningStrategy(), new TailForeshorteningStrategy()],
            BodyPlan.Quadruped => [new TorsoForeshorteningStrategy(), new HeadForeshorteningStrategy(), new QuadrupedLegForeshorteningStrategy(), new TailForeshorteningStrategy()],
            BodyPlan.Spider => [new TorsoForeshorteningStrategy(), new HeadForeshorteningStrategy(), new SpiderLegForeshorteningStrategy()],
            _ => []
        };
    }
}
