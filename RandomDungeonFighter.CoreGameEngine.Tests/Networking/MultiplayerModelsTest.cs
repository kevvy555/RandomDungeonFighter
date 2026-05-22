using System.Text.Json;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Networking;

[TestFixture]
public sealed class MultiplayerModelsTest
{
    [Test]
    public void Message_type_constants_are_non_empty()
    {
        Assert.Multiple(() =>
        {
            Assert.That(MultiplayerMessageTypes.JoinRequest, Is.Not.Empty);
            Assert.That(MultiplayerMessageTypes.StartGame, Is.Not.Empty);
            Assert.That(MultiplayerMessageTypes.Leave, Is.Not.Empty);
        });
    }

    [Test]
    public void MultiplayerEnvelope_Serialize_round_trips_join_request()
    {
        var playerId = Guid.NewGuid();
        var json = MultiplayerEnvelope<JoinRequest>.Serialize(
            MultiplayerMessageTypes.JoinRequest,
            new JoinRequest(playerId, "Alice"));

        using var doc = JsonDocument.Parse(json);
        Assert.Multiple(() =>
        {
            Assert.That(doc.RootElement.GetProperty("Type").GetString(),
                Is.EqualTo(MultiplayerMessageTypes.JoinRequest));
            Assert.That(doc.RootElement.GetProperty("Payload").GetProperty("PlayerName").GetString(),
                Is.EqualTo("Alice"));
        });
    }

    [Test]
    public void PlayerState_ToSpatialCoordinate_uses_segment_and_local_position()
    {
        var state = new PlayerState(Guid.NewGuid(), 1.5f, 2.5f, 10, 20, 3);

        var coord = state.ToSpatialCoordinate();

        Assert.Multiple(() =>
        {
            Assert.That(coord.Segment.SegX, Is.EqualTo(10));
            Assert.That(coord.Segment.SegY, Is.EqualTo(20));
            Assert.That(coord.Segment.SegZ, Is.EqualTo(3));
            Assert.That(coord.Local.X, Is.EqualTo(1.5f).Within(0.001f));
            Assert.That(coord.Local.Y, Is.EqualTo(2.5f).Within(0.001f));
        });
    }
}
