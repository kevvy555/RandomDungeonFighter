namespace RandomDungeonFighter.Core.Dungeon;

public sealed record DungeonSessionConfig(
    int Width,
    int Height,
    int Seed,
    float PlayerSpeedTilesPerSecond
);
