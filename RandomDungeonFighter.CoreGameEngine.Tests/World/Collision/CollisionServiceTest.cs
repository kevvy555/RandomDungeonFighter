using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.World.Collision;

namespace RandomDungeonFighter.CoreGameEngine.Tests.World.Collision;

[TestFixture]
public sealed class CollisionServiceTest
{
    private const int Depth = 2;

    private static MonsterInstance AliveMonster(float x, float y, int dungeonIndex, double strength = 10.0)
    {
        return new MonsterInstance
        {
            X = x,
            Y = y,
            State = MonsterState.Alive,
            DepthLevel = Depth,
            DungeonIndex = dungeonIndex,
            Strength = strength,
            CollisionHalfWidth = 0.25f,
            CollisionHalfDepth = 0.2f,
            FacingAngle = 0f
        };
    }

    private static MonsterInstance DeadCorpse(float x, float y, float facingAtDeath, float liveFacing = 0f)
    {
        return new MonsterInstance
        {
            X = x,
            Y = y,
            State = MonsterState.Dead,
            IsActive = true,
            DepthLevel = Depth,
            DungeonIndex = 0,
            CollisionHalfWidth = 0.3f,
            CollisionHalfDepth = 0.25f,
            FacingAngle = liveFacing,
            DeathState = new DeathState
            {
                IsDead = true,
                FacingAngleAtDeath = facingAtDeath,
                StackHeight = 1
            }
        };
    }

    [Test]
    public void ResolvePlayerMonsterCollisions_EmptyList_DoesNotMovePlayer()
    {
        var px = 5f;
        var py = 4f;

        CollisionService.ResolvePlayerMonsterCollisions(
            ref px, ref py,
            0.3f, 0.25f, 0f, 20.0,
            new List<MonsterInstance>(),
            Depth,
            playerDungeonIndex: 1);

        Assert.That(px, Is.EqualTo(5f));
        Assert.That(py, Is.EqualTo(4f));
    }

    [Test]
    public void ResolvePlayerMonsterCollisions_DifferentInstancedDungeon_SkipsMonster()
    {
        var px = 5f;
        var py = 5f;
        var monster = AliveMonster(5f, 5f, dungeonIndex: 0, strength: 5.0);
        var monsters = new List<MonsterInstance> { monster };

        CollisionService.ResolvePlayerMonsterCollisions(
            ref px, ref py,
            0.3f, 0.25f, 0f, 30.0,
            monsters,
            Depth,
            playerDungeonIndex: 1);

        Assert.That(px, Is.EqualTo(5f));
        Assert.That(py, Is.EqualTo(5f));
        Assert.That(monster.X, Is.EqualTo(5f));
        Assert.That(monster.Y, Is.EqualTo(5f));
    }

    [Test]
    public void ResolvePlayerMonsterCollisions_SameInstancedDungeon_SeparatesOverlap()
    {
        var px = 5f;
        var py = 5f;
        var monster = AliveMonster(5f, 5f, dungeonIndex: 1, strength: 5.0);
        var monsters = new List<MonsterInstance> { monster };

        CollisionService.ResolvePlayerMonsterCollisions(
            ref px, ref py,
            0.3f, 0.25f, 0f, 30.0,
            monsters,
            Depth,
            playerDungeonIndex: 1);

        Assert.That(
            System.MathF.Sqrt((px - monster.X) * (px - monster.X) + (py - monster.Y) * (py - monster.Y)),
            Is.GreaterThan(0.01f));
    }

    [Test]
    public void ResolvePlayerMonsterCollisions_NegativeDungeonIndex_ResolvesAllDungeons()
    {
        var px = 6f;
        var py = 6f;
        var monster = AliveMonster(6f, 6f, dungeonIndex: 99, strength: 5.0);
        var monsters = new List<MonsterInstance> { monster };

        CollisionService.ResolvePlayerMonsterCollisions(
            ref px, ref py,
            0.3f, 0.25f, 0f, 30.0,
            monsters,
            Depth,
            playerDungeonIndex: -1);

        Assert.That(
            System.MathF.Sqrt((px - monster.X) * (px - monster.X) + (py - monster.Y) * (py - monster.Y)),
            Is.GreaterThan(0.01f));
    }

    [Test]
    public void ResolvePlayerCorpseCollisions_UsesFacingAngleAtDeath_ForObbIntersection()
    {
        const float corpseX = 10f;
        const float corpseY = 10f;
        const float chw = 0.5f;
        const float chd = 0.08f;
        const float phw = 0.22f;
        const float phd = 0.18f;

        float playerX = 0f;
        float playerY = 0f;
        var found = false;
        for (var ox = 0.12f; ox <= 0.35f && !found; ox += 0.02f)
        {
            for (var oy = 0.02f; oy <= 0.25f && !found; oy += 0.02f)
            {
                var px = corpseX + ox;
                var py = corpseY + oy;
                var hitAligned = ObbCollision2D.Intersects(
                    px, py, phw, phd, 0f,
                    corpseX, corpseY, chw, chd, 0f);
                var hitRotated = ObbCollision2D.Intersects(
                    px, py, phw, phd, 0f,
                    corpseX, corpseY, chw, chd, System.MathF.PI / 2f);
                if (hitAligned && !hitRotated)
                {
                    playerX = px;
                    playerY = py;
                    found = true;
                }
            }
        }

        Assert.That(found, Is.True, "Expected a player offset that intersects one corpse orientation only.");

        int StackHeight(int _, int __, int ___) => 1;

        var corpseAligned = DeadCorpse(corpseX, corpseY, 0f);
        corpseAligned.CollisionHalfWidth = chw;
        corpseAligned.CollisionHalfDepth = chd;

        var corpseRotated = DeadCorpse(corpseX, corpseY, System.MathF.PI / 2f);
        corpseRotated.CollisionHalfWidth = chw;
        corpseRotated.CollisionHalfDepth = chd;

        var aligned = CollisionService.ResolvePlayerCorpseCollisions(
            playerX, playerY, playerX - 0.5f, playerY,
            phw, phd, 0f,
            new List<MonsterInstance> { corpseAligned },
            Depth,
            StackHeight);

        var rotated = CollisionService.ResolvePlayerCorpseCollisions(
            playerX, playerY, playerX - 0.5f, playerY,
            phw, phd, 0f,
            new List<MonsterInstance> { corpseRotated },
            Depth,
            StackHeight);

        Assert.That(aligned.SpeedMultiplier, Is.EqualTo(0.4f).Within(1e-6));
        Assert.That(rotated.SpeedMultiplier, Is.EqualTo(1f).Within(1e-6));
    }

    [Test]
    public void ResolvePlayerCorpseCollisions_SingleCorpse_AppliesSpeedBump()
    {
        var corpse = DeadCorpse(3f, 3f, facingAtDeath: 0f);
        var result = CollisionService.ResolvePlayerCorpseCollisions(
            3.1f, 3f, 2.5f, 3f,
            0.25f, 0.2f, 0f,
            new List<MonsterInstance> { corpse },
            Depth,
            (_, _, _) => 1);

        Assert.That(result.Blocked, Is.False);
        Assert.That(result.SpeedMultiplier, Is.EqualTo(0.4f).Within(1e-6));
        Assert.That(result.ScaleMultiplier, Is.EqualTo(1.15f).Within(1e-6));
    }
}
