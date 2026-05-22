using RandomDungeonFighter.CoreGameEngine.Items.Events;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Events;

[TestFixture]
public sealed class GameEventTest
{
    [Test]
    public void Record_exposes_tick_type_and_data()
    {
        IReadOnlyDictionary<string, string> data = new Dictionary<string, string>
        {
            ["partId"] = "finish_pick_head_small",
            ["delta"] = "1",
        };

        IGameEvent evt = new GameEvent(42, EventTypes.DurabilityChanged, data);

        Assert.Multiple(() =>
        {
            Assert.That(evt.Tick, Is.EqualTo(42));
            Assert.That(evt.EventType, Is.EqualTo(EventTypes.DurabilityChanged));
            Assert.That(evt.Data["partId"], Is.EqualTo("finish_pick_head_small"));
        });
    }
}
