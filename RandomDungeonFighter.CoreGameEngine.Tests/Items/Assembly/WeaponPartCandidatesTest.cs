using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Assembly;

[TestFixture]
public sealed class WeaponPartCandidatesTest
{
    [Test]
    public void FromDefinitionStore_includes_weapon_frames_and_striking_finishes()
    {
        var defs = StubDefinitions.CreateStore();
        var pools = WeaponPartCandidates.FromDefinitionStore(defs);

        Assert.Multiple(() =>
        {
            Assert.That(pools.StructuralWeaponFrames, Is.Not.Empty);
            Assert.That(pools.FinishingWeaponStriking, Is.Not.Empty);
            Assert.That(pools.StructuralWeaponFrames, Does.Contain(new DefinitionId("struct_handle")));
            Assert.That(pools.FinishingWeaponStriking, Does.Contain(new DefinitionId("finish_pick_head_medium")));
        });
    }
}
