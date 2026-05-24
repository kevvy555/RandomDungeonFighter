using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Session;

[TestFixture]
public sealed class GenerationControllerTest
{
    [Test]
    public void BuildGameStartRequest_returns_request_with_config_and_character()
    {
        var controller = new GenerationController();
        var characterId = EntityId.New();
        const int seed = 42001;

        var request = controller.BuildGameStartRequest(characterId, seed);

        Assert.That(request, Is.Not.Null);
        Assert.That(request.CharacterId, Is.EqualTo(characterId));
        Assert.That(request.SessionSeed, Is.EqualTo(seed));
        Assert.That(request.Config, Is.Not.Null);
        Assert.That(request.Config.Seed, Is.EqualTo(seed));
        Assert.That(request.MinPlanetSize, Is.EqualTo(controller.MinPlanetSize));
        Assert.That(request.MaxPlanetSize, Is.EqualTo(controller.MaxPlanetSize));
    }

    [Test]
    public void JunctionPercentTotal_sums_junction_fields()
    {
        var controller = new GenerationController();
        controller.SetCrossJunctionPercent(10);
        controller.SetTJunctionPercent(20);
        controller.SetRightTurnPercent(30);
        controller.SetLeftTurnPercent(25);
        controller.SetDeadEndPercent(15);

        Assert.That(controller.JunctionPercentTotal, Is.EqualTo(100));
    }

    [Test]
    public void CapturePreset_ApplyPreset_round_trip_preserves_room_counts()
    {
        var controller = new GenerationController();
        controller.SetRoomCount(17);
        controller.SetMinRoomCount(5);
        controller.SetCrossJunctionPercent(22);

        var preset = controller.CapturePreset("test-preset");
        controller.SetRoomCount(1);
        controller.SetMinRoomCount(1);
        controller.ApplyPreset(preset);

        Assert.Multiple(() =>
        {
            Assert.That(controller.RoomCount, Is.EqualTo(17));
            Assert.That(controller.MinRoomCount, Is.EqualTo(5));
            Assert.That(controller.CrossJunctionPercent, Is.EqualTo(22));
        });
    }
}
