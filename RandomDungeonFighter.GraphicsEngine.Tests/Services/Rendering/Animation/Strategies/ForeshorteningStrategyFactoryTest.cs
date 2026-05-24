using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation.Strategies;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Animation.Strategies;

[TestFixture]
public sealed class ForeshorteningStrategyFactoryTest
{
    [Test]
    public void Create_Humanoid_includes_arm_leg_head_torso_tail_wing()
    {
        var strategies = ForeshorteningStrategyFactory.Create(BodyPlan.Humanoid);
        Assert.That(strategies, Has.Count.EqualTo(6));
        Assert.That(strategies[0], Is.TypeOf<TorsoForeshorteningStrategy>());
        Assert.That(strategies[1], Is.TypeOf<HeadForeshorteningStrategy>());
        Assert.That(strategies[2], Is.TypeOf<ArmForeshorteningStrategy>());
        Assert.That(strategies.Any(s => s is LegForeshorteningStrategy), Is.True);
        Assert.That(strategies.Any(s => s is WingForeshorteningStrategy), Is.True);
        Assert.That(strategies.Any(s => s is TailForeshorteningStrategy), Is.True);
    }

    [Test]
    public void Create_Quadruped_uses_quadruped_leg_strategy()
    {
        var strategies = ForeshorteningStrategyFactory.Create(BodyPlan.Quadruped);
        Assert.That(strategies, Has.Count.EqualTo(4));
        Assert.That(strategies.Any(s => s is QuadrupedLegForeshorteningStrategy), Is.True);
        Assert.That(strategies.Any(s => s is ArmForeshorteningStrategy), Is.False);
    }

    [Test]
    public void Create_Spider_uses_spider_leg_strategy()
    {
        var strategies = ForeshorteningStrategyFactory.Create(BodyPlan.Spider);
        Assert.That(strategies, Has.Count.EqualTo(3));
        Assert.That(strategies.Any(s => s is SpiderLegForeshorteningStrategy), Is.True);
    }

    [Test]
    public void Create_UnknownPlan_ReturnsEmpty()
    {
        var strategies = ForeshorteningStrategyFactory.Create((BodyPlan)999);
        Assert.That(strategies, Is.Empty);
    }
}
