using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Creatures.Persistence.Dto;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;

namespace RandomDungeonFighter.CoreGameEngine.Models;

/// <summary>
/// Top-level save game container — serialized as a single savegame.json file.
/// Captures the full state of a celestial-body game session.
/// </summary>
public sealed class SaveGameDocument
{
    public Guid CharacterId { get; set; }
    public string SessionConfigJson { get; set; } = string.Empty;
    public double TotalGameSeconds { get; set; }
    public int MinRadius { get; set; }
    public int MaxRadius { get; set; }
    public SpatialManagerDto SpatialManager { get; set; } = new();
    public Dictionary<string, CelestialBodyStateDto> SphereDigStates { get; set; } = [];
    public PlayerPositionDto PlayerPosition { get; set; } = new();
    public ControllerStateDto? ControllerState { get; set; }
    public List<DungeonScenarioStateDto> DungeonScenarios { get; set; } = [];
}

/// <summary>
/// Serializable representation of the SpatialManager's region tree and seed.
/// Segments are regenerated from the session config — only the region tree and
/// configuration are persisted.
/// </summary>
public sealed class SpatialManagerDto
{
    public int MasterSeed { get; set; }
    public int SegmentSizeTiles { get; set; }
    public List<RegionDto> RootRegions { get; set; } = [];
}

/// <summary>
/// Serializable region in the hierarchy tree.
/// </summary>
public sealed class RegionDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string TypeName { get; set; } = string.Empty;
    public int DerivedSeed { get; set; }

    // Bounds
    public long BoundsMinX { get; set; }
    public long BoundsMinY { get; set; }
    public long BoundsMinZ { get; set; }
    public long BoundsMaxX { get; set; }
    public long BoundsMaxY { get; set; }
    public long BoundsMaxZ { get; set; }

    // Optional sphere shape (null for AABB regions)
    public SphereShapeDto? SphereShape { get; set; }

    public List<RegionDto> Children { get; set; } = [];
}

public sealed class SphereShapeDto
{
    public double CenterX { get; set; }
    public double CenterY { get; set; }
    public double CenterZ { get; set; }
    public double Radius { get; set; }
}

/// <summary>
/// Player position: segment address + local offset.
/// </summary>
public sealed class PlayerPositionDto
{
    public long SegX { get; set; }
    public long SegY { get; set; }
    public long SegZ { get; set; }
    public float LocalX { get; set; }
    public float LocalY { get; set; }
    public float LocalZ { get; set; }
}

/// <summary>
/// Persisted traversal and controller mode state for save/continue.
/// Mirrors <see cref="Gameplay.Session.ControllerSnapshot"/>.
/// </summary>
public sealed class ControllerStateDto
{
    public bool SurfaceMode { get; set; }
    public bool SurfaceModeChecked { get; set; }
    public bool UndergroundMode { get; set; }
    public bool SpaceMode { get; set; }
    public double ZSliceZ { get; set; }
    public double SphereTheta { get; set; }
    public double SpherePhi { get; set; }
    public double SurfaceAltitude { get; set; }
    public float SurfaceCollisionRadius { get; set; }
    public double UnwrappedPhi { get; set; }
    public double UnwrappedTheta { get; set; }
    public double DigEntryTheta { get; set; }
    public double DigEntryPhi { get; set; }
    public long DigEntrySegX { get; set; }
    public long DigEntrySegY { get; set; }
    public int DigEntryCenterTileX { get; set; }
    public int DigEntryCenterTileY { get; set; }
    public double DigEntryZSlice { get; set; }
    public int DigEntryDepthSign { get; set; }
    public int LastDigInwardTiles { get; set; }
    public double DigEntryUnwrappedPhi { get; set; }
    public double DigEntryUnwrappedTheta { get; set; }
    public float SurfaceFracPhi { get; set; }
    public float SurfaceFracTheta { get; set; }
    public double SpaceX { get; set; }
    public double SpaceY { get; set; }
    public double SpaceZ { get; set; }
    public double SpaceVX { get; set; }
    public double SpaceVY { get; set; }
    public double SpaceVZ { get; set; }
    public float PlayerX { get; set; }
    public float PlayerY { get; set; }
}

/// <summary>
/// Persisted dungeon scenario and objective progress.
/// </summary>
public sealed class DungeonScenarioStateDto
{
    public Guid CelestialBodyRegionId { get; set; }
    public int DungeonIndex { get; set; }
    public string DungeonName { get; set; } = string.Empty;
    public int Theme { get; set; }
    public int Difficulty { get; set; }
    public int ObjectiveType { get; set; }
    public int ObjectiveState { get; set; }
    public int TargetRoomId { get; set; }
    public Guid? TargetMonsterId { get; set; }
    public string DisplayText { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
    public bool BossSpawned { get; set; }
    public string? BossName { get; set; }
    public double BossStrength { get; set; }
    public Dictionary<int, int> RoomRoles { get; set; } = [];
}

/// <summary>
/// Serializable spatial coordinate: segment address + local offset.
/// Mirrors <see cref="RandomDungeonFighter.CoreGameEngine.Spatial.SpatialCoordinate"/>.
/// </summary>
public sealed class SpatialCoordinateDto
{
    public long SegX { get; set; }
    public long SegY { get; set; }
    public long SegZ { get; set; }
    public float LocalX { get; set; }
    public float LocalY { get; set; }
    public float LocalZ { get; set; }
}

/// <summary>
/// All persistent state for a single celestial body.
/// </summary>
public sealed class CelestialBodyStateDto
{
    public VoxelGeometryDto Geometry { get; set; } = new();
    public VoxelStructureDto Structures { get; set; } = new();
    public VoxelMetadataDto Metadata { get; set; } = new();
    public BodyMaterialProfileDto? MaterialProfile { get; set; }
    public List<MonsterInstanceDto> Monsters { get; set; } = [];
    public List<MonsterInstanceDto>? DeadMonsters { get; set; } = [];
    public List<DroppedItemEntityDto> DroppedItems { get; set; } = [];
    public List<DoorInstanceDto> Doors { get; set; } = [];
    public List<DoorLevelConfigDto> DoorLevelConfigs { get; set; } = [];
    public List<ResourceChunkEntityDto> ResourceChunks { get; set; } = [];
    public List<PlacedObjectDto> PlacedObjects { get; set; } = [];
    public List<PartialVoxelDamageDto> PartialVoxelDamage { get; set; } = [];
    public SphereDungeonLayoutDto? DungeonLayout { get; set; }
}

/// <summary>
/// Persisted dungeon layout metadata for depth/dungeon filtering and spawn logic after load.
/// </summary>
public sealed class SphereDungeonLayoutDto
{
    public List<DungeonLayoutLevelDto> Levels { get; set; } = [];
    public List<DungeonLayoutRoomDto> Rooms { get; set; } = [];
    public List<DungeonLayoutCorridorDto> Corridors { get; set; } = [];
    public List<DungeonLayoutJunctionDto> Junctions { get; set; } = [];
    public List<DungeonLayoutDoorDto> Doors { get; set; } = [];
    public List<DungeonLayoutEntryDto> SurfaceEntries { get; set; } = [];
    public List<DungeonLayoutDungeonSummaryDto> Dungeons { get; set; } = [];
    public List<SegmentAddressDto> AllocatedSegments { get; set; } = [];
    public int TotalVoxelsDug { get; set; }
}

public sealed class DungeonLayoutLevelDto
{
    public int Index { get; set; }
    public long AbsZ { get; set; }
    public double WorldZ { get; set; }
    public double CrossSectionRadiusTiles { get; set; }
    public int DungeonIndex { get; set; }
}

public sealed class DungeonLayoutRoomDto
{
    public int Id { get; set; }
    public int LevelIndex { get; set; }
    public long CenterAbsX { get; set; }
    public long CenterAbsY { get; set; }
    public int RadiusTiles { get; set; }
    public int Shape { get; set; }
    public int DungeonIndex { get; set; }
}

public sealed class DungeonLayoutCorridorDto
{
    public int LevelIndex { get; set; }
    public long StartAbsX { get; set; }
    public long StartAbsY { get; set; }
    public int Length { get; set; }
    public int Width { get; set; }
    public int Direction { get; set; }
    public int DungeonIndex { get; set; }
}

public sealed class DungeonLayoutJunctionDto
{
    public int LevelIndex { get; set; }
    public long CenterAbsX { get; set; }
    public long CenterAbsY { get; set; }
    public int Size { get; set; }
    public int Type { get; set; }
    public int DungeonIndex { get; set; }
}

public sealed class DungeonLayoutDoorDto
{
    public int LevelIndex { get; set; }
    public long AbsX { get; set; }
    public long AbsY { get; set; }
    public int Width { get; set; }
    public int FaceDirection { get; set; }
    public int DungeonIndex { get; set; }
}

public sealed class DungeonLayoutEntryDto
{
    public long AbsX { get; set; }
    public long AbsY { get; set; }
    public long AbsZ { get; set; }
    public int DungeonIndex { get; set; }
}

public sealed class DungeonLayoutDungeonSummaryDto
{
    public int Index { get; set; }
    public int LevelCount { get; set; }
    public int RoomCount { get; set; }
}

/// <summary>Segment address without local offset (allocated dungeon segments).</summary>
public sealed class SegmentAddressDto
{
    public long SegX { get; set; }
    public long SegY { get; set; }
    public long SegZ { get; set; }
}

/// <summary>
/// In-progress mining damage for a single voxel (not yet fully dug).
/// </summary>
public sealed class PartialVoxelDamageDto
{
    public long AbsX { get; set; }
    public long AbsY { get; set; }
    public long AbsZ { get; set; }
    public double CurrentHp { get; set; }
    public double MaxHp { get; set; }
    public double PendingRemovedVolume { get; set; }
}

/// <summary>
/// Serializable geometry state — tracks carved voxels.
/// Long tuples are stored as flat arrays: [x0,y0,z0, x1,y1,z1, ...].
/// </summary>
public sealed class VoxelGeometryDto
{
    public long[] DugVoxels { get; set; } = [];
    public long[] ShaftVoxels { get; set; } = [];
    public long[] StairsVoxels { get; set; } = [];
    public long[] DugSurfaceGrid { get; set; } = [];
    public long[] SurfaceEntryGrid { get; set; } = [];
    public List<SurfaceEntryDto> SurfaceEntries { get; set; } = [];
    public List<VoxelErosionEntryDto> ErosionEntries { get; set; } = [];
}

public sealed class VoxelErosionEntryDto
{
    public long X { get; set; }
    public long Y { get; set; }
    public long Z { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public byte[] MaskBits { get; set; } = [];
    public int RemovedPixelCount { get; set; }
    public int Revision { get; set; }
}

public sealed class SurfaceEntryDto
{
    public double Theta { get; set; }
    public double Phi { get; set; }
    public long AbsX { get; set; }
    public long AbsY { get; set; }
    public long AbsZ { get; set; }
    public int DungeonIndex { get; set; }
}

/// <summary>
/// Serializable structure state — rooms, corridors, doors, junctions, materials, etc.
/// </summary>
public sealed class VoxelStructureDto
{
    public long[] RoomVoxels { get; set; } = [];
    public long[] CorridorVoxels { get; set; } = [];
    public long[] DoorVoxels { get; set; } = [];
    public List<JunctionEntryDto> JunctionVoxels { get; set; } = [];
    public List<StructureInfoDto> StructureInfos { get; set; } = [];
    public List<DungeonEntranceDto> DungeonEntrances { get; set; } = [];
    public List<VoxelMaterialDto> VoxelMaterials { get; set; } = [];
    public int NextStructureId { get; set; }
}

public sealed class JunctionEntryDto
{
    public long X { get; set; }
    public long Y { get; set; }
    public long Z { get; set; }
    public byte Subtype { get; set; }
}

public sealed class StructureInfoDto
{
    public int StructureId { get; set; }
    public string Kind { get; set; } = string.Empty;
    public List<StructurePropertyDto> Properties { get; set; } = [];
}

public sealed class StructurePropertyDto
{
    public string Label { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}

public sealed class DungeonEntranceDto
{
    public int DungeonIndex { get; set; }
    public long X { get; set; }
    public long Y { get; set; }
    public long Z { get; set; }
}

public sealed class VoxelMaterialDto
{
    public long X { get; set; }
    public long Y { get; set; }
    public long Z { get; set; }
    public string MaterialId { get; set; } = string.Empty;
}

/// <summary>
/// Serializable metadata state — per-voxel annotations.
/// </summary>
public sealed class VoxelMetadataDto
{
    public List<VoxelByteEntryDto> Directions { get; set; } = [];
    public List<VoxelByteEntryDto> Markers { get; set; } = [];
    public List<VoxelIntEntryDto> StructureIds { get; set; } = [];
}

public sealed class VoxelByteEntryDto
{
    public long X { get; set; }
    public long Y { get; set; }
    public long Z { get; set; }
    public byte Value { get; set; }
}

public sealed class VoxelIntEntryDto
{
    public long X { get; set; }
    public long Y { get; set; }
    public long Z { get; set; }
    public int Value { get; set; }
}

/// <summary>
/// Serializable body material profile.
/// </summary>
public sealed class BodyMaterialProfileDto
{
    public string DefaultMaterialId { get; set; } = string.Empty;
    public List<DepthBandDto> DepthBands { get; set; } = [];
}

public sealed class DepthBandDto
{
    public float MinDepthPercent { get; set; }
    public float MaxDepthPercent { get; set; }
    public string PrimaryMaterialId { get; set; } = string.Empty;
    public List<VeinEntryDto> VeinEntries { get; set; } = [];
}

public sealed class VeinEntryDto
{
    public string MaterialId { get; set; } = string.Empty;
    public int CellSize { get; set; }
    public float SpawnChance { get; set; }
    public float MinRadius { get; set; }
    public float MaxRadius { get; set; }
    public float SizeExponent { get; set; }
    public float Rarity { get; set; } = 1.0f;
}

/// <summary>
/// Serializable monster instance for save/load.
/// </summary>
public sealed class MonsterInstanceDto
{
    public Guid Id { get; set; }
    public string SpeciesId { get; set; } = string.Empty;
    /// <summary>Canonical spatial position. If non-null, supersedes X/Y/DepthLevel during deserialization.</summary>
    public SpatialCoordinateDto? Position { get; set; }
    // Legacy flat fields — kept for migration from saves written before Position was added
    public float X { get; set; }
    public float Y { get; set; }
    public int DepthLevel { get; set; }
    /// <summary>Dungeon index within the celestial body (multi-dungeon isolation).</summary>
    public int DungeonIndex { get; set; }
    public float FacingAngle { get; set; }
    public double Health { get; set; }
    public double MaxHealth { get; set; }
    public int State { get; set; }
    public int Behavior { get; set; }

    // New fields for spec compliance
    public bool EverActivated { get; set; }
    public float StateTimer { get; set; }
    public double StaminaCurrent { get; set; } = 100.0;
    public double StaminaMax { get; set; } = 100.0;
    public double StaminaRegenPerSecond { get; set; } = 5.0;
    public double Strength { get; set; } = 10.0;
    public double Dexterity { get; set; } = 10.0;
    public double Intelligence { get; set; } = 10.0;
    public float OriginRoomCenterX { get; set; }
    public float OriginRoomCenterY { get; set; }
    public int OriginRoomRadius { get; set; }
    public bool IsCorridorSpawn { get; set; }
    public float BaseDamage { get; set; }

    // Body part wound/blood state (null = legacy save without body parts)
    public List<BodyPartDto>? BodyParts { get; set; }
    public BloodStateDto? Blood { get; set; }

    // Runtime properties formerly on MonsterConfig
    public float SpeedTilesPerSecond { get; set; } = 3f;
    public float AttackCooldown { get; set; } = 1.0f;
    public float AttackRange { get; set; } = 1.5f;
    public string SpritePrefix { get; set; } = string.Empty;
    public string DeadSpritePath { get; set; } = string.Empty;
    public string LootMaterialId { get; set; } = "mat_meat";
    public int LootCount { get; set; } = 1;
    public float CollisionRadius { get; set; } = 0.4f;

    /// <summary>Torso AABB half-width in tile space. Zero = derive from body on load.</summary>
    public float CollisionHalfWidth { get; set; }

    /// <summary>Torso AABB half-depth in tile space. Zero = derive from body on load.</summary>
    public float CollisionHalfDepth { get; set; }

    // Hand slots
    public HandSlotDto[] HandSlots { get; set; } = Array.Empty<HandSlotDto>();
    public int DominantHandSideIndex { get; set; } = 0;

    // Death / Decay (null fields indicate still alive)
    public bool IsDead { get; set; }
    public double? DeathGameTime { get; set; }
    public int? DecayStage { get; set; }
    public float? FacingAngleAtDeath { get; set; }
    public uint? BloodColorPacked { get; set; }
    public string? CauseOfDeath { get; set; }
    public int? StackHeight { get; set; }
    public int? HitCount { get; set; }

    /// <summary>
    /// Active death countdown timers at save time.
    /// Null when the creature is alive and healthy (no timers running).
    /// </summary>
    public List<DeathTimerDto>? ActiveTimers { get; set; }
}

/// <summary>
/// Serializable dropped item entity for save/load.
/// </summary>
public sealed class DroppedItemEntityDto
{
    public Guid Id { get; set; }
    /// <summary>Canonical spatial position. If non-null, supersedes X/Y/DepthLevel during deserialization.</summary>
    public SpatialCoordinateDto? Position { get; set; }
    // Legacy flat fields — kept for migration from saves written before Position was added
    public float X { get; set; }
    public float Y { get; set; }
    public int DepthLevel { get; set; }
    public Guid ItemId { get; set; }
    public string SourceSpeciesId { get; set; } = string.Empty;

    /// <summary>
    /// Game-time (in seconds) when this item was dropped. Used for scrap cleanup
    /// scheduling and placed furniture positioning. <see langword="null"/> for items
    /// dropped before this field was introduced (legacy saves).
    /// </summary>
    public double? GameSecondsDropped { get; set; }
}

/// <summary>
/// Serializable door instance for save/load.
/// </summary>
public sealed class DoorInstanceDto
{
    public Guid DoorId { get; set; }
    public int StructureId { get; set; }
    /// <summary>Canonical spatial position. If non-null, supersedes AbsX/AbsY/AbsZ during deserialization.</summary>
    public SpatialCoordinateDto? Position { get; set; }
    // Legacy flat fields — kept for migration from saves written before Position was added
    public long AbsX { get; set; }
    public long AbsY { get; set; }
    public long AbsZ { get; set; }
    public int Width { get; set; }
    public int FaceDirection { get; set; }
    public int HingeSide { get; set; }
    public int SwingDirection { get; set; }
    public float MaxSwingDegrees { get; set; }
    public float SwingSpeedDegreesPerSecond { get; set; }
    public int State { get; set; }
    public bool IsLocked { get; set; }
    public float CurrentAngleDegrees { get; set; }
    public float TargetAngleDegrees { get; set; }
    public Guid? LinkedKeyId { get; set; }
    public string MaterialId { get; set; } = string.Empty;
    public double Durability { get; set; }
    public double MaxDurability { get; set; }
    public double MaterialSurfaceHardness { get; set; }
    public bool IsTwoWaySwing { get; set; }
}

/// <summary>
/// Serializable per-level door configuration for save/load.
/// </summary>
public sealed class DoorLevelConfigDto
{
    public int LevelIndex { get; set; }
    public int DungeonIndex { get; set; }
    public int HingeSide { get; set; }
    public int SwingDirection { get; set; }
    public bool IsTwoWaySwing { get; set; }
}

/// <summary>
/// Serializable body part state for wound/blood persistence.
/// </summary>
public sealed class BodyPartDto
{
    public Guid ComponentId { get; set; }
    public string MaterialId { get; set; } = string.Empty;
    public int PartType { get; set; }
    /// <summary>Legacy single-severity field. Kept for backward compatibility with older saves.</summary>
    public int WoundSeverity { get; set; }
    public double BleedRateMultiplier { get; set; } = 1.0;
    public double Width { get; set; }
    public double Height { get; set; }
    public double Depth { get; set; }
    public int JointType { get; set; }
    public string? SpritePathTemplate { get; set; }

    // ── Wound Counts ─────────────────────────────────────────────────
    public int ScratchCount { get; set; }
    public int CutCount { get; set; }
    public int DeepWoundCount { get; set; }
    public int BluntCutCount { get; set; }
    public int BluntDeepWoundCount { get; set; }
    public bool IsSevered { get; set; }

    /// <summary>Species severance bleed (litres/sec) when <see cref="IsSevered"/>; 0 = legacy default at runtime.</summary>
    public double AppliedSeveranceBleedLitresPerSec { get; set; }

    // ── Organ Containment (Phase 5, Task 5.1) ────────────────────────
    public string? ParentBodyPartId { get; set; }
    public List<string>? ChildOrganIds { get; set; }
    public float? OrganHealth { get; set; }
    public string? OrganType { get; set; }

    /// <summary>
    /// Lateral placement for paired parts (0 = left, 1 = right in layout; even/odd heuristics).
    /// Required for correct limb rendering; was missing in older saves (defaults to 0).
    /// </summary>
    public int SideIndex { get; set; }

    // ── Equipment (Phase 5, Task 5.2) ────────────────────────────────
    public List<WornItemEntryDto>? WornItems { get; set; }
    public string? HeldItemId { get; set; }
    public float AimedStrikePenalty { get; set; }
}

/// <summary>
/// Serializable blood volume state for wound/blood persistence.
/// </summary>
public sealed class BloodStateDto
{
    public double TotalVolume { get; set; }
    public double CurrentVolume { get; set; }
    public int Type { get; set; }
    public uint BloodColorPacked { get; set; } = 0xFF0000FF;
}
