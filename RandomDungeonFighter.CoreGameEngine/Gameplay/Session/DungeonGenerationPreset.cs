using System.Collections.Generic;

using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Session;

public sealed class DungeonGenerationPreset
{
    public string Name { get; set; } = "New Preset";

    public int SegmentSizeIndex { get; set; }
    public int RoomCount { get; set; }
    public int MinRoomCount { get; set; }
    public int MinRoomSize { get; set; }
    public int MaxRoomSize { get; set; }
    public int MinRoomSpacing { get; set; }
    public int MaxRoomSpacing { get; set; }
    public int MinPassageWidth { get; set; }
    public int MaxPassageWidth { get; set; }
    public int MinPlanetSize { get; set; }
    public int MaxPlanetSize { get; set; }
    public int MinLevel { get; set; }
    public int MaxLevel { get; set; }
    public int MinSegments { get; set; }
    public int MaxSegments { get; set; }
    public bool AllSegments { get; set; }
    public bool RandomSegments { get; set; }
    public int MinDungeonCount { get; set; }
    public int MaxDungeonCount { get; set; }
    public int MinDungeonLevels { get; set; }
    public int MaxDungeonLevels { get; set; }
    public int MinLevelSpacing { get; set; } = 1;
    public int MaxLevelSpacing { get; set; } = 3;
    public bool EnableCircles { get; set; }
    public bool EnableSquares { get; set; }
    public bool EnableRectangles { get; set; }
    public bool EnablePolygons { get; set; }
    public string GalaxyName { get; set; } = "Default Galaxy";
    public string SolarSystemName { get; set; } = "Default System";
    public string CelestialBodyName { get; set; } = "Dungeon Planet";
    public string DungeonName { get; set; } = "The Dungeon";

    // Corridor parameters
    public int MinCorridorLength { get; set; } = 5;
    public int MaxCorridorLength { get; set; } = 50;
    public int MinCorridorWidth { get; set; } = 2;
    public int MaxCorridorWidth { get; set; } = 6;

    // Junction chance percentages
    public int JunctionRoomChancePercent { get; set; } = 50;
    public int CrossJunctionPercent { get; set; } = 20;
    public int TJunctionPercent { get; set; } = 20;
    public int RightTurnPercent { get; set; } = 15;
    public int LeftTurnPercent { get; set; } = 15;
    public int DeadEndPercent { get; set; } = 15;

    // Door parameters
    public int MinDoorsPerCorridor { get; set; }
    public int MaxDoorsPerCorridor { get; set; } = 3;
    public int MinDoorsPerRoom { get; set; } = 1;
    public int MaxDoorsPerRoom { get; set; } = 4;
    public int MinDoorWidth { get; set; } = 1;
    public int MaxDoorWidth { get; set; } = 3;
    public int MinimumDoorSpacing { get; set; } = 3;
    public int LockedDoorPercent { get; set; } = 15;
    public int DoorSwingMode { get; set; } = 2; // 0=BothWays, 1=OneWay, 2=Random

    // Polygon room parameters
    public int MinPolygonVertices { get; set; } = 5;
    public int MaxPolygonVertices { get; set; } = 12;

    // Spacing and placement
    public int MinimumStructureSpacing { get; set; } = 2;
    public int MaxPlacementAttempts { get; set; } = 20;
    public int DungeonSeed { get; set; }
    public int StairChancePercent { get; set; } = 15;

    // Monster spawning parameters
    public int MonsterBaseBudget { get; set; } = 500;
    public int MaxMonstersPerRoom { get; set; } = 20;
    public int MaxMonstersPerCorridor { get; set; } = 5;
    public int MonsterMaxPerLevel { get; set; } = 2000;
}

public sealed class DungeonPresetsDocument
{
    public List<DungeonGenerationPreset> Presets { get; set; } = [];
}
