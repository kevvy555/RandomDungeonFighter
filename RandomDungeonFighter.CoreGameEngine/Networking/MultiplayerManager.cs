using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Spatial;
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
    private readonly object _membership = new();
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<TcpClient, SemaphoreSlim> _writeLocks = new();
    private TaskCompletionSource<JoinAccepted>? _join;
    private bool _joined;
    private int _protocolVersion = 1;
    private SessionConfig? _activeConfig;
    public string? LastError { get; private set; }

    public Guid LocalPlayerId { get; private set; } = Guid.NewGuid();
    public string LocalPlayerName { get; private set; } = "Player";
    public Guid? GameId { get; private set; }
    public bool IsHosting { get; private set; }
    public bool IsConnected => IsHosting || _joined;
    public int MaxPlayers { get; private set; } = 4;
    public int? ListeningPort => (_hostListener?.LocalEndpoint as IPEndPoint)?.Port;

    public event Action? LobbyUpdated;
    public event Action<SessionConfig>? GameStarted;

    public IReadOnlyCollection<PlayerInfo> Players => _players.Values.ToList();
    public IReadOnlyCollection<PlayerState> RemotePlayerStates => _playerStates.Values.Where(s => s.PlayerId != LocalPlayerId).ToList();
    public IReadOnlyCollection<DiscoveredGame> AvailableGames => _discoveredGames.Values.OrderBy(g => g.GameId).ToList();

    public void StartDiscovery()
    {
        _cts ??= new CancellationTokenSource();

        if (_discoveryListener is null)
        {
            var listener = new UdpClient(AddressFamily.InterNetwork);
            try
            {
                listener.ExclusiveAddressUse = false;
                listener.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                listener.Client.Bind(new IPEndPoint(IPAddress.Any, DiscoveryPort));
                listener.EnableBroadcast = true;
                _discoveryListener = listener;
            }
            catch
            {
                listener.Dispose();
                throw;
            }
            var token = _cts.Token;
            _ = Task.Run(() => DiscoveryListenLoop(token), token);
        }
    }

    public void StartHosting(SessionConfig config, string hostName, int maxPlayers = 4, int port = DefaultHostPort, bool physical = false)
    {
        if (IsHosting)
            return;

        if (maxPlayers <= 0) throw new ArgumentOutOfRangeException(nameof(maxPlayers));
        if (port is < 0 or > 65535) throw new ArgumentOutOfRangeException(nameof(port));
        StopNetworking();
        _cts = new CancellationTokenSource();
        LastError = null;
        _protocolVersion = physical ? DiscoveryAnnouncement.PhysicalProtocol : 1;
        GameId = Guid.NewGuid();
        MaxPlayers = maxPlayers;
        LocalPlayerName = hostName;

        _players[LocalPlayerId] = new PlayerInfo(LocalPlayerId, LocalPlayerName);
        _playerStates[LocalPlayerId] = new PlayerState(LocalPlayerId, 0f, 0f);

        _hostListener = new TcpListener(IPAddress.Any, port);
        try
        {
            _hostListener.Start();
            _discoveryBroadcaster = new UdpClient { EnableBroadcast = true };
            IsHosting = true;
        }
        catch
        {
            StopNetworking();
            throw;
        }

        var token = _cts.Token;
        _ = Task.Run(() => HostAcceptLoop(token), token);
        var actualPort = ((IPEndPoint)_hostListener.LocalEndpoint).Port;
        _ = Task.Run(() => HostBroadcastLoop(token, hostName, maxPlayers, actualPort), token);

        LobbyUpdated?.Invoke();
    }

    public async Task JoinGameAsync(DiscoveredGame game, string playerName, bool physical = false)
    {
        if (IsConnected || _serverConnection is not null) return;
        if (physical && game.ProtocolVersion != DiscoveryAnnouncement.PhysicalProtocol)
            throw new InvalidOperationException("This lobby does not support physical 3D sessions.");

        StopNetworking();
        LastError = null;
        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        _protocolVersion = physical ? DiscoveryAnnouncement.PhysicalProtocol : 1;
        LocalPlayerName = playerName;
        GameId = game.GameId;
        MaxPlayers = game.MaxPlayers;
        var client = new TcpClient();
        _serverConnection = client;
        var joinResult = new TaskCompletionSource<JoinAccepted>(TaskCreationOptions.RunContinuationsAsynchronously);
        _join = joinResult;
        try
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            using var operation = CancellationTokenSource.CreateLinkedTokenSource(token, deadline.Token);
            await client.ConnectAsync(game.HostAddress, game.Port, operation.Token);
            await SendAsync(client, MultiplayerMessageTypes.JoinRequest,
                new JoinRequest(LocalPlayerId, LocalPlayerName, _protocolVersion), operation.Token);
            _ = Task.Run(() => ClientReadLoop(client, token), token);
            // StopNetworking completes/cancels _join itself. Waiting on the
            // linked lifetime token here races with a received JoinRejected
            // (or disconnect error) when the read loop closes the connection.
            // Only the independent deadline can interrupt the join result.
            await joinResult.Task.WaitAsync(deadline.Token);
        }
        catch (Exception error)
        {
            if (ReferenceEquals(_serverConnection, client))
            {
                LastError = error is OperationCanceledException ? "Join cancelled or timed out." : error.Message;
                StopNetworking();
            }
            throw;
        }
        finally
        {
            if (ReferenceEquals(_join, joinResult)) _join = null;
        }
    }

    public void StartGame(SessionConfig config)
    {
        if (!IsHosting || GameId is null)
            throw new InvalidOperationException("Only the host can start the game.");

        if (_protocolVersion == DiscoveryAnnouncement.PhysicalProtocol && !config.UseConnectedPhysicalStairs)
            throw new InvalidOperationException("A physical lobby requires physical world generation.");
        lock (_membership)
        {
            if (!IsHosting || GameId is null || _activeConfig is not null)
                throw new InvalidOperationException("Lobby is no longer ready to start.");
            _activeConfig = config;
            _playerStates.Clear();
            var message = new StartGameMessage(GameId.Value, config);
            BroadcastToClients(MultiplayerMessageTypes.StartGame, message);
        }
        GameStarted?.Invoke(config);
    }

    public void UpdateLocalPlayer(float x, float y)
    {
        if (!IsConnected || _protocolVersion == DiscoveryAnnouncement.PhysicalProtocol)
            return;

        var state = new PlayerState(LocalPlayerId, x, y);
        _playerStates[LocalPlayerId] = state;

        if (IsHosting)
        {
            BroadcastToClients(MultiplayerMessageTypes.PlayerState, state);
        }
        else if (_serverConnection is not null)
        {
            _ = SendBestEffortAsync(_serverConnection, MultiplayerMessageTypes.PlayerState, state, _cts?.Token ?? CancellationToken.None);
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

        if (_protocolVersion == DiscoveryAnnouncement.PhysicalProtocol && _activeConfig is null) return;
        var seg = position.Segment;
        var state = _activeConfig is { } config && _protocolVersion == DiscoveryAnnouncement.PhysicalProtocol
            ? PlayerState.FromPhysical(LocalPlayerId, position, config.SegmentSizeTiles)
            : new PlayerState(LocalPlayerId, position.Local.X, position.Local.Y, seg.SegX, seg.SegY, seg.SegZ, position.Local.Z);
        _playerStates[LocalPlayerId] = state;

        if (IsHosting)
        {
            BroadcastToClients(MultiplayerMessageTypes.PlayerState, state);
        }
        else if (_serverConnection is not null)
        {
            _ = SendBestEffortAsync(_serverConnection, MultiplayerMessageTypes.PlayerState, state, _cts?.Token ?? CancellationToken.None);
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
            _ = SendBestEffortAsync(_serverConnection, MultiplayerMessageTypes.Leave, new LeaveMessage(LocalPlayerId), _cts?.Token ?? CancellationToken.None);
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

        var listener = _hostListener;
        try
        {
            while (!token.IsCancellationRequested)
            {
                var client = await listener.AcceptTcpClientAsync(token);
                _ = Task.Run(() => HostClientReadLoop(client, token));
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (ObjectDisposedException) when (token.IsCancellationRequested) { }
        catch (SocketException error) { if (!token.IsCancellationRequested) LastError = error.Message; }
    }

    private async Task HostClientReadLoop(TcpClient client, CancellationToken token)
    {
        try
        {
            using var reader = new StreamReader(client.GetStream(), Encoding.UTF8, leaveOpen: true);
            while (!token.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(token);
                if (line is null) break;
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var envelope = JsonSerializer.Deserialize<MultiplayerEnvelope>(line, _jsonOptions);
                if (envelope is null)
                    continue;

                await HandleHostMessage(client, envelope, token);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception error) { if (!token.IsCancellationRequested) LastError = error.Message; }
        finally
        {
            RemoveClient(client, token);
            client.Dispose();
        }
    }

    private void RemoveClient(TcpClient client, CancellationToken token)
    {
        if (token.IsCancellationRequested) return;
        lock (_membership)
        {
            var entry = _clients.FirstOrDefault(p => ReferenceEquals(p.Value, client));
            if (entry.Value is null) return;
            _clients.TryRemove(entry.Key, out _);
            _players.TryRemove(entry.Key, out _);
            _playerStates.TryRemove(entry.Key, out _);
        }
        BroadcastToClients(MultiplayerMessageTypes.LobbyUpdate, new LobbyUpdate(_players.Values.ToList(), MaxPlayers));
        LobbyUpdated?.Invoke();
    }

    private bool Owns(TcpClient client, Guid player) =>
        _clients.TryGetValue(player, out var owner) && ReferenceEquals(client, owner);

    private bool ValidState(PlayerState state) =>
        state.PlayerId != Guid.Empty && float.IsFinite(state.X) && float.IsFinite(state.Y) &&
        (_protocolVersion != DiscoveryAnnouncement.PhysicalProtocol ||
         (_activeConfig is { } config && state.TryGetPhysicalCoordinate(config.SegmentSizeTiles, out _)));

    private async Task HandleHostMessage(TcpClient client, MultiplayerEnvelope envelope, CancellationToken token)
    {
        switch (envelope.Type)
        {
            case MultiplayerMessageTypes.JoinRequest:
            {
                var request = envelope.Payload.Deserialize<JoinRequest>(_jsonOptions);
                if (request is null || GameId is null)
                    return;

                string? rejection = null;
                JoinAccepted? accepted = null;
                Task? acceptanceWrite = null;
                lock (_membership)
                {
                    if (token.IsCancellationRequested || !IsHosting || GameId is null) return;
                    if (request.ProtocolVersion != _protocolVersion) rejection = "Incompatible game protocol.";
                    else if (_activeConfig is not null) rejection = "Game has already started.";
                    else if (_players.Count >= MaxPlayers) rejection = "Lobby is full.";
                    else if (request.PlayerId == Guid.Empty || string.IsNullOrWhiteSpace(request.PlayerName) ||
                        _players.ContainsKey(request.PlayerId) || _clients.Values.Contains(client))
                        rejection = "Invalid or duplicate player.";
                    else
                    {
                        _players[request.PlayerId] = new PlayerInfo(request.PlayerId, request.PlayerName);
                        _clients[request.PlayerId] = client;
                        accepted = new JoinAccepted(GameId.Value, _players.Values.ToList(), MaxPlayers, _protocolVersion);
                        // Queue the acceptance before another thread can queue StartGame.
                        acceptanceWrite = SendAsync(client, MultiplayerMessageTypes.JoinAccepted, accepted, token);
                    }
                }
                if (accepted is null)
                {
                    await SendAsync(client, MultiplayerMessageTypes.JoinRejected, new JoinRejected(rejection!), token);
                    client.Close();
                    return;
                }

                await acceptanceWrite!;

                BroadcastToClients(MultiplayerMessageTypes.LobbyUpdate, new LobbyUpdate(new List<PlayerInfo>(_players.Values), MaxPlayers));
                LobbyUpdated?.Invoke();
                break;
            }
            case MultiplayerMessageTypes.PlayerState:
            {
                var state = envelope.Payload.Deserialize<PlayerState>(_jsonOptions);
                if (state is null || !Owns(client, state.PlayerId) || !ValidState(state))
                    return;

                _playerStates[state.PlayerId] = state;
                BroadcastToClients(MultiplayerMessageTypes.PlayerState, state, excludePlayerId: state.PlayerId);
                break;
            }
            case MultiplayerMessageTypes.Leave:
            {
                var leave = envelope.Payload.Deserialize<LeaveMessage>(_jsonOptions);
                if (leave is null || !Owns(client, leave.PlayerId)) return;
                RemoveClient(client, token);
                client.Close();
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
                var line = await reader.ReadLineAsync(token);
                if (line is null) break;
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var envelope = JsonSerializer.Deserialize<MultiplayerEnvelope>(line, _jsonOptions);
                if (envelope is null)
                    continue;

                HandleClientMessage(envelope);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception error) { if (!token.IsCancellationRequested) LastError = error.Message; }
        finally
        {
            var disconnected = false;
            lock (_membership)
            {
                if (ReferenceEquals(_serverConnection, client))
                {
                    LastError ??= "Host disconnected.";
                    _join?.TrySetException(new IOException(LastError));
                    StopNetworking();
                    disconnected = true;
                }
            }
            if (disconnected) LobbyUpdated?.Invoke();
        }
    }

    private void HandleClientMessage(MultiplayerEnvelope envelope)
    {
        switch (envelope.Type)
        {
            case MultiplayerMessageTypes.JoinAccepted:
            {
                var accepted = envelope.Payload.Deserialize<JoinAccepted>(_jsonOptions);
                if (accepted is null || accepted.GameId != GameId || accepted.ProtocolVersion != _protocolVersion ||
                    !accepted.Players.Any(p => p.PlayerId == LocalPlayerId))
                {
                    _join?.TrySetException(new InvalidOperationException("Invalid lobby acceptance."));
                    return;
                }
                _joined = true;
                GameId = accepted.GameId;
                MaxPlayers = accepted.MaxPlayers;
                _players.Clear();
                foreach (var player in accepted.Players)
                    _players[player.PlayerId] = player;

                _join?.TrySetResult(accepted);
                LobbyUpdated?.Invoke();
                break;
            }
            case MultiplayerMessageTypes.JoinRejected:
            {
                var rejected = envelope.Payload.Deserialize<JoinRejected>(_jsonOptions);
                LastError = rejected?.Reason ?? "Join rejected.";
                _join?.TrySetException(new InvalidOperationException(LastError));
                break;
            }
            case MultiplayerMessageTypes.LobbyUpdate:
            {
                var update = envelope.Payload.Deserialize<LobbyUpdate>(_jsonOptions);
                if (update is null || !_joined)
                    return;

                MaxPlayers = update.MaxPlayers;
                _players.Clear();
                foreach (var player in update.Players)
                    _players[player.PlayerId] = player;

                foreach (var id in _playerStates.Keys)
                    if (!_players.ContainsKey(id)) _playerStates.TryRemove(id, out _);
                LobbyUpdated?.Invoke();
                break;
            }
            case MultiplayerMessageTypes.StartGame:
            {
                var start = envelope.Payload.Deserialize<StartGameMessage>(_jsonOptions);
                if (start is null || !_joined || start.GameId != GameId ||
                    (_protocolVersion == DiscoveryAnnouncement.PhysicalProtocol && !start.Config.UseConnectedPhysicalStairs))
                    return;
                _activeConfig = start.Config;
                _playerStates.Clear();
                GameStarted?.Invoke(start.Config);
                break;
            }
            case MultiplayerMessageTypes.PlayerState:
            {
                var state = envelope.Payload.Deserialize<PlayerState>(_jsonOptions);
                if (state is null || !_joined || !_players.ContainsKey(state.PlayerId) || !ValidState(state))
                    return;

                _playerStates[state.PlayerId] = state;
                break;
            }
            case MultiplayerMessageTypes.Leave:
            {
                LastError = "Host left the game.";
                StopNetworking();
                LobbyUpdated?.Invoke();
                break;
            }
        }
    }

    private async Task HostBroadcastLoop(CancellationToken token, string hostName, int maxPlayers, int port)
    {
        if (_discoveryBroadcaster is not { } broadcaster || GameId is not { } gameId) return;
        var endpoint = new IPEndPoint(IPAddress.Broadcast, DiscoveryPort);
        try
        {
            while (!token.IsCancellationRequested && _activeConfig is null)
            {
                var announcement = new DiscoveryAnnouncement(gameId, hostName, _players.Count,
                    maxPlayers, port, _protocolVersion);
                var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(announcement, _jsonOptions));
                await broadcaster.SendAsync(bytes, bytes.Length, endpoint);
                await Task.Delay(1000, token);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (ObjectDisposedException) when (token.IsCancellationRequested) { }
        catch (SocketException error) { if (!token.IsCancellationRequested) LastError = error.Message; }
    }

    private async Task DiscoveryListenLoop(CancellationToken token)
    {
        if (_discoveryListener is not { } listener) return;
        try
        {
            while (!token.IsCancellationRequested)
            {
                var result = await listener.ReceiveAsync(token);
                try
                {
                    var announcement = JsonSerializer.Deserialize<DiscoveryAnnouncement>(result.Buffer, _jsonOptions);
                    if (announcement is null || !announcement.IsValid) continue;
                    _discoveredGames[announcement.GameId] = new DiscoveredGame(announcement.GameId,
                        announcement.HostName, result.RemoteEndPoint.Address.ToString(), announcement.PlayerCount,
                        announcement.MaxPlayers, announcement.Port, DateTime.UtcNow, announcement.ProtocolVersion);
                }
                catch (JsonException) { /* Ignore malformed discovery packets. */ }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (ObjectDisposedException) when (token.IsCancellationRequested) { }
        catch (SocketException error) { if (!token.IsCancellationRequested) LastError = error.Message; }
    }

    private async Task SendAsync<T>(TcpClient client, string type, T payload, CancellationToken token)
    {
        var gate = _writeLocks.GetValue(client, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(token);
        try
        {
            var stream = client.GetStream();
            var message = MultiplayerEnvelope<T>.Serialize(type, payload);
            var bytes = Encoding.UTF8.GetBytes(message + "\n");
            await stream.WriteAsync(bytes, token);
        }
        finally { gate.Release(); }
    }

    private async Task SendBestEffortAsync<T>(TcpClient client, string type, T payload, CancellationToken token)
    {
        try { await SendAsync(client, type, payload, token); }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception error)
        {
            if (!token.IsCancellationRequested) LastError = error.Message;
            client.Close();
        }
    }

    private void BroadcastToClients<T>(string type, T payload, Guid? excludePlayerId = null)
    {
        foreach (var (playerId, client) in _clients)
        {
            if (excludePlayerId.HasValue && playerId == excludePlayerId.Value)
                continue;

            _ = SendBestEffortAsync(client, type, payload, _cts?.Token ?? CancellationToken.None);
        }
    }

    public void StopNetworking()
    {
        lock (_membership) StopNetworkingCore();
    }

    private void StopNetworkingCore()
    {
        var cancellation = _cts;
        _cts = null;
        cancellation?.Cancel();
        cancellation?.Dispose();
        _join?.TrySetCanceled();
        _join = null;
        _joined = false;
        IsHosting = false;
        GameId = null;
        _activeConfig = null;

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
        _discoveredGames.Clear();
    }

    public void Dispose()
    {
        StopNetworking();
    }
}
