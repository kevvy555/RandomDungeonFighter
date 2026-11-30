using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat;

public sealed class CombatServiceTest
{
    [TestCase(WeaponType.Blunt)]
    [TestCase(WeaponType.Slashing)]
    public void AnatomicalContactUsesIdenticalPipelineAndOneWound(WeaponType type)
    {
        Character Actor()
        {
            var actor=new Character();
            actor.SetBodyParts(new[]{new BodyPartComponent(EntityId.New(),new("torso"),BodyPartType.Torso,.4,.6,.2,_=>1000)});
            return actor;
        }
        var direct=Actor();var routed=Actor();
        var attack=new AttackDefinition{RawDamage=10,StrikeIntensity=1,WeaponType=type};
        var source=CombatSource.FromCreature(EntityId.New(),"Test");
        var pipeline=new DamagePipelineService(new HitLocationService(),new WoundService(),new InjuryEffectService(),
            new EmptyInjuries(),new CriticalInjuryService(new DeathTimerService()),new EmptySpecies(),new DamageReportPool());
        var expected=pipeline.ResolveDamage(direct,attack.ToDamagePacket(source.AttackerId),
            new PipelineStepConfig{SkipHitLocation=true,TargetPart=direct.BodyParts.Single()},new Random(5));
        var equip=new EquipService();
        var service=new CombatService(pipeline,new CombatOutcomeProcessor(new SeveranceService(equip),equip),new Random(5));
        try
        {
            var count=0;
            service.ResolveCombat(new CombatTarget{Target=routed,Attack=attack,ForcedHitLocation=routed.BodyParts.Single()},source,
                observeResult:actual=>
                {
                    count++;
                    Assert.That(actual.HitBodyPart,Is.SameAs(routed.BodyParts.Single()));
                    Assert.That(actual.DamageAfterArmour,Is.EqualTo(expected.DamageAfterArmour));
                    Assert.That(actual.WoundSeverityResult,Is.EqualTo(expected.WoundSeverityResult));
                    Assert.That(actual.BleedRateChange,Is.EqualTo(expected.BleedRateChange));
                });
            Assert.That(count,Is.EqualTo(1));
            var a=direct.BodyParts.Single();var b=routed.BodyParts.Single();
            Assert.That(b.ScratchCount,Is.EqualTo(a.ScratchCount));
            Assert.That(b.CutCount,Is.EqualTo(a.CutCount));
            Assert.That(b.DeepWoundCount,Is.EqualTo(a.DeepWoundCount));
            Assert.That(b.BluntCutCount,Is.EqualTo(a.BluntCutCount));
            Assert.That(b.BluntDeepWoundCount,Is.EqualTo(a.BluntDeepWoundCount));
            Assert.That(b.ActiveBleedRate,Is.EqualTo(a.ActiveBleedRate));
        }
        finally{pipeline.ReturnReport(expected);}
    }

    private sealed class EmptyInjuries:IInjuryEffectDefinitionService
    {
        public InjuryEffectDefinition? GetDefinition(string speciesId)=>null;
    }
    private sealed class EmptySpecies:ISpeciesDefinitionService
    {
        public SpeciesDefinition? GetDefinition(string speciesId)=>null;
        public IReadOnlyList<SpeciesDefinition> GetAll()=>Array.Empty<SpeciesDefinition>();
        public bool Exists(string speciesId)=>false;
    }
}
