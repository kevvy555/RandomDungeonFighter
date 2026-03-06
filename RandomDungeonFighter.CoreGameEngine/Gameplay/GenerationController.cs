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
    private const int MinLevelCountValue = 1;
    private const int MaxLevelCountValue = 1000;
    private const int MinExtentValue = 1;
    private const int MaxExtentValue = 10;
    private const int MinMaxSegmentsValue = 1;
    private const int MaxMaxSegmentsValue = 1000;
    private const int MinRoomSpacingValue = 1;
    private const int MaxRoomSpacingValue = 1000;

    public const int SettingCount = 14;

    public int SettingIndex { get; private set; }

    public int SegmentSizeIndex { get; private set; } = SegmentSize.DefaultIndex;
    public int CurrentSegmentSize => SegmentSize.AtIndex(SegmentSizeIndex);

    public int RoomCount { get; private set; } = 20;
    public int MinRoomSize { get; private set; } = 8;
    public int MaxRoomSize { get; private set; } = 24;
    public int MinRoomSpacing { get; private set; } = 10;
    public int MaxRoomSpacing { get; private set; } = 100;
    public int MinPassageWidth { get; private set; } = 2;
    public int MaxPassageWidth { get; private set; } = 6;
    public int MinLevelCount { get; private set; } = 2;
    public int MaxLevelCount { get; private set; } = 10;

    // Dungeon extent in segments
    public int MinDungeonWidth { get; private set; } = 1;
    public int MaxDungeonWidth { get; private set; } = 3;
    public int MinDungeonLength { get; private set; } = 1;
    public int MaxDungeonLength { get; private set; } = 3;
    public int MinDungeonHeight { get; private set; } = 1;
    public int MaxDungeonHeight { get; private set; } = 3;
    public int MaxDungeonSegments { get; private set; } = 12;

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

    public int MinRoomCount => MinRoomCountValue;
    public int MaxRoomCount => MaxRoomCountValue;
    public int MinRoomSizeMin => MinRoomSizeValue;
    public int MinRoomSizeMax => MaxRoomSizeValue;
    public int MaxRoomSizeMin => MinRoomSizeValue;
    public int MaxRoomSizeMax => MaxRoomSizeValue;
    public int MinPassageWidthMin => MinPassageWidthValue;
    public int MinPassageWidthMax => MaxPassageWidthValue;
    public int MaxPassageWidthMin => MinPassageWidthValue;
    public int MaxPassageWidthMax => MaxPassageWidthValue;
    public int MinLevelCountMin => MinLevelCountValue;
    public int MinLevelCountMax => MaxLevelCountValue;
    public int MaxLevelCountMin => MinLevelCountValue;
    public int MaxLevelCountMax => MaxLevelCountValue;
    public int MinRoomSpacingMin => MinRoomSpacingValue;
    public int MinRoomSpacingMax => MaxRoomSpacingValue;
    public int MaxRoomSpacingMin => MinRoomSpacingValue;
    public int MaxRoomSpacingMax => MaxRoomSpacingValue;

    // Extent min/max accessors
    public int ExtentMin => MinExtentValue;
    public int ExtentMax => MaxExtentValue;
    public int MaxSegmentsMin => MinMaxSegmentsValue;
    public int MaxSegmentsMax => MaxMaxSegmentsValue;

    /// <summary>
    /// The theoretical max segments given the current extent settings.
    /// MaxDungeonSegments is clamped to this.
    /// </summary>
    public int TotalPossibleSegments => MaxDungeonWidth * MaxDungeonLength * MaxDungeonHeight;

    public void MoveSettingIndex(int delta)
    {
        SettingIndex = Math.Clamp(SettingIndex + delta, 0, SettingCount - 1);
    }

    public void CycleSegmentSize(int delta)
    {
        SegmentSizeIndex = Math.Clamp(SegmentSizeIndex + delta, 0, SegmentSize.AllowedSizes.Length - 1);
    }

    public void SetSegmentSizeIndex(int index)
    {
        SegmentSizeIndex = Math.Clamp(index, 0, SegmentSize.AllowedSizes.Length - 1);
    }

    public void AdjustSelectedSetting(int delta)
    {
        switch (SettingIndex)
        {
            case 0:
                SetRoomCount(RoomCount + delta);
                break;
            case 1:
                SetMinRoomSize(MinRoomSize + delta);
                break;
            case 2:
                SetMaxRoomSize(MaxRoomSize + delta);
                break;
            case 3:
                SetMinPassageWidth(MinPassageWidth + delta);
                break;
            case 4:
                SetMaxPassageWidth(MaxPassageWidth + delta);
                break;
            case 5:
                SetMinLevelCount(MinLevelCount + delta);
                break;
            case 6:
                SetMaxLevelCount(MaxLevelCount + delta);
                break;
            case 7:
                SetMinDungeonWidth(MinDungeonWidth + delta);
                break;
            case 8:
                SetMaxDungeonWidth(MaxDungeonWidth + delta);
                break;
            case 9:
                SetMinDungeonLength(MinDungeonLength + delta);
                break;
            case 10:
                SetMaxDungeonLength(MaxDungeonLength + delta);
                break;
            case 11:
                SetMinDungeonHeight(MinDungeonHeight + delta);
                break;
            case 12:
                SetMaxDungeonHeight(MaxDungeonHeight + delta);
                break;
            case 13:
                SetMaxDungeonSegments(MaxDungeonSegments + delta);
                break;
        }
    }

    public void SetRoomCount(int value) => RoomCount = value;
    public void SetMinRoomSize(int value) => MinRoomSize = value;
    public void SetMaxRoomSize(int value) => MaxRoomSize = value;
    public void SetMinRoomSpacing(int value) => MinRoomSpacing = Math.Clamp(value, MinRoomSpacingValue, MaxRoomSpacingValue);
    public void SetMaxRoomSpacing(int value) => MaxRoomSpacing = Math.Clamp(value, MinRoomSpacingValue, MaxRoomSpacingValue);
    public void SetMinPassageWidth(int value) => MinPassageWidth = value;
    public void SetMaxPassageWidth(int value) => MaxPassageWidth = value;
    public void SetMinLevelCount(int value) => MinLevelCount = value;
    public void SetMaxLevelCount(int value) => MaxLevelCount = value;

    public void SetMinDungeonWidth(int value) => MinDungeonWidth = Math.Clamp(value, MinExtentValue, MaxExtentValue);
    public void SetMaxDungeonWidth(int value) => MaxDungeonWidth = Math.Clamp(value, MinExtentValue, MaxExtentValue);
    public void SetMinDungeonLength(int value) => MinDungeonLength = Math.Clamp(value, MinExtentValue, MaxExtentValue);
    public void SetMaxDungeonLength(int value) => MaxDungeonLength = Math.Clamp(value, MinExtentValue, MaxExtentValue);
    public void SetMinDungeonHeight(int value) => MinDungeonHeight = Math.Clamp(value, MinExtentValue, MaxExtentValue);
    public void SetMaxDungeonHeight(int value) => MaxDungeonHeight = Math.Clamp(value, MinExtentValue, MaxExtentValue);
    public void SetMaxDungeonSegments(int value) => MaxDungeonSegments = Math.Clamp(value, MinMaxSegmentsValue, MaxMaxSegmentsValue);

    public void SetMinPlanetSize(int value) => MinPlanetSize = Math.Clamp(value, 1, 10);
    public void SetMaxPlanetSize(int value) => MaxPlanetSize = Math.Clamp(value, 1, 10);

    public SessionConfig BuildConfig(int seed)
    {
        return new SessionConfig(
            SegmentSizeTiles: CurrentSegmentSize,
            Seed: seed,
            PlayerSpeedTilesPerSecond: PlayerSpeedTilesPerSecond,
            RoomCount: RoomCount,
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
            MinLevelCount: MinLevelCount,
            MaxLevelCount: MaxLevelCount,
            MinDungeonWidth: MinDungeonWidth,
            MaxDungeonWidth: MaxDungeonWidth,
            MinDungeonLength: MinDungeonLength,
            MaxDungeonLength: MaxDungeonLength,
            MinDungeonHeight: MinDungeonHeight,
            MaxDungeonHeight: MaxDungeonHeight,
            MaxDungeonSegments: MaxDungeonSegments,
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
}
