using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.Godot.Game.Application;

/// <summary>Shared combat composition for campaign and isolated arena runs.</summary>
internal static class PhysicalCombatComposition
{
    public static (PhysicalCombatSession Session,CombatService Service) Create(GameDataCatalog data,
        CraftingServices crafting,ItemStorageService items,int? seed=null,PhysicalAnatomyCalibration? calibration=null)
    {
        var equip=new EquipService();
        var pipeline=new DamagePipelineService(new HitLocationService(),new WoundService(),new InjuryEffectService(),
            data.InjuryDefinitions,new CriticalInjuryService(new DeathTimerService()),data.SpeciesDefinitions,
            new DamageReportPool(),items);
        var combat=new CombatService(pipeline,new CombatOutcomeProcessor(new SeveranceService(equip),equip),
            rng:seed.HasValue?new Random(seed.Value):null,durabilityService:new DurabilityService(crafting.MaterialAggregation),defs:data.Definitions,itemStorage:items);
        return (new PhysicalCombatSession(data.Definitions,crafting.Derived,data.SpeciesDefinitions,items,combat,calibration),combat);
    }
}
