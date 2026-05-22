using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Services;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services;

[TestFixture]
public sealed class HeldBodyPartDisplayMapperTest
{
    [Test]
    public void ToDroppedLimb_uses_pickup_mass_when_positive()
    {
        var part = new HeldBodyPart
        {
            ObjectId = EntityId.New(),
            PartType = BodyPartType.Hand,
            PickupMassKg = 2.5,
            Width = 0.1,
            Height = 0.1,
            Depth = 0.05
        };

        var limb = HeldBodyPartDisplayMapper.ToDroppedLimb(part);

        Assert.That(limb.Mass, Is.EqualTo(2.5).Within(0.001));
        Assert.That(limb.SourceObjectId, Is.EqualTo(part.ObjectId));
    }
}
