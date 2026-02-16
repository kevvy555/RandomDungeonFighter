using System;
using System.Diagnostics;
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
    public FacingDirection Facing { get; private set; } = FacingDirection.Down;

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

        UpdateFacing(input);
        DungeonMovement.Step(World, input, SpeedTilesPerSecond, deltaSeconds);
        _multiplayer.UpdateLocalPlayer(World.PlayerX, World.PlayerY);
    }

    public bool TryAttack(float damage)
    {
        if (!IsPlaying || damage <= 0)
            return false;

        var (tx, ty) = GetFacingTile();
        return TryAttackAt(tx, ty, damage);
    }

    public bool TryAttackAt(int tx, int ty, float damage)
    {
        if (!IsPlaying || damage <= 0)
            return false;

        if (!Session.TileLayer.TryGetTile(tx, ty, out var tile))
            return false;

        if (!tile.IsDestructible)
            return false;

        tile.Durability -= damage;
        Debug.WriteLine($"Tile hit at ({tx},{ty}) type {tile.ObjectType} durability {tile.Durability}/{tile.MaxDurability}");
        if (tile.Durability <= 0)
        {
            Session.TileLayer.RemoveTile(tx, ty, Session.TileMap, Session.Map);
            World.RebuildDistanceField();
        }
        else
        {
            Session.TileLayer.ApplyTile(tile, Session.TileMap, Session.Map);
        }

        return true;
    }

    public (int X, int Y) GetFacingTile()
    {
        var x = (int)MathF.Floor(World.PlayerX);
        var y = (int)MathF.Floor(World.PlayerY);

        return Facing switch
        {
            FacingDirection.Up => (x, y - 1),
            FacingDirection.Down => (x, y + 1),
            FacingDirection.Left => (x - 1, y),
            FacingDirection.Right => (x + 1, y),
            _ => (x, y)
        };
    }

    private void UpdateFacing(DungeonInputState input)
    {
        if (input.Up)
            Facing = FacingDirection.Up;
        else if (input.Down)
            Facing = FacingDirection.Down;
        else if (input.Left)
            Facing = FacingDirection.Left;
        else if (input.Right)
            Facing = FacingDirection.Right;
    }
}
