using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Physical.Components;

[TestFixture]
public sealed class BodyPartSideIndexMigrationTest
{
    [Test]
    public void ApplyLegacyPairedPartFix_TwoUpperLegsBothZero_AssignsLeftAndRight()
    {
        var a = new BodyPartComponent(
            new EntityId(Guid.NewGuid()),
            new DefinitionId("UpperLeg"),
            BodyPartType.UpperLeg,
            0.1, 0.2, 0.1) { SideIndex = 0 };

        var b = new BodyPartComponent(
            new EntityId(Guid.NewGuid()),
            new DefinitionId("UpperLeg"),
            BodyPartType.UpperLeg,
            0.1, 0.2, 0.1) { SideIndex = 0 };

        var parts = new List<BodyPartComponent> { a, b };
        BodyPartSideIndexMigration.ApplyLegacyPairedPartFix(parts);

        Assert.That(new[] { a.SideIndex, b.SideIndex }, Is.EquivalentTo(new[] { 0, 1 }));
    }

    [Test]
    public void ApplyLegacyPairedPartFix_Already01_DoesNotChange()
    {
        var a = new BodyPartComponent(
            new EntityId(Guid.NewGuid()),
            new DefinitionId("UpperLeg"),
            BodyPartType.UpperLeg,
            0.1, 0.2, 0.1) { SideIndex = 0 };

        var b = new BodyPartComponent(
            new EntityId(Guid.NewGuid()),
            new DefinitionId("UpperLeg"),
            BodyPartType.UpperLeg,
            0.1, 0.2, 0.1) { SideIndex = 1 };

        var parts = new List<BodyPartComponent> { a, b };
        BodyPartSideIndexMigration.ApplyLegacyPairedPartFix(parts);

        Assert.That(a.SideIndex, Is.EqualTo(0));
        Assert.That(b.SideIndex, Is.EqualTo(1));
    }
}
