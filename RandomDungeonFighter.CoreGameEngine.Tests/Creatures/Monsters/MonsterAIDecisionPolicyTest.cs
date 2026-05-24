using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.World.Generation;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Creatures.Monsters;

[TestFixture]
public sealed class MonsterAIDecisionPolicyTest
{
    [Test]
    public void ShouldRetreatForStamina_true_below_ten_percent()
    {
        Assert.That(MonsterAIDecisionPolicy.ShouldRetreatForStamina(5, 100), Is.True);
        Assert.That(MonsterAIDecisionPolicy.ShouldRetreatForStamina(15, 100), Is.False);
    }

    [Test]
    public void HasRecoveredStamina_true_at_sixty_percent()
    {
        Assert.That(MonsterAIDecisionPolicy.HasRecoveredStamina(59, 100), Is.False);
        Assert.That(MonsterAIDecisionPolicy.HasRecoveredStamina(61, 100), Is.True);
    }

    [Test]
    public void IsWithinAttackRange_uses_squared_distance()
    {
        Assert.That(MonsterAIDecisionPolicy.IsWithinAttackRange(0, 0, 1.5f, 0, attackRange: 2f), Is.True);
        Assert.That(MonsterAIDecisionPolicy.IsWithinAttackRange(0, 0, 2.1f, 0, attackRange: 2f), Is.False);
    }

    [Test]
    public void IsWithinVisionCone_rejects_targets_outside_arc()
    {
        var monster = new MonsterInstance { X = 0, Y = 0, FacingAngle = 0 };
        Assert.That(MonsterAIDecisionPolicy.IsWithinVisionCone(
            monster.X, monster.Y, monster.FacingAngle, targetX: 0, targetY: -5, range: 10, arcDegrees: 45), Is.True);
        Assert.That(MonsterAIDecisionPolicy.IsWithinVisionCone(
            monster.X, monster.Y, monster.FacingAngle, targetX: 5, targetY: 0, range: 10, arcDegrees: 45), Is.False);
    }

    [Test]
    public void IsAllyBlocking_true_when_ally_on_line_to_player()
    {
        var attacker = new MonsterInstance { X = 0, Y = 0, DepthLevel = 0, DungeonIndex = 0, State = MonsterState.Alive };
        var blocker = new MonsterInstance { X = 1, Y = 0, DepthLevel = 0, DungeonIndex = 0, State = MonsterState.Alive };
        IReadOnlyList<MonsterInstance> all = [attacker, blocker];

        Assert.That(MonsterAIDecisionPolicy.IsAllyBlocking(attacker, playerX: 3, playerY: 0, all), Is.True);
    }

    [Test]
    public void IsLosBlocked_true_when_wall_between_points()
    {
        var geometry = new VoxelGeometryState();
        for (var x = 0; x <= 3; x++)
            geometry.SetDug(x, 0, 0);

        Assert.That(MonsterAIDecisionPolicy.IsLosBlocked(
            0.5f, 0.5f, 3.5f, 0.5f, geometry, absZ: 0,
            isExtraBlocked: (x, y) => x == 2 && y == 0), Is.True);
        Assert.That(MonsterAIDecisionPolicy.IsLosBlocked(0.5f, 0.5f, 1.5f, 0.5f, geometry, absZ: 0), Is.False);
    }

    [Test]
    public void NormalizeAngle_and_LerpAngle_use_shortest_arc()
    {
        var normalized = MonsterAIDecisionPolicy.NormalizeAngle(MathF.PI * 3);
        Assert.That(normalized, Is.EqualTo(MathF.PI).Within(1e-5f));

        var lerped = MonsterAIDecisionPolicy.LerpAngle(0, MathF.PI / 2, maxDeltaRadians: 0.1f);
        Assert.That(lerped, Is.EqualTo(0.1f).Within(1e-5f));
    }
}
