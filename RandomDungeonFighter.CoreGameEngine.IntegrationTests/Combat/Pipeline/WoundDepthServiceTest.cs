using System;
using System.Collections.Generic;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat.Pipeline;

[TestFixture]
public sealed class WoundDepthServiceTest
{
    private WoundDepthService _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _sut = new WoundDepthService();
    }

    // ── Part type gate ───────────────────────────────────────────

    [Test]
    public void RollOrganHit_legPart_alwaysReturnsNull()
    {
        var leg = MakeExternalPart(BodyPartType.UpperLeg);
        var all = new List<BodyPartComponent> { leg };

        var result = _sut.RollOrganHit(leg, PenetrationDepth.OrganReach, WeaponType.Piercing, all, new Random(42));

        Assert.That(result, Is.Null);
    }

    [Test]
    public void RollOrganHit_handPart_alwaysReturnsNull()
    {
        var hand = MakeExternalPart(BodyPartType.Hand);
        var all = new List<BodyPartComponent> { hand };

        var result = _sut.RollOrganHit(hand, PenetrationDepth.OrganReach, WeaponType.Piercing, all, new Random(0));

        Assert.That(result, Is.Null);
    }

    // ── Depth gate ───────────────────────────────────────────────

    [Test]
    public void RollOrganHit_torso_depthBelowOrganReach_returnsNull()
    {
        var torso = MakeExternalPart(BodyPartType.Torso);
        var organ = MakeOrgan(BodyPartType.Heart, torso);
        var all = new List<BodyPartComponent> { torso, organ };

        // Bone depth < OrganReach -> null
        var result = _sut.RollOrganHit(torso, PenetrationDepth.Bone, WeaponType.Piercing, all, new Random(42));

        Assert.That(result, Is.Null);
    }

    // ── No organs ────────────────────────────────────────────────

    [Test]
    public void RollOrganHit_torsoWithNoChildOrgans_returnsNull()
    {
        var torso = MakeExternalPart(BodyPartType.Torso);
        // No organs linked
        var all = new List<BodyPartComponent> { torso };

        var result = _sut.RollOrganHit(torso, PenetrationDepth.OrganReach, WeaponType.Piercing, all, new Random(1));

        Assert.That(result, Is.Null);
    }

    // ── Organ reach with seeded RNG ──────────────────────────────

    [Test]
    public void RollOrganHit_torsoWithOrgan_canReturnOrganWithHighPiercing()
    {
        // Use multiple seeds to confirm that at least one seed hits
        var torso = MakeExternalPart(BodyPartType.Torso);
        var organ = MakeOrgan(BodyPartType.Heart, torso);
        var all = new List<BodyPartComponent> { torso, organ };

        bool hitAtLeastOnce = false;
        for (int seed = 0; seed < 20; seed++)
        {
            var result = _sut.RollOrganHit(torso, PenetrationDepth.OrganReach, WeaponType.Piercing, all, new Random(seed));
            if (result is not null)
            {
                hitAtLeastOnce = true;
                Assert.That(result.PartType, Is.EqualTo(BodyPartType.Heart));
            }
        }

        Assert.That(hitAtLeastOnce, Is.True, "Expected at least one seed to produce an organ hit with Piercing weapons.");
    }

    // ── RollBluntTraumaOrganHit ──────────────────────────────────

    [Test]
    public void RollBluntTraumaOrganHit_legPart_returnsNull()
    {
        var leg = MakeExternalPart(BodyPartType.UpperLeg);
        var all = new List<BodyPartComponent> { leg };

        var result = _sut.RollBluntTraumaOrganHit(leg, WoundSeverity.DeepWound, all, new Random(42));

        Assert.That(result, Is.Null);
    }

    [Test]
    public void RollBluntTraumaOrganHit_torso_belowDeepWound_returnsNull()
    {
        var torso = MakeExternalPart(BodyPartType.Torso);
        var organ = MakeOrgan(BodyPartType.Heart, torso);
        var all = new List<BodyPartComponent> { torso, organ };

        var result = _sut.RollBluntTraumaOrganHit(torso, WoundSeverity.Cut, all, new Random(42));

        Assert.That(result, Is.Null);
    }

    // ── FindBrainOrgan ───────────────────────────────────────────

    [Test]
    public void FindBrainOrgan_headWithBrain_returnsBrainPart()
    {
        var head = MakeExternalPart(BodyPartType.Head);
        var brain = MakeOrgan(BodyPartType.Brain, head);
        var all = new List<BodyPartComponent> { head, brain };

        var result = _sut.FindBrainOrgan(head, all);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.PartType, Is.EqualTo(BodyPartType.Brain));
    }

    [Test]
    public void FindBrainOrgan_headWithNoOrgans_returnsNull()
    {
        var head = MakeExternalPart(BodyPartType.Head);
        var all = new List<BodyPartComponent> { head };

        var result = _sut.FindBrainOrgan(head, all);

        Assert.That(result, Is.Null);
    }

    [Test]
    public void FindBrainOrgan_torsoPart_returnsNull()
    {
        var torso = MakeExternalPart(BodyPartType.Torso);
        var organ = MakeOrgan(BodyPartType.Heart, torso);
        var all = new List<BodyPartComponent> { torso, organ };

        var result = _sut.FindBrainOrgan(torso, all);

        Assert.That(result, Is.Null);
    }

    // ── Helpers ──────────────────────────────────────────────────

    private static BodyPartComponent MakeExternalPart(BodyPartType partType)
    {
        return new BodyPartComponent(
            componentId: EntityId.New(),
            definitionId: new DefinitionId("bp_test"),
            partType: partType,
            width: 0.4,
            height: 0.5,
            depth: 0.3);
    }

    private static BodyPartComponent MakeOrgan(BodyPartType organType, BodyPartComponent container)
    {
        var organId = EntityId.New();
        var organ = new BodyPartComponent(
            componentId: organId,
            definitionId: new DefinitionId(organType.ToString()),
            partType: organType,
            width: 0.1,
            height: 0.1,
            depth: 0.1)
        {
            ParentBodyPartId = container.ComponentId.Value
        };

        container.ChildOrganIds.Add(organId.Value);
        return organ;
    }
}
