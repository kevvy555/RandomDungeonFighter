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
    private const int MaxDungeonLevelsValue = 1000;
    private const int MinDungeonCountValue = 1;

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

    public int MinPlanetSize { get; private set; } = 2;
    public int MaxPlanetSize { get; private set; } = 4;

    public bool EnableCircles { get; set; } = true;
    public bool EnableSquares { get; set; } = true;
    public bool EnableRectangles { get; set; } = true;
    public bool EnablePolygons { get; set; } = true;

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
            GalaxyName: GalaxyName,
            SolarSystemName: SolarSystemName,
            CelestialBodyName: CelestialBodyName,
            DungeonName: DungeonName);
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
        EnableCircles = EnableCircles,
        EnableSquares = EnableSquares,
        EnableRectangles = EnableRectangles,
        EnablePolygons = EnablePolygons,
        GalaxyName = GalaxyName,
        SolarSystemName = SolarSystemName,
        CelestialBodyName = CelestialBodyName,
        DungeonName = DungeonName,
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
        EnableCircles = preset.EnableCircles;
        EnableSquares = preset.EnableSquares;
        EnableRectangles = preset.EnableRectangles;
        EnablePolygons = preset.EnablePolygons;
        GalaxyName = preset.GalaxyName;
        SolarSystemName = preset.SolarSystemName;
        CelestialBodyName = preset.CelestialBodyName;
        DungeonName = preset.DungeonName;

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
