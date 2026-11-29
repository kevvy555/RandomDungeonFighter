using System;
using System.IO;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Creatures;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Facade;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Time;

namespace RandomDungeonFighter.CoreGameEngine.Arena;

/// <summary>
/// Portable combat service wiring for headless simulation and the combat test tool.
/// </summary>
public sealed class CombatSimulationBootstrap
{
    public SpeciesDefinitionStore SpeciesStore { get; }
    public IDefinitionStore DefinitionStore { get; }
    public ItemStorageService ItemStorage { get; }
    public EquipService EquipService { get; }
    public CombatService CombatService { get; }
    public CreatureMeleeCombatService MeleeCombatService { get; }
    public MonsterService MonsterService { get; }
    public CreatureFactory CreatureFactory { get; }
    public DerivedStatsService DerivedStatsService { get; }
    public CombatAttackBuilder AttackBuilder { get; }
    public DeathTimerService DeathTimerService { get; }
    public BleedService BleedService { get; }
    public GameTimeService GameTimeService { get; }
    public ISpeciesDefinitionService SpeciesDefinitionService { get; }
    public Random Random { get; }

    private CombatSimulationBootstrap(
        SpeciesDefinitionStore speciesStore,
        IDefinitionStore definitionStore,
        ItemStorageService itemStorage,
        EquipService equipService,
        CombatService combatService,
        CreatureMeleeCombatService meleeCombatService,
        MonsterService monsterService,
        CreatureFactory creatureFactory,
        DerivedStatsService derivedStatsService,
        CombatAttackBuilder attackBuilder,
        DeathTimerService deathTimerService,
        BleedService bleedService,
        GameTimeService gameTimeService,
        ISpeciesDefinitionService speciesDefinitionService,
        Random random)
    {
        SpeciesStore = speciesStore;
        DefinitionStore = definitionStore;
        ItemStorage = itemStorage;
        EquipService = equipService;
        CombatService = combatService;
        MeleeCombatService = meleeCombatService;
        MonsterService = monsterService;
        CreatureFactory = creatureFactory;
        DerivedStatsService = derivedStatsService;
        AttackBuilder = attackBuilder;
        DeathTimerService = deathTimerService;
        BleedService = bleedService;
        GameTimeService = gameTimeService;
        SpeciesDefinitionService = speciesDefinitionService;
        Random = random;
    }

    public static CombatSimulationBootstrap Create(IDefinitionStore definitionStore, int seed)
    {
        ArgumentNullException.ThrowIfNull(definitionStore);

        var speciesStore = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(speciesStore);

        var itemStorage = new ItemStorageService();
        var equipService = new EquipService();
        var deathTimerService = new DeathTimerService();
        var bleedService = new BleedService();
        var gameTimeService = new GameTimeService(new GameTimeSettings());

        var speciesDataPath = Path.Combine(AppContext.BaseDirectory, "Data", "species");
        var speciesDefinitionService = new SpeciesDefinitionService(speciesStore, speciesDataPath);

        var hitLocationService = new HitLocationService();
        var woundService = new WoundService();
        var injuryEffectService = new InjuryEffectService();

        var injuryEffectsPath = Path.Combine(AppContext.BaseDirectory, "Data", "InjuryEffects");
        IInjuryEffectDefinitionService injuryDefService = new InjuryEffectDefinitionService(injuryEffectsPath);

        var criticalInjuryService = new CriticalInjuryService(deathTimerService);
        var damageReportPool = new DamageReportPool();
        var damagePipelineService = new DamagePipelineService(
            hitLocationService,
            woundService,
            injuryEffectService,
            injuryDefService,
            criticalInjuryService,
            speciesDefinitionService,
            damageReportPool,
            itemStorage);

        var severanceService = new SeveranceService(equipService);
        var outcomeProcessor = new CombatOutcomeProcessor(
            severanceService, equipService, criticalInjuryService, itemStorage);

        var weaponImpactPipeline = ItemSystemFacadeFactory.CreateWeaponImpactPipeline(definitionStore);
        var combatService = new CombatService(
            damagePipelineService,
            outcomeProcessor,
            rng: new Random(seed),
            weaponImpactPipeline: weaponImpactPipeline,
            defs: definitionStore,
            itemStorage: itemStorage);

        CreatureEntity.SetPipelineService(damagePipelineService);

        var materials = new MaterialAggregationService();
        var derivedStatsService = new DerivedStatsService(materials);
        var attackBuilder = new CombatAttackBuilder(new CombatContactPartSelector(), derivedStatsService);

        var monsterService = new MonsterService(
            speciesStore,
            definitionStore,
            seed: seed,
            itemStorage,
            equipService,
            attackBuilder: attackBuilder,
            injuryEffectService: injuryEffectService,
            injuryDefService: injuryDefService);

        var random = new Random(seed);
        var meleeCombatService = new CreatureMeleeCombatService(
            combatService, monsterService, speciesStore, random);

        var creatureFactory = new CreatureFactory(
            speciesStore, definitionStore, itemStorage, equipService, proceduralItemSeed: seed);

        return new CombatSimulationBootstrap(
            speciesStore,
            definitionStore,
            itemStorage,
            equipService,
            combatService,
            meleeCombatService,
            monsterService,
            creatureFactory,
            derivedStatsService,
            attackBuilder,
            deathTimerService,
            bleedService,
            gameTimeService,
            speciesDefinitionService,
            random);
    }
}
