using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Animation.Clips;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Animation;

public sealed class PortableClipFactoryTest
{
    [Test]
    public void EverySeededSpeciesCanProduceSharedIdleAndWalkTracks()
    {
        var store = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(store);
        foreach (var species in store.AllSpecies)
        {
            var body = new SpeciesBodyGenerator().Generate(species, 42);
            var context = PortableCreatureAnimationContext.FromBodyParts(body);
            var walk = new WalkClipFactory().Create(context);
            var idle = new IdleClipFactory().Create(context);
            walk.Validate();
            idle.Validate();
            Assert.That(walk.Tracks.Count(t => t.PartType == BodyPartType.UpperLeg), Is.EqualTo(context.LegCount));
            Assert.That(idle.Tracks.Count(t => t.PartType == BodyPartType.Head), Is.EqualTo(context.HeadCount));
            Assert.That(walk.Events.Count(e => e.EventId == AnimationEventId.Footstep), Is.EqualTo(2));
        }
    }

    [Test]
    public void SharedSwingRetainsImpactEventAndParticipatingHand()
    {
        var context = new PortableCreatureAnimationContext { ArmCount = 4, LegCount = 4, HandCount = 4,
            HeadCount = 2, TailCount = 0, WingCount = 0, Grip = GripStyle.OneHandMedium,
            ParticipatingHandSideIndexes = new[] { 3 } };
        var swing = new SwingClipFactory().Create(context);
        swing.Validate();
        Assert.That(swing.Events.Count(e => e.EventId == AnimationEventId.Impact), Is.EqualTo(1));
        Assert.That(swing.Tracks.All(t => t.SideIndex == 3), Is.True);
        Assert.That(swing.Events.Single(e => e.EventId == AnimationEventId.Impact).TimeSeconds,
            Is.LessThan(swing.DurationSeconds));
    }
}
