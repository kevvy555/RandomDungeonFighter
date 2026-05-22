using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Validation;

[TestFixture]
public sealed class ValidationServiceTest
{
    [Test]
    public void ValidateItemGraph_missing_root_part_is_invalid()
    {
        var root = EntityId.New();
        var other = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("v1.0"), EntityId.New(), root);
        item.Parts[other] = MakePart();

        var service = new ValidationService();
        var ctx = new ValidationContext(
            GameMode.PvE,
            new DefinitionVersion("v1.0"),
            DefaultHardLimits.Create(),
            ValidationScope.Crafting);

        var result = service.ValidateItemGraph(item, ctx);

        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Violations.Any(v => v.Code == "ROOT_MISSING"), Is.True);
    }

    private static ItemPartComponent MakePart() =>
        new(
            componentId: EntityId.New(),
            definitionId: new DefinitionId("part_test"),
            materialId: new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            transform: Transform3D.Identity,
            durability: new DurabilityState(1.0),
            instability: new InstabilityState(0),
            width: 0.1,
            height: 0.1,
            depth: 0.05);
}
