using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using Stride.Core.Mathematics;
using Stride.Engine;
using Stride.Rendering.Colors;
using Stride.Rendering.Lights;

namespace RandomDungeonFighter.Stride3D.Rendering;

/// <summary>
/// Creates point light entities at room centres and junction centres for
/// atmospheric dungeon lighting. Lights are positioned at Y = 2.5 (near
/// the ceiling, below <see cref="DungeonMeshBuilder"/> WallHeight of 3).
/// </summary>
public static class DungeonLightPlacer
{
    private const float LightY = 2.5f;

    /// <summary>
    /// Creates point lights for all rooms and junctions visible at the given level.
    /// Multiple dungeons sharing the same AbsZ are all included.
    /// </summary>
    public static List<Entity> CreateLightsForLevel(
        SphereDungeonLayout layout,
        int levelListIndex,
        long centerSegX, long centerSegY, int segSize)
    {
        var lights = new List<Entity>();
        if (levelListIndex < 0 || levelListIndex >= layout.Levels.Count)
            return lights;

        var targetAbsZ = layout.Levels[levelListIndex].AbsZ;

        // Collect all (LevelIndex, DungeonIndex) pairs at this AbsZ
        var matchingLevels = new List<(int LevelIndex, int DungeonIndex)>();
        foreach (var lvl in layout.Levels)
        {
            if (lvl.AbsZ == targetAbsZ)
                matchingLevels.Add((lvl.Index, lvl.DungeonIndex));
        }

        // Room lights — warm orange glow, intensity scales with radius
        foreach (var room in layout.Rooms)
        {
            var match = false;
            foreach (var (li, di) in matchingLevels)
            {
                if (room.LevelIndex == li && room.DungeonIndex == di)
                {
                    match = true;
                    break;
                }
            }
            if (!match) continue;

            var x = (float)(room.CenterAbsX - centerSegX * segSize);
            var z = (float)(room.CenterAbsY - centerSegY * segSize);
            var radius = Math.Max(room.RadiusTiles, 3);

            var entity = new Entity($"RoomLight_{room.CenterAbsX}_{room.CenterAbsY}");
            entity.Transform.Position = new Vector3(x, LightY, z);
            entity.Add(new LightComponent
            {
                Type = new LightPoint
                {
                    Color = new ColorRgbProvider(new Color3(1f, 0.85f, 0.6f)),
                    Radius = radius * 2.5f,
                },
                Intensity = 1.5f + radius * 0.15f,
            });
            lights.Add(entity);
        }

        // Junction lights — cooler, dimmer; entrance junctions are brighter
        foreach (var junction in layout.Junctions)
        {
            var match = false;
            foreach (var (li, di) in matchingLevels)
            {
                if (junction.LevelIndex == li && junction.DungeonIndex == di)
                {
                    match = true;
                    break;
                }
            }
            if (!match) continue;

            var x = (float)(junction.CenterAbsX - centerSegX * segSize);
            var z = (float)(junction.CenterAbsY - centerSegY * segSize);
            var isEntrance = junction.Type == JunctionType.DungeonEntranceStairs;

            var entity = new Entity($"JunctionLight_{junction.CenterAbsX}_{junction.CenterAbsY}");
            entity.Transform.Position = new Vector3(x, LightY, z);
            entity.Add(new LightComponent
            {
                Type = new LightPoint
                {
                    Color = new ColorRgbProvider(isEntrance
                        ? new Color3(1f, 0.95f, 0.8f)
                        : new Color3(0.8f, 0.85f, 1f)),
                    Radius = isEntrance ? 20f : junction.Size * 3f,
                },
                Intensity = isEntrance ? 3f : 1f,
            });
            lights.Add(entity);
        }

        return lights;
    }

    /// <summary>
    /// Creates a torch point light to attach as a child of the player entity.
    /// </summary>
    public static Entity CreatePlayerTorch()
    {
        var torch = new Entity("PlayerTorch");
        torch.Transform.Position = new Vector3(0, 0.5f, 0);
        torch.Add(new LightComponent
        {
            Type = new LightPoint
            {
                Color = new ColorRgbProvider(new Color3(1f, 0.9f, 0.7f)),
                Radius = 18f,
            },
            Intensity = 3f,
        });
        return torch;
    }
}
