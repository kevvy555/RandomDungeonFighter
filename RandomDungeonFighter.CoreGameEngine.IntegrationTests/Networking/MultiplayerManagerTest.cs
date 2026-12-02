using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Networking;

public sealed class MultiplayerManagerTest
{
    [Test]
    public async Task PhysicalLoopbackSharesSeedAndAllAxesAndRemovesDisconnectedPlayers()
    {
        using var host = new MultiplayerManager();
        using var client = new MultiplayerManager();
        var config = new SessionConfig(8, 42, 6) { UseConnectedPhysicalStairs = true,
            PhysicalMinPlanetRadius = 2, PhysicalMaxPlanetRadius = 3 };
        host.StartHosting(config, "Host", maxPlayers: 2, port: 0, physical: true);
        var game = new DiscoveredGame(host.GameId!.Value, "Host", "127.0.0.1", 1, 2,
            host.ListeningPort!.Value, DateTime.UtcNow, DiscoveryAnnouncement.PhysicalProtocol);
        var start = new TaskCompletionSource<SessionConfig>(TaskCreationOptions.RunContinuationsAsynchronously);
        client.GameStarted += value => start.TrySetResult(value);
        await client.JoinGameAsync(game, "Client", physical: true);
        Assert.That(client.IsConnected, Is.True);
        Assert.That(host.Players.Count, Is.EqualTo(2));

        using var extra = new MultiplayerManager();
        Assert.ThrowsAsync<InvalidOperationException>(async () => await extra.JoinGameAsync(game, "Extra", physical: true));
        Assert.That(extra.IsConnected, Is.False);
        host.StartGame(config);
        Assert.That(await start.Task.WaitAsync(TimeSpan.FromSeconds(5)), Is.EqualTo(config));
        var position = new SpatialCoordinate(-2, 3, -4, 1, 2, 7.25f);
        client.UpdateLocalPlayer(position);
        await UntilAsync(() => host.RemotePlayerStates.Any(p => p.PlayerId == client.LocalPlayerId));
        var state = host.RemotePlayerStates.Single(p => p.PlayerId == client.LocalPlayerId);
        Assert.That(state.TryGetPhysicalCoordinate(8, out var received), Is.True);
        Assert.That(received, Is.EqualTo(position));

        host.UpdateLocalPlayer(new SpatialCoordinate(0, 0, 1, 2, 3, .5f));
        await UntilAsync(() => client.RemotePlayerStates.Any(p => p.PlayerId == host.LocalPlayerId));
        Assert.That(client.RemotePlayerStates.Single().Z, Is.EqualTo(.5f));
        client.LeaveGame();
        await UntilAsync(() => host.Players.Count == 1 && host.RemotePlayerStates.Count == 0);
        Assert.That(host.RemotePlayerStates, Is.Empty);
        host.LeaveGame();
        Assert.That(host.IsHosting, Is.False);
        Assert.That(host.GameId, Is.Null);
    }

    [Test]
    public void PhysicalClientRejectsIncompatibleLobbyBeforeOpeningSocket()
    {
        using var client = new MultiplayerManager();
        var game = new DiscoveredGame(Guid.NewGuid(), "Legacy", "127.0.0.1", 1, 4, 54546, DateTime.UtcNow);
        Assert.ThrowsAsync<InvalidOperationException>(async () => await client.JoinGameAsync(game, "Client", physical: true));
        Assert.That(client.IsConnected, Is.False);
    }

    [Test]
    public void FullLobbyRejectionRemainsAuthoritativeDuringSocketCleanup()
    {
        using var host=new MultiplayerManager();
        var config=new SessionConfig(8,42,6){UseConnectedPhysicalStairs=true};
        host.StartHosting(config,"Host",maxPlayers:1,port:0,physical:true);
        var game=new DiscoveredGame(host.GameId!.Value,"Host","127.0.0.1",1,1,
            host.ListeningPort!.Value,DateTime.UtcNow,DiscoveryAnnouncement.PhysicalProtocol);
        for(var attempt=0;attempt<32;attempt++)
        {
            using var client=new MultiplayerManager();
            var error=Assert.ThrowsAsync<InvalidOperationException>(async()=>await client.JoinGameAsync(game,"Extra",physical:true));
            Assert.That(error!.Message,Is.EqualTo("Lobby is full."));
            Assert.That(client.LastError,Is.EqualTo("Lobby is full."));
            Assert.That(client.IsConnected,Is.False);
            Assert.That(client.GameId,Is.Null);
        }
        Assert.That(host.Players,Has.Count.EqualTo(1));
    }

    private static async Task UntilAsync(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (!condition()) await Task.Delay(20, timeout.Token);
    }
}
