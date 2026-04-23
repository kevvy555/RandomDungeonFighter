using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat;

[TestFixture]
public sealed class CompactCombatConditionSnapshotBuilderTest
{
    [Test]
    public void Build_OrdersExternalPartsAndAssignsInstanceOrdinals_Deterministically()
    {
        var head = Part(BodyPartType.Head, sideIndex: 0, guid: "10000000-0000-0000-0000-000000000001");
        var rightArm = Part(BodyPartType.UpperArm, sideIndex: 1, guid: "20000000-0000-0000-0000-000000000001");
        var leftArm = Part(BodyPartType.UpperArm, sideIndex: 0, guid: "20000000-0000-0000-0000-000000000002");
        var fingerA = Part(BodyPartType.Finger, sideIndex: 0, guid: "30000000-0000-0000-0000-000000000002");
        var fingerB = Part(BodyPartType.Finger, sideIndex: 0, guid: "30000000-0000-0000-0000-000000000001");
        var heart = Part(BodyPartType.Heart, sideIndex: 0, guid: "40000000-0000-0000-0000-000000000001");
        heart.ParentBodyPartId = head.ComponentId.Value;
        heart.OrganType = "Heart";
        heart.OrganHealth = 1f;
        head.ChildOrganIds.Add(heart.ComponentId.Value);

        var creature = new CreatureEntity { SpeciesId = InitialSpeciesData.Human.Id };
        creature.SetBodyParts(new[] { rightArm, heart, fingerA, head, leftArm, fingerB });

        var builder = new CompactCombatConditionSnapshotBuilder();
        var snapshot = builder.Build(creature, recentHit: null, speciesDefinition: InitialSpeciesData.Human.Definition);

        var ordered = snapshot.BodyPartStates.Select(s => (s.PartType, s.SideIndex, s.InstanceOrdinalWithinType)).ToList();
        Assert.That(ordered, Is.EqualTo(new List<(BodyPartType, int, int)>
        {
            (BodyPartType.Head, 0, 0),
            (BodyPartType.UpperArm, 0, 0),
            (BodyPartType.UpperArm, 1, 0),
            (BodyPartType.Finger, 0, 0),
            (BodyPartType.Finger, 0, 1)
        }));
        Assert.That(snapshot.BodyPartStates.Count, Is.EqualTo(5), "Internal organs must not be listed as external body entries.");
        Assert.That(snapshot.BodyPartStates[1].DisplayName, Is.EqualTo("Left UpperArm"));
        Assert.That(snapshot.BodyPartStates[2].DisplayName, Is.EqualTo("Right UpperArm"));
    }

    [Test]
    public void Build_RecentHitClassification_BlockedUsesBodyPartIdMapping()
    {
        var arm = Part(BodyPartType.UpperArm, sideIndex: 0, guid: "50000000-0000-0000-0000-000000000001");
        var creature = new CreatureEntity { SpeciesId = InitialSpeciesData.Human.Id };
        creature.SetBodyParts(new[] { arm });

        var recentHit = new CombatHitOutcome
        {
            StrikeLanded = true,
            DamageAfterArmour = 0.0,
            WoundSeverityResult = WoundSeverity.None,
            HitBodyPart = new HitBodyPartSnapshot
            {
                PartType = arm.PartType,
                ComponentId = arm.ComponentId
            }
        };

        var builder = new CompactCombatConditionSnapshotBuilder();
        var snapshot = builder.Build(creature, recentHit, InitialSpeciesData.Human.Definition);

        Assert.Multiple(() =>
        {
            Assert.That(snapshot.RecentHit.HasRecentHit, Is.True);
            Assert.That(snapshot.RecentHit.LastHitResult, Is.EqualTo(CompactRecentHitResult.Blocked));
            Assert.That(snapshot.RecentHit.LastHitBodyPartId, Is.EqualTo(arm.ComponentId));
            Assert.That(snapshot.RecentHit.LastHitBodyPart, Is.EqualTo("UpperArm"));
            Assert.That(snapshot.BodyPartStates.Single().WasRecentlyHit, Is.True);
        });
    }

    [Test]
    public void Build_InternalWarningsAndActiveEffects_AreProjectedFromCoreState()
    {
        var torso = Part(BodyPartType.Torso, sideIndex: 0, guid: "60000000-0000-0000-0000-000000000001");
        var leg = Part(BodyPartType.UpperLeg, sideIndex: 0, guid: "60000000-0000-0000-0000-000000000002");
        leg.CutCount = 1;

        var heart = Part(BodyPartType.Heart, sideIndex: 0, guid: "60000000-0000-0000-0000-000000000003");
        heart.ParentBodyPartId = torso.ComponentId.Value;
        heart.OrganType = "Heart";
        heart.OrganHealth = 0f;
        torso.ChildOrganIds.Add(heart.ComponentId.Value);

        var creature = new CreatureEntity { SpeciesId = InitialSpeciesData.Human.Id };
        creature.SetBodyParts(new[] { torso, leg, heart });
        creature.Blood = new BloodState
        {
            TotalVolume = 5.0,
            CurrentVolume = 0.0,
            Type = BloodType.Normal
        };
        creature.DeathState = new DeathState
        {
            ActiveTimers = new List<DeathTimer>
            {
                new()
                {
                    OrganType = "Heart",
                    Cause = "Heart failure",
                    RemainingGameSeconds = 12.0
                }
            }
        };

        var defService = new InjuryEffectDefinitionService();
        defService.Register(new InjuryEffectDefinition
        {
            SpeciesId = InitialSpeciesData.Human.Id,
            Effects = new List<BodyPartInjuryEffect>
            {
                new()
                {
                    PartType = BodyPartType.UpperLeg,
                    MinSeverity = WoundSeverity.Cut,
                    AffectedStat = "Speed",
                    Multiplier = 0.5,
                    SpecialEffect = "CannotWalk",
                    Cumulative = false
                }
            }
        });

        var builder = new CompactCombatConditionSnapshotBuilder(
            injuryEffectService: new InjuryEffectService(),
            injuryDefService: defService);

        var snapshot = builder.Build(creature, recentHit: null, speciesDefinition: InitialSpeciesData.Human.Definition);

        Assert.That(snapshot.InternalWarnings.Any(w => w.Label.Contains("Heart", StringComparison.Ordinal)), Is.True);
        Assert.That(snapshot.InternalWarnings.Any(w => w.Countdown == "12.0s"), Is.True);
        Assert.That(snapshot.ActivePenalties.Any(p => p.StartsWith("Speed Reduced", StringComparison.Ordinal)), Is.True);
        Assert.That(snapshot.ActivePenalties.Contains("Heavy Bleeding"), Is.True);
        Assert.That(snapshot.ActivePenalties.Contains("Fatal Blood Loss"), Is.True);
        Assert.That(snapshot.ActiveSpecialEffects.Contains("CannotWalk"), Is.True);
    }

    private static BodyPartComponent Part(BodyPartType type, int sideIndex, string guid)
    {
        return new BodyPartComponent(
            new EntityId(Guid.Parse(guid)),
            new DefinitionId(type.ToString()),
            type,
            width: 0.2,
            height: 0.3,
            depth: 0.2)
        {
            SideIndex = sideIndex
        };
    }
}
