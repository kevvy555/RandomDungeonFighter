using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline.Steps;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat;

[TestFixture]
public sealed class CriticalInjuryServiceTest
{
    private static SpeciesDefinition HumanSpecies => InitialSpeciesData.Human.Definition;

    [Test]
    public void HeartDestroyed_StartsSpeciesDeathTimer()
    {
        var deathTimers = new DeathTimerService();
        var sut = new CriticalInjuryService(deathTimers);
        var creature = new CreatureEntity { SpeciesId = HumanSpecies.SpeciesId };

        var torsoId = EntityId.New();
        var torso = new BodyPartComponent(
            torsoId,
            new DefinitionId("mat_flesh"),
            BodyPartType.Torso,
            0.4,
            0.6,
            0.3,
            _ => 1000.0);

        var heart = new BodyPartComponent(
            EntityId.New(),
            new DefinitionId("Heart"),
            BodyPartType.Heart,
            0.05,
            0.05,
            0.05,
            _ => 1000.0)
        {
            ParentBodyPartId = torsoId.Value,
            OrganHealth = 0f,
            OrganType = BodyPartType.Heart.ToString()
        };

        creature.SetBodyParts(new[] { torso, heart });

        var result = sut.CheckDeathConditions(creature, HumanSpecies);

        Assert.That(creature.IsDead, Is.False);
        Assert.That(result.DeathTimersStarted.Count, Is.EqualTo(1));
        Assert.That(result.DeathTimersStarted[0].RemainingGameSeconds, Is.EqualTo(300.0));
        Assert.That(creature.DeathState!.ActiveTimers.Count, Is.EqualTo(1));
    }

    [Test]
    public void BrainOrganHealthAtOrBelowThreshold_KillsInstantly()
    {
        var deathTimers = new DeathTimerService();
        var sut = new CriticalInjuryService(deathTimers);
        var creature = new CreatureEntity { SpeciesId = HumanSpecies.SpeciesId };

        var headId = EntityId.New();
        var head = new BodyPartComponent(
            headId,
            new DefinitionId("mat_flesh"),
            BodyPartType.Head,
            0.2,
            0.2,
            0.2,
            _ => 1000.0);

        var brain = new BodyPartComponent(
            EntityId.New(),
            new DefinitionId("Brain"),
            BodyPartType.Brain,
            0.05,
            0.05,
            0.05,
            _ => 1000.0)
        {
            ParentBodyPartId = headId.Value,
            OrganHealth = 0.34f,
            OrganType = BodyPartType.Brain.ToString()
        };

        creature.SetBodyParts(new[] { head, brain });

        var result = sut.CheckDeathConditions(creature, HumanSpecies);

        Assert.That(creature.IsDead, Is.True);
        Assert.That(result.DeathTimersStarted, Is.Empty);
    }

    [Test]
    public void SingleLungDestroyed_DoesNotStartDeathTimer()
    {
        var deathTimers = new DeathTimerService();
        var sut = new CriticalInjuryService(deathTimers);
        var creature = new CreatureEntity { SpeciesId = HumanSpecies.SpeciesId };

        var torsoId = EntityId.New();
        var torso = new BodyPartComponent(
            torsoId,
            new DefinitionId("mat_flesh"),
            BodyPartType.Torso,
            0.4,
            0.6,
            0.3,
            _ => 1000.0);

        var lungA = new BodyPartComponent(
            EntityId.New(),
            new DefinitionId("Lung"),
            BodyPartType.Lung,
            0.05,
            0.05,
            0.05,
            _ => 1000.0)
        {
            ParentBodyPartId = torsoId.Value,
            OrganHealth = 0f,
            OrganType = BodyPartType.Lung.ToString()
        };

        var lungB = new BodyPartComponent(
            EntityId.New(),
            new DefinitionId("Lung"),
            BodyPartType.Lung,
            0.05,
            0.05,
            0.05,
            _ => 1000.0)
        {
            ParentBodyPartId = torsoId.Value,
            OrganHealth = 1f,
            OrganType = BodyPartType.Lung.ToString()
        };

        creature.SetBodyParts(new[] { torso, lungA, lungB });

        var result = sut.CheckDeathConditions(creature, HumanSpecies);

        Assert.That(creature.IsDead, Is.False);
        Assert.That(result.DeathTimersStarted, Is.Empty);
    }

    [Test]
    public void BothLungsDestroyed_StartsLungTimer()
    {
        var deathTimers = new DeathTimerService();
        var sut = new CriticalInjuryService(deathTimers);
        var creature = new CreatureEntity { SpeciesId = HumanSpecies.SpeciesId };

        var torsoId = EntityId.New();
        var torso = new BodyPartComponent(
            torsoId,
            new DefinitionId("mat_flesh"),
            BodyPartType.Torso,
            0.4,
            0.6,
            0.3,
            _ => 1000.0);

        var lungA = new BodyPartComponent(
            EntityId.New(),
            new DefinitionId("Lung"),
            BodyPartType.Lung,
            0.05,
            0.05,
            0.05,
            _ => 1000.0)
        {
            ParentBodyPartId = torsoId.Value,
            OrganHealth = 0f,
            OrganType = BodyPartType.Lung.ToString()
        };

        var lungB = new BodyPartComponent(
            EntityId.New(),
            new DefinitionId("Lung"),
            BodyPartType.Lung,
            0.05,
            0.05,
            0.05,
            _ => 1000.0)
        {
            ParentBodyPartId = torsoId.Value,
            OrganHealth = 0f,
            OrganType = BodyPartType.Lung.ToString()
        };

        creature.SetBodyParts(new[] { torso, lungA, lungB });

        var result = sut.CheckDeathConditions(creature, HumanSpecies);

        Assert.That(creature.IsDead, Is.False);
        Assert.That(result.DeathTimersStarted.Count, Is.EqualTo(1));
        Assert.That(result.DeathTimersStarted[0].RemainingGameSeconds, Is.EqualTo(600.0));
    }
}

[TestFixture]
public sealed class OrganDamageStepTest
{
    [Test]
    public void SameSeverity_DifferentDamageRatio_ProducesDifferentOrganDamage()
    {
        var step = new OrganDamageStep();
        var torso = new BodyPartComponent(
            EntityId.New(),
            new DefinitionId("mat_flesh"),
            BodyPartType.Torso,
            0.4,
            0.6,
            0.3,
            _ => 1000.0);

        var organLight = new BodyPartComponent(
            EntityId.New(),
            new DefinitionId("Heart"),
            BodyPartType.Heart,
            0.05,
            0.05,
            0.05,
            _ => 1000.0)
        {
            OrganHealth = 1f,
            OrganType = "Heart"
        };

        var organHeavy = new BodyPartComponent(
            EntityId.New(),
            new DefinitionId("Heart"),
            BodyPartType.Heart,
            0.05,
            0.05,
            0.05,
            _ => 1000.0)
        {
            OrganHealth = 1f,
            OrganType = "Heart"
        };

        var ctx = new PipelineContext();

        var lightReport = new DamageReport
        {
            HitBodyPart = torso,
            DamageAfterArmour = 25.0,
            WoundSeverityResult = WoundSeverity.DeepWound
        };
        lightReport.OrgansHit.Add(organLight);

        var heavyReport = new DamageReport
        {
            HitBodyPart = torso,
            DamageAfterArmour = 90.0,
            WoundSeverityResult = WoundSeverity.DeepWound
        };
        heavyReport.OrgansHit.Add(organHeavy);

        step.Execute(ctx, lightReport);
        step.Execute(ctx, heavyReport);

        Assert.That(organHeavy.OrganHealth, Is.LessThan(organLight.OrganHealth!.Value));
    }
}
