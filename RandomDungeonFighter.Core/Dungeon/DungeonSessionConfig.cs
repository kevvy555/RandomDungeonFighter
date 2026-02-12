namespace RandomDungeonFighter.Core.Dungeon;

public sealed record DungeonSessionConfig(
    int Width,
    int Height,
    int Seed,
    float PlayerSpeedTilesPerSecond,
    int RoomCount = 20,
    int MinRoomSize = 8,
    int MaxRoomSize = 24
);
