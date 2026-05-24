using Microsoft.Xna.Framework;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class MonsterRendererTest
{
    [Test]
    public void Update_with_empty_monster_list_does_not_throw()
    {
        var renderer = new MonsterRenderer();
        Assert.DoesNotThrow(() => renderer.Update(0.016f, Array.Empty<MonsterInstance>()));
    }

    [TestCase(0f, 1f, 0f)]
    [TestCase(0.5f, 1f, 0f)]
    public void ComputeLegacySwingRotation_matches_policy(float timer, float duration, float expectedNearZero)
    {
        var rot = MonsterPresentationPolicy.ComputeLegacySwingRotation(timer, duration);
        Assert.That(rot, Is.EqualTo(expectedNearZero).Within(0.01f));
    }

    [TestCase(AiBehavior.Attack, 5, 0, false)]
    [TestCase(AiBehavior.Wander, 5, 2, true)]
    [TestCase(AiBehavior.Wander, null, 0, false)]
    public void IsMonsterVisuallyMoving_matches_update_gate(
        AiBehavior behavior, int? pathLen, int pathIndex, bool expected)
    {
        Assert.That(
            MonsterPresentationPolicy.IsMonsterVisuallyMoving(behavior, pathLen, pathIndex),
            Is.EqualTo(expected));
    }

    [Test]
    public void ResolveHeldItemHandSides_falls_back_to_first_hand()
    {
        var hand = new BodyPartComponent(EntityId.New(), new DefinitionId("hand"), BodyPartType.Hand, 0.1f, 0.1f, 0.05f)
        {
            SideIndex = 2
        };

        var sides = MonsterPresentationPolicy.ResolveHeldItemHandSides(null, new[] { hand });
        Assert.That(sides, Is.EqualTo(new[] { 2 }));
    }
}
