using System;
using System.Collections.Generic;
using System.Text.Json;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Networking;

public static class MultiplayerMessageTypes
{
    public const string JoinRequest = "JoinRequest";
    public const string JoinAccepted = "JoinAccepted";
    public const string JoinRejected = "JoinRejected";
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

public sealed record JoinRequest(Guid PlayerId, string PlayerName, int ProtocolVersion = 1);

public sealed record JoinRejected(string Reason);

public sealed record JoinAccepted(Guid GameId, IReadOnlyList<PlayerInfo> Players, int MaxPlayers, int ProtocolVersion = 1);

public sealed record LobbyUpdate(IReadOnlyList<PlayerInfo> Players, int MaxPlayers);

public sealed record StartGameMessage(Guid GameId, SessionConfig Config);

public sealed record PlayerState(Guid PlayerId, float X, float Y, long SegX = 0, long SegY = 0, long SegZ = 0, float? Z = null)
{
    /// <summary>
    /// Returns the full <see cref="SpatialCoordinate"/> for this player state (v4 req 16.2).
    /// </summary>
    public SpatialCoordinate ToSpatialCoordinate() =>
        new(new SegmentAddress(SegX, SegY, SegZ), new LocalPosition(X, Y, Z ?? 0f));

    public static PlayerState FromPhysical(Guid playerId, SpatialCoordinate position, int size)
    {
        var p = SpatialCoordinateMath.Normalize(position, size);
        return new(playerId, p.Local.X, p.Local.Y, p.Segment.SegX, p.Segment.SegY, p.Segment.SegZ, p.Local.Z);
    }

    public bool TryGetPhysicalCoordinate(int size, out SpatialCoordinate position)
    {
        position = SpatialCoordinate.None;
        if (PlayerId == Guid.Empty || size <= 0 || Z is not { } z ||
            !float.IsFinite(X) || !float.IsFinite(Y) || !float.IsFinite(z) ||
            X < 0 || X >= size || Y < 0 || Y >= size || z < 0 || z >= size)
            return false;
        var candidate = ToSpatialCoordinate();
        if (!candidate.IsValid) return false;
        position = candidate;
        return true;
    }
}

public sealed record LeaveMessage(Guid PlayerId);

public sealed record PlayerInfo(Guid PlayerId, string Name);

public sealed record DiscoveredGame(Guid GameId, string HostName, string HostAddress, int PlayerCount, int MaxPlayers, int Port, DateTime LastSeen, int ProtocolVersion = 1);

/// <summary>Matches the actual LAN discovery wire format (case-insensitive JSON).</summary>
public sealed record DiscoveryAnnouncement(Guid GameId, string HostName, int PlayerCount, int MaxPlayers, int Port, int ProtocolVersion = 1)
{
    public const int PhysicalProtocol = 2;
    public bool IsValid => GameId != Guid.Empty && !string.IsNullOrWhiteSpace(HostName) &&
        MaxPlayers > 0 && PlayerCount >= 0 && PlayerCount <= MaxPlayers && Port is > 0 and <= 65535;
}
