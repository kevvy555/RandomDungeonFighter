using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Animation;

[TestFixture]
public sealed class CreatureAnimationContextTest
{
    [Test]
    public void FromBodyParts_CountsNonSeveredExternalParts()
    {
        var parts = new[]
        {
            new BodyPartComponent(EntityId.New(), new DefinitionId("torso"), BodyPartType.Torso, 1, 1, 1),
            new BodyPartComponent(EntityId.New(), new DefinitionId("head"), BodyPartType.Head, 1, 1, 1) { SideIndex = 0 },
            new BodyPartComponent(EntityId.New(), new DefinitionId("arm"), BodyPartType.UpperArm, 1, 1, 1) { SideIndex = 0 },
            new BodyPartComponent(EntityId.New(), new DefinitionId("arm2"), BodyPartType.UpperArm, 1, 1, 1) { SideIndex = 1, IsSevered = true },
            new BodyPartComponent(EntityId.New(), new DefinitionId("brain"), BodyPartType.Brain, 1, 1, 1)
        };

        var ctx = CreatureAnimationContext.FromBodyParts(parts);
        Assert.Multiple(() =>
        {
            Assert.That(ctx.HeadCount, Is.EqualTo(1));
            Assert.That(ctx.ArmCount, Is.EqualTo(1));
            Assert.That(ctx.LegCount, Is.Zero);
        });
    }
}
