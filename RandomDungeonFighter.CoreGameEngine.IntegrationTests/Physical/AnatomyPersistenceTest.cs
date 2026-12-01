using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Mapping;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Physical;

public sealed class AnatomyPersistenceTest
{
    [Test]
    public void CharacterRoundTripPreservesSideAndDefinedTissues()
    {
        var character = new Character { Id = EntityId.New(), Name = "Anatomy" };
        var part = new BodyPartComponent(EntityId.New(), new DefinitionId("Hand"), BodyPartType.Hand, .1, .2, .1)
        {
            SideIndex = 1, Tissues = new[] { BodyPartTissue.Skin, BodyPartTissue.Flesh, BodyPartTissue.Bone },
            IsSevered = true,
            Attachment = new BodyPartAttachment(Guid.NewGuid(),1,1,2,1,2)
        };
        part.MaterialId = new DefinitionId("mat_flesh");
        character.SetBodyParts(new[] { part });
        var restored = character.ToDto().ToDomain().BodyParts.Single();
        Assert.That(restored.ComponentId, Is.EqualTo(part.ComponentId));
        Assert.That(restored.SideIndex, Is.EqualTo(1));
        Assert.That(restored.HasKnownSideIndex, Is.True);
        Assert.That(restored.Tissues, Is.EqualTo(part.Tissues));
        Assert.That(restored.IsSevered, Is.True);
        Assert.That(restored.Attachment,Is.EqualTo(part.Attachment));
        Assert.That(restored.IsOrgan,Is.False);
    }

    [Test]
    public void LegacySideRemainsUnknownThroughAnotherSave()
    {
        var character = new Character { Id = EntityId.New(), Name = "Legacy" };
        var part = new BodyPartComponent(EntityId.New(), new DefinitionId("Hand"), BodyPartType.Hand, .1, .2, .1);
        part.MaterialId = new DefinitionId("mat_flesh");
        character.SetBodyParts(new[] { part });
        var dto = character.ToDto();
        dto.BodyParts[0].SideIndex = null;
        var restored = dto.ToDomain();
        Assert.That(restored.BodyParts[0].HasKnownSideIndex, Is.False);
        Assert.That(restored.ToDto().BodyParts[0].SideIndex, Is.Null);
    }
}
