using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.Items.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Facade;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Items.Processing;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Services;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.GraphicsEngine.Scenes;
using System;
using System.IO;

namespace RandomDungeonFighter.GraphicsEngine.Services;

/// <summary>
/// Bundles the combat pipeline services that are constructed together in the scene.
/// Keeps <see cref="DungeonGameScene"/> from owning a dozen loosely related service fields.
/// </summary>
internal sealed class DungeonCombatPipeline
{
    // ── Combat services ──────────────────────────────────────────────────────

    internal CombatService CombatService { get; }
    internal ISpeciesDefinitionService SpeciesDefinitionService { get; }
    internal GameTimeService GameTimeService { get; }
    internal DeathTimerService DeathTimerService { get; }
    internal CorpseDecayService? CorpseDecayService { get; }
    internal ScrapCleanupService? ScrapCleanupService { get; }
    internal InjuryEffectService InjuryEffectService { get; }
    internal IInjuryEffectDefinitionService InjuryEffectDefinitionService { get; }

    // ── Mutable runtime state ────────────────────────────────────────────────

    /// <summary>
    /// Initial sentinel: ensures scrap cleanup fires on the very first game-day tick (day 0 &gt; -1).
    /// </summary>
    internal const long NeverCleaned = -1;

    /// <summary>Game day on which scrap cleanup last ran; compared against current game day each frame.</summary>
    internal long LastScrapCleanupGameDay { get; set; } = NeverCleaned;

    // ── Post-construction wiring helpers ─────────────────────────────────────

    /// <summary>
    /// Exposes the combat outcome processor so the scene can wire in
    /// <see cref="WorldDropService"/> and the drop-context resolver after construction.
    /// </summary>
    internal CombatOutcomeProcessor CombatOutcomeProcessor { get; }

    /// <summary>
    /// Exposes the species store so the scene can pass it to
    /// <see cref="CreatureMeleeCombatService"/> after <see cref="MonsterService"/> is available.
    /// </summary>
    internal SpeciesDefinitionStore SpeciesStore { get; }

    /// <summary>
    /// Exposes the equip service for passing to <see cref="MonsterService"/> after construction.
    /// </summary>
    internal EquipService EquipService { get; }

    // ── Constructor ──────────────────────────────────────────────────────────

    internal DungeonCombatPipeline(
        IDefinitionStore definitionStore,
        ItemStorageService itemStorage,
        GameSettings? audioSettings,
        GameTimeService? gameTimeService = null)
    {
        var speciesStore = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(speciesStore);
        SpeciesStore = speciesStore;

        var equipService = new EquipService();
        EquipService = equipService;
        var speciesDataPath = Path.Combine(AppContext.BaseDirectory, "Data", "species");
        var speciesDefService = new SpeciesDefinitionService(speciesStore, speciesDataPath);
        SpeciesDefinitionService = speciesDefService;

        DeathTimerService = new DeathTimerService();
        var hitLocationService = new HitLocationService();
        var woundService = new WoundService();
        InjuryEffectService = new InjuryEffectService();

        var injuryEffectsPath = Path.Combine(AppContext.BaseDirectory, "Data", "InjuryEffects");
        InjuryEffectDefinitionService = new InjuryEffectDefinitionService(injuryEffectsPath);

        var criticalInjuryService = new CriticalInjuryService(DeathTimerService);
        var damageReportPool = new DamageReportPool();
        var damagePipelineService = new DamagePipelineService(
            hitLocationService, woundService, InjuryEffectService,
            InjuryEffectDefinitionService, criticalInjuryService, speciesDefService, damageReportPool,
            itemStorage);

        var severanceService = new SeveranceService(equipService);
        CombatOutcomeProcessor = new CombatOutcomeProcessor(
            severanceService, equipService, criticalInjuryService, itemStorage);

        var weaponImpactPipeline = ItemSystemFacadeFactory.CreateWeaponImpactPipeline(definitionStore);
        CombatService = new CombatService(
            damagePipelineService,
            CombatOutcomeProcessor,
            weaponImpactPipeline: weaponImpactPipeline,
            defs: definitionStore,
            itemStorage: itemStorage);

        // Wire the damage pipeline into all CreatureEntity instances (global static wiring).
        // This was previously done in the scene constructor immediately after building the service.
        CreatureEntity.SetPipelineService(damagePipelineService);

        GameTimeService = gameTimeService ?? new GameTimeService(new GameTimeSettings());

        if (audioSettings is not null)
            CorpseDecayService = new CorpseDecayService(GameTimeService, audioSettings);

        if (audioSettings is not null)
            ScrapCleanupService = new ScrapCleanupService(GameTimeService, audioSettings);
    }
}
