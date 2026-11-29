using System.Text.Json;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Networking;

public sealed class MultiplayerModelsTest
{
    [Test]
    public void PhysicalPositionPreservesAllAxesIncludingNegativeSegmentBoundary()
    {
        var id = Guid.NewGuid();
        var position = new SpatialCoordinate(-2, 3, -4, 7.5f, 1.25f, 8.75f);
        var state = PlayerState.FromPhysical(id, position, 8);
        var decoded = JsonSerializer.Deserialize<PlayerState>(JsonSerializer.Serialize(state))!;
        Assert.That(decoded.TryGetPhysicalCoordinate(8, out var restored), Is.True);
        Assert.That(restored, Is.EqualTo(new SpatialCoordinate(-2, 3, -3, 7.5f, 1.25f, .75f)));
        Assert.That(decoded.PlayerId, Is.EqualTo(id));
    }

    [Test]
    public void LegacyMissingLocalZIsNotSilentlyAcceptedAsPhysicalPosition()
    {
        var state = new PlayerState(Guid.NewGuid(), 1, 2, 3, 4, 5);
        Assert.That(state.TryGetPhysicalCoordinate(8, out _), Is.False);
        Assert.That(state.ToSpatialCoordinate().Local.Z, Is.Zero);
    }

    [TestCase(-1f)]
    [TestCase(8f)]
    [TestCase(float.NaN)]
    public void PhysicalReceiverRejectsInvalidLocalCoordinate(float z)
    {
        var state = new PlayerState(Guid.NewGuid(), 1, 2, 3, 4, 5, z);
        Assert.That(state.TryGetPhysicalCoordinate(8, out _), Is.False);
    }

    [Test]
    public void DiscoveryReadsActualCamelCaseAnnouncementAndVersion()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var sent = new DiscoveryAnnouncement(Guid.NewGuid(), "Host", 2, 4, 54546, 2);
        var decoded = JsonSerializer.Deserialize<DiscoveryAnnouncement>(JsonSerializer.Serialize(sent, options), options);
        Assert.That(decoded, Is.EqualTo(sent));
        Assert.That(decoded!.IsValid, Is.True);
        Assert.That((decoded with { PlayerCount = 5 }).IsValid, Is.False);
    }

    [Test]
    public void StopNetworkingClearsConnectionStateAndIdentity()
    {
        using var manager = new MultiplayerManager();
        manager.StopNetworking();
        Assert.That(manager.IsConnected, Is.False);
        Assert.That(manager.IsHosting, Is.False);
        Assert.That(manager.GameId, Is.Null);
        Assert.That(manager.RemotePlayerStates, Is.Empty);
    }
}
