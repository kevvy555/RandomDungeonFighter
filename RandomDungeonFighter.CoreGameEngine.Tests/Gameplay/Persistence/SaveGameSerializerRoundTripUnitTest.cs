using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Persistence;

[TestFixture]
public sealed class SaveGameSerializerRoundTripUnitTest
{
    [Test]
    public async Task RoundTrip_minimal_pipeline_session_preserves_dig_state_count()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync(seed: 77771);
        var originalDigCount = session.SphereDigStates.Count;

        session.LastControllerSnapshot = new ControllerSnapshot
        {
            UndergroundMode = true,
            SurfaceMode = false,
            SurfaceModeChecked = true,
            ZSliceZ = -2.0,
            PlayerX = 1f,
            PlayerY = 2f,
        };

        var loaded = SaveGameSerializer.FromDocuments(
            SaveGameSerializer.ToSessionDocument(session),
            SaveGameSerializer.ToWorldDocument(session));

        Assert.That(loaded.SphereDigStates.Count, Is.EqualTo(originalDigCount));
        Assert.That(loaded.LastControllerSnapshot, Is.Not.Null);
        Assert.That(loaded.LastControllerSnapshot!.UndergroundMode, Is.True);
        Assert.That(loaded.ResumedFromSave, Is.True);
    }
}
