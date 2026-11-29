using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.Godot.GraphicsEngine.Creatures;

namespace RandomDungeonFighter.Godot.Tests.Creatures;

public sealed class CreaturePosePlayerTest
{
    private static CreaturePosePlayer Player()
    {
        var store = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(store);
        var species = store.AllSpecies.Single(s => s.BodyPartSlots.Any(p => p.PartType == BodyPartType.UpperLeg && p.MinCount == 4));
        return new CreaturePosePlayer(CreatureRigLayout.Build(new SpeciesBodyGenerator().Generate(species, 42)));
    }

    [Test]
    public void FourLegsUseSharedGaitAndSpeedChangesPlayback()
    {
        var slow = Player();
        var fast = Player();
        var slowPose = slow.Step(new CreatureMotionFrame(.1f, 3, true));
        var fastPose = fast.Step(new CreatureMotionFrame(.1f, 9, true));
        Assert.That(slow.IsWalking, Is.True);
        Assert.That(slowPose.AllPoses.Keys.Count(k => k.PartType == BodyPartType.UpperLeg), Is.EqualTo(4));
        Assert.That(slowPose.AllPoses[(BodyPartType.UpperLeg, 0)], Is.Not.EqualTo(fastPose.AllPoses[(BodyPartType.UpperLeg, 0)]));
    }

    [Test]
    public void PhysicalJumpDoesNotPlayWalkingCycle()
    {
        var player = Player();
        var pose = player.Step(new CreatureMotionFrame(.1f, 9, false, .5f));
        Assert.That(player.IsWalking, Is.False);
        Assert.That(player.GroundContact.IsAirborne, Is.True);
        Assert.That(pose.TryGetPartPose(BodyPartType.UpperLeg, 3, out var thigh), Is.True);
        Assert.That(thigh.PitchRadians, Is.GreaterThan(0));
    }

    [Test]
    public void AirborneMotionDoesNotInventFootsteps()
    {
        var player = Player();
        player.Step(new CreatureMotionFrame(.1f, 10, false));
        Assert.That(player.IsWalking, Is.False);
        Assert.That(player.GroundContact.IsAirborne, Is.True);
    }
}
