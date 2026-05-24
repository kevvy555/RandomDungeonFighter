using Microsoft.Xna.Framework;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class DungeonTileDrawPolicyTest
{
    [Test]
    public void TryResolveMonsterDrawDepth_arena_mode_uses_zero_depth()
    {
        Assert.That(
            DungeonTileDrawPolicy.TryResolveMonsterDrawDepth(
                hasDungeonLayout: false,
                isUndergroundMode: false,
                levelIndex: null,
                dungeonIndex: null,
                out var filter),
            Is.True);
        Assert.That(filter.DepthLevel, Is.Zero);
        Assert.That(filter.DungeonIndex, Is.Zero);
    }

    [Test]
    public void TryResolveMonsterDrawDepth_underground_without_layout_fails()
    {
        Assert.That(
            DungeonTileDrawPolicy.TryResolveMonsterDrawDepth(false, true, null, null, out _),
            Is.False);
    }

    [Test]
    public void ShouldDrawAliveMonster_requires_alive_matching_depth()
    {
        Assert.That(
            DungeonTileDrawPolicy.ShouldDrawAliveMonster(
                MonsterState.Alive, 2, 1, 2, 1),
            Is.True);
        Assert.That(
            DungeonTileDrawPolicy.ShouldDrawAliveMonster(
                MonsterState.Dead, 2, 1, 2, 1),
            Is.False);
        Assert.That(
            DungeonTileDrawPolicy.ShouldDrawAliveMonster(
                MonsterState.Alive, 2, 1, 3, 1),
            Is.False);
    }

    [Test]
    public void JunctionConnectedSides_matches_renderer_wrapper()
    {
        Assert.That(
            DungeonTileDrawPolicy.JunctionConnectedSides(VoxelTileType.JunctionT, 0),
            Is.EqualTo(DungeonTileRenderer.JunctionConnectedSides(VoxelTileType.JunctionT, 0)));
    }

    [Test]
    public void AdvanceSmoothCorpseScale_moves_toward_target()
    {
        var next = DungeonTileDrawPolicy.AdvanceSmoothCorpseScale(1f, 2f, 0.5f, 1f);
        Assert.That(next, Is.EqualTo(1.5f).Within(0.001f));
    }

    [Test]
    public void ComputeChunkScreenRect_centers_drop_on_tile()
    {
        var rect = DungeonTileDrawPolicy.ComputeChunkScreenRect(new Vector2(100, 200), 3f, 4f, 32f, 16);
        Assert.That(rect.Width, Is.EqualTo(16));
        Assert.That(rect.X, Is.EqualTo(100 + (int)(3f * 32f) - 8));
        Assert.That(rect.Y, Is.EqualTo(200 + (int)(4f * 32f) - 8));
    }
}
