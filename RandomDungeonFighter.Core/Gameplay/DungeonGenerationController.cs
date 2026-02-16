using System;
using RandomDungeonFighter.Core.Dungeon;

namespace RandomDungeonFighter.Core.Gameplay;

public sealed class DungeonGenerationController
{
    private const int MinMapSize = 16;
    private const int MaxMapSize = 512;
    private const int MinRoomCountValue = 5;
    private const int MaxRoomCountValue = 100;
    private const int MinRoomSizeValue = 4;
    private const int MaxRoomSizeValue = 60;
    private const int MinPassageWidthValue = 1;
    private const int MaxPassageWidthValue = 20;

    public const int SettingCount = 7;

    public int SettingIndex { get; private set; }

    public int MapWidth { get; private set; } = 128;
    public int MapHeight { get; private set; } = 128;
    public int RoomCount { get; private set; } = 20;
    public int MinRoomSize { get; private set; } = 8;
    public int MaxRoomSize { get; private set; } = 24;
    public int MinPassageWidth { get; private set; } = 2;
    public int MaxPassageWidth { get; private set; } = 6;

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
    public int MinRoomSizeMax => MaxRoomSize - 2;
    public int MaxRoomSizeMin => MinRoomSize + 2;
    public int MaxRoomSizeMax => MaxRoomSizeValue;
    public int MinPassageWidthMin => MinPassageWidthValue;
    public int MinPassageWidthMax => MaxPassageWidth - 1;
    public int MaxPassageWidthMin => MinPassageWidth + 1;
    public int MaxPassageWidthMax => MaxPassageWidthValue;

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
        }
    }

    public void SetMapWidth(int value)
    {
        MapWidth = Math.Clamp(value, MinMapSize, MaxMapSize);
    }

    public void SetMapHeight(int value)
    {
        MapHeight = Math.Clamp(value, MinMapSize, MaxMapSize);
    }

    public void SetRoomCount(int value)
    {
        RoomCount = Math.Clamp(value, MinRoomCountValue, MaxRoomCountValue);
    }

    public void SetMinRoomSize(int value)
    {
        MinRoomSize = Math.Clamp(value, MinRoomSizeValue, MaxRoomSize - 2);
        if (MaxRoomSize < MinRoomSize + 2)
            MaxRoomSize = Math.Clamp(MinRoomSize + 2, MinRoomSize + 2, MaxRoomSizeValue);
    }

    public void SetMaxRoomSize(int value)
    {
        MaxRoomSize = Math.Clamp(value, MinRoomSize + 2, MaxRoomSizeValue);
        if (MinRoomSize > MaxRoomSize - 2)
            MinRoomSize = Math.Clamp(MaxRoomSize - 2, MinRoomSizeValue, MaxRoomSize - 2);
    }

    public void SetMinPassageWidth(int value)
    {
        MinPassageWidth = Math.Clamp(value, MinPassageWidthValue, MaxPassageWidth - 1);
        if (MaxPassageWidth < MinPassageWidth + 1)
            MaxPassageWidth = Math.Clamp(MinPassageWidth + 1, MinPassageWidth + 1, MaxPassageWidthValue);
    }

    public void SetMaxPassageWidth(int value)
    {
        MaxPassageWidth = Math.Clamp(value, MinPassageWidth + 1, MaxPassageWidthValue);
        if (MinPassageWidth > MaxPassageWidth - 1)
            MinPassageWidth = Math.Clamp(MaxPassageWidth - 1, MinPassageWidthValue, MaxPassageWidth - 1);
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
            MaxPassageWidth: MaxPassageWidth);
    }

    public DungeonSessionConfig StartSession(Guid characterId, int seed)
    {
        var config = BuildConfig(seed);
        DungeonSessionStore.StartNew(characterId, config);
        return config;
    }
}
