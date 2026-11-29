using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Animation;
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
    public void SwingUsesActualGripIdAndPreservesLocomotionLegs()
    {
        var store = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(store);
        var species = store.AllSpecies.First(s => s.BodyPartSlots.Any(p => p.PartType == BodyPartType.Hand && p.MinCount == 2));
        var layout = CreatureRigLayout.Build(new SpeciesBodyGenerator().Generate(species, 42));
        var hand = layout.Parts.Single(p => p.Part.PartType == BodyPartType.Hand && p.PoseIndex == 1);
        var idle = new CreaturePosePlayer(layout);
        var attack = new CreaturePosePlayer(layout);
        var baseline = idle.Step(new CreatureMotionFrame(.1f, 6, true));
        var swing = attack.Step(new CreatureMotionFrame(.1f, 6, true, SwingProgress: .4f),
            new EquippedGripAssessment(GripStyle.OneHandMedium, new[] { hand.Part.ComponentId }));
        Assert.That(swing.AllPoses[(BodyPartType.UpperLeg, 0)], Is.EqualTo(baseline.AllPoses[(BodyPartType.UpperLeg, 0)]));
        Assert.That(swing.AllPoses[(BodyPartType.UpperArm, 1)], Is.Not.EqualTo(baseline.AllPoses[(BodyPartType.UpperArm, 1)]));
        Assert.That(swing.AllPoses[(BodyPartType.UpperArm, 0)], Is.EqualTo(baseline.AllPoses[(BodyPartType.UpperArm, 0)]));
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
