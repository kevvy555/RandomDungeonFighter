using System;
using System.Collections.Generic;
using System.Text.Json;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;

namespace RandomDungeonFighter.CoreGameEngine.Networking;

public static class MultiplayerMessageTypes
{
    public const string JoinRequest = "JoinRequest";
    public const string JoinAccepted = "JoinAccepted";
    public const string LobbyUpdate = "LobbyUpdate";
    public const string StartGame = "StartGame";
    public const string PlayerState = "PlayerState";
    public const string Leave = "Leave";
}

public sealed record MultiplayerEnvelope<T>(string Type, T Payload)
{
    public static string Serialize(string type, T payload)
        => JsonSerializer.Serialize(new MultiplayerEnvelope<T>(type, payload));
}

public sealed record MultiplayerEnvelope(string Type, JsonElement Payload);

public sealed record JoinRequest(Guid PlayerId, string PlayerName);

public sealed record JoinAccepted(Guid GameId, IReadOnlyList<PlayerInfo> Players, int MaxPlayers);

public sealed record LobbyUpdate(IReadOnlyList<PlayerInfo> Players, int MaxPlayers);

public sealed record StartGameMessage(Guid GameId, SessionConfig Config);

public sealed record PlayerState(Guid PlayerId, float X, float Y, long SegX = 0, long SegY = 0, long SegZ = 0)
{
    /// <summary>
    /// Returns the full <see cref="SpatialCoordinate"/> for this player state (v4 req 16.2).
    /// </summary>
    public SpatialCoordinate ToSpatialCoordinate() =>
        new(new SegmentAddress(SegX, SegY, SegZ), new LocalPosition(X, Y, 0f));
}

public sealed record LeaveMessage(Guid PlayerId);

public sealed record PlayerInfo(Guid PlayerId, string Name);

public sealed record DiscoveredGame(Guid GameId, string HostName, string HostAddress, int PlayerCount, int MaxPlayers, int Port, DateTime LastSeen);
