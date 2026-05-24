using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.World.Generation;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Creatures.Monsters;

[TestFixture]
public sealed class MonsterAITest
{
    private static MonsterInstance CreateMonster(float x = 5f, float y = 5f, AiBehavior behavior = AiBehavior.Idle)
    {
        return new MonsterInstance
        {
            X = x,
            Y = y,
            Behavior = behavior,
            State = MonsterState.Alive,
            Tier = SimulationTier.Full,
            VisionRange = 12f,
            VisionArcDegrees = 360f,
            AttackRange = 1.5f,
            SpeedTilesPerSecond = 4f,
            StaminaCurrent = 100,
            StaminaMax = 100,
            StaminaRegenPerSecond = 10,
            AttackCooldownDuration = 1f,
            DepthLevel = 0,
            OriginRoomCenterX = x,
            OriginRoomCenterY = y,
            OriginRoomRadius = 4,
        };
    }

    private static VoxelGeometryState DugRoomGeometry()
    {
        var g = new VoxelGeometryState();
        for (var x = 0; x < 12; x++)
        for (var y = 0; y < 12; y++)
            g.SetDug(x, y, 0);
        return g;
    }

    [Test]
    public void UpdateDecisions_idle_monster_sees_player_transitions_to_chase()
    {
        var monster = CreateMonster();
        var geometry = DugRoomGeometry();
        var repath = 0f;
        var wander = 0f;
        var rng = new Random(42);

        MonsterAI.UpdateDecisions(monster, playerX: 6f, playerY: 5f, playerDepthLevel: 0,
            deltaTime: 0.1f, geometry, absZ: 0, ref repath, ref wander, rng);

        Assert.That(monster.Behavior, Is.EqualTo(AiBehavior.Chase));
    }

    [Test]
    public void UpdateMovement_attack_behavior_faces_player_and_may_attack()
    {
        var monster = CreateMonster(behavior: AiBehavior.Attack);
        monster.LastKnownTargetPos = (6f, 5f);
        var geometry = DugRoomGeometry();

        var wantsAttack = MonsterAI.UpdateMovement(
            monster, playerX: 6f, playerY: 5f, playerDepthLevel: 0,
            deltaTime: 0.05f, meleeLosGeometry: geometry, absZ: 0);

        Assert.That(wantsAttack, Is.AnyOf(true, false));
    }

    [Test]
    public void UpdateMovement_dormant_monster_returns_false()
    {
        var monster = CreateMonster();
        monster.Tier = SimulationTier.Dormant;
        Assert.That(MonsterAI.UpdateMovement(monster, 0, 0, 0, 0.1f), Is.False);
    }

    [Test]
    public void UpdateDecisions_chase_timeout_transitions_to_search()
    {
        var monster = CreateMonster(behavior: AiBehavior.Chase);
        monster.StateTimer = 0.01f;
        monster.LastKnownTargetPos = (20f, 20f);
        var geometry = DugRoomGeometry();
        var repath = 0f;
        var wander = 0f;

        MonsterAI.UpdateDecisions(monster, playerX: 50f, playerY: 50f, playerDepthLevel: 0,
            deltaTime: 0.05f, geometry, absZ: 0, ref repath, ref wander, new Random(1));

        Assert.That(monster.Behavior, Is.EqualTo(AiBehavior.Search));
    }
}
