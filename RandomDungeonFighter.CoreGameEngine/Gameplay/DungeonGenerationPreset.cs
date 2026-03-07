using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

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
    public bool EnableCircles { get; set; }
    public bool EnableSquares { get; set; }
    public bool EnableRectangles { get; set; }
    public bool EnablePolygons { get; set; }
    public string GalaxyName { get; set; } = "Default Galaxy";
    public string SolarSystemName { get; set; } = "Default System";
    public string CelestialBodyName { get; set; } = "Dungeon Planet";
    public string DungeonName { get; set; } = "The Dungeon";
}

public sealed class DungeonPresetsDocument
{
    public List<DungeonGenerationPreset> Presets { get; set; } = [];
}
