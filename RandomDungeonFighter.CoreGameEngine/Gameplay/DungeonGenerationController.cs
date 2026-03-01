using RandomDungeonFighter.CoreGameEngine.Dungeon;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

public sealed class DungeonGenerationController
{
    private const int MinMapSize = 16;
    private const int MaxMapSize = 512;
    private const int MinRoomCountValue = 1;
    private const int MaxRoomCountValue = 100;
    private const int MinRoomSizeValue = 4;
    private const int MaxRoomSizeValue = 60;
    private const int MinPassageWidthValue = 1;
    private const int MaxPassageWidthValue = 20;
    private const int MinLevelCountValue = 2;
    private const int MaxLevelCountValue = 10;
    private const int MinRockLayersValue = 4;
    private const int MaxRockLayersValue = 10;

    public const int SettingCount = 11;

    public int SettingIndex { get; private set; }

    public int MapWidth { get; private set; } = 128;
    public int MapHeight { get; private set; } = 128;
    public int RoomCount { get; private set; } = 20;
    public int MinRoomSize { get; private set; } = 8;
    public int MaxRoomSize { get; private set; } = 24;
    public int MinPassageWidth { get; private set; } = 2;
    public int MaxPassageWidth { get; private set; } = 6;
    public int MinLevelCount { get; private set; } = 2;
    public int MaxLevelCount { get; private set; } = 10;
    public int MinRockLayersPerLevel { get; private set; } = 4;
    public int MaxRockLayersPerLevel { get; private set; } = 10;

    public bool EnableCircles { get; set; } = true;
    public bool EnableSquares { get; set; } = true;
    public bool EnableRectangles { get; set; } = true;
    public bool EnablePolygons { get; set; } = true;

    public float PlayerSpeedTilesPerSecond { get; set; } = 6f;

    public int MinMapWidth => MinMapSize;
    public int MaxMapWidth => MaxMapSize;
    public int MinMapHeight => MinMapSize;
    public int MaxMapHeight => MaxMapSize;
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
    public int MinRockLayersMin => MinRockLayersValue;
    public int MinRockLayersMax => MaxRockLayersValue;
    public int MaxRockLayersMin => MinRockLayersValue;
    public int MaxRockLayersMax => MaxRockLayersValue;

    public void MoveSettingIndex(int delta)
    {
        SettingIndex = Math.Clamp(SettingIndex + delta, 0, SettingCount - 1);
    }

    public void AdjustSelectedSetting(int delta)
    {
        switch (SettingIndex)
        {
            case 0:
                SetMapWidth(MapWidth + delta);
                break;
            case 1:
                SetMapHeight(MapHeight + delta);
                break;
            case 2:
                SetRoomCount(RoomCount + delta);
                break;
            case 3:
                SetMinRoomSize(MinRoomSize + delta);
                break;
            case 4:
                SetMaxRoomSize(MaxRoomSize + delta);
                break;
            case 5:
                SetMinPassageWidth(MinPassageWidth + delta);
                break;
            case 6:
                SetMaxPassageWidth(MaxPassageWidth + delta);
                break;
            case 7:
                SetMinLevelCount(MinLevelCount + delta);
                break;
            case 8:
                SetMaxLevelCount(MaxLevelCount + delta);
                break;
            case 9:
                SetMinRockLayersPerLevel(MinRockLayersPerLevel + delta);
                break;
            case 10:
                SetMaxRockLayersPerLevel(MaxRockLayersPerLevel + delta);
                break;
        }
    }

    public void SetMapWidth(int value)
    {
        MapWidth = value;
    }

    public void SetMapHeight(int value)
    {
        MapHeight = value;
    }

    public void SetRoomCount(int value)
    {
        RoomCount = value;
    }

    public void SetMinRoomSize(int value)
    {
        MinRoomSize = value;
    }

    public void SetMaxRoomSize(int value)
    {
        MaxRoomSize = value;
    }

    public void SetMinPassageWidth(int value)
    {
        MinPassageWidth = value;
    }

    public void SetMaxPassageWidth(int value)
    {
        MaxPassageWidth = value;
    }

    public void SetMinLevelCount(int value)
    {
        MinLevelCount = value;
    }

    public void SetMaxLevelCount(int value)
    {
        MaxLevelCount = value;
    }

    public void SetMinRockLayersPerLevel(int value)
    {
        MinRockLayersPerLevel = value;
    }

    public void SetMaxRockLayersPerLevel(int value)
    {
        MaxRockLayersPerLevel = value;
    }

    public DungeonSessionConfig BuildConfig(int seed)
    {
        return new DungeonSessionConfig(
            Width: MapWidth,
            Height: MapHeight,
            Seed: seed,
            PlayerSpeedTilesPerSecond: PlayerSpeedTilesPerSecond,
            RoomCount: RoomCount,
            MinRoomSize: MinRoomSize,
            MaxRoomSize: MaxRoomSize,
            EnableCircles: EnableCircles,
            EnableSquares: EnableSquares,
            EnableRectangles: EnableRectangles,
            EnablePolygons: EnablePolygons,
            MinPassageWidth: MinPassageWidth,
            MaxPassageWidth: MaxPassageWidth,
            MinLevelCount: MinLevelCount,
            MaxLevelCount: MaxLevelCount,
            MinRockLayersPerLevel: MinRockLayersPerLevel,
            MaxRockLayersPerLevel: MaxRockLayersPerLevel);
    }

    public DungeonSessionConfig StartSession(EntityId characterId, int seed)
    {
        var config = BuildConfig(seed);
        DungeonSessionStore.StartNewWithSpatial(characterId, config);
        return config;
    }
}
