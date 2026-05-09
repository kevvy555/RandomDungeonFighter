using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.Stride3D.Rendering;
using Stride.Core.Mathematics;
using Stride.Engine;
using Stride.Input;

namespace RandomDungeonFighter.Stride3D.Scenes;

/// <summary>
/// Handles dungeon level transitions via PageUp/PageDown keys.
/// On level change: removes old meshes, bakes the new Z-slice across all segments,
/// builds new meshes, swaps the collision map, and teleports the player to stairs
/// (or first walkable tile).
/// </summary>
public sealed class LevelTransitionScript : SyncScript
{
    private SphereRegionShape _sphere = null!;
    private CelestialBodyState _digState = null!;
    private SphereDungeonLayout _layout = null!;
    private int _segSize;
    private SegmentWorld _world = null!;
    private Entity _playerEntity = null!;
    private readonly List<Entity> _meshEntities = [];
    private int _currentLevelIndex;

    /// <summary>
    /// Initialises the script with all dungeon state needed for level transitions.
    /// Called once by <see cref="DungeonBootstrap"/> after initial setup.
    /// </summary>
    public void Init(
        SphereRegionShape sphere,
        CelestialBodyState digState,
        SphereDungeonLayout layout,
        int segSize,
        SegmentWorld world,
        Entity playerEntity,
        IEnumerable<Entity> initialMeshEntities,
        int startLevelIndex)
    {
        _sphere = sphere;
        _digState = digState;
        _layout = layout;
        _segSize = segSize;
        _world = world;
        _playerEntity = playerEntity;
        _meshEntities.AddRange(initialMeshEntities);
        _currentLevelIndex = startLevelIndex;
    }

    public override void Update()
    {
        // PageDown = deeper (higher index), PageUp = shallower (lower index)
        if (Input.IsKeyPressed(Keys.PageDown) && _currentLevelIndex + 1 < _layout.Levels.Count)
            ChangeLevel(_currentLevelIndex + 1);
        else if (Input.IsKeyPressed(Keys.PageUp) && _currentLevelIndex > 0)
            ChangeLevel(_currentLevelIndex - 1);
    }

    private void ChangeLevel(int newIndex)
    {
        _currentLevelIndex = newIndex;
        var level = _layout.Levels[_currentLevelIndex];
        var rootScene = SceneSystem.SceneInstance.RootScene;

        // Remove old mesh entities
        foreach (var entity in _meshEntities)
            rootScene.Entities.Remove(entity);
        _meshEntities.Clear();

        // Determine segments at new level
        var absZ = level.AbsZ;
        var segZ = (long)Math.Floor(level.WorldZ);
        var centerSegX = (long)Math.Floor(_sphere.CenterX);
        var centerSegY = (long)Math.Floor(_sphere.CenterY);

        var segmentsAtLevel = new List<SegmentAddress>();
        foreach (var seg in _layout.AllocatedSegments)
        {
            if (seg.SegZ == segZ)
                segmentsAtLevel.Add(seg);
        }
        if (segmentsAtLevel.Count == 0)
            segmentsAtLevel.Add(new SegmentAddress(centerSegX, centerSegY, segZ));

        // Bake and build meshes
        DensityMap? playerMap = null;
        foreach (var seg in segmentsAtLevel)
        {
            var segMap = new DensityMap(_segSize, _segSize);
            ZSliceBaker.Bake(_sphere, _digState, seg.SegX, seg.SegY, absZ, _segSize, segMap);

            var segEntity = DungeonMeshBuilder.Build(segMap, GraphicsDevice, rootScene);
            segEntity.Transform.Position = new Vector3(
                (seg.SegX - centerSegX) * _segSize, 0,
                (seg.SegY - centerSegY) * _segSize);
            rootScene.Entities.Add(segEntity);
            _meshEntities.Add(segEntity);

            if (seg.SegX == centerSegX && seg.SegY == centerSegY)
                playerMap = segMap;
        }

        playerMap ??= new DensityMap(_segSize, _segSize);

        // Point lights at rooms and junctions for the new level
        var lightEntities = DungeonLightPlacer.CreateLightsForLevel(
            _layout, _currentLevelIndex, centerSegX, centerSegY, _segSize);
        foreach (var le in lightEntities)
        {
            rootScene.Entities.Add(le);
            _meshEntities.Add(le);
        }

        // Find spawn: prefer stairs on this level, fall back to first walkable tile
        var stairsPos = _digState.FindFirstStairsAtZ(absZ);
        float spawnX, spawnY;
        if (stairsPos.HasValue)
        {
            spawnX = (stairsPos.Value.X - centerSegX * _segSize) + 0.5f;
            spawnY = (stairsPos.Value.Y - centerSegY * _segSize) + 0.5f;
        }
        else
        {
            var sp = SpawnFinder.FindFirstFloor(playerMap);
            spawnX = sp.X + 0.5f;
            spawnY = sp.Y + 0.5f;
        }

        // Swap collision map and teleport player
        _world.SwapMap(playerMap);
        _world.Player.X = spawnX;
        _world.Player.Y = spawnY;
        _playerEntity.Transform.Position = new Vector3(spawnX, 1.5f, spawnY);

        // Update window title with current level
        Game.Window.Title = $"Random Dungeon Fighter 3D \u2014 Level {_currentLevelIndex + 1} of {_layout.Levels.Count}";
    }
}
