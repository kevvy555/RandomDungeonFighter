using System.Collections.Generic;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat.Pipeline;

[TestFixture]
public sealed class TissueDepthServiceTest
{
    private TissueDepthService _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _sut = new TissueDepthService();
    }

    // ── None wound severity ──────────────────────────────────────

    [Test]
    public void ResolvePenetration_noneWound_returnsNone()
    {
        var part = MakePart(BodyPartType.Torso, withBone: true);
        var depth = _sut.ResolvePenetration(part, WoundSeverity.None, WeaponType.Slashing);

        Assert.That(depth, Is.EqualTo(PenetrationDepth.None));
    }

    // ── Slashing (low penetration modifier -0.2) ─────────────────

    [Test]
    public void ResolvePenetration_scratch_slashing_returnsSurface()
    {
        var part = MakePart(BodyPartType.Torso, withBone: true);
        var depth = _sut.ResolvePenetration(part, WoundSeverity.Scratch, WeaponType.Slashing);

        Assert.That(depth, Is.EqualTo(PenetrationDepth.Surface));
    }

    [Test]
    public void ResolvePenetration_cut_slashing_returnsFlesh()
    {
        var part = MakePart(BodyPartType.Torso, withBone: true);
        var depth = _sut.ResolvePenetration(part, WoundSeverity.Cut, WeaponType.Slashing);

        Assert.That(depth, Is.EqualTo(PenetrationDepth.Flesh));
    }

    [Test]
    public void ResolvePenetration_deepWound_slashing_returnsBone()
    {
        var part = MakePart(BodyPartType.Torso, withBone: true);
        var depth = _sut.ResolvePenetration(part, WoundSeverity.DeepWound, WeaponType.Slashing);

        Assert.That(depth, Is.EqualTo(PenetrationDepth.Bone));
    }

    [Test]
    public void ResolvePenetration_severed_slashing_returnsOrganReach()
    {
        var part = MakePart(BodyPartType.Torso, withBone: true);
        var depth = _sut.ResolvePenetration(part, WoundSeverity.Severed, WeaponType.Slashing);

        Assert.That(depth, Is.EqualTo(PenetrationDepth.OrganReach));
    }

    // ── Piercing (high penetration modifier +0.6) ────────────────

    [Test]
    public void ResolvePenetration_cut_piercing_upgradesDepth()
    {
        // Piercing modifier 0.6 > 0.3 -> base Flesh should be upgraded to Bone
        var part = MakePart(BodyPartType.Torso, withBone: true);
        var depth = _sut.ResolvePenetration(part, WoundSeverity.Cut, WeaponType.Piercing);

        Assert.That(depth, Is.EqualTo(PenetrationDepth.Bone));
    }

    [Test]
    public void ResolvePenetration_scratch_piercing_upgradesDepth()
    {
        // Piercing modifier 0.6 > 0.3 -> base Surface should be upgraded to Flesh
        var part = MakePart(BodyPartType.Torso, withBone: true);
        var depth = _sut.ResolvePenetration(part, WoundSeverity.Scratch, WeaponType.Piercing);

        Assert.That(depth, Is.EqualTo(PenetrationDepth.Flesh));
    }

    // ── Bone layer skipping ──────────────────────────────────────

    [Test]
    public void ResolvePenetration_partWithoutBone_deepWound_slashing_skipsToFlesh()
    {
        // DeepWound -> base Bone depth, but no bone tissue -> falls back to Flesh
        var part = MakePart(BodyPartType.LowerArm, withBone: false);
        var depth = _sut.ResolvePenetration(part, WoundSeverity.DeepWound, WeaponType.Slashing);

        Assert.That(depth, Is.EqualTo(PenetrationDepth.Flesh));
    }

    [Test]
    public void ResolvePenetration_partWithBone_deepWound_slashing_returnsBone()
    {
        var part = MakePart(BodyPartType.Torso, withBone: true);
        var depth = _sut.ResolvePenetration(part, WoundSeverity.DeepWound, WeaponType.Slashing);

        Assert.That(depth, Is.EqualTo(PenetrationDepth.Bone));
    }

    // ── Helpers ──────────────────────────────────────────────────

    private static BodyPartComponent MakePart(BodyPartType partType, bool withBone)
    {
        var tissues = new List<BodyPartTissue> { BodyPartTissue.Skin, BodyPartTissue.Flesh };
        if (withBone)
            tissues.Add(BodyPartTissue.Bone);

        return new BodyPartComponent(
            componentId: EntityId.New(),
            definitionId: new DefinitionId("bp_test"),
            partType: partType,
            width: 0.4,
            height: 0.5,
            depth: 0.3)
        {
            Tissues = tissues
        };
    }
}
