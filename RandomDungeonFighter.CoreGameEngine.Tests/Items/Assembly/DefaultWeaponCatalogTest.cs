using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Assembly;

[TestFixture]
public sealed class DefaultWeaponCatalogTest
{
    [Test]
    public void BuildWarPick_succeeds_with_stub_definitions()
    {
        var defs = StubDefinitions.CreateStore();
        var weapon = DefaultWeaponCatalog.BuildWarPick(defs, EntityId.New());
        Assert.That(weapon, Is.Not.Null);
        Assert.That(weapon!.Parts.Count, Is.GreaterThanOrEqualTo(2));
    }

    [Test]
    public void GetAllEntries_includes_war_pick()
    {
        var names = DefaultWeaponCatalog.GetAllEntries().Select(e => e.DisplayName).ToList();
        Assert.That(names, Does.Contain("War Pick"));
    }
}
