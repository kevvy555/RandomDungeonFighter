using System;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.GraphicsEngine.Services.World;

/// <summary>
/// Wires <see cref="FloorDropScatterResolver"/> to segment walkability for <see cref="WorldDropService"/>.
/// </summary>
internal static class FloorDropScatterBridge
{
    public static Func<float, float, int, int, (float X, float Y)> Create(GameSessionController session)
    {
        ArgumentNullException.ThrowIfNull(session);
        var rng = new Random();
        var world = session.World;
        var segSize = session.Session.Config.SegmentSizeTiles;

        return (originX, originY, _, _) =>
        {
            var seg = world.Player.Position.Segment;
            return FloorDropScatterResolver.ScatterAroundOrigin(
                rng,
                originX,
                originY,
                (wx, wy) =>
                {
                    var localX = wx - seg.SegX * segSize;
                    var localY = wy - seg.SegY * segSize;
                    return world.IsWalkable(localX, localY);
                });
        };
    }
}
