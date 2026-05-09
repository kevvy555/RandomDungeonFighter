using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace RandomDungeonFighter.CoreGameEngine.Networking;

public sealed class MultiplayerManager : IDisposable
{
    private const int DiscoveryPort = 54545;
    private const int DefaultHostPort = 54546;
    private const int DiscoveryTtlSeconds = 5;
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ConcurrentDictionary<Guid, PlayerInfo> _players = new();
    private readonly ConcurrentDictionary<Guid, PlayerState> _playerStates = new();
    private readonly ConcurrentDictionary<Guid, DiscoveredGame> _discoveredGames = new();

    private CancellationTokenSource? _cts;
    private UdpClient? _discoveryListener;
    private UdpClient? _discoveryBroadcaster;
    private TcpListener? _hostListener;
    private readonly ConcurrentDictionary<Guid, TcpClient> _clients = new();
    private TcpClient? _serverConnection;

    public Guid LocalPlayerId { get; private set; } = Guid.NewGuid();
    public string LocalPlayerName { get; private set; } = "Player";
    public Guid? GameId { get; private set; }
    public bool IsHosting { get; private set; }
    public bool IsConnected => IsHosting || _serverConnection is not null;
    public int MaxPlayers { get; private set; } = 4;

    public event Action? LobbyUpdated;
    public event Action<SessionConfig>? GameStarted;

    public IReadOnlyCollection<PlayerInfo> Players => _players.Values.ToList();
    public IReadOnlyCollection<PlayerState> RemotePlayerStates => _playerStates.Values.ToList();
    public IReadOnlyCollection<DiscoveredGame> AvailableGames => _discoveredGames.Values.ToList();

    public void StartDiscovery()
    {
        _cts ??= new CancellationTokenSource();

        if (_discoveryListener is null)
        {
            _discoveryListener = new UdpClient(DiscoveryPort)
            {
                EnableBroadcast = true
            };
            _ = Task.Run(() => DiscoveryListenLoop(_cts.Token), _cts.Token);
        }
    }

    public void StartHosting(SessionConfig config, string hostName, int maxPlayers = 4, int port = DefaultHostPort)
    {
        if (IsHosting)
            return;

        StopNetworking();
        _cts = new CancellationTokenSource();

        GameId = Guid.NewGuid();
        IsHosting = true;
        MaxPlayers = maxPlayers;
        LocalPlayerName = hostName;

        _players[LocalPlayerId] = new PlayerInfo(LocalPlayerId, LocalPlayerName);
        _playerStates[LocalPlayerId] = new PlayerState(LocalPlayerId, 0f, 0f);

        _hostListener = new TcpListener(IPAddress.Any, port);
        _hostListener.Start();

        _discoveryBroadcaster = new UdpClient { EnableBroadcast = true };

        _ = Task.Run(() => HostAcceptLoop(_cts.Token), _cts.Token);
        _ = Task.Run(() => HostBroadcastLoop(_cts.Token, hostName, maxPlayers, port), _cts.Token);

        LobbyUpdated?.Invoke();
    }

    public async Task JoinGameAsync(DiscoveredGame game, string playerName)
    {
        if (IsConnected)
            return;

        StopNetworking();
        _cts = new CancellationTokenSource();

        LocalPlayerName = playerName;
        GameId = game.GameId;
        MaxPlayers = game.MaxPlayers;

        _serverConnection = new TcpClient();
        await _serverConnection.ConnectAsync(game.HostAddress, game.Port);

        var join = new JoinRequest(LocalPlayerId, LocalPlayerName);
        await SendAsync(_serverConnection, MultiplayerMessageTypes.JoinRequest, join, _cts.Token);

        _ = Task.Run(() => ClientReadLoop(_serverConnection, _cts.Token), _cts.Token);
    }

    public void StartGame(SessionConfig config)
    {
        if (!IsHosting || GameId is null)
            return;

        var message = new StartGameMessage(GameId.Value, config);
        BroadcastToClients(MultiplayerMessageTypes.StartGame, message);
        GameStarted?.Invoke(config);
    }

    public void UpdateLocalPlayer(float x, float y)
    {
        if (!IsConnected)
            return;

        var state = new PlayerState(LocalPlayerId, x, y);
        _playerStates[LocalPlayerId] = state;

        if (IsHosting)
        {
            BroadcastToClients(MultiplayerMessageTypes.PlayerState, state);
        }
        else if (_serverConnection is not null)
        {
            _ = SendAsync(_serverConnection, MultiplayerMessageTypes.PlayerState, state, _cts?.Token ?? CancellationToken.None);
        }
    }

    /// <summary>
    /// Segment-aware position update (v4 req 16.2).
    /// Transmits the full spatial coordinate including segment address.
    /// </summary>
    public void UpdateLocalPlayer(SpatialCoordinate position)
    {
        if (!IsConnected)
            return;

        var seg = position.Segment;
        var state = new PlayerState(LocalPlayerId, position.Local.X, position.Local.Y, seg.SegX, seg.SegY, seg.SegZ);
        _playerStates[LocalPlayerId] = state;

        if (IsHosting)
        {
            BroadcastToClients(MultiplayerMessageTypes.PlayerState, state);
        }
        else if (_serverConnection is not null)
        {
            _ = SendAsync(_serverConnection, MultiplayerMessageTypes.PlayerState, state, _cts?.Token ?? CancellationToken.None);
        }
    }

    public void LeaveGame()
    {
        if (IsHosting)
        {
            BroadcastToClients(MultiplayerMessageTypes.Leave, new LeaveMessage(LocalPlayerId));
        }
        else if (_serverConnection is not null)
        {
            _ = SendAsync(_serverConnection, MultiplayerMessageTypes.Leave, new LeaveMessage(LocalPlayerId), _cts?.Token ?? CancellationToken.None);
        }

        StopNetworking();
    }

    public void UpdateDiscoveredGames()
    {
        var now = DateTime.UtcNow;
        foreach (var game in _discoveredGames.Values)
        {
            if ((now - game.LastSeen).TotalSeconds > DiscoveryTtlSeconds)
                _discoveredGames.TryRemove(game.GameId, out _);
        }
    }

    private async Task HostAcceptLoop(CancellationToken token)
    {
        if (_hostListener is null)
            return;

        while (!token.IsCancellationRequested)
        {
            var client = await _hostListener.AcceptTcpClientAsync(token);
            _ = Task.Run(() => HostClientReadLoop(client, token), token);
        }
    }

    private async Task HostClientReadLoop(TcpClient client, CancellationToken token)
    {
        try
        {
            using var reader = new StreamReader(client.GetStream(), Encoding.UTF8, leaveOpen: true);
            while (!token.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync();
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var envelope = JsonSerializer.Deserialize<MultiplayerEnvelope>(line, _jsonOptions);
                if (envelope is null)
                    continue;

                await HandleHostMessage(client, envelope, token);
            }
        }
        catch
        {
            client.Close();
        }
    }

    private async Task HandleHostMessage(TcpClient client, MultiplayerEnvelope envelope, CancellationToken token)
    {
        switch (envelope.Type)
        {
            case MultiplayerMessageTypes.JoinRequest:
            {
                var request = envelope.Payload.Deserialize<JoinRequest>(_jsonOptions);
                if (request is null || GameId is null)
                    return;

                if (_players.Count >= MaxPlayers)
                    return;

                _players[request.PlayerId] = new PlayerInfo(request.PlayerId, request.PlayerName);
                _playerStates[request.PlayerId] = new PlayerState(request.PlayerId, 0f, 0f);
                _clients[request.PlayerId] = client;

                var accepted = new JoinAccepted(GameId.Value, new List<PlayerInfo>(_players.Values), MaxPlayers);
                await SendAsync(client, MultiplayerMessageTypes.JoinAccepted, accepted, token);

                BroadcastToClients(MultiplayerMessageTypes.LobbyUpdate, new LobbyUpdate(new List<PlayerInfo>(_players.Values), MaxPlayers));
                LobbyUpdated?.Invoke();
                break;
            }
            case MultiplayerMessageTypes.PlayerState:
            {
                var state = envelope.Payload.Deserialize<PlayerState>(_jsonOptions);
                if (state is null)
                    return;

                _playerStates[state.PlayerId] = state;
                BroadcastToClients(MultiplayerMessageTypes.PlayerState, state, excludePlayerId: state.PlayerId);
                break;
            }
            case MultiplayerMessageTypes.Leave:
            {
                var leave = envelope.Payload.Deserialize<LeaveMessage>(_jsonOptions);
                if (leave is null)
                    return;

                _players.TryRemove(leave.PlayerId, out _);
                _playerStates.TryRemove(leave.PlayerId, out _);
                _clients.TryRemove(leave.PlayerId, out _);
                BroadcastToClients(MultiplayerMessageTypes.LobbyUpdate, new LobbyUpdate(new List<PlayerInfo>(_players.Values), MaxPlayers));
                LobbyUpdated?.Invoke();
                break;
            }
        }
    }

    private async Task ClientReadLoop(TcpClient client, CancellationToken token)
    {
        try
        {
            using var reader = new StreamReader(client.GetStream(), Encoding.UTF8, leaveOpen: true);
            while (!token.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync();
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var envelope = JsonSerializer.Deserialize<MultiplayerEnvelope>(line, _jsonOptions);
                if (envelope is null)
                    continue;

                HandleClientMessage(envelope);
            }
        }
        catch
        {
            StopNetworking();
        }
    }

    private void HandleClientMessage(MultiplayerEnvelope envelope)
    {
        switch (envelope.Type)
        {
            case MultiplayerMessageTypes.JoinAccepted:
            {
                var accepted = envelope.Payload.Deserialize<JoinAccepted>(_jsonOptions);
                if (accepted is null)
                    return;

                GameId = accepted.GameId;
                MaxPlayers = accepted.MaxPlayers;
                _players.Clear();
                foreach (var player in accepted.Players)
                    _players[player.PlayerId] = player;

                LobbyUpdated?.Invoke();
                break;
            }
            case MultiplayerMessageTypes.LobbyUpdate:
            {
                var update = envelope.Payload.Deserialize<LobbyUpdate>(_jsonOptions);
                if (update is null)
                    return;

                MaxPlayers = update.MaxPlayers;
                _players.Clear();
                foreach (var player in update.Players)
                    _players[player.PlayerId] = player;

                LobbyUpdated?.Invoke();
                break;
            }
            case MultiplayerMessageTypes.StartGame:
            {
                var start = envelope.Payload.Deserialize<StartGameMessage>(_jsonOptions);
                if (start is null)
                    return;

                GameStarted?.Invoke(start.Config);
                break;
            }
            case MultiplayerMessageTypes.PlayerState:
            {
                var state = envelope.Payload.Deserialize<PlayerState>(_jsonOptions);
                if (state is null)
                    return;

                _playerStates[state.PlayerId] = state;
                break;
            }
            case MultiplayerMessageTypes.Leave:
            {
                StopNetworking();
                break;
            }
        }
    }

    private async Task HostBroadcastLoop(CancellationToken token, string hostName, int maxPlayers, int port)
    {
        if (_discoveryBroadcaster is null || GameId is null)
            return;

        var endpoint = new IPEndPoint(IPAddress.Broadcast, DiscoveryPort);

        while (!token.IsCancellationRequested)
        {
            var announcement = new
            {
                GameId = GameId.Value,
                HostName = hostName,
                PlayerCount = _players.Count,
                MaxPlayers = maxPlayers,
                Port = port
            };

            var payload = JsonSerializer.Serialize(announcement, _jsonOptions);
            var bytes = Encoding.UTF8.GetBytes(payload);
            await _discoveryBroadcaster.SendAsync(bytes, bytes.Length, endpoint);

            await Task.Delay(1000, token);
        }
    }

    private async Task DiscoveryListenLoop(CancellationToken token)
    {
        if (_discoveryListener is null)
            return;

        while (!token.IsCancellationRequested)
        {
            var result = await _discoveryListener.ReceiveAsync(token);
            var payload = Encoding.UTF8.GetString(result.Buffer);
            try
            {
                using var document = JsonDocument.Parse(payload);
                var root = document.RootElement;

                var gameId = root.GetProperty("GameId").GetGuid();
                var hostName = root.GetProperty("HostName").GetString() ?? "Host";
                var playerCount = root.GetProperty("PlayerCount").GetInt32();
                var maxPlayers = root.GetProperty("MaxPlayers").GetInt32();
                var port = root.GetProperty("Port").GetInt32();
                var hostAddress = result.RemoteEndPoint.Address.ToString();
                _discoveredGames[gameId] = new DiscoveredGame(gameId, hostName, hostAddress, playerCount, maxPlayers, port, DateTime.UtcNow);
            }
            catch
            {
                // Ignore invalid packets
            }
        }
    }

    private static async Task SendAsync<T>(TcpClient client, string type, T payload, CancellationToken token)
    {
        if (!client.Connected)
            return;

        var stream = client.GetStream();
        var message = MultiplayerEnvelope<T>.Serialize(type, payload);
        var bytes = Encoding.UTF8.GetBytes(message + "\n");
        await stream.WriteAsync(bytes, token);
    }

    private void BroadcastToClients<T>(string type, T payload, Guid? excludePlayerId = null)
    {
        foreach (var (playerId, client) in _clients)
        {
            if (excludePlayerId.HasValue && playerId == excludePlayerId.Value)
                continue;

            _ = SendAsync(client, type, payload, _cts?.Token ?? CancellationToken.None);
        }
    }

    public void StopNetworking()
    {
        _cts?.Cancel();
        _cts = null;

        _discoveryListener?.Close();
        _discoveryListener = null;

        _discoveryBroadcaster?.Close();
        _discoveryBroadcaster = null;

        _hostListener?.Stop();
        _hostListener = null;

        _serverConnection?.Close();
        _serverConnection = null;

        foreach (var client in _clients.Values)
            client.Close();

        _clients.Clear();
        _players.Clear();
        _playerStates.Clear();
    }

    public void Dispose()
    {
        StopNetworking();
    }
}
