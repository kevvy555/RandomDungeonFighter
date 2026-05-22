namespace RandomDungeonFighter.CoreGameEngine.Tests.Services.Persistence;

[TestFixture]
public sealed class PersistenceWriteGateTest
{
    [Test]
    public async Task RunAsync_serializes_concurrent_increments()
    {
        var gate = new RandomDungeonFighter.CoreGameEngine.Services.Persistence.PersistenceWriteGate();
        var counter = 0;

        var tasks = Enumerable.Range(0, 20)
            .Select(_ => gate.RunAsync(async () =>
            {
                var snapshot = counter;
                await Task.Delay(1);
                counter = snapshot + 1;
                return snapshot;
            }))
            .ToArray();

        await Task.WhenAll(tasks);

        Assert.That(counter, Is.EqualTo(20));
    }
}
