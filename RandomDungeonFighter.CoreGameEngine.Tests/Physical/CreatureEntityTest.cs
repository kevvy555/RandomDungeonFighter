using System.Collections.Generic;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Physical;

[TestFixture]
public sealed class CreatureEntityTest
{
    [Test]
    public void TryCommitDeath_FirstCall_SetsIsDeadDeathStateBackingHealthAndStaysActive()
    {
        var creature = new CreatureEntity { MaxHealth = 100f, IsActive = false };
        creature.SetBodyParts(new[]
        {
            new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"),
                BodyPartType.Torso, 0.4, 0.6, 0.3, _ => 1000.0)
        });

        var first = creature.TryCommitDeath("Test cause", clearActiveDeathTimers: true);

        Assert.That(first, Is.True);
        Assert.That(creature.IsDead, Is.True);
        Assert.That(creature.IsActive, Is.True);
        Assert.That(creature.DeathState, Is.Not.Null);
        Assert.That(creature.DeathState!.IsDead, Is.True);
        Assert.That(creature.DeathState.CauseOfDeath, Is.EqualTo("Test cause"));
    }

    [Test]
    public void TryCommitDeath_SecondCall_IsNoOpAndReturnsFalse()
    {
        var creature = new CreatureEntity { MaxHealth = 50f };
        Assert.That(creature.TryCommitDeath("A", clearActiveDeathTimers: true), Is.True);
        Assert.That(creature.TryCommitDeath("B", clearActiveDeathTimers: true), Is.False);
        Assert.That(creature.DeathState!.CauseOfDeath, Is.EqualTo("A"));
    }

    [Test]
    public void TryCommitDeath_Repairs_IsDeadWithoutDeathStateFlag()
    {
        var creature = new CreatureEntity { MaxHealth = 10f, IsDead = true };
        var committed = creature.TryCommitDeath("Repair", clearActiveDeathTimers: true);

        Assert.That(committed, Is.True);
        Assert.That(creature.DeathState, Is.Not.Null);
        Assert.That(creature.DeathState!.IsDead, Is.True);
        Assert.That(creature.IsActive, Is.True);
    }

    [Test]
    public void TryCommitDeath_SetsOrientation_ToProneOrSupineNeverStanding()
    {
        for (var i = 0; i < 50; i++)
        {
            var creature = new CreatureEntity { MaxHealth = 100f };
            creature.TryCommitDeath("test");

            Assert.That(creature.Orientation, Is.Not.EqualTo(BodyOrientation.Standing),
                "Dead creature must never remain in Standing orientation.");
            Assert.That(creature.Orientation,
                Is.EqualTo(BodyOrientation.Prone).Or.EqualTo(BodyOrientation.Supine),
                "Dead creature orientation must be Prone or Supine.");
        }
    }

    [Test]
    public void TryCommitDeath_OrientationRemainsStanding_WhileAlive()
    {
        var creature = new CreatureEntity { MaxHealth = 100f };
        Assert.That(creature.Orientation, Is.EqualTo(BodyOrientation.Standing));
    }

    [Test]
    public void TryReleaseItem_clears_every_hand_that_references_the_item()
    {
        var itemId = EntityId.New();
        var left = new BodyPartComponent(
            EntityId.New(),
            new DefinitionId("mat_flesh"),
            BodyPartType.Hand,
            width: 0.08,
            height: 0.12,
            depth: 0.04,
            densityResolver: _ => 1050.0)
        {
            SideIndex = 0,
            HeldItemId = itemId
        };
        var right = new BodyPartComponent(
            EntityId.New(),
            new DefinitionId("mat_flesh"),
            BodyPartType.Hand,
            width: 0.08,
            height: 0.12,
            depth: 0.04,
            densityResolver: _ => 1050.0)
        {
            SideIndex = 1,
            HeldItemId = itemId
        };

        var creature = new CreatureEntity();
        creature.SetBodyParts(new[] { left, right });

        Assert.That(creature.TryReleaseItem(itemId), Is.True);
        Assert.That(creature.MainHandItemId, Is.Null);
        Assert.That(left.HeldItemId, Is.Null);
        Assert.That(right.HeldItemId, Is.Null);
    }

    [Test]
    public void TryCommitDeath_BothOrientationsOccur_OverManyDeaths()
    {
        var orientations = new HashSet<BodyOrientation>();
        for (var i = 0; i < 200; i++)
        {
            var creature = new CreatureEntity { MaxHealth = 100f };
            creature.TryCommitDeath("test");
            orientations.Add(creature.Orientation);
        }

        Assert.That(orientations, Contains.Item(BodyOrientation.Prone),
            "Prone should occur in a large sample.");
        Assert.That(orientations, Contains.Item(BodyOrientation.Supine),
            "Supine should occur in a large sample.");
    }

    [Test]
    public void GetMaterialSummaries_AggregatesMassAndVolumePerMaterial()
    {
        var creature = new CreatureEntity();
        var matId = new DefinitionId("mat_test_iron");

        var chunkA = ResourceChunkService.CreateFromMass(matId, mass: 2.0, density: 1000.0, purity: 0.9, yield: 0.8);
        var chunkB = ResourceChunkService.CreateFromMass(matId, mass: 3.0, density: 1000.0, purity: 0.5, yield: 1.0);

        creature.AddResourceChunk(chunkA);
        creature.AddResourceChunk(chunkB);

        var summaries = creature.GetMaterialSummaries();

        Assert.That(summaries, Has.Count.EqualTo(1));
        var s = summaries[0];
        Assert.That(s.MaterialId, Is.EqualTo(matId));
        Assert.That(s.TotalMass, Is.EqualTo(5.0).Within(1e-6));
        Assert.That(s.TotalVolume, Is.EqualTo(chunkA.Volume + chunkB.Volume).Within(1e-9));
    }

    [Test]
    public void ResolveDominantParticipatingHandSideIndex_WhenDominantParticipates_ReturnsDominant()
    {
        var creature = new CreatureEntity { DominantHandSideIndex = 2 };

        var resolved = creature.ResolveDominantParticipatingHandSideIndex(new[] { 1, 2, 3 });

        Assert.That(resolved, Is.EqualTo(2));
    }

    [Test]
    public void ResolveDominantParticipatingHandSideIndex_WhenDominantMissing_ReturnsFirstParticipating()
    {
        var creature = new CreatureEntity { DominantHandSideIndex = 3 };

        var resolved = creature.ResolveDominantParticipatingHandSideIndex(new[] { 0, 1 });

        Assert.That(resolved, Is.EqualTo(0));
    }

    [Test]
    public void InitialiseHandSlots_SeedsDefaultGripTiltYawAndPalmPitch()
    {
        var creature = new CreatureEntity();
        creature.InitialiseHandSlots(2);

        Assert.That(creature.GetWeaponHoldTilt(0), Is.EqualTo(WeaponGripDefaults.DefaultGripTiltRadians).Within(1e-6f));
        Assert.That(creature.GetWeaponHoldTilt(1), Is.EqualTo(WeaponGripDefaults.DefaultGripTiltRadians).Within(1e-6f));
        Assert.That(creature.GetWeaponHandGripRotation(0),
            Is.EqualTo(WeaponGripDefaults.DefaultWeaponGripYawRadians).Within(1e-6f));
        Assert.That(creature.GetWeaponHandGripRotation(1),
            Is.EqualTo(WeaponGripDefaults.DefaultWeaponGripYawRadians).Within(1e-6f));
        Assert.That(creature.GetWeaponHandGripPitch(0),
            Is.EqualTo(WeaponGripDefaults.DefaultHandPalmPitchRadians).Within(1e-6f));
        Assert.That(creature.GetWeaponHandGripPitch(1),
            Is.EqualTo(WeaponGripDefaults.DefaultHandPalmPitchRadians).Within(1e-6f));
    }

    [Test]
    public void WeaponHoldTilt_StateHelpers_SetStepAndResetPerHand()
    {
        var creature = new CreatureEntity();
        creature.InitialiseHandSlots(2);

        creature.SetWeaponHoldTilt(1, 0.25f);
        Assert.That(creature.GetWeaponHoldTilt(1), Is.EqualTo(0.25f).Within(1e-6f));

        var stepped = creature.StepWeaponHoldTilt(1, 0.1f);
        Assert.That(stepped, Is.EqualTo(0.35f).Within(1e-6f));
        Assert.That(creature.GetWeaponHoldTilt(1), Is.EqualTo(0.35f).Within(1e-6f));

        creature.ResetWeaponHoldTilt(1);
        Assert.That(creature.GetWeaponHoldTilt(1), Is.EqualTo(WeaponGripDefaults.DefaultGripTiltRadians).Within(1e-6f));
    }

    [Test]
    public void WeaponHandGripRotation_StateHelpers_SetStepAndResetPerHand()
    {
        var creature = new CreatureEntity();
        creature.InitialiseHandSlots(2);

        creature.SetWeaponHandGripRotation(1, 0.25f);
        Assert.That(creature.GetWeaponHandGripRotation(1), Is.EqualTo(0.25f).Within(1e-6f));

        var stepped = creature.StepWeaponHandGripRotation(1, 0.1f);
        Assert.That(stepped, Is.EqualTo(0.35f).Within(1e-6f));
        Assert.That(creature.GetWeaponHandGripRotation(1), Is.EqualTo(0.35f).Within(1e-6f));

        creature.ResetWeaponHandGripRotation(1);
        Assert.That(creature.GetWeaponHandGripRotation(1),
            Is.EqualTo(WeaponGripDefaults.DefaultWeaponGripYawRadians).Within(1e-6f));
    }

    [Test]
    public void WeaponHandGripPitch_StateHelpers_SetStepAndResetPerHand()
    {
        var creature = new CreatureEntity();
        creature.InitialiseHandSlots(2);

        creature.SetWeaponHandGripPitch(1, 0.25f);
        Assert.That(creature.GetWeaponHandGripPitch(1), Is.EqualTo(0.25f).Within(1e-6f));

        var stepped = creature.StepWeaponHandGripPitch(1, 0.1f);
        Assert.That(stepped, Is.EqualTo(0.35f).Within(1e-6f));
        Assert.That(creature.GetWeaponHandGripPitch(1), Is.EqualTo(0.35f).Within(1e-6f));

        creature.ResetWeaponHandGripPitch(1);
        Assert.That(creature.GetWeaponHandGripPitch(1),
            Is.EqualTo(WeaponGripDefaults.DefaultHandPalmPitchRadians).Within(1e-6f));
    }

    [Test]
    public void StepDominantParticipatingWeaponHoldTilt_UsesResolvedDominantHand()
    {
        var creature = new CreatureEntity { DominantHandSideIndex = 1 };
        creature.InitialiseHandSlots(2);

        var expected = WeaponGripDefaults.DefaultGripTiltRadians + 0.2f;
        var result = creature.StepDominantParticipatingWeaponHoldTilt(new[] { 0, 1 }, 0.2f);

        Assert.That(result.HandSideIndex, Is.EqualTo(1));
        Assert.That(result.TiltRadians, Is.EqualTo(expected).Within(1e-6f));
        Assert.That(creature.GetWeaponHoldTilt(1), Is.EqualTo(expected).Within(1e-6f));
        Assert.That(creature.GetWeaponHoldTilt(0), Is.EqualTo(WeaponGripDefaults.DefaultGripTiltRadians).Within(1e-6f));
    }

    [Test]
    public void SetBodyParts_replaces_parts_and_recalculates_blood()
    {
        var creature = new CreatureEntity();
        var torso = new BodyPartComponent(
            EntityId.New(),
            new DefinitionId("mat_flesh"),
            BodyPartType.Torso,
            0.4, 0.6, 0.3,
            _ => 1000.0);

        creature.SetBodyParts(new[] { torso });

        Assert.That(creature.BodyParts, Has.Count.EqualTo(1));
        Assert.That(creature.Blood.TotalVolume, Is.GreaterThan(0));
    }

    [Test]
    public void TryHoldItem_and_TryReleaseItem_manage_hand_slots()
    {
        var itemId = EntityId.New();
        var hand = new BodyPartComponent(
            EntityId.New(),
            new DefinitionId("mat_flesh"),
            BodyPartType.Hand,
            0.08, 0.12, 0.04,
            _ => 1050.0) { SideIndex = 0 };
        var creature = new CreatureEntity();
        creature.SetBodyParts(new[] { hand });

        Assert.That(creature.TryHoldItem(itemId), Is.True);
        Assert.That(creature.MainHandItemId, Is.EqualTo(itemId));
        Assert.That(creature.TryReleaseItem(itemId), Is.True);
        Assert.That(creature.MainHandItemId, Is.Null);
    }

    [Test]
    public void OwnedItemIds_track_add_remove_and_ownership()
    {
        var creature = new CreatureEntity();
        var id = EntityId.New();

        creature.AddOwnedItem(id);
        Assert.That(creature.OwnsItem(id), Is.True);
        Assert.That(creature.OwnedItemCount, Is.EqualTo(1));

        Assert.That(creature.RemoveOwnedItem(id), Is.True);
        Assert.That(creature.OwnsItem(id), Is.False);
    }

    [Test]
    public void RegenerateLifeforceFromEssence_converts_essence_to_lifeforce()
    {
        var creature = new CreatureEntity
        {
            Essence = 50,
            LifeforceCurrent = 10,
            LifeforceMax = 100,
            LifeforceRegenPerSecond = 5
        };

        var gained = creature.RegenerateLifeforceFromEssence(1f);

        Assert.That(gained, Is.GreaterThan(0));
        Assert.That(creature.LifeforceCurrent, Is.GreaterThan(10));
        Assert.That(creature.Essence, Is.LessThan(50));
    }

    [Test]
    public void Health_derives_from_blood_ratio_when_body_parts_present()
    {
        var creature = new CreatureEntity { MaxHealth = 100f };
        creature.SetBodyParts(new[]
        {
            new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"),
                BodyPartType.Torso, 0.4, 0.6, 0.3, _ => 1000.0)
        });
        creature.Blood.CurrentVolume = creature.Blood.TotalVolume * 0.5;

        Assert.That(creature.Health, Is.EqualTo(50f).Within(1f));
    }

    [Test]
    public void DeductChunkMass_removes_mass_from_matching_material_chunks()
    {
        var creature = new CreatureEntity();
        var matId = new DefinitionId("mat_iron");
        creature.AddResourceChunk(ResourceChunkService.CreateFromMass(matId, 5.0, 7800, 1, 1));

        var removed = creature.DeductChunkMass(matId, 2.0);

        Assert.That(removed, Is.EqualTo(2.0).Within(1e-6));
        Assert.That(creature.GetChunksByMaterial(matId).Sum(c => c.Mass), Is.EqualTo(3.0).Within(1e-6));
    }
}
