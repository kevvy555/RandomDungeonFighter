using System;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat;

[TestFixture]
public sealed class AttackMotionFoundationTest
{
    [Test]
    public void MonsterAttackPicker_DefaultWeights_EventuallyReturnsEachAttack()
    {
        var rng = new Random(42);
        var gotF = false;
        var gotS = false;
        var gotW = false;
        for (var i = 0; i < 800; i++)
        {
            var id = MonsterAttackPicker.Pick(rng, MonsterAttackPicker.DefaultEntries);
            gotF |= id == AttackId.Forward;
            gotS |= id == AttackId.Side;
            gotW |= id == AttackId.Whirl;
        }

        Assert.That(gotF && gotS && gotW, Is.True);
    }

    [Test]
    public void MonsterAttackPicker_EmptyEntries_returns_Forward()
    {
        var rng = new Random(1);
        var id = MonsterAttackPicker.Pick(rng, ReadOnlySpan<MonsterAttackPicker.Entry>.Empty);
        Assert.That(id, Is.EqualTo(AttackId.Forward));
    }

    [Test]
    public void AttackMotionRunner_forward_emits_at_least_one_resolve()
    {
        var script = AttackMotionScripts.Forward;
        var r = new AttackMotionRunner(script, 1f, 0f, 0f, 0f);
        var resolves = 0;
        while (!r.Completed)
        {
            var t = r.Tick(0.05f);
            if (t.ShouldResolveHits)
                resolves++;
        }

        Assert.That(resolves, Is.EqualTo(1));
    }

}
