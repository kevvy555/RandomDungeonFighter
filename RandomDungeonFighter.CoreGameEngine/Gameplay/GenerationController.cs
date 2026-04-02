using RandomDungeonFighter.Application.DungeonGen;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using System;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

public sealed class GenerationController
{
    private const int MinRoomCountValue = 1;
    private const int MaxRoomCountValue = 1000;
    private const int MinRoomSizeValue = 1;
    private const int MaxRoomSizeValue = 1000;
    private const int MinPassageWidthValue = 1;
    private const int MaxPassageWidthValue = 20;
    private const int MinRoomSpacingValue = 1;
    private const int MaxRoomSpacingValue = 1000;
    private const int MinDungeonLevelsValue = 1;
    private const int MaxDungeonLevelsValue = 100;
    private const int MinLevelSpacingValue = 1;
    private const int MaxLevelSpacingValue = 50;
    private const int MinDungeonCountValue = 1;
    private const int MinCorridorLengthValue = 1;
    private const int MaxCorridorLengthValue = 1000;
    private const int MinCorridorWidthValue = 1;
    private const int MaxCorridorWidthValue = 20;
    private const int MinDoorWidthValue = 1;
    private const int MaxDoorWidthValue = 10;
    private const int MinDoorCountValue = 0;
    private const int MaxDoorCountValue = 100;
    private const int MinDoorSpacingValue = 1;
    private const int MaxDoorSpacingValue = 10;
    private const int MinPolygonVerticesValue = 3;
    private const int MaxPolygonVerticesValue = 32;
    private const int MinStructureSpacingValue = 0;
    private const int MaxStructureSpacingValue = 100;
    private const int MinPlacementAttemptsValue = 1;
    private const int MaxPlacementAttemptsValue = 100;
    private const int MinMonsterBaseBudgetValue = 1;
    private const int MaxMonsterBaseBudgetValue = 100_000;
    private const int MinMaxMonstersPerRoomValue = 1;
    private const int MaxMaxMonstersPerRoomValue = 200;
    private const int MinMaxMonstersPerCorridorValue = 1;
    private const int MaxMaxMonstersPerCorridorValue = 50;
    private const int MinMonsterMaxPerLevelValue = 1;
    private const int MaxMonsterMaxPerLevelValue = 2000;

    public const int SettingCount = 7;

    public int SettingIndex { get; private set; }

    public int SegmentSizeIndex { get; private set; } = SegmentSize.DefaultIndex;
    public int CurrentSegmentSize => SegmentSize.AtIndex(SegmentSizeIndex);

    public int RoomCount { get; private set; } = 20;
    public int MinRoomCount { get; private set; } = 1;
    public int MinRoomSize { get; private set; } = 8;
    public int MaxRoomSize { get; private set; } = 24;
    public int MinRoomSpacing { get; private set; } = 10;
    public int MaxRoomSpacing { get; private set; } = 100;
    public int MinPassageWidth { get; private set; } = 2;
    public int MaxPassageWidth { get; private set; } = 6;

    // Level allocation — absolute Z-slice range (auto-calculated from planet, user-adjustable)
    public int MinLevel { get; private set; }
    public int MaxLevel { get; private set; }

    // Segment allocation
    public int MinSegments { get; private set; } = 1;
    public int MaxSegments { get; private set; }
    public bool AllSegments { get; private set; } = true;
    public bool RandomSegments { get; private set; }

    // Multiple isolated dungeons
    public int MinDungeonCount { get; private set; } = 1;
    public int MaxDungeonCount { get; private set; } = 1;

    // Per-dungeon level count
    public int MinDungeonLevels { get; private set; } = 2;
    public int MaxDungeonLevels { get; private set; } = 10;

    // Level spacing — per-level gap is randomised between Min and Max
    public int MinLevelSpacing { get; private set; } = 1;
    public int MaxLevelSpacing { get; private set; } = 3;

    public int MinPlanetSize { get; private set; } = 2;
    public int MaxPlanetSize { get; private set; } = 4;

    public bool EnableCircles { get; set; } = true;
    public bool EnableSquares { get; set; } = true;
    public bool EnableRectangles { get; set; } = true;
    public bool EnablePolygons { get; set; } = true;

    // Corridor parameters
    public int MinCorridorLength { get; private set; } = 5;
    public int MaxCorridorLength { get; private set; } = 50;
    public int MinCorridorWidth { get; private set; } = 2;
    public int MaxCorridorWidth { get; private set; } = 6;

    // Junction chance percentages (must sum to 100)
    public int JunctionRoomChancePercent { get; private set; } = 50;
    public int CrossJunctionPercent { get; private set; } = 20;
    public int TJunctionPercent { get; private set; } = 20;
    public int RightTurnPercent { get; private set; } = 15;
    public int LeftTurnPercent { get; private set; } = 15;
    public int DeadEndPercent { get; private set; } = 15;

    // Door parameters
    public int MinDoorsPerCorridor { get; private set; }
    public int MaxDoorsPerCorridor { get; private set; } = 3;
    public int MinDoorsPerRoom { get; private set; } = 1;
    public int MaxDoorsPerRoom { get; private set; } = 4;
    public int MinDoorWidth { get; private set; } = 1;
    public int MaxDoorWidth { get; private set; } = 3;
    public int MinimumDoorSpacing { get; private set; } = 3;
    public int LockedDoorPercent { get; private set; } = 15;
    public Doors.DoorSwingMode DoorSwingMode { get; private set; } = Doors.DoorSwingMode.Random;

    // Polygon room parameters
    public int MinPolygonVertices { get; private set; } = 5;
    public int MaxPolygonVertices { get; private set; } = 12;

    // Stair generation
    public int StairChancePercent { get; private set; } = 15;

    // Monster spawning parameters
    public int MonsterBaseBudget { get; private set; } = 500;
    public int MaxMonstersPerRoom { get; private set; } = 20;
    public int MaxMonstersPerCorridor { get; private set; } = 5;
    public int MonsterMaxPerLevel { get; private set; } = 2000;

    // Spacing and placement
    public int MinimumStructureSpacing { get; private set; } = 2;
    public int MaxPlacementAttempts { get; private set; } = 20;
    public int DungeonSeed { get; private set; }

    public float PlayerSpeedTilesPerSecond { get; set; } = 6f;

    // Region names
    public string GalaxyName { get; set; } = "Default Galaxy";
    public string SolarSystemName { get; set; } = "Default System";
    public string CelestialBodyName { get; set; } = "Dungeon Planet";
    public string DungeonName { get; set; } = "The Dungeon";

    // ── Slider bound accessors ──

    public int RoomCountMin => MinRoomCountValue;
    public int RoomCountMax => MaxRoomCountValue;
    public int MinRoomCountMin => MinRoomCountValue;
    public int MinRoomCountMax => MaxRoomCountValue;
    public int MinRoomSizeMin => MinRoomSizeValue;
    public int MinRoomSizeMax => MaxRoomSizeValue;
    public int MaxRoomSizeMin => MinRoomSizeValue;
    public int MaxRoomSizeMax => MaxRoomSizeValue;
    public int MinPassageWidthMin => MinPassageWidthValue;
    public int MinPassageWidthMax => MaxPassageWidthValue;
    public int MaxPassageWidthMin => MinPassageWidthValue;
    public int MaxPassageWidthMax => MaxPassageWidthValue;
    public int MinRoomSpacingMin => MinRoomSpacingValue;
    public int MinRoomSpacingMax => MaxRoomSpacingValue;
    public int MaxRoomSpacingMin => MinRoomSpacingValue;
    public int MaxRoomSpacingMax => MaxRoomSpacingValue;
    public int MinDungeonLevelsMin => MinDungeonLevelsValue;
    public int MinDungeonLevelsMax => MaxDungeonLevelsValue;
    public int MaxDungeonLevelsMin => MinDungeonLevelsValue;
    public int MaxDungeonLevelsMax => MaxDungeonLevelsValue;
    public int MinLevelSpacingMin => MinLevelSpacingValue;
    public int MinLevelSpacingMax => MaxLevelSpacingValue;
    public int MaxLevelSpacingMin => MinLevelSpacingValue;
    public int MaxLevelSpacingMax => MaxLevelSpacingValue;
    public int MinCorridorLengthMin => MinCorridorLengthValue;
    public int MinCorridorLengthMax => MaxCorridorLengthValue;
    public int MaxCorridorLengthMin => MinCorridorLengthValue;
    public int MaxCorridorLengthMax => MaxCorridorLengthValue;
    public int MinCorridorWidthMin => MinCorridorWidthValue;
    public int MinCorridorWidthMax => MaxCorridorWidthValue;
    public int MaxCorridorWidthMin => MinCorridorWidthValue;
    public int MaxCorridorWidthMax => MaxCorridorWidthValue;
    public int MinDoorWidthMin => MinDoorWidthValue;
    public int MinDoorWidthMax => MaxDoorWidthValue;
    public int MaxDoorWidthMin => MinDoorWidthValue;
    public int MaxDoorWidthMax => MaxDoorWidthValue;
    public int MinDoorsPerCorridorMin => MinDoorCountValue;
    public int MinDoorsPerCorridorMax => MaxDoorCountValue;
    public int MaxDoorsPerCorridorMin => MinDoorCountValue;
    public int MaxDoorsPerCorridorMax => MaxDoorCountValue;
    public int MinDoorsPerRoomMin => MinDoorCountValue;
    public int MinDoorsPerRoomMax => MaxDoorCountValue;
    public int MaxDoorsPerRoomMin => MinDoorCountValue;
    public int MaxDoorsPerRoomMax => MaxDoorCountValue;
    public int MinimumDoorSpacingMin => MinDoorSpacingValue;
    public int MinimumDoorSpacingMax => MaxDoorSpacingValue;
    public int LockedDoorPercentMin => 0;
    public int LockedDoorPercentMax => 100;
    public int MinPolygonVerticesMin => MinPolygonVerticesValue;
    public int MinPolygonVerticesMax => MaxPolygonVerticesValue;
    public int MaxPolygonVerticesMin => MinPolygonVerticesValue;
    public int MaxPolygonVerticesMax => MaxPolygonVerticesValue;
    public int MinimumStructureSpacingMin => MinStructureSpacingValue;
    public int MinimumStructureSpacingMax => MaxStructureSpacingValue;
    public int MaxPlacementAttemptsMin => MinPlacementAttemptsValue;
    public int MaxPlacementAttemptsMax => MaxPlacementAttemptsValue;
    public int MonsterBaseBudgetMin => MinMonsterBaseBudgetValue;
    public int MonsterBaseBudgetMax => MaxMonsterBaseBudgetValue;
    public int MaxMonstersPerRoomMin => MinMaxMonstersPerRoomValue;
    public int MaxMonstersPerRoomMax => MaxMaxMonstersPerRoomValue;
    public int MaxMonstersPerCorridorMin => MinMaxMonstersPerCorridorValue;
    public int MaxMonstersPerCorridorMax => MaxMaxMonstersPerCorridorValue;
    public int MonsterMaxPerLevelMin => MinMonsterMaxPerLevelValue;
    public int MonsterMaxPerLevelMax => MaxMonsterMaxPerLevelValue;

    // ── Auto-calculated bounds (recalculated when planet size changes) ──

    /// <summary>Lowest possible absolute Z tile for the current max planet radius.</summary>
    public int LevelSliderMin { get; private set; }

    /// <summary>Highest possible absolute Z tile for the current max planet radius.</summary>
    public int LevelSliderMax { get; private set; }

    /// <summary>Maximum number of segments overlapping the sphere for the current max planet radius.</summary>
    public int SegmentSliderMax { get; private set; } = 1;

    /// <summary>
    /// Estimated maximum number of dungeons that can fit given current settings.
    /// Used as the hard maximum for the dungeon count slider.
    /// </summary>
    public int DungeonCountSliderMax { get; private set; } = 1;

    /// <summary>
    /// Raised after <see cref="RecalculateDerivedBounds"/> runs so the UI can
    /// refresh dynamic slider ranges (level, segment, dungeon count).
    /// </summary>
    public event Action OnDerivedBoundsChanged;

    public GenerationController()
    {
        RecalculateDerivedBounds();
    }

    // ── Setters ──

    public void MoveSettingIndex(int delta)
    {
        SettingIndex = Math.Clamp(SettingIndex + delta, 0, SettingCount - 1);
    }

    public void CycleSegmentSize(int delta)
    {
        SegmentSizeIndex = Math.Clamp(SegmentSizeIndex + delta, 0, SegmentSize.AllowedSizes.Length - 1);
        RecalculateDerivedBounds();
    }

    public void SetSegmentSizeIndex(int index)
    {
        SegmentSizeIndex = Math.Clamp(index, 0, SegmentSize.AllowedSizes.Length - 1);
        RecalculateDerivedBounds();
    }

    public void AdjustSelectedSetting(int delta)
    {
        switch (SettingIndex)
        {
            case 0: SetRoomCount(RoomCount + delta); break;
            case 1: SetMinRoomSize(MinRoomSize + delta); break;
            case 2: SetMaxRoomSize(MaxRoomSize + delta); break;
            case 3: SetMinPassageWidth(MinPassageWidth + delta); break;
            case 4: SetMaxPassageWidth(MaxPassageWidth + delta); break;
            case 5: SetMinRoomSpacing(MinRoomSpacing + delta); break;
            case 6: SetMaxRoomSpacing(MaxRoomSpacing + delta); break;
        }
    }

    public void SetRoomCount(int value) { RoomCount = value; RecalculateDungeonCountMax(); }
    public void SetMinRoomCount(int value) { MinRoomCount = Math.Clamp(value, MinRoomCountValue, MaxRoomCountValue); RecalculateDungeonCountMax(); }
    public void SetMinRoomSize(int value) { MinRoomSize = value; RecalculateDungeonCountMax(); }
    public void SetMaxRoomSize(int value) { MaxRoomSize = value; RecalculateDungeonCountMax(); }
    public void SetMinRoomSpacing(int value) { MinRoomSpacing = Math.Clamp(value, MinRoomSpacingValue, MaxRoomSpacingValue); RecalculateDungeonCountMax(); }
    public void SetMaxRoomSpacing(int value) { MaxRoomSpacing = Math.Clamp(value, MinRoomSpacingValue, MaxRoomSpacingValue); RecalculateDungeonCountMax(); }
    public void SetMinPassageWidth(int value) { MinPassageWidth = value; RecalculateDungeonCountMax(); }
    public void SetMaxPassageWidth(int value) { MaxPassageWidth = value; RecalculateDungeonCountMax(); }

    public void SetMinLevel(int value) { MinLevel = Math.Clamp(value, LevelSliderMin, LevelSliderMax); RecalculateDungeonCountMax(); }
    public void SetMaxLevel(int value) { MaxLevel = Math.Clamp(value, LevelSliderMin, LevelSliderMax); RecalculateDungeonCountMax(); }

    public void SetMinSegments(int value) { MinSegments = Math.Clamp(value, 1, SegmentSliderMax); RecalculateDungeonCountMax(); }
    public void SetMaxSegments(int value) { MaxSegments = Math.Clamp(value, 1, SegmentSliderMax); RecalculateDungeonCountMax(); }

    public void SetAllSegments(bool value)
    {
        AllSegments = value;
        if (value) RandomSegments = false;
    }

    public void SetRandomSegments(bool value)
    {
        RandomSegments = value;
        if (value) AllSegments = false;
    }

    public void SetMinDungeonCount(int value) => MinDungeonCount = Math.Clamp(value, MinDungeonCountValue, DungeonCountSliderMax);
    public void SetMaxDungeonCount(int value) => MaxDungeonCount = Math.Clamp(value, MinDungeonCountValue, DungeonCountSliderMax);

    public void SetMinDungeonLevels(int value) { MinDungeonLevels = Math.Clamp(value, MinDungeonLevelsValue, MaxDungeonLevelsValue); RecalculateDungeonCountMax(); }
    public void SetMaxDungeonLevels(int value) { MaxDungeonLevels = Math.Clamp(value, MinDungeonLevelsValue, MaxDungeonLevelsValue); RecalculateDungeonCountMax(); }
    public void SetMinLevelSpacing(int value) { MinLevelSpacing = Math.Clamp(value, MinLevelSpacingValue, MaxLevelSpacingValue); RecalculateDungeonCountMax(); }
    public void SetMaxLevelSpacing(int value) { MaxLevelSpacing = Math.Clamp(value, MinLevelSpacingValue, MaxLevelSpacingValue); RecalculateDungeonCountMax(); }

    public void SetMinCorridorLength(int value) => MinCorridorLength = Math.Clamp(value, MinCorridorLengthValue, MaxCorridorLengthValue);
    public void SetMaxCorridorLength(int value) => MaxCorridorLength = Math.Clamp(value, MinCorridorLengthValue, MaxCorridorLengthValue);
    public void SetMinCorridorWidth(int value) => MinCorridorWidth = Math.Clamp(value, MinCorridorWidthValue, MaxCorridorWidthValue);
    public void SetMaxCorridorWidth(int value) => MaxCorridorWidth = Math.Clamp(value, MinCorridorWidthValue, MaxCorridorWidthValue);

    public void SetJunctionRoomChancePercent(int value) => JunctionRoomChancePercent = Math.Clamp(value, 0, 100);
    public void SetCrossJunctionPercent(int value) => CrossJunctionPercent = Math.Clamp(value, 0, 100);
    public void SetTJunctionPercent(int value) => TJunctionPercent = Math.Clamp(value, 0, 100);
    public void SetRightTurnPercent(int value) => RightTurnPercent = Math.Clamp(value, 0, 100);
    public void SetLeftTurnPercent(int value) => LeftTurnPercent = Math.Clamp(value, 0, 100);
    public void SetDeadEndPercent(int value) => DeadEndPercent = Math.Clamp(value, 0, 100);
    public int JunctionPercentTotal => CrossJunctionPercent + TJunctionPercent + RightTurnPercent + LeftTurnPercent + DeadEndPercent;

    public void SetMinDoorsPerCorridor(int value) => MinDoorsPerCorridor = Math.Clamp(value, MinDoorCountValue, MaxDoorCountValue);
    public void SetMaxDoorsPerCorridor(int value) => MaxDoorsPerCorridor = Math.Clamp(value, MinDoorCountValue, MaxDoorCountValue);
    public void SetMinDoorsPerRoom(int value) => MinDoorsPerRoom = Math.Clamp(value, MinDoorCountValue, MaxDoorCountValue);
    public void SetMaxDoorsPerRoom(int value) => MaxDoorsPerRoom = Math.Clamp(value, MinDoorCountValue, MaxDoorCountValue);
    public void SetMinDoorWidth(int value) => MinDoorWidth = Math.Clamp(value, MinDoorWidthValue, MaxDoorWidthValue);
    public void SetMaxDoorWidth(int value) => MaxDoorWidth = Math.Clamp(value, MinDoorWidthValue, MaxDoorWidthValue);
    public void SetMinimumDoorSpacing(int value) => MinimumDoorSpacing = Math.Clamp(value, MinDoorSpacingValue, MaxDoorSpacingValue);
    public void SetLockedDoorPercent(int value) => LockedDoorPercent = Math.Clamp(value, 0, 100);
    public void SetDoorSwingMode(Doors.DoorSwingMode value) => DoorSwingMode = value;

    public void SetMinPolygonVertices(int value) => MinPolygonVertices = Math.Clamp(value, MinPolygonVerticesValue, MaxPolygonVerticesValue);
    public void SetMaxPolygonVertices(int value) => MaxPolygonVertices = Math.Clamp(value, MinPolygonVerticesValue, MaxPolygonVerticesValue);

    public void SetMinimumStructureSpacing(int value) => MinimumStructureSpacing = Math.Clamp(value, MinStructureSpacingValue, MaxStructureSpacingValue);
    public void SetMaxPlacementAttempts(int value) => MaxPlacementAttempts = Math.Clamp(value, MinPlacementAttemptsValue, MaxPlacementAttemptsValue);
    public void SetDungeonSeed(int value) => DungeonSeed = value;
    public void SetStairChancePercent(int value) => StairChancePercent = Math.Clamp(value, 1, 100);
    public void SetMonsterBaseBudget(int value) => MonsterBaseBudget = Math.Clamp(value, MinMonsterBaseBudgetValue, MaxMonsterBaseBudgetValue);
    public void SetMaxMonstersPerRoom(int value) => MaxMonstersPerRoom = Math.Clamp(value, MinMaxMonstersPerRoomValue, MaxMaxMonstersPerRoomValue);
    public void SetMaxMonstersPerCorridor(int value) => MaxMonstersPerCorridor = Math.Clamp(value, MinMaxMonstersPerCorridorValue, MaxMaxMonstersPerCorridorValue);
    public void SetMonsterMaxPerLevel(int value) => MonsterMaxPerLevel = Math.Clamp(value, MinMonsterMaxPerLevelValue, MaxMonsterMaxPerLevelValue);

    public void SetMinPlanetSize(int value)
    {
        MinPlanetSize = Math.Clamp(value, 1, 10);
        RecalculateDerivedBounds();
    }

    public void SetMaxPlanetSize(int value)
    {
        MaxPlanetSize = Math.Clamp(value, 1, 10);
        RecalculateDerivedBounds();
    }

    // ── Derived bounds recalculation ──

    /// <summary>
    /// Recalculates slider bounds that depend on planet size and segment size.
    /// Called when planet size or segment size changes.
    /// </summary>
    public void RecalculateDerivedBounds(bool fireEvent = true)
    {
        var maxR = Math.Max(MinPlanetSize, MaxPlanetSize);
        var segSize = CurrentSegmentSize;

        // Level bounds: full Z range of the sphere in absolute tile coordinates.
        // A sphere centred at 0.5 with radius R spans [0.5 - R, 0.5 + R] in world Z.
        var (minAbsZ, maxAbsZ) = ComputeLevelBounds(maxR, segSize);
        LevelSliderMin = minAbsZ;
        LevelSliderMax = maxAbsZ;

        // Clamp current values to new bounds, defaulting to full range
        if (MinLevel == 0 && MaxLevel == 0)
        {
            MinLevel = LevelSliderMin;
            MaxLevel = LevelSliderMax;
        }
        else
        {
            MinLevel = Math.Clamp(MinLevel, LevelSliderMin, LevelSliderMax);
            MaxLevel = Math.Clamp(MaxLevel, LevelSliderMin, LevelSliderMax);
        }

        // Segment bounds: approximate number of segments overlapping the sphere
        SegmentSliderMax = ComputeMaxSegments(maxR);
        MinSegments = Math.Clamp(MinSegments, 1, SegmentSliderMax);
        MaxSegments = Math.Clamp(MaxSegments == 0 ? SegmentSliderMax : MaxSegments, 1, SegmentSliderMax);

        // Dungeon count max: estimated from available tiles
        DungeonCountSliderMax = ComputeMaxDungeonCount();
        MinDungeonCount = Math.Clamp(MinDungeonCount, MinDungeonCountValue, DungeonCountSliderMax);
        MaxDungeonCount = Math.Clamp(MaxDungeonCount, MinDungeonCountValue, DungeonCountSliderMax);

        if (fireEvent) OnDerivedBoundsChanged?.Invoke();
    }

    /// <summary>
    /// Lightweight recalculation that only updates the dungeon count max
    /// (used when room/passage/level settings change but planet/segment size hasn't).
    /// </summary>
    private void RecalculateDungeonCountMax()
    {
        DungeonCountSliderMax = ComputeMaxDungeonCount();
        MinDungeonCount = Math.Clamp(MinDungeonCount, MinDungeonCountValue, DungeonCountSliderMax);
        MaxDungeonCount = Math.Clamp(MaxDungeonCount, MinDungeonCountValue, DungeonCountSliderMax);
        OnDerivedBoundsChanged?.Invoke();
    }

    /// <summary>
    /// Computes the full Z-slice range of a sphere in absolute tile coordinates.
    /// Uses the largest planet radius and centres at 0.5 (origin segment centre).
    /// </summary>
    public static (int MinAbsZ, int MaxAbsZ) ComputeLevelBounds(int radius, int segmentSize)
    {
        var centerZ = 0.5;
        var minWorldZ = centerZ - radius;
        var maxWorldZ = centerZ + radius;
        var minAbsZ = (int)Math.Ceiling(minWorldZ * segmentSize);
        var maxAbsZ = (int)Math.Floor(maxWorldZ * segmentSize);
        return (minAbsZ, maxAbsZ);
    }

    /// <summary>
    /// Approximate number of segments overlapping a sphere of the given radius.
    /// Uses the bounding box volume as an upper bound: (2R+1)^3 covers the
    /// worst case (sphere aligned to segment boundaries).
    /// </summary>
    public static int ComputeMaxSegments(int radius)
    {
        var side = 2 * radius + 1;
        return Math.Max(1, side * side * side);
    }

    /// <summary>
    /// Estimates the maximum number of separate dungeons that can fit given current settings.
    /// Total available tiles = (level Z range) * (segment XY footprint from MaxSegments).
    /// Per-dungeon estimate = RoomCount * avgRoomArea * avgDungeonLevels * passageOverhead.
    /// </summary>
    private int ComputeMaxDungeonCount()
    {
        var segSize = CurrentSegmentSize;

        // Total available tiles from level allocation (Z range) and segment allocation
        var zLevels = Math.Max(1, MaxLevel - MinLevel + 1);
        var xyTilesPerSegment = (long)segSize * segSize;
        var totalTiles = (long)Math.Max(1, MaxSegments) * xyTilesPerSegment * zLevels;

        // Estimated tiles used per dungeon
        var avgRoomRadius = Math.Max(2, (MinRoomSize + MaxRoomSize) / 4);
        var avgRoomArea = (long)(avgRoomRadius * 2 + 1) * (avgRoomRadius * 2 + 1);
        var avgLevels = Math.Max(1, (MinDungeonLevels + MaxDungeonLevels) / 2);
        var avgRoomSpacing = Math.Max(1, (MinRoomSpacing + MaxRoomSpacing) / 2);
        var avgPassageWidth = Math.Max(1, (MinPassageWidth + MaxPassageWidth) / 2);
        var passageOverhead = 1.0 + (avgPassageWidth * avgRoomSpacing * 0.01);
        var estimatedPerDungeon = (long)(Math.Max(MinRoomCount, RoomCount) * avgRoomArea * avgLevels * passageOverhead);
        if (estimatedPerDungeon <= 0) estimatedPerDungeon = 1;

        var max = (int)Math.Min(1000, totalTiles / estimatedPerDungeon);
        return Math.Max(1, max);
    }

    // ── Config building ──

    public SessionConfig BuildConfig(int seed)
    {
        return new SessionConfig(
            SegmentSizeTiles: CurrentSegmentSize,
            Seed: seed,
            PlayerSpeedTilesPerSecond: PlayerSpeedTilesPerSecond,
            RoomCount: RoomCount,
            MinRoomCount: MinRoomCount,
            MinRoomSize: MinRoomSize,
            MaxRoomSize: MaxRoomSize,
            MinRoomSpacing: MinRoomSpacing,
            MaxRoomSpacing: MaxRoomSpacing,
            EnableCircles: EnableCircles,
            EnableSquares: EnableSquares,
            EnableRectangles: EnableRectangles,
            EnablePolygons: EnablePolygons,
            MinPassageWidth: MinPassageWidth,
            MaxPassageWidth: MaxPassageWidth,
            MinCorridorLength: MinCorridorLength,
            MaxCorridorLength: MaxCorridorLength,
            MinCorridorWidth: MinCorridorWidth,
            MaxCorridorWidth: MaxCorridorWidth,
            JunctionRoomChancePercent: JunctionRoomChancePercent,
            CrossJunctionPercent: CrossJunctionPercent,
            TJunctionPercent: TJunctionPercent,
            RightTurnPercent: RightTurnPercent,
            LeftTurnPercent: LeftTurnPercent,
            DeadEndPercent: DeadEndPercent,
            MinDoorsPerCorridor: MinDoorsPerCorridor,
            MaxDoorsPerCorridor: MaxDoorsPerCorridor,
            MinDoorsPerRoom: MinDoorsPerRoom,
            MaxDoorsPerRoom: MaxDoorsPerRoom,
            MinDoorWidth: MinDoorWidth,
            MaxDoorWidth: MaxDoorWidth,
            MinimumDoorSpacing: MinimumDoorSpacing,
            LockedDoorPercent: LockedDoorPercent,
            DoorSwingMode: (int)DoorSwingMode,
            MinPolygonVertices: MinPolygonVertices,
            MaxPolygonVertices: MaxPolygonVertices,
            MinimumStructureSpacing: MinimumStructureSpacing,
            MaxPlacementAttempts: MaxPlacementAttempts,
            DungeonSeed: DungeonSeed,
            StairChancePercent: StairChancePercent,
            MinLevel: MinLevel,
            MaxLevel: MaxLevel,
            MinSegments: MinSegments,
            MaxSegments: MaxSegments,
            AllSegments: AllSegments,
            RandomSegments: RandomSegments,
            MinDungeonCount: MinDungeonCount,
            MaxDungeonCount: MaxDungeonCount,
            MinDungeonLevels: MinDungeonLevels,
            MaxDungeonLevels: MaxDungeonLevels,
            MinLevelSpacing: MinLevelSpacing,
            MaxLevelSpacing: MaxLevelSpacing,
            GalaxyName: GalaxyName,
            SolarSystemName: SolarSystemName,
            CelestialBodyName: CelestialBodyName,
            DungeonName: DungeonName,
            MonsterBaseBudget: MonsterBaseBudget,
            MaxMonstersPerRoom: MaxMonstersPerRoom,
            MaxMonstersPerCorridor: MaxMonstersPerCorridor,
            MonsterMaxPerLevel: MonsterMaxPerLevel);
    }

    public SessionConfig StartSession(EntityId characterId, int seed)
    {
        var config = BuildConfig(seed);
        GameSessionStore.StartNewWithSpatial(characterId, config);
        return config;
    }

    public SessionConfig StartSessionOnCelestialBody(EntityId characterId, int seed)
    {
        var config = BuildConfig(seed);
        GameSessionStore.StartOnCelestialBody(characterId, config, MinPlanetSize, MaxPlanetSize);
        return config;
    }

    /// <summary>
    /// Generates all celestial bodies and their dungeons without starting a game session.
    /// Returns preview data suitable for rendering Z-slice cross-sections.
    /// </summary>
    public DungeonPreviewData GeneratePreview(int seed)
    {
        var config = BuildConfig(seed);
        var planetRng = new Random(seed ^ 0x3A7F1B2C);
        int PickRadius() => MinPlanetSize >= MaxPlanetSize ? MinPlanetSize : planetRng.Next(MinPlanetSize, MaxPlanetSize + 1);

        var bodies = new (string Name, SphereRegionShape Shape, int DerivedSeed)[]
        {
            (CelestialBodyName, new SphereRegionShape(0.5, 0.5, 0.5, PickRadius()), SeedDeriver.DeriveRegionSeed(seed, Guid.Empty)),
            ("Nearby Moon", new SphereRegionShape(10.5, 0.5, 0.5, PickRadius()), SeedDeriver.DeriveRegionSeed(seed, new Guid("00000000-0000-0000-0000-000000000001"))),
            ("Gas Giant", new SphereRegionShape(0.5, 14.5, 0.5, PickRadius()), SeedDeriver.DeriveRegionSeed(seed, new Guid("00000000-0000-0000-0000-000000000002"))),
            ("Ice World", new SphereRegionShape(-8.5, -5.5, 8.5, PickRadius()), SeedDeriver.DeriveRegionSeed(seed, new Guid("00000000-0000-0000-0000-000000000003"))),
            ("Mining Asteroid", new SphereRegionShape(5.5, 3.5, -6.5, PickRadius()), SeedDeriver.DeriveRegionSeed(seed, new Guid("00000000-0000-0000-0000-000000000004"))),
            ("Distant Star", new SphereRegionShape(22.5, 0.5, 16.5, PickRadius()), SeedDeriver.DeriveRegionSeed(seed, new Guid("00000000-0000-0000-0000-000000000005")))
        };

        var preview = new DungeonPreviewData { SegmentSize = config.SegmentSizeTiles };

        foreach (var (name, shape, derivedSeed) in bodies)
        {
            var result = SphereDungeonGenerator.Generate(shape, config, config.SegmentSizeTiles, derivedSeed);
            preview.Planets.Add(new DungeonPreviewData.PlanetPreview(name, shape, result.DigState, result.Layout));
        }

        return preview;
    }

    // ── Preset capture / apply ──

    /// <summary>
    /// Captures all current settings into a new <see cref="DungeonGenerationPreset"/>.
    /// </summary>
    public DungeonGenerationPreset CapturePreset(string name) => new()
    {
        Name = name,
        SegmentSizeIndex = SegmentSizeIndex,
        RoomCount = RoomCount,
        MinRoomCount = MinRoomCount,
        MinRoomSize = MinRoomSize,
        MaxRoomSize = MaxRoomSize,
        MinRoomSpacing = MinRoomSpacing,
        MaxRoomSpacing = MaxRoomSpacing,
        MinPassageWidth = MinPassageWidth,
        MaxPassageWidth = MaxPassageWidth,
        MinPlanetSize = MinPlanetSize,
        MaxPlanetSize = MaxPlanetSize,
        MinLevel = MinLevel,
        MaxLevel = MaxLevel,
        MinSegments = MinSegments,
        MaxSegments = MaxSegments,
        AllSegments = AllSegments,
        RandomSegments = RandomSegments,
        MinDungeonCount = MinDungeonCount,
        MaxDungeonCount = MaxDungeonCount,
        MinDungeonLevels = MinDungeonLevels,
        MaxDungeonLevels = MaxDungeonLevels,
        MinLevelSpacing = MinLevelSpacing,
        MaxLevelSpacing = MaxLevelSpacing,
        EnableCircles = EnableCircles,
        EnableSquares = EnableSquares,
        EnableRectangles = EnableRectangles,
        EnablePolygons = EnablePolygons,
        GalaxyName = GalaxyName,
        SolarSystemName = SolarSystemName,
        CelestialBodyName = CelestialBodyName,
        DungeonName = DungeonName,
        MinCorridorLength = MinCorridorLength,
        MaxCorridorLength = MaxCorridorLength,
        MinCorridorWidth = MinCorridorWidth,
        MaxCorridorWidth = MaxCorridorWidth,
        JunctionRoomChancePercent = JunctionRoomChancePercent,
        CrossJunctionPercent = CrossJunctionPercent,
        TJunctionPercent = TJunctionPercent,
        RightTurnPercent = RightTurnPercent,
        LeftTurnPercent = LeftTurnPercent,
        DeadEndPercent = DeadEndPercent,
        MinDoorsPerCorridor = MinDoorsPerCorridor,
        MaxDoorsPerCorridor = MaxDoorsPerCorridor,
        MinDoorsPerRoom = MinDoorsPerRoom,
        MaxDoorsPerRoom = MaxDoorsPerRoom,
        MinDoorWidth = MinDoorWidth,
        MaxDoorWidth = MaxDoorWidth,
        MinimumDoorSpacing = MinimumDoorSpacing,
        LockedDoorPercent = LockedDoorPercent,
        DoorSwingMode = (int)DoorSwingMode,
        MinPolygonVertices = MinPolygonVertices,
        MaxPolygonVertices = MaxPolygonVertices,
        MinimumStructureSpacing = MinimumStructureSpacing,
        MaxPlacementAttempts = MaxPlacementAttempts,
        DungeonSeed = DungeonSeed,
        StairChancePercent = StairChancePercent,
        MonsterBaseBudget = MonsterBaseBudget,
        MaxMonstersPerRoom = MaxMonstersPerRoom,
        MaxMonstersPerCorridor = MaxMonstersPerCorridor,
        MonsterMaxPerLevel = MonsterMaxPerLevel,
    };

    /// <summary>
    /// Applies all settings from a <see cref="DungeonGenerationPreset"/> to this controller
    /// and fires <see cref="OnDerivedBoundsChanged"/> once when complete.
    /// </summary>
    public void ApplyPreset(DungeonGenerationPreset preset)
    {
        // Non-derived settings
        SegmentSizeIndex = Math.Clamp(preset.SegmentSizeIndex, 0, SegmentSize.AllowedSizes.Length - 1);
        RoomCount = preset.RoomCount;
        MinRoomCount = Math.Clamp(preset.MinRoomCount, MinRoomCountValue, MaxRoomCountValue);
        MinRoomSize = preset.MinRoomSize;
        MaxRoomSize = preset.MaxRoomSize;
        MinRoomSpacing = Math.Clamp(preset.MinRoomSpacing, MinRoomSpacingValue, MaxRoomSpacingValue);
        MaxRoomSpacing = Math.Clamp(preset.MaxRoomSpacing, MinRoomSpacingValue, MaxRoomSpacingValue);
        MinPassageWidth = preset.MinPassageWidth;
        MaxPassageWidth = preset.MaxPassageWidth;
        MinPlanetSize = Math.Clamp(preset.MinPlanetSize, 1, 10);
        MaxPlanetSize = Math.Clamp(preset.MaxPlanetSize, 1, 10);
        AllSegments = preset.AllSegments;
        RandomSegments = preset.RandomSegments;
        MinDungeonLevels = Math.Clamp(preset.MinDungeonLevels, MinDungeonLevelsValue, MaxDungeonLevelsValue);
        MaxDungeonLevels = Math.Clamp(preset.MaxDungeonLevels, MinDungeonLevelsValue, MaxDungeonLevelsValue);
        MinLevelSpacing = Math.Clamp(preset.MinLevelSpacing, MinLevelSpacingValue, MaxLevelSpacingValue);
        MaxLevelSpacing = Math.Clamp(preset.MaxLevelSpacing, MinLevelSpacingValue, MaxLevelSpacingValue);
        EnableCircles = preset.EnableCircles;
        EnableSquares = preset.EnableSquares;
        EnableRectangles = preset.EnableRectangles;
        EnablePolygons = preset.EnablePolygons;
        GalaxyName = preset.GalaxyName;
        SolarSystemName = preset.SolarSystemName;
        CelestialBodyName = preset.CelestialBodyName;
        DungeonName = preset.DungeonName;

        MinCorridorLength = Math.Clamp(preset.MinCorridorLength, MinCorridorLengthValue, MaxCorridorLengthValue);
        MaxCorridorLength = Math.Clamp(preset.MaxCorridorLength, MinCorridorLengthValue, MaxCorridorLengthValue);
        MinCorridorWidth = Math.Clamp(preset.MinCorridorWidth, MinCorridorWidthValue, MaxCorridorWidthValue);
        MaxCorridorWidth = Math.Clamp(preset.MaxCorridorWidth, MinCorridorWidthValue, MaxCorridorWidthValue);
        JunctionRoomChancePercent = Math.Clamp(preset.JunctionRoomChancePercent, 0, 100);
        CrossJunctionPercent = Math.Clamp(preset.CrossJunctionPercent, 0, 100);
        TJunctionPercent = Math.Clamp(preset.TJunctionPercent, 0, 100);
        RightTurnPercent = Math.Clamp(preset.RightTurnPercent, 0, 100);
        LeftTurnPercent = Math.Clamp(preset.LeftTurnPercent, 0, 100);
        DeadEndPercent = Math.Clamp(preset.DeadEndPercent, 0, 100);
        MinDoorsPerCorridor = Math.Clamp(preset.MinDoorsPerCorridor, MinDoorCountValue, MaxDoorCountValue);
        MaxDoorsPerCorridor = Math.Clamp(preset.MaxDoorsPerCorridor, MinDoorCountValue, MaxDoorCountValue);
        MinDoorsPerRoom = Math.Clamp(preset.MinDoorsPerRoom, MinDoorCountValue, MaxDoorCountValue);
        MaxDoorsPerRoom = Math.Clamp(preset.MaxDoorsPerRoom, MinDoorCountValue, MaxDoorCountValue);
        MinDoorWidth = Math.Clamp(preset.MinDoorWidth, MinDoorWidthValue, MaxDoorWidthValue);
        MaxDoorWidth = Math.Clamp(preset.MaxDoorWidth, MinDoorWidthValue, MaxDoorWidthValue);
        MinimumDoorSpacing = Math.Clamp(preset.MinimumDoorSpacing, MinDoorSpacingValue, MaxDoorSpacingValue);
        LockedDoorPercent = Math.Clamp(preset.LockedDoorPercent, 0, 100);
        DoorSwingMode = (Doors.DoorSwingMode)Math.Clamp(preset.DoorSwingMode, 0, 2);
        MinPolygonVertices = Math.Clamp(preset.MinPolygonVertices, MinPolygonVerticesValue, MaxPolygonVerticesValue);
        MaxPolygonVertices = Math.Clamp(preset.MaxPolygonVertices, MinPolygonVerticesValue, MaxPolygonVerticesValue);
        MinimumStructureSpacing = Math.Clamp(preset.MinimumStructureSpacing, MinStructureSpacingValue, MaxStructureSpacingValue);
        MaxPlacementAttempts = Math.Clamp(preset.MaxPlacementAttempts, MinPlacementAttemptsValue, MaxPlacementAttemptsValue);
        DungeonSeed = preset.DungeonSeed;
        StairChancePercent = Math.Clamp(preset.StairChancePercent, 1, 100);
        MonsterBaseBudget = Math.Clamp(preset.MonsterBaseBudget, MinMonsterBaseBudgetValue, MaxMonsterBaseBudgetValue);
        MaxMonstersPerRoom = Math.Clamp(preset.MaxMonstersPerRoom, MinMaxMonstersPerRoomValue, MaxMaxMonstersPerRoomValue);
        MaxMonstersPerCorridor = Math.Clamp(preset.MaxMonstersPerCorridor, MinMaxMonstersPerCorridorValue, MaxMaxMonstersPerCorridorValue);
        MonsterMaxPerLevel = Math.Clamp(preset.MonsterMaxPerLevel, MinMonsterMaxPerLevelValue, MaxMonsterMaxPerLevelValue);

        // Bypass sentinels: set non-zero values so RecalculateDerivedBounds doesn't default to full range
        MinLevel = 1;
        MaxLevel = 1;
        MinSegments = 1;
        MaxSegments = 1;

        // Recompute slider bounds silently
        RecalculateDerivedBounds(fireEvent: false);

        // Now apply the preset's derived values within the freshly computed bounds
        MinLevel = Math.Clamp(preset.MinLevel, LevelSliderMin, LevelSliderMax);
        MaxLevel = Math.Clamp(preset.MaxLevel, LevelSliderMin, LevelSliderMax);
        MinSegments = Math.Clamp(preset.MinSegments, 1, SegmentSliderMax);
        MaxSegments = Math.Clamp(preset.MaxSegments, 1, SegmentSliderMax);
        MinDungeonCount = Math.Clamp(preset.MinDungeonCount, MinDungeonCountValue, DungeonCountSliderMax);
        MaxDungeonCount = Math.Clamp(preset.MaxDungeonCount, MinDungeonCountValue, DungeonCountSliderMax);

        OnDerivedBoundsChanged?.Invoke();
    }
}
