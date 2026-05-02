using System.Collections.Generic;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat.Height;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat.Height;

[TestFixture]
public sealed class AttackVerticalRangeCalculatorTest
{
    [Test]
    public void IntervalsOverlap_touching_edges_true()
    {
        Assert.That(AttackVerticalRangeCalculator.IntervalsOverlap(0f, 1f, 1f, 2f), Is.True);
    }

    [Test]
    public void IntervalsOverlap_separated_false()
    {
        Assert.That(AttackVerticalRangeCalculator.IntervalsOverlap(0f, 1f, 1.1f, 2f), Is.False);
    }

    [Test]
    public void ComputeAttackVerticalIntervalMetres_neutral_overlaps_body()
    {
        var profile = new CreatureHeightProfile(0f, 1.7f, new Dictionary<EntityId, (float MinMetres, float MaxMetres)>());
        var (aMin, aMax) = AttackVerticalRangeCalculator.ComputeAttackVerticalIntervalMetres(
            profile, 0.5f, AttackHeightAim.Neutral, PostureModifier.Neutral);
        Assert.That(AttackVerticalRangeCalculator.IntervalsOverlap(aMin, aMax, profile.BodyMinMetres, profile.BodyMaxMetres), Is.True);
    }
}
