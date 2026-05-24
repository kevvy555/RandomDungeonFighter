using RandomDungeonFighter.CoreGameEngine.Items.Processing;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Processing;

[TestFixture]
public sealed class ScrapCleanupServiceTest
{
    [Test]
    public void Cleanup_removes_expired_scrap_only()
    {
        var gameTime = new GameTimeService(new GameTimeSettings { GameTimeMultiplier = 1 })
        {
            TotalGameSeconds = 100_000
        };
        var settings = new GameSettings { ScrapCleanupGameSeconds = 3600 };
        var service = new ScrapCleanupService(gameTime, settings);

        var fresh = new PlacedObject
        {
            ObjectId = Guid.NewGuid(),
            IsScrap = true,
            GameSecondsCreated = 99_000
        };
        var expired = new PlacedObject
        {
            ObjectId = Guid.NewGuid(),
            IsScrap = true,
            GameSecondsCreated = 90_000
        };
        var notScrap = new PlacedObject
        {
            ObjectId = Guid.NewGuid(),
            IsScrap = false,
            GameSecondsCreated = 0
        };

        var list = new List<PlacedObject> { fresh, expired, notScrap };
        var removed = service.Cleanup(list);

        Assert.Multiple(() =>
        {
            Assert.That(removed, Is.EqualTo(1));
            Assert.That(list, Has.Count.EqualTo(2));
            Assert.That(list, Does.Contain(fresh));
            Assert.That(list, Does.Not.Contain(expired));
            Assert.That(list, Does.Contain(notScrap));
        });
    }

    [Test]
    public void IsExpired_false_for_non_scrap()
    {
        var service = new ScrapCleanupService(
            new GameTimeService(new GameTimeSettings()) { TotalGameSeconds = 10_000 },
            new GameSettings { ScrapCleanupGameSeconds = 100 });

        var obj = new PlacedObject { IsScrap = false, GameSecondsCreated = 0 };
        Assert.That(service.IsExpired(obj), Is.False);
    }
}
