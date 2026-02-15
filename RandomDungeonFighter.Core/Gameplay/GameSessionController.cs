using System;
using RandomDungeonFighter.Core.Dungeon;
using RandomDungeonFighter.Core.Networking;

namespace RandomDungeonFighter.Core.Gameplay;

public sealed class GameSessionController
{
    private readonly MultiplayerManager _multiplayer;

    public DungeonSession Session { get; }
    public DungeonWorld World { get; }
    public bool IsPlaying { get; set; } = true;
    public float SpeedTilesPerSecond { get; set; } = 6f;

    public GameSessionController(DungeonSession session, MultiplayerManager multiplayer)
    {
        Session = session ?? throw new ArgumentNullException(nameof(session));
        _multiplayer = multiplayer ?? throw new ArgumentNullException(nameof(multiplayer));
        World = session.World;
    }

    public void SetCollisionRadius(float radiusTiles)
    {
        World.CollisionRadiusTiles = radiusTiles;
    }

    public void Update(DungeonInputState input, float deltaSeconds)
    {
        if (!IsPlaying)
            return;

        DungeonMovement.Step(World, input, SpeedTilesPerSecond, deltaSeconds);
        _multiplayer.UpdateLocalPlayer(World.PlayerX, World.PlayerY);
    }
}
