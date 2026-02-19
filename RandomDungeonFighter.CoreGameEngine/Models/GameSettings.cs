namespace RandomDungeonFighter.CoreGameEngine.Models;

public sealed class GameSettings
{
    public int DungeonTileSize { get; set; } = 40;
    public bool DungeonFullscreen { get; set; } = true;
    public double PlayerSpeedPerSecond { get; set; } = 0.35;
    public int DungeonScrollMargin { get; set; } = 480;
    public double DungeonZoomMultiplier { get; set; } = 1.35;
}
