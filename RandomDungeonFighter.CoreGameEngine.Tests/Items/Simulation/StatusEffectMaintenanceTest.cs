using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Simulation;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Simulation;

[TestFixture]
public sealed class StatusEffectMaintenanceTest
{
    [Test]
    public void PruneByActiveSources_keeps_only_statuses_from_active_items()
    {
        var activeSource = EntityId.New();
        var inactiveSource = EntityId.New();
        var target = EntityId.New();

        var statuses = new[]
        {
            new StatusEffectInstance(new DefinitionId("slow"), activeSource, target, 1, 3),
            new StatusEffectInstance(new DefinitionId("burn"), inactiveSource, target, 2, 5),
        };

        var pruned = StatusEffectMaintenance.PruneByActiveSources(statuses, new[] { activeSource });

        Assert.Multiple(() =>
        {
            Assert.That(pruned, Has.Count.EqualTo(1));
            Assert.That(pruned[0].SourceItemId, Is.EqualTo(activeSource));
        });
    }

    [Test]
    public void PruneByActiveSources_empty_active_list_removes_all()
    {
        var statuses = new[]
        {
            new StatusEffectInstance(new DefinitionId("slow"), EntityId.New(), EntityId.New(), 1, 3),
        };

        var pruned = StatusEffectMaintenance.PruneByActiveSources(statuses, Array.Empty<EntityId>());
        Assert.That(pruned, Is.Empty);
    }
}
