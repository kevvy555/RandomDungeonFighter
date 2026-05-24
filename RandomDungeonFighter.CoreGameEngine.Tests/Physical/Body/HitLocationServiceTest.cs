using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Physical.Body;

[TestFixture]
public sealed class HitLocationServiceTest
{
    private HitLocationService _sut = null!;
    private Random _rng = null!;

    [SetUp]
    public void SetUp()
    {
        _sut = new HitLocationService();
        _rng = new Random(42);
    }

    [Test]
    public void SelectHitTarget_empty_body_returns_null()
    {
        var creature = new CreatureEntity();
        creature.SetBodyParts(Array.Empty<BodyPartComponent>());

        Assert.That(_sut.SelectHitTarget(creature, HitZone.Random, _rng), Is.Null);
    }

    [Test]
    public void SelectHitTarget_upper_zone_prefers_head_parts()
    {
        var head = new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"),
            BodyPartType.Head, 0.2, 0.2, 0.2, _ => 1000.0);
        var leg = new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"),
            BodyPartType.LowerLeg, 0.3, 0.5, 0.2, _ => 1000.0);
        var creature = new CreatureEntity();
        creature.SetBodyParts(new[] { head, leg });

        var hit = _sut.SelectHitTarget(creature, HitZone.Upper, _rng);

        Assert.That(hit!.PartType, Is.EqualTo(BodyPartType.Head));
    }

    [Test]
    public void SelectHitTarget_same_seed_is_deterministic()
    {
        var torso = new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"),
            BodyPartType.Torso, 0.5, 0.5, 0.3, _ => 1000.0);
        var arm = new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"),
            BodyPartType.UpperArm, 0.2, 0.4, 0.15, _ => 1000.0);
        var creature = new CreatureEntity();
        creature.SetBodyParts(new[] { torso, arm });

        var a = _sut.SelectHitTarget(creature, HitZone.Random, new Random(99));
        var b = _sut.SelectHitTarget(creature, HitZone.Random, new Random(99));

        Assert.That(a!.ComponentId, Is.EqualTo(b!.ComponentId));
    }
}
