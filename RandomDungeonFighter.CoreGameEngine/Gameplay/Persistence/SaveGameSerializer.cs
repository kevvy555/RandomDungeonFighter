using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Mappers;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using ResourceChunkEntity = RandomDungeonFighter.CoreGameEngine.World.Entities.ResourceChunkEntity;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Persistence.Dto;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Layout;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Objectives;

using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;

/// <summary>
/// Converts between live <see cref="GameSession"/> state and the
/// serializable <see cref="SaveGameDocument"/>, and vice-versa.
/// </summary>
public static class SaveGameSerializer
{
    // ───────────────────────── SAVE ─────────────────────────

    /// <summary>
    /// Captures the full state of a running celestial-body session into a document.
    /// </summary>
    public static SaveGameDocument ToDocument(GameSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(session.Spatial);

        var doc = new SaveGameDocument
        {
            CharacterId = session.CharacterId.Value,
            SessionConfigJson = SessionConfigSerializer.ToJson(session.Config),
        };

        // Player position
        var player = session.World.Player;
        doc.PlayerPosition = new PlayerPositionDto
        {
            SegX = player.Position.Segment.SegX,
            SegY = player.Position.Segment.SegY,
            SegZ = player.Position.Segment.SegZ,
            LocalX = player.Position.Local.X,
            LocalY = player.Position.Local.Y,
            LocalZ = player.Position.Local.Z,
        };

        // Spatial manager
        var spatial = session.Spatial;
        doc.SpatialManager = new SpatialManagerDto
        {
            MasterSeed = spatial.MasterSeed,
            SegmentSizeTiles = spatial.SegmentSizeTiles,
            RootRegions = spatial.RootRegions.Select(SerializeRegion).ToList(),
        };

        // Sphere dig states
        foreach (var (regionId, bodyState) in session.SphereDigStates)
            doc.SphereDigStates[regionId.ToString()] = SerializeCelestialBodyState(bodyState);

        if (session.LastControllerSnapshot is { } snapshot)
            doc.ControllerState = ToControllerStateDto(snapshot);

        doc.DungeonScenarios = SerializeDungeonScenarios(session.DungeonScenarios);

        return doc;
    }

    /// <summary>
    /// Produces the session-only portion of the split save (savegame-session.json).
    /// </summary>
    public static SessionSaveDocument ToSessionDocument(GameSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(session.Spatial);

        var spatial = session.Spatial;
        var player = session.World.Player;
        return new SessionSaveDocument
        {
            CharacterId = session.CharacterId.Value,
            SessionConfigJson = SessionConfigSerializer.ToJson(session.Config),
            MinRadius = 0,
            MaxRadius = 0,
            SpatialManager = new SpatialManagerDto
            {
                MasterSeed = spatial.MasterSeed,
                SegmentSizeTiles = spatial.SegmentSizeTiles,
                RootRegions = spatial.RootRegions.Select(SerializeRegion).ToList(),
            },
            PlayerPosition = new PlayerPositionDto
            {
                SegX = player.Position.Segment.SegX,
                SegY = player.Position.Segment.SegY,
                SegZ = player.Position.Segment.SegZ,
                LocalX = player.Position.Local.X,
                LocalY = player.Position.Local.Y,
                LocalZ = player.Position.Local.Z,
            },
            ControllerState = session.LastControllerSnapshot is { } snap ? ToControllerStateDto(snap) : null,
            DungeonScenarios = SerializeDungeonScenarios(session.DungeonScenarios),
        };
    }

    /// <summary>
    /// Produces the world-state portion of the split save (savegame-world.json).
    /// </summary>
    public static WorldSaveDocument ToWorldDocument(GameSession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        var doc = new WorldSaveDocument();
        foreach (var (regionId, bodyState) in session.SphereDigStates)
            doc.CelestialBodyStates[regionId.ToString()] = SerializeCelestialBodyState(bodyState);

        return doc;
    }

    /// <summary>
    /// Reconstructs a full <see cref="GameSession"/> from split save documents.
    /// </summary>
    public static GameSession FromDocuments(SessionSaveDocument session, WorldSaveDocument world, IDefinitionStore? definitionStore = null)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(world);

        var combined = new SaveGameDocument
        {
            CharacterId = session.CharacterId,
            SessionConfigJson = session.SessionConfigJson,
            TotalGameSeconds = session.TotalGameSeconds,
            MinRadius = session.MinRadius,
            MaxRadius = session.MaxRadius,
            PlayerPosition = session.PlayerPosition,
            SpatialManager = session.SpatialManager,
            SphereDigStates = world.CelestialBodyStates,
            ControllerState = session.ControllerState,
            DungeonScenarios = session.DungeonScenarios,
        };

        return FromDocument(combined, definitionStore);
    }

    // ───────────────────────── LOAD ─────────────────────────

    /// <summary>
    /// Reconstructs a full <see cref="GameSession"/> from a persisted document.
    /// Re-creates the SpatialManager, region tree, content providers, and
    /// restores all dig states, then activates the player's segment.
    /// </summary>
    public static GameSession FromDocument(SaveGameDocument doc, IDefinitionStore? definitionStore = null)
    {
        ArgumentNullException.ThrowIfNull(doc);

        var config = SessionConfigSerializer.FromJson(doc.SessionConfigJson)
            ?? throw new InvalidOperationException("Failed to deserialize SessionConfig from save.");

        var characterId = new EntityId(doc.CharacterId);

        // Rebuild spatial manager
        var spatial = new SpatialManager(doc.SpatialManager.MasterSeed);
        spatial.SegmentSizeTiles = doc.SpatialManager.SegmentSizeTiles;

        // Rebuild region tree
        foreach (var regionDto in doc.SpatialManager.RootRegions)
        {
            var region = DeserializeRegion(regionDto, parent: null);
            spatial.AddRootRegion(region);
        }

        // Register content providers (same as GameStartPipeline)
        spatial.RegisterContentProvider(RegionType.CelestialBody, new RockContentProvider(config.SegmentSizeTiles, walkable: true));
        spatial.RegisterContentProvider(RegionType.Galaxy, new SpaceContentProvider(config.SegmentSizeTiles));

        // Restore dig states
        var digStates = new Dictionary<Guid, CelestialBodyState>();
        foreach (var (idStr, bodyDto) in doc.SphereDigStates)
        {
            var id = Guid.Parse(idStr);
            digStates[id] = DeserializeCelestialBodyState(bodyDto, definitionStore);
        }

        // Activate the player's segment
        var playerSegment = new SegmentAddress(doc.PlayerPosition.SegX, doc.PlayerPosition.SegY, doc.PlayerPosition.SegZ);
        spatial.ActivateSegment(playerSegment);
        spatial.PreloadNeighbours(playerSegment);

        var segment = spatial.GetOrCreateSegment(playerSegment);
        var content = (SegmentContent)segment.Content!;

        // Restore player position
        content.World.Player.Position = new SpatialCoordinate(
            playerSegment,
            new LocalPosition(doc.PlayerPosition.LocalX, doc.PlayerPosition.LocalY, doc.PlayerPosition.LocalZ));

        var session = new GameSession(
            characterId,
            config,
            GameRunMode.Campaign,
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

        if (doc.ControllerState is { } controllerDto)
        {
            session.LastControllerSnapshot = FromControllerStateDto(controllerDto);
            session.ResumedFromSave = true;
        }

        RestoreDungeonScenarios(session, doc.DungeonScenarios);

        return session;
    }

    // ───────────────────────── Controller / scenario serialization ─────────────────────────

    private static ControllerStateDto ToControllerStateDto(ControllerSnapshot snapshot) => new()
    {
        SurfaceMode = snapshot.SurfaceMode,
        SurfaceModeChecked = snapshot.SurfaceModeChecked,
        UndergroundMode = snapshot.UndergroundMode,
        SpaceMode = snapshot.SpaceMode,
        ZSliceZ = snapshot.ZSliceZ,
        SphereTheta = snapshot.SphereTheta,
        SpherePhi = snapshot.SpherePhi,
        SurfaceAltitude = snapshot.SurfaceAltitude,
        SurfaceCollisionRadius = snapshot.SurfaceCollisionRadius,
        UnwrappedPhi = snapshot.UnwrappedPhi,
        UnwrappedTheta = snapshot.UnwrappedTheta,
        DigEntryTheta = snapshot.DigEntryTheta,
        DigEntryPhi = snapshot.DigEntryPhi,
        DigEntrySegX = snapshot.DigEntrySegX,
        DigEntrySegY = snapshot.DigEntrySegY,
        DigEntryCenterTileX = snapshot.DigEntryCenterTileX,
        DigEntryCenterTileY = snapshot.DigEntryCenterTileY,
        DigEntryZSlice = snapshot.DigEntryZSlice,
        DigEntryDepthSign = snapshot.DigEntryDepthSign,
        LastDigInwardTiles = snapshot.LastDigInwardTiles,
        DigEntryUnwrappedPhi = snapshot.DigEntryUnwrappedPhi,
        DigEntryUnwrappedTheta = snapshot.DigEntryUnwrappedTheta,
        SurfaceFracPhi = snapshot.SurfaceFracPhi,
        SurfaceFracTheta = snapshot.SurfaceFracTheta,
        SpaceX = snapshot.SpaceX,
        SpaceY = snapshot.SpaceY,
        SpaceZ = snapshot.SpaceZ,
        SpaceVX = snapshot.SpaceVX,
        SpaceVY = snapshot.SpaceVY,
        SpaceVZ = snapshot.SpaceVZ,
        PlayerX = snapshot.PlayerX,
        PlayerY = snapshot.PlayerY,
    };

    private static ControllerSnapshot FromControllerStateDto(ControllerStateDto dto) => new()
    {
        SurfaceMode = dto.SurfaceMode,
        SurfaceModeChecked = dto.SurfaceModeChecked,
        UndergroundMode = dto.UndergroundMode,
        SpaceMode = dto.SpaceMode,
        ZSliceZ = dto.ZSliceZ,
        SphereTheta = dto.SphereTheta,
        SpherePhi = dto.SpherePhi,
        SurfaceAltitude = dto.SurfaceAltitude,
        SurfaceCollisionRadius = dto.SurfaceCollisionRadius,
        UnwrappedPhi = dto.UnwrappedPhi,
        UnwrappedTheta = dto.UnwrappedTheta,
        DigEntryTheta = dto.DigEntryTheta,
        DigEntryPhi = dto.DigEntryPhi,
        DigEntrySegX = dto.DigEntrySegX,
        DigEntrySegY = dto.DigEntrySegY,
        DigEntryCenterTileX = dto.DigEntryCenterTileX,
        DigEntryCenterTileY = dto.DigEntryCenterTileY,
        DigEntryZSlice = dto.DigEntryZSlice,
        DigEntryDepthSign = dto.DigEntryDepthSign,
        LastDigInwardTiles = dto.LastDigInwardTiles,
        DigEntryUnwrappedPhi = dto.DigEntryUnwrappedPhi,
        DigEntryUnwrappedTheta = dto.DigEntryUnwrappedTheta,
        SurfaceFracPhi = dto.SurfaceFracPhi,
        SurfaceFracTheta = dto.SurfaceFracTheta,
        SpaceX = dto.SpaceX,
        SpaceY = dto.SpaceY,
        SpaceZ = dto.SpaceZ,
        SpaceVX = dto.SpaceVX,
        SpaceVY = dto.SpaceVY,
        SpaceVZ = dto.SpaceVZ,
        PlayerX = dto.PlayerX,
        PlayerY = dto.PlayerY,
    };

    private static List<DungeonScenarioStateDto> SerializeDungeonScenarios(
        Dictionary<DungeonScenarioKey, DungeonScenario> scenarios)
    {
        var list = new List<DungeonScenarioStateDto>(scenarios.Count);
        foreach (var (_, scenario) in scenarios)
        {
            list.Add(new DungeonScenarioStateDto
            {
                CelestialBodyRegionId = scenario.CelestialBodyRegionId,
                DungeonIndex = scenario.DungeonIndex,
                DungeonName = scenario.DungeonName,
                Theme = (int)scenario.Theme,
                Difficulty = scenario.Difficulty,
                ObjectiveType = (int)scenario.Objective.Type,
                ObjectiveState = (int)scenario.Objective.State,
                TargetRoomId = scenario.Objective.TargetRoomId,
                TargetMonsterId = scenario.Objective.TargetMonsterId?.Value,
                DisplayText = scenario.Objective.DisplayText,
                IsCompleted = scenario.IsCompleted,
                BossSpawned = scenario.BossSpawned,
                BossName = scenario.BossName,
                BossStrength = scenario.BossStrength,
                RoomRoles = scenario.RoomRoles.ToDictionary(kvp => kvp.Key, kvp => (int)kvp.Value),
            });
        }

        return list;
    }

    private static void RestoreDungeonScenarios(GameSession session, List<DungeonScenarioStateDto>? dtos)
    {
        if (dtos is null || dtos.Count == 0)
            return;

        foreach (var dto in dtos)
        {
            var objective = new DungeonObjective(
                (ObjectiveType)dto.ObjectiveType,
                dto.TargetRoomId,
                dto.DisplayText);
            objective.RestoreSavedState(
                (ObjectiveState)dto.ObjectiveState,
                dto.TargetMonsterId.HasValue ? new EntityId(dto.TargetMonsterId.Value) : null,
                dto.DisplayText);

            var roomRoles = dto.RoomRoles.ToDictionary(
                kvp => kvp.Key,
                kvp => (RoomType)kvp.Value);

            var scenario = new DungeonScenario(
                dto.CelestialBodyRegionId,
                dto.DungeonIndex,
                dto.DungeonName,
                (DungeonTheme)dto.Theme,
                dto.Difficulty,
                objective,
                roomRoles);

            scenario.RestoreSavedProgress(dto.IsCompleted, dto.BossSpawned, dto.BossName, dto.BossStrength);

            session.DungeonScenarios[new DungeonScenarioKey(dto.CelestialBodyRegionId, dto.DungeonIndex)] = scenario;
        }
    }

    // ───────────────────────── Region serialization ─────────────────────────

    private static RegionDto SerializeRegion(Region region)
    {
        var dto = new RegionDto
        {
            Id = region.Id.ToString(),
            Name = region.Name,
            TypeName = region.Type.Name,
            DerivedSeed = region.DerivedSeed,
            BoundsMinX = region.Bounds.Min.SegX,
            BoundsMinY = region.Bounds.Min.SegY,
            BoundsMinZ = region.Bounds.Min.SegZ,
            BoundsMaxX = region.Bounds.Max.SegX,
            BoundsMaxY = region.Bounds.Max.SegY,
            BoundsMaxZ = region.Bounds.Max.SegZ,
        };

        if (region.Shape is SphereRegionShape sphere)
        {
            dto.SphereShape = new SphereShapeDto
            {
                CenterX = sphere.CenterX,
                CenterY = sphere.CenterY,
                CenterZ = sphere.CenterZ,
                Radius = sphere.Radius,
            };
        }

        dto.Children = region.Children.Select(SerializeRegion).ToList();
        return dto;
    }

    private static Region DeserializeRegion(RegionDto dto, Region? parent)
    {
        var id = Guid.Parse(dto.Id);
        var type = new RegionType(dto.TypeName);
        var bounds = new RegionBounds(
            new SegmentAddress(dto.BoundsMinX, dto.BoundsMinY, dto.BoundsMinZ),
            new SegmentAddress(dto.BoundsMaxX, dto.BoundsMaxY, dto.BoundsMaxZ));

        IRegionShape? shape = null;
        if (dto.SphereShape is not null)
        {
            shape = new SphereRegionShape(
                dto.SphereShape.CenterX,
                dto.SphereShape.CenterY,
                dto.SphereShape.CenterZ,
                dto.SphereShape.Radius);
        }

        var region = new Region(id, dto.Name, type, bounds, dto.DerivedSeed, parent, shape);

        foreach (var childDto in dto.Children)
            DeserializeRegion(childDto, region); // Region constructor auto-adds to parent.Children

        return region;
    }

    // ───────────────────────── CelestialBodyState serialization ─────────────────────────

    private static CelestialBodyStateDto SerializeCelestialBodyState(CelestialBodyState state)
    {
        return new CelestialBodyStateDto
        {
            Geometry = SerializeGeometry(state.Geometry),
            Structures = SerializeStructures(state.Structures),
            Metadata = SerializeMetadata(state.Metadata),
            MaterialProfile = state.MaterialProfile is not null
                ? SerializeMaterialProfile(state.MaterialProfile)
                : null,
            Monsters = state.Monsters.Select(SerializeMonster).ToList(),
            DeadMonsters = state.DeadMonsters.Select(SerializeMonster).ToList(),
            DroppedItems = [],
            Doors = state.Doors.AllDoors.Select(SerializeDoor).ToList(),
            DoorLevelConfigs = state.Doors.AllLevelConfigs.Select(SerializeDoorLevelConfig).ToList(),
            ResourceChunks = state.ResourceChunks.Select(SerializeResourceChunk).ToList(),
            PlacedObjects = state.PlacedObjects.Select(PlacedObjectMapper.Serialize).ToList(),
            PartialVoxelDamage = SerializePartialVoxelDamage(state),
            DungeonLayout = state.DungeonLayout is not null
                ? SerializeDungeonLayout(state.DungeonLayout)
                : null,
        };
    }

    private static List<PartialVoxelDamageDto> SerializePartialVoxelDamage(CelestialBodyState state)
    {
        var list = new List<PartialVoxelDamageDto>(state.PartialVoxelHp.Count);
        foreach (var ((x, y, z), (current, max)) in state.PartialVoxelHp)
        {
            state.PendingRemovedVolume.TryGetValue((x, y, z), out var pending);
            list.Add(new PartialVoxelDamageDto
            {
                AbsX = x,
                AbsY = y,
                AbsZ = z,
                CurrentHp = current,
                MaxHp = max,
                PendingRemovedVolume = pending,
            });
        }

        return list;
    }

    private static void RestorePartialVoxelDamage(CelestialBodyState state, List<PartialVoxelDamageDto>? entries)
    {
        if (entries is null)
            return;

        foreach (var entry in entries)
        {
            state.SetVoxelHp(entry.AbsX, entry.AbsY, entry.AbsZ, entry.CurrentHp, entry.MaxHp);
            if (entry.PendingRemovedVolume > 1e-12)
                state.SetPendingRemovedVolume(entry.AbsX, entry.AbsY, entry.AbsZ, entry.PendingRemovedVolume);
        }
    }

    private static CelestialBodyState DeserializeCelestialBodyState(CelestialBodyStateDto dto, IDefinitionStore? definitionStore)
    {
        var state = new CelestialBodyState();

        // Geometry
        RestoreGeometry(dto.Geometry, state.Geometry);

        // Structures
        RestoreStructures(dto.Structures, state.Structures);

        // Metadata
        RestoreMetadata(dto.Metadata, state.Metadata);

        // Material profile
        if (dto.MaterialProfile is not null)
            state.MaterialProfile = DeserializeMaterialProfile(dto.MaterialProfile);

        // Monsters
        foreach (var mDto in dto.Monsters)
            state.Monsters.Add(DeserializeMonster(mDto, definitionStore));

        // Dead monsters
        if (dto.DeadMonsters is not null)
        {
            foreach (var mDto in dto.DeadMonsters)
                state.DeadMonsters.Add(DeserializeMonster(mDto, definitionStore));
        }
        // Legacy corpse data ignored (Q8=B complete save reset)
        // Legacy DroppedItems ignored — floor items persist via PlacedObjects only.

        // Doors
        foreach (var doorDto in dto.Doors)
            state.Doors.RestoreDoor(DeserializeDoor(doorDto));

        foreach (var configDto in dto.DoorLevelConfigs)
            state.Doors.RestoreLevelConfig(DeserializeDoorLevelConfig(configDto));

        // Resource chunks
        foreach (var rcDto in dto.ResourceChunks)
            state.ResourceChunks.Add(DeserializeResourceChunk(rcDto));

        // Placed objects
        foreach (var poDto in dto.PlacedObjects)
            state.PlacedObjects.Add(PlacedObjectMapper.Deserialize(poDto));

        RestorePartialVoxelDamage(state, dto.PartialVoxelDamage);

        if (definitionStore is not null && state.ResourceChunks.Count > 0)
        {
            var densityResolver = BodyPartDensityResolverFactory.Create(definitionStore);
            foreach (var chunk in state.ResourceChunks)
                chunk.AttachDensityResolver(densityResolver);
        }

        state.DungeonLayout = DeserializeDungeonLayout(dto.DungeonLayout);
        if (DungeonLayoutRebuilder.NeedsMinimalLayoutRebuild(state))
            state.DungeonLayout = DungeonLayoutRebuilder.BuildMinimal(state);

        return state;
    }

    private static SphereDungeonLayoutDto SerializeDungeonLayout(SphereDungeonLayout layout)
    {
        return new SphereDungeonLayoutDto
        {
            TotalVoxelsDug = layout.TotalVoxelsDug,
            Levels = layout.Levels.Select(l => new DungeonLayoutLevelDto
            {
                Index = l.Index,
                AbsZ = l.AbsZ,
                WorldZ = l.WorldZ,
                CrossSectionRadiusTiles = l.CrossSectionRadiusTiles,
                DungeonIndex = l.DungeonIndex,
            }).ToList(),
            Rooms = layout.Rooms.Select(r => new DungeonLayoutRoomDto
            {
                Id = r.Id,
                LevelIndex = r.LevelIndex,
                CenterAbsX = r.CenterAbsX,
                CenterAbsY = r.CenterAbsY,
                RadiusTiles = r.RadiusTiles,
                Shape = (int)r.Shape,
                DungeonIndex = r.DungeonIndex,
            }).ToList(),
            Corridors = layout.Corridors.Select(c => new DungeonLayoutCorridorDto
            {
                LevelIndex = c.LevelIndex,
                StartAbsX = c.StartAbsX,
                StartAbsY = c.StartAbsY,
                Length = c.Length,
                Width = c.Width,
                Direction = (int)c.Direction,
                DungeonIndex = c.DungeonIndex,
            }).ToList(),
            Junctions = layout.Junctions.Select(j => new DungeonLayoutJunctionDto
            {
                LevelIndex = j.LevelIndex,
                CenterAbsX = j.CenterAbsX,
                CenterAbsY = j.CenterAbsY,
                Size = j.Size,
                Type = (int)j.Type,
                DungeonIndex = j.DungeonIndex,
            }).ToList(),
            Doors = layout.Doors.Select(d => new DungeonLayoutDoorDto
            {
                LevelIndex = d.LevelIndex,
                AbsX = d.AbsX,
                AbsY = d.AbsY,
                Width = d.Width,
                FaceDirection = (int)d.FaceDirection,
                DungeonIndex = d.DungeonIndex,
            }).ToList(),
            SurfaceEntries = layout.SurfaceEntries.Select(e => new DungeonLayoutEntryDto
            {
                AbsX = e.AbsX,
                AbsY = e.AbsY,
                AbsZ = e.AbsZ,
                DungeonIndex = e.DungeonIndex,
            }).ToList(),
            Dungeons = layout.Dungeons.Select(d => new DungeonLayoutDungeonSummaryDto
            {
                Index = d.Index,
                LevelCount = d.LevelCount,
                RoomCount = d.RoomCount,
            }).ToList(),
            AllocatedSegments = layout.AllocatedSegments.Select(s => new SegmentAddressDto
            {
                SegX = s.SegX,
                SegY = s.SegY,
                SegZ = s.SegZ,
            }).ToList(),
        };
    }

    private static SphereDungeonLayout? DeserializeDungeonLayout(SphereDungeonLayoutDto? dto)
    {
        if (dto is null)
            return null;

        var layout = new SphereDungeonLayout { TotalVoxelsDug = dto.TotalVoxelsDug };

        foreach (var l in dto.Levels)
        {
            layout.Levels.Add(new SphereDungeonLayout.LevelInfo(
                l.Index, l.AbsZ, l.WorldZ, l.CrossSectionRadiusTiles, l.DungeonIndex));
        }

        foreach (var r in dto.Rooms)
        {
            layout.Rooms.Add(new SphereDungeonLayout.RoomInfo(
                r.Id, r.LevelIndex, r.CenterAbsX, r.CenterAbsY, r.RadiusTiles,
                (SphereDungeonLayout.RoomShape)r.Shape, r.DungeonIndex));
        }

        foreach (var c in dto.Corridors)
        {
            layout.Corridors.Add(new SphereDungeonLayout.CorridorInfo(
                c.LevelIndex, c.StartAbsX, c.StartAbsY, c.Length, c.Width,
                (CardinalDirection)c.Direction, c.DungeonIndex));
        }

        foreach (var j in dto.Junctions)
        {
            layout.Junctions.Add(new SphereDungeonLayout.JunctionInfo(
                j.LevelIndex, j.CenterAbsX, j.CenterAbsY, j.Size,
                (JunctionType)j.Type, j.DungeonIndex));
        }

        foreach (var d in dto.Doors)
        {
            layout.Doors.Add(new SphereDungeonLayout.DoorInfo(
                d.LevelIndex, d.AbsX, d.AbsY, d.Width,
                (CardinalDirection)d.FaceDirection, d.DungeonIndex));
        }

        foreach (var e in dto.SurfaceEntries)
        {
            layout.SurfaceEntries.Add(new SphereDungeonLayout.EntryInfo(
                e.AbsX, e.AbsY, e.AbsZ, e.DungeonIndex));
        }

        foreach (var d in dto.Dungeons)
        {
            layout.Dungeons.Add(new SphereDungeonLayout.DungeonInfo(d.Index, d.LevelCount, d.RoomCount));
        }

        foreach (var s in dto.AllocatedSegments)
        {
            layout.AllocatedSegments.Add(new SegmentAddress(s.SegX, s.SegY, s.SegZ));
        }

        return layout;
    }

    // ── Geometry ──

    private static VoxelGeometryDto SerializeGeometry(VoxelGeometryState geo)
    {
        return new VoxelGeometryDto
        {
            DugVoxels = FlattenXYZ(geo.DugPositions),
            ShaftVoxels = FlattenXYZ(geo.ShaftPositions),
            StairsVoxels = FlattenXYZ(geo.StairsPositions),
            DugSurfaceGrid = FlattenPair(geo.DugSurfaceGridCells),
            SurfaceEntryGrid = FlattenPair(geo.SurfaceEntryGridCells),
            ErosionEntries = geo.ErosionEntries.Select(e => new VoxelErosionEntryDto
            {
                X = e.X,
                Y = e.Y,
                Z = e.Z,
                Width = e.State.Width,
                Height = e.State.Height,
                MaskBits = e.State.MaskBits,
                RemovedPixelCount = e.State.RemovedPixelCount,
                Revision = e.State.Revision
            }).ToList(),
            SurfaceEntries = geo.SurfaceEntryPositions.Select(e => new SurfaceEntryDto
            {
                Theta = e.Theta, Phi = e.Phi,
                AbsX = e.AbsX, AbsY = e.AbsY, AbsZ = e.AbsZ,
                DungeonIndex = e.DungeonIndex,
            }).ToList(),
        };
    }

    private static void RestoreGeometry(VoxelGeometryDto dto, VoxelGeometryState geo)
    {
        // Dug voxels (plain dug, not shaft/stairs)
        for (var i = 0; i < dto.DugVoxels.Length; i += 3)
            geo.SetDug(dto.DugVoxels[i], dto.DugVoxels[i + 1], dto.DugVoxels[i + 2]);

        // Shafts (SetShaft also marks dug, but dug already set — no harm)
        for (var i = 0; i < dto.ShaftVoxels.Length; i += 3)
            geo.SetShaft(dto.ShaftVoxels[i], dto.ShaftVoxels[i + 1], dto.ShaftVoxels[i + 2]);

        // Stairs
        for (var i = 0; i < dto.StairsVoxels.Length; i += 3)
            geo.SetStairs(dto.StairsVoxels[i], dto.StairsVoxels[i + 1], dto.StairsVoxels[i + 2]);

        // Surface grid cells — the 3D voxels are already restored via DugVoxels,
        // so we only need to set the grid flag.
        for (var i = 0; i < dto.DugSurfaceGrid.Length; i += 2)
            geo.SetSurfaceGridFlag(dto.DugSurfaceGrid[i], dto.DugSurfaceGrid[i + 1]);

        // Surface entry grid cells
        for (var i = 0; i < dto.SurfaceEntryGrid.Length; i += 2)
            geo.SetSurfaceEntry(dto.SurfaceEntryGrid[i], dto.SurfaceEntryGrid[i + 1]);

        // Surface entry positions
        foreach (var e in dto.SurfaceEntries)
            geo.AddSurfaceEntryPosition(e.Theta, e.Phi, e.AbsX, e.AbsY, e.AbsZ, e.DungeonIndex);

        // Erosion visual state (optional in legacy saves)
        if (dto.ErosionEntries is not null)
        {
            foreach (var e in dto.ErosionEntries)
            {
                if (e.Width <= 0 || e.Height <= 0 || e.MaskBits is null || e.MaskBits.Length == 0)
                    continue;

                geo.RestoreErosionState(e.X, e.Y, e.Z, new VoxelErosionState
                {
                    Width = e.Width,
                    Height = e.Height,
                    MaskBits = e.MaskBits,
                    RemovedPixelCount = e.RemovedPixelCount,
                    Revision = e.Revision
                });
            }
        }
    }

    // ── Structures ──

    private static VoxelStructureDto SerializeStructures(VoxelStructureState str)
    {
        var dto = new VoxelStructureDto
        {
            RoomVoxels = FlattenXYZ(str.RoomPositions),
            CorridorVoxels = FlattenXYZ(str.CorridorPositions),
            DoorVoxels = FlattenXYZ(str.DoorPositions),
            NextStructureId = str.CurrentNextStructureId,
        };

        foreach (var ((x, y, z), subtype) in str.JunctionEntries)
            dto.JunctionVoxels.Add(new JunctionEntryDto { X = x, Y = y, Z = z, Subtype = subtype });

        foreach (var (id, info) in str.StructureInfoEntries)
        {
            dto.StructureInfos.Add(new StructureInfoDto
            {
                StructureId = id,
                Kind = info.Kind,
                Properties = info.Properties.Select(p => new StructurePropertyDto { Label = p.Label, Value = p.Value }).ToList(),
            });
        }

        foreach (var (idx, (x, y, z)) in str.DungeonEntranceEntries)
            dto.DungeonEntrances.Add(new DungeonEntranceDto { DungeonIndex = idx, X = x, Y = y, Z = z });

        foreach (var ((x, y, z), matId) in str.VoxelMaterialEntries)
            dto.VoxelMaterials.Add(new VoxelMaterialDto { X = x, Y = y, Z = z, MaterialId = matId.Value });

        return dto;
    }

    private static void RestoreStructures(VoxelStructureDto dto, VoxelStructureState str)
    {
        for (var i = 0; i < dto.RoomVoxels.Length; i += 3)
            str.SetRoom(dto.RoomVoxels[i], dto.RoomVoxels[i + 1], dto.RoomVoxels[i + 2]);

        for (var i = 0; i < dto.CorridorVoxels.Length; i += 3)
            str.SetCorridor(dto.CorridorVoxels[i], dto.CorridorVoxels[i + 1], dto.CorridorVoxels[i + 2]);

        for (var i = 0; i < dto.DoorVoxels.Length; i += 3)
            str.SetDoor(dto.DoorVoxels[i], dto.DoorVoxels[i + 1], dto.DoorVoxels[i + 2]);

        foreach (var j in dto.JunctionVoxels)
            str.SetJunction(j.X, j.Y, j.Z, j.Subtype);

        foreach (var info in dto.StructureInfos)
        {
            var props = info.Properties.Select(p => (p.Label, p.Value)).ToList();
            str.RegisterStructure(info.StructureId, new StructureDisplayInfo(info.Kind, props));
        }

        foreach (var e in dto.DungeonEntrances)
            str.SetDungeonEntrance(e.DungeonIndex, e.X, e.Y, e.Z);

        foreach (var m in dto.VoxelMaterials)
            str.SetMaterialId(m.X, m.Y, m.Z, new DefinitionId(m.MaterialId));

        str.SetNextStructureId(dto.NextStructureId);
    }

    // ── Metadata ──

    private static VoxelMetadataDto SerializeMetadata(VoxelMetadataState meta)
    {
        var dto = new VoxelMetadataDto();

        foreach (var ((x, y, z), val) in meta.DirectionEntries)
            dto.Directions.Add(new VoxelByteEntryDto { X = x, Y = y, Z = z, Value = val });

        foreach (var ((x, y, z), val) in meta.MarkerEntries)
            dto.Markers.Add(new VoxelByteEntryDto { X = x, Y = y, Z = z, Value = val });

        foreach (var ((x, y, z), val) in meta.StructureIdEntries)
            dto.StructureIds.Add(new VoxelIntEntryDto { X = x, Y = y, Z = z, Value = val });

        return dto;
    }

    private static void RestoreMetadata(VoxelMetadataDto dto, VoxelMetadataState meta)
    {
        foreach (var d in dto.Directions)
            meta.SetDirection(d.X, d.Y, d.Z, d.Value);

        foreach (var m in dto.Markers)
            meta.SetMarker(m.X, m.Y, m.Z, m.Value);

        foreach (var s in dto.StructureIds)
            meta.SetStructureId(s.X, s.Y, s.Z, s.Value);
    }

    // ── Material Profile ──

    private static BodyMaterialProfileDto SerializeMaterialProfile(BodyMaterialProfile profile)
    {
        return new BodyMaterialProfileDto
        {
            DefaultMaterialId = profile.DefaultMaterialId.Value,
            DepthBands = profile.DepthBands.Select(b => new DepthBandDto
            {
                MinDepthPercent = b.MinDepthPercent,
                MaxDepthPercent = b.MaxDepthPercent,
                PrimaryMaterialId = b.PrimaryMaterialId.Value,
                VeinEntries = b.VeinEntries.Select(v => new VeinEntryDto
                {
                    MaterialId = v.MaterialId.Value,
                    CellSize = v.CellSize,
                    SpawnChance = v.SpawnChance,
                    MinRadius = v.MinRadius,
                    MaxRadius = v.MaxRadius,
                    SizeExponent = v.SizeExponent,
                    Rarity = v.Rarity,
                }).ToList(),
            }).ToList(),
        };
    }

    private static BodyMaterialProfile DeserializeMaterialProfile(BodyMaterialProfileDto dto)
    {
        return new BodyMaterialProfile(
            new DefinitionId(dto.DefaultMaterialId),
            dto.DepthBands.Select(b => new DepthBand(
                b.MinDepthPercent,
                b.MaxDepthPercent,
                new DefinitionId(b.PrimaryMaterialId),
                b.VeinEntries.Select(v => new VeinEntry(
                    new DefinitionId(v.MaterialId),
                    v.CellSize,
                    v.SpawnChance,
                    v.MinRadius,
                    v.MaxRadius,
                    v.SizeExponent,
                    v.Rarity
                )).ToList()
            )).ToList()
        );
    }

    // ───────────────────────── Monster / Corpse serialization ─────────────────────────

    private static MonsterInstanceDto SerializeMonster(MonsterInstance m)
    {
        var dto = new MonsterInstanceDto
        {
            Id = m.Id.Value,
            SpeciesId = m.SpeciesId,
            Position = ToSpatialCoordinateDto(m.Position),
            X = m.X,
            Y = m.Y,
            DepthLevel = m.DepthLevel,
            DungeonIndex = m.DungeonIndex,
            FacingAngle = m.FacingAngle,
            Health = m.Health,
            MaxHealth = m.MaxHealth,
            State = (int)m.State,
            Behavior = (int)m.Behavior,
            EverActivated = m.EverActivated,
            StateTimer = m.StateTimer,
            StaminaCurrent = m.StaminaCurrent,
            StaminaMax = m.StaminaMax,
            StaminaRegenPerSecond = m.StaminaRegenPerSecond,
            Strength = m.Strength,
            Dexterity = m.Dexterity,
            Intelligence = m.Intelligence,
            OriginRoomCenterX = m.OriginRoomCenterX,
            OriginRoomCenterY = m.OriginRoomCenterY,
            OriginRoomRadius = m.OriginRoomRadius,
            IsCorridorSpawn = m.IsCorridorSpawn,
            BaseDamage = m.BaseDamage,
            // Runtime properties (sourced from Species profiles at spawn)
            SpeedTilesPerSecond = m.SpeedTilesPerSecond,
            AttackCooldown = m.AttackCooldownDuration,
            AttackRange = m.AttackRange,
            SpritePrefix = m.SpritePrefix,
            DeadSpritePath = m.DeadSpritePath,
            LootMaterialId = m.LootMaterialId,
            LootCount = m.LootCount,
            CollisionRadius = m.CollisionRadius,
            CollisionHalfWidth = m.CollisionHalfWidth,
            CollisionHalfDepth = m.CollisionHalfDepth,
            DominantHandSideIndex = m.DominantHandSideIndex,
        };

        // Serialize hand slots
        if (m.HandSlots.Count > 0)
        {
            dto.HandSlots = new HandSlotDto[m.HandSlots.Count];
            for (var i = 0; i < m.HandSlots.Count; i++)
            {
                var hs = m.HandSlots[i];
                dto.HandSlots[i] = new HandSlotDto
                {
                    SlotIndex = hs.SlotIndex,
                    EquippedItemId = hs.EquippedItemId?.Value.ToString(),
                    HeldItemId = hs.HeldItemId?.Value.ToString(),
                };
            }
        }

        // Serialize body parts (wound state + organ fields + equipment)
        if (m.BodyParts.Count > 0)
        {
            dto.BodyParts = new List<BodyPartDto>(m.BodyParts.Count);
            foreach (var bp in m.BodyParts)
            {
                dto.BodyParts.Add(new BodyPartDto
                {
                    ComponentId = bp.ComponentId.Value,
                    MaterialId = bp.MaterialId.Value,
                    PartType = (int)bp.PartType,
                    WoundSeverity = (int)bp.CurrentWound,
                    ScratchCount = bp.ScratchCount,
                    CutCount = bp.CutCount,
                    DeepWoundCount = bp.DeepWoundCount,
                    BluntCutCount = bp.BluntCutCount,
                    BluntDeepWoundCount = bp.BluntDeepWoundCount,
                    IsSevered = bp.IsSevered,
                    AppliedSeveranceBleedLitresPerSec = bp.AppliedSeveranceBleedLitresPerSec,
                    BleedRateMultiplier = bp.BleedRateMultiplier,
                    Width = bp.Width,
                    Height = bp.Height,
                    Depth = bp.Depth,
                    JointType = (int)bp.JointType,
                    SpritePathTemplate = bp.SpritePathTemplate,
                    // Organ containment
                    ParentBodyPartId = bp.ParentBodyPartId?.ToString(),
                    ChildOrganIds = bp.ChildOrganIds.Count > 0
                        ? bp.ChildOrganIds.ConvertAll(g => g.ToString())
                        : null,
                    OrganHealth = bp.OrganHealth,
                    OrganType = bp.OrganType,
                    SideIndex = bp.SideIndex,
                    // Equipment
                    WornItems = bp.WornItems.Count > 0
                        ? bp.WornItems.ConvertAll(w => new WornItemEntryDto
                        {
                            ItemId = w.ItemId.Value.ToString(),
                            ItemPartId = w.ItemPartId.Value.ToString(),
                            LayerIndex = w.LayerIndex,
                            MaterialCategory = w.MaterialCategory,
                        })
                        : null,
                    HeldItemId = bp.HeldItemId?.Value.ToString(),
                    AimedStrikePenalty = bp.AimedStrikePenalty,
                });
            }

            dto.Blood = new BloodStateDto
            {
                TotalVolume = m.Blood.TotalVolume,
                CurrentVolume = m.Blood.CurrentVolume,
                Type = (int)m.Blood.Type,
                BloodColorPacked = m.Blood.BloodColorPacked,
            };
        }

        // Serialize death state
        if (m.DeathState is { } ds)
        {
            dto.IsDead = ds.IsDead;
            dto.DeathGameTime = ds.DeathGameTime;
            dto.DecayStage = (int)ds.Stage;
            dto.FacingAngleAtDeath = ds.FacingAngleAtDeath;
            dto.BloodColorPacked = ds.BloodColorPacked;
            dto.CauseOfDeath = ds.CauseOfDeath;
            dto.StackHeight = ds.StackHeight;
            dto.HitCount = ds.HitCount;

            if (ds.ActiveTimers.Count > 0)
            {
                dto.ActiveTimers = ds.ActiveTimers.ConvertAll(t => new DeathTimerDto
                {
                    OrganType = t.OrganType,
                    Cause = t.Cause,
                    RemainingGameSeconds = t.RemainingGameSeconds,
                    IsPaused = t.IsPaused,
                });
            }
        }

        return dto;
    }

    private static MonsterInstance DeserializeMonster(MonsterInstanceDto dto, IDefinitionStore? definitionStore)
    {
        var monster = new MonsterInstance
        {
            Id = new EntityId(dto.Id),
            SpeciesId = dto.SpeciesId,
            FacingAngle = dto.FacingAngle,
            Health = (float)dto.Health,
            MaxHealth = (float)dto.MaxHealth,
            State = (MonsterState)dto.State,
            Behavior = (AiBehavior)dto.Behavior,
            EverActivated = dto.EverActivated,
            StateTimer = dto.StateTimer,
            StaminaCurrent = dto.StaminaCurrent,
            StaminaMax = dto.StaminaMax,
            StaminaRegenPerSecond = dto.StaminaRegenPerSecond,
            Strength = dto.Strength,
            Dexterity = dto.Dexterity,
            Intelligence = dto.Intelligence,
            OriginRoomCenterX = dto.OriginRoomCenterX,
            OriginRoomCenterY = dto.OriginRoomCenterY,
            OriginRoomRadius = dto.OriginRoomRadius,
            IsCorridorSpawn = dto.IsCorridorSpawn,
            BaseDamage = dto.BaseDamage,
            // Runtime properties (sourced from Species profiles at spawn)
            SpeedTilesPerSecond = dto.SpeedTilesPerSecond,
            AttackCooldownDuration = dto.AttackCooldown,
            AttackRange = dto.AttackRange,
            SpritePrefix = dto.SpritePrefix,
            DeadSpritePath = dto.DeadSpritePath,
            LootMaterialId = dto.LootMaterialId,
            LootCount = dto.LootCount,
            CollisionRadius = dto.CollisionRadius,
            CollisionHalfWidth = dto.CollisionHalfWidth,
            CollisionHalfDepth = dto.CollisionHalfDepth,
            DominantHandSideIndex = dto.DominantHandSideIndex,
        };

        // Restore hand slots
        if (dto.HandSlots is { Length: > 0 })
        {
            monster.InitialiseHandSlots(dto.HandSlots.Length);
            for (var i = 0; i < dto.HandSlots.Length; i++)
            {
                var hsDto = dto.HandSlots[i];
                var slot = monster.HandSlots[i];
                if (!string.IsNullOrEmpty(hsDto.EquippedItemId) && Guid.TryParse(hsDto.EquippedItemId, out var eqGuid))
                    slot.EquippedItemId = new EntityId(eqGuid);
                if (!string.IsNullOrEmpty(hsDto.HeldItemId) && Guid.TryParse(hsDto.HeldItemId, out var heldGuid))
                    slot.HeldItemId = new EntityId(heldGuid);
            }
        }

        // Restore body parts (wound state + organ fields + equipment)
        if (dto.BodyParts is { Count: > 0 })
        {
            var parts = new List<BodyPartComponent>(dto.BodyParts.Count);
            foreach (var bpDto in dto.BodyParts)
            {
                var part = new BodyPartComponent(
                    new EntityId(bpDto.ComponentId),
                    new DefinitionId(bpDto.MaterialId),
                    (BodyPartType)bpDto.PartType,
                    bpDto.Width, bpDto.Height, bpDto.Depth)
                {
                    // Wound counts (new model). If wound counts are all zero but legacy
                    // WoundSeverity is set, the CurrentWound setter handles migration.
                    ScratchCount = bpDto.ScratchCount,
                    CutCount = bpDto.CutCount,
                    DeepWoundCount = bpDto.DeepWoundCount,
                    BluntCutCount = bpDto.BluntCutCount,
                    BluntDeepWoundCount = bpDto.BluntDeepWoundCount,
                    IsSevered = bpDto.IsSevered,
                    AppliedSeveranceBleedLitresPerSec = bpDto.AppliedSeveranceBleedLitresPerSec,
                    BleedRateMultiplier = bpDto.BleedRateMultiplier,
                    JointType = (JointType)bpDto.JointType,
                    SpritePathTemplate = bpDto.SpritePathTemplate,
                    // Organ containment
                    ParentBodyPartId = !string.IsNullOrEmpty(bpDto.ParentBodyPartId)
                        && Guid.TryParse(bpDto.ParentBodyPartId, out var parentGuid)
                        ? parentGuid : null,
                    ChildOrganIds = bpDto.ChildOrganIds is { Count: > 0 }
                        ? bpDto.ChildOrganIds.ConvertAll(s => Guid.TryParse(s, out var g) ? g : Guid.Empty)
                        : new List<Guid>(),
                    OrganHealth = bpDto.OrganHealth,
                    OrganType = bpDto.OrganType,
                    SideIndex = bpDto.SideIndex,
                    // Equipment
                    HeldItemId = !string.IsNullOrEmpty(bpDto.HeldItemId)
                        && Guid.TryParse(bpDto.HeldItemId, out var heldPartGuid)
                        ? new EntityId(heldPartGuid) : null,
                    AimedStrikePenalty = bpDto.AimedStrikePenalty,
                };

                // Legacy migration: if new wound counts are all zero but the old WoundSeverity
                // field has a value, use the CurrentWound setter to populate counts from the legacy model.
                if (bpDto.ScratchCount == 0 && bpDto.CutCount == 0 && bpDto.DeepWoundCount == 0
                    && !bpDto.IsSevered && bpDto.WoundSeverity != 0)
                {
                    part.CurrentWound = (WoundSeverity)bpDto.WoundSeverity;
                }

                part.MaterialId = new DefinitionId(bpDto.MaterialId ?? "mat_flesh");

                // Restore worn items
                if (bpDto.WornItems is { Count: > 0 })
                {
                    foreach (var wDto in bpDto.WornItems)
                    {
                        if (Guid.TryParse(wDto.ItemId, out var wItemGuid)
                            && Guid.TryParse(wDto.ItemPartId, out var wPartGuid))
                        {
                            part.WornItems.Add(new WornItemEntry
                            {
                                ItemId = new EntityId(wItemGuid),
                                ItemPartId = new EntityId(wPartGuid),
                                LayerIndex = wDto.LayerIndex,
                                MaterialCategory = wDto.MaterialCategory,
                            });
                        }
                    }
                }

                parts.Add(part);
            }

            BodyPartSideIndexMigration.ApplyLegacyPairedPartFix(parts);

            monster.SetBodyParts(parts);
            monster.AttachBodyPartDensityResolvers(BodyPartDensityResolverFactory.Create(definitionStore));
            var primaryBodyPart = parts.FirstOrDefault(p => !p.IsOrgan);
            if (primaryBodyPart is not null)
                monster.BodyMaterialId = primaryBodyPart.MaterialId;
            if (definitionStore is not null)
                monster.ResolveSurfaceHardness(definitionStore);

            // Restore blood state (SetBodyParts recalculates to full — override with saved values)
                if (dto.Blood is not null)
                {
                    monster.Blood.TotalVolume = dto.Blood.TotalVolume;
                    monster.Blood.CurrentVolume = dto.Blood.CurrentVolume;
                    monster.Blood.Type = (BloodType)dto.Blood.Type;
                    monster.Blood.BloodColorPacked = dto.Blood.BloodColorPacked;
                }

                if (monster.CollisionHalfWidth <= 0f || monster.CollisionHalfDepth <= 0f)
                    TorsoCollisionBounds.ApplyToEntityFromBodyParts(monster, monster.BodyParts, monster.CollisionRadius);
            }

            // Restore death state
            if (dto.IsDead)
            {
                var deathState = new DeathState
                {
                    IsDead = true,
                    DeathGameTime = dto.DeathGameTime ?? 0.0,
                    Stage = (DecayStage)(dto.DecayStage ?? 0),
                    FacingAngleAtDeath = dto.FacingAngleAtDeath ?? 0f,
                    BloodColorPacked = dto.BloodColorPacked ?? 0,
                    CauseOfDeath = dto.CauseOfDeath,
                    StackHeight = dto.StackHeight ?? 1,
                    HitCount = dto.HitCount ?? 0,
                };

                // Restore death timers
                if (dto.ActiveTimers is { Count: > 0 })
                {
                    foreach (var tDto in dto.ActiveTimers)
                    {
                        deathState.ActiveTimers.Add(new DeathTimer
                        {
                            OrganType = tDto.OrganType,
                            Cause = tDto.Cause,
                            RemainingGameSeconds = tDto.RemainingGameSeconds,
                            IsPaused = tDto.IsPaused,
                        });
                    }
                }

                monster.DeathState = deathState;
            }

        // Dungeon rendering uses world-absolute tile X/Y (see DungeonTileRenderer), not segment-local Position.
        monster.X = dto.X;
        monster.Y = dto.Y;
        monster.DepthLevel = dto.DepthLevel;
        monster.DungeonIndex = dto.DungeonIndex;

        if (dto.IsDead || monster.DeathState?.IsDead == true)
        {
            monster.State = MonsterState.Dead;
            monster.IsActive = true;
        }

        return monster;
    }

    // Legacy CorpseEntity serialization removed — dead monsters are now serialized
    // as MonsterInstance via SerializeMonster/DeserializeMonster.

    // ── Resource chunks ──

    private static ResourceChunkEntityDto SerializeResourceChunk(ResourceChunkEntity rc)
    {
        return new ResourceChunkEntityDto
        {
            Id = rc.Id.Value.ToString(),
            X = rc.X,
            Y = rc.Y,
            Z = rc.Z,
            Width = rc.Width,
            Height = rc.Height,
            Depth = rc.Depth,
            MaterialId = rc.MaterialId.Value,
            Purity = rc.Purity,
            Yield = rc.Yield,
            IsActive = rc.IsActive,
        };
    }

    private static ResourceChunkEntity DeserializeResourceChunk(ResourceChunkEntityDto dto)
    {
        return new ResourceChunkEntity
        {
            Id = Guid.TryParse(dto.Id, out var id) ? new EntityId(id) : EntityId.New(),
            X = dto.X,
            Y = dto.Y,
            Z = dto.Z,
            Width = (float)dto.Width,
            Height = (float)dto.Height,
            Depth = (float)dto.Depth,
            MaterialId = new DefinitionId(dto.MaterialId),
            Purity = dto.Purity,
            Yield = dto.Yield,
            IsActive = dto.IsActive,
        };
    }

    // ───────────────────────── Helpers ─────────────────────────

    private static long[] FlattenXYZ(IReadOnlyCollection<(long X, long Y, long Z)> positions)
    {
        var arr = new long[positions.Count * 3];
        var i = 0;
        foreach (var (x, y, z) in positions)
        {
            arr[i++] = x;
            arr[i++] = y;
            arr[i++] = z;
        }
        return arr;
    }

    private static long[] FlattenPair(IReadOnlyCollection<(long A, long B)> pairs)
    {
        var arr = new long[pairs.Count * 2];
        var i = 0;
        foreach (var (a, b) in pairs)
        {
            arr[i++] = a;
            arr[i++] = b;
        }
        return arr;
    }

    private static SpatialCoordinateDto ToSpatialCoordinateDto(SpatialCoordinate coord) => new()
    {
        SegX = coord.Segment.SegX,
        SegY = coord.Segment.SegY,
        SegZ = coord.Segment.SegZ,
        LocalX = coord.Local.X,
        LocalY = coord.Local.Y,
        LocalZ = coord.Local.Z,
    };

    private static SpatialCoordinate FromSpatialCoordinateDto(SpatialCoordinateDto dto) =>
        new(new SegmentAddress(dto.SegX, dto.SegY, dto.SegZ), new LocalPosition(dto.LocalX, dto.LocalY, dto.LocalZ));

    // ── Doors ──

    private static DoorInstanceDto SerializeDoor(DoorInstance door)
    {
        return new DoorInstanceDto
        {
            DoorId = door.DoorId.Value,
            StructureId = door.StructureId,
            Position = ToSpatialCoordinateDto(door.Position),
            AbsX = door.AbsX,
            AbsY = door.AbsY,
            AbsZ = door.AbsZ,
            Width = door.Width,
            FaceDirection = (int)door.FaceDirection,
            HingeSide = (int)door.HingeSide,
            SwingDirection = (int)door.SwingDirection,
            MaxSwingDegrees = door.MaxSwingDegrees,
            SwingSpeedDegreesPerSecond = door.SwingSpeedDegreesPerSecond,
            State = (int)door.State,
            IsLocked = door.IsLocked,
            CurrentAngleDegrees = door.CurrentAngleDegrees,
            TargetAngleDegrees = door.TargetAngleDegrees,
            LinkedKeyId = door.LinkedKeyId?.Value,
            MaterialId = door.MaterialId.Value,
            Durability = door.Durability,
            MaxDurability = door.MaxDurability,
            MaterialSurfaceHardness = door.MaterialSurfaceHardness,
            IsTwoWaySwing = door.IsTwoWaySwing,
        };
    }

    private static DoorInstance DeserializeDoor(DoorInstanceDto dto)
    {
        var door = new DoorInstance(new EntityId(dto.DoorId))
        {
            StructureId = dto.StructureId,
            Position = dto.Position is { } p
                ? FromSpatialCoordinateDto(p)
                : new SpatialCoordinate(new SegmentAddress(dto.AbsX, dto.AbsY, dto.AbsZ), LocalPosition.Zero),
            Width = dto.Width,
            FaceDirection = (CardinalDirection)dto.FaceDirection,
            HingeSide = (DoorHingeSide)dto.HingeSide,
            SwingDirection = (DoorSwingDirection)dto.SwingDirection,
            MaxSwingDegrees = dto.MaxSwingDegrees,
            SwingSpeedDegreesPerSecond = dto.SwingSpeedDegreesPerSecond,
            MaterialId = new DefinitionId(dto.MaterialId),
            MaxDurability = dto.MaxDurability,
            MaterialSurfaceHardness = dto.MaterialSurfaceHardness,
            IsTwoWaySwing = dto.IsTwoWaySwing,
        };
        door.State = (DoorState)dto.State;
        door.IsLocked = dto.IsLocked;
        door.CurrentAngleDegrees = dto.CurrentAngleDegrees;
        door.TargetAngleDegrees = dto.TargetAngleDegrees;
        door.Durability = dto.Durability;
        door.LinkedKeyId = dto.LinkedKeyId.HasValue ? new EntityId(dto.LinkedKeyId.Value) : null;
        return door;
    }

    private static DoorLevelConfigDto SerializeDoorLevelConfig(DoorLevelConfig config)
    {
        return new DoorLevelConfigDto
        {
            LevelIndex = config.LevelIndex,
            DungeonIndex = config.DungeonIndex,
            HingeSide = (int)config.HingeSide,
            SwingDirection = (int)config.SwingDirection,
            IsTwoWaySwing = config.IsTwoWaySwing,
        };
    }

    private static DoorLevelConfig DeserializeDoorLevelConfig(DoorLevelConfigDto dto)
    {
        return new DoorLevelConfig
        {
            LevelIndex = dto.LevelIndex,
            DungeonIndex = dto.DungeonIndex,
            HingeSide = (DoorHingeSide)dto.HingeSide,
            SwingDirection = (DoorSwingDirection)dto.SwingDirection,
            IsTwoWaySwing = dto.IsTwoWaySwing,
        };
    }
}
