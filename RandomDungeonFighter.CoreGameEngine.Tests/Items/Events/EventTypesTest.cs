using RandomDungeonFighter.CoreGameEngine.Items.Events;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Events;

[TestFixture]
public sealed class EventTypesTest
{
    [Test]
    public void Constants_are_unique_non_empty_strings()
    {
        var values = new[]
        {
            EventTypes.PartAttached,
            EventTypes.PartDetached,
            EventTypes.CascadeResolved,
            EventTypes.DurabilityChanged,
            EventTypes.InstabilityChanged,
            EventTypes.StatusApplied,
            EventTypes.StatusStackChanged,
            EventTypes.StatusExpired,
            EventTypes.LifeforceChanged,
            EventTypes.StaminaChanged,
            EventTypes.ItemInvalidated,
            EventTypes.PvPEntryRejected,
        };

        Assert.Multiple(() =>
        {
            Assert.That(values, Is.All.Not.Empty);
            Assert.That(values.Distinct(StringComparer.Ordinal).Count(), Is.EqualTo(values.Length));
        });
    }
}
