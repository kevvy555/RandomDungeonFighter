using RandomDungeonFighter.CoreGameEngine.DungeonGen.Generation;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Layout;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Objectives;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;

/// <summary>
/// Orchestrates every step required to go from a <see cref="GameStartRequest"/>
/// (pure data assembled by the UI) to a fully initialised <see cref="GameSession"/>
/// ready for gameplay.  Each step is a named method so the pipeline reads as a
/// linear, easily understood sequence.
/// </summary>
public sealed class GameStartPipeline
{
    private readonly CharacterService _characterService;

    public GameStartPipeline(CharacterService characterService)
    {
        _characterService = characterService ?? throw new ArgumentNullException(nameof(characterService));
    }

    /// <summary>
    /// Runs the full game-start pipeline: pre-game loading followed by world generation.
    /// Returns a ready-to-play <see cref="GameSession"/>.
    /// </summary>
    public async Task<GameSession> ExecuteAsync(GameStartRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        // -- Pre-game loading --
        await LoadItems();
        await LoadCharacter(request.CharacterId);

        // -- World generation --
        var config = request.Config;
        var spatial = CreateSpatialManager(config);

        var bodyShapes = CelestialBodyDefinitions.BuildShapes(
            config.Seed, config.CelestialBodyName, request.MinPlanetSize, request.MaxPlanetSize);

        var (galaxy, solarSystem, bodies) = BuildRegionHierarchy(config, spatial, bodyShapes);
        RegisterContentProviders(spatial, config);

        var spawnAddress = ActivateSpawnSegment(spatial);

        var (digStates, allScenarios) = GenerateDungeonsAndScenarios(bodies, config);

        PreloadNeighbours(spatial, spawnAddress);

        var content = LoadSpawnSegment(spatial, spawnAddress);
        SetPlayerSpawnPosition(content, config);

        var session = AssembleSession(request.CharacterId, config, request.RunMode, content, spatial, digStates, allScenarios);

        return session;
    }

    // -- Step 1: Load Items --

    private async Task LoadItems()
    {
        await _characterService.ItemStorage.LoadAsync();
    }

    // -- Step 2: Load Character --

    private async Task LoadCharacter(EntityId characterId)
    {
        var all = await _characterService.GetAllAsync();
        var character = all.FirstOrDefault(c => c.Id == characterId);
        if (character is not null)
            _characterService.SetCurrentCharacter(character);
    }

    // -- Step 3: Create Spatial Manager --

    private static SpatialManager CreateSpatialManager(SessionConfig config)
    {
        var spatial = new SpatialManager(config.Seed)
        {
            SegmentSizeTiles = config.SegmentSizeTiles
        };
        return spatial;
    }

    // -- Step 4+5: Build Region Hierarchy --

    private static (Region Galaxy, Region SolarSystem, List<Region> Bodies) BuildRegionHierarchy(
        SessionConfig config,
        SpatialManager spatial,
        List<(string Name, SphereRegionShape Shape, Guid SeedId)> bodyShapes)
    {
        var allBounds = new List<RegionBounds>(bodyShapes.Count);
        foreach (var (_, shape, _) in bodyShapes)
            allBounds.Add(shape.BoundingBox);

        var systemBounds = allBounds[0];
        for (var i = 1; i < allBounds.Count; i++)
            systemBounds = RegionBounds.Union(systemBounds, allBounds[i]);

        var galaxy = new Region(
            Guid.NewGuid(), config.GalaxyName, RegionType.Galaxy,
            systemBounds, SeedDeriver.DeriveRegionSeed(config.Seed, Guid.Empty));

        var solarSystem = new Region(
            Guid.NewGuid(), config.SolarSystemName, RegionType.SolarSystem,
            systemBounds, SeedDeriver.DeriveRegionSeed(galaxy.DerivedSeed, Guid.Empty),
            parent: galaxy);

        var bodies = new List<Region>(bodyShapes.Count);
        for (var i = 0; i < bodyShapes.Count; i++)
        {
            var (name, shape, seedId) = bodyShapes[i];
            var body = new Region(
                Guid.NewGuid(), name, RegionType.CelestialBody,
                allBounds[i], SeedDeriver.DeriveRegionSeed(solarSystem.DerivedSeed, seedId),
                parent: solarSystem,
                shape: shape);
            bodies.Add(body);
        }

        spatial.AddRootRegion(galaxy);

        return (galaxy, solarSystem, bodies);
    }

    // -- Step 6: Register Content Providers --

    private static void RegisterContentProviders(SpatialManager spatial, SessionConfig config)
    {
        spatial.RegisterContentProvider(
            RegionType.CelestialBody,
            new RockContentProvider(config.SegmentSizeTiles, walkable: true));
        spatial.RegisterContentProvider(
            RegionType.Galaxy,
            new SpaceContentProvider(config.SegmentSizeTiles));
    }

    // -- Step 7: Activate Spawn Segment --

    private static SegmentAddress ActivateSpawnSegment(SpatialManager spatial)
    {
        var spawnAddress = SegmentAddress.Origin;
        spatial.ActivateSegment(spawnAddress);
        return spawnAddress;
    }

    // -- Steps 8+9: Generate Dungeons and Build Scenarios --

    private static (Dictionary<Guid, CelestialBodyState> DigStates, Dictionary<DungeonScenarioKey, DungeonScenario> Scenarios)
        GenerateDungeonsAndScenarios(List<Region> bodies, SessionConfig config)
    {
        var digStates = new Dictionary<Guid, CelestialBodyState>();
        var allScenarios = new Dictionary<DungeonScenarioKey, DungeonScenario>();

        foreach (var body in bodies)
        {
            if (body.Shape is SphereRegionShape bodyShape)
            {
                var dungeonResult = SphereDungeonGenerator.Generate(
                    bodyShape, config, config.SegmentSizeTiles, body.DerivedSeed);
                digStates[body.Id] = dungeonResult.DigState;

                if (dungeonResult.Layout.Dungeons.Count > 0)
                {
                    var scenarios = DungeonScenarioBuilder.BuildScenarios(
                        body.Id, dungeonResult.Layout, body.DerivedSeed);
                    foreach (var kvp in scenarios)
                        allScenarios[kvp.Key] = kvp.Value;
                }
            }
            else
            {
                digStates[body.Id] = new CelestialBodyState();
            }
        }

        return (digStates, allScenarios);
    }

    // -- Step 10: Preload Neighbours --

    private static void PreloadNeighbours(SpatialManager spatial, SegmentAddress spawnAddress)
    {
        spatial.PreloadNeighbours(spawnAddress);
    }

    // -- Step 11: Load Spawn Segment --

    private static SegmentContent LoadSpawnSegment(SpatialManager spatial, SegmentAddress spawnAddress)
    {
        var segment = spatial.GetOrCreateSegment(spawnAddress);
        return (SegmentContent)segment.Content!;
    }

    // -- Step 12: Set Player Spawn Position --

    private static void SetPlayerSpawnPosition(SegmentContent content, SessionConfig config)
    {
        var size = config.SegmentSizeTiles;
        content.World.Player.Position = new SpatialCoordinate(
            SegmentAddress.Origin,
            new LocalPosition(size / 2 + 0.5f, size / 2 + 0.5f, 0f));
    }

    // -- Step 13: Assemble Session --

    private static GameSession AssembleSession(
        EntityId characterId,
        SessionConfig config,
        GameRunMode runMode,
        SegmentContent content,
        SpatialManager spatial,
        Dictionary<Guid, CelestialBodyState> digStates,
        Dictionary<DungeonScenarioKey, DungeonScenario> scenarios)
    {
        var session = new GameSession(
            characterId,
            config,
            runMode,
            content.Map,
            content.TileMap,
            content.TileLayer,
            content.World,
            content.LevelMaps,
            content.LevelTileMaps,
            content.GeneratedLayers,
            content.TotalLayers,
            content.ExposedLayerDepth,
            content.BaseSeed,
            content.LayerTileVariants,
            content.LayerHasMap)
        {
            Spatial = spatial,
            SegmentContent = content
        };

        foreach (var (id, state) in digStates)
            session.SphereDigStates[id] = state;

        foreach (var (key, scenario) in scenarios)
            session.DungeonScenarios[key] = scenario;

        return session;
    }
}
