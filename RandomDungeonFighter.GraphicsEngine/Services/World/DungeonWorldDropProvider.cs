using System;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.GraphicsEngine.Services;

namespace RandomDungeonFighter.GraphicsEngine.Services.World;

/// <summary>
/// Single owner for <see cref="WorldDropService"/> construction and wiring in dungeon gameplay.
/// </summary>
internal sealed class DungeonWorldDropProvider
{
    private readonly GameSessionController _sessionController;
    private readonly DungeonDropRuntime _drops;
    private readonly MonsterService? _monsterService;
    private readonly CombatOutcomeProcessor? _combatOutcomeProcessor;

    public DungeonWorldDropProvider(
        GameSessionController sessionController,
        DungeonDropRuntime drops,
        MonsterService? monsterService = null,
        CombatOutcomeProcessor? combatOutcomeProcessor = null)
    {
        _sessionController = sessionController ?? throw new ArgumentNullException(nameof(sessionController));
        _drops = drops ?? throw new ArgumentNullException(nameof(drops));
        _monsterService = monsterService;
        _combatOutcomeProcessor = combatOutcomeProcessor;
    }

    public WorldDropService? GetOrCreate()
    {
        if (_drops.WorldDropService is not null)
            return _drops.WorldDropService;

        var resourceSink = _sessionController.CurrentDigState?.ResourceChunks
            ?? _drops.FallbackDroppedResourceChunks;
        var placedSink = _sessionController.CurrentDigState?.PlacedObjects
            ?? _drops.FallbackPlacedObjects;

        var ballisticResolver = BallisticDropLandingResolver.Create(_sessionController);
        var scatterResolver = FloorDropScatterBridge.Create(_sessionController);
        var service = new WorldDropService(resourceSink, placedSink, ballisticResolver, scatterResolver);
        _drops.WorldDropService = service;

        if (_monsterService is not null)
        {
            _monsterService.WorldDropService = service;
            _monsterService.ResolveDropLocation = ResolveDropLocationContext;
        }

        if (_combatOutcomeProcessor is not null)
        {
            _combatOutcomeProcessor.WorldDropService = service;
            _combatOutcomeProcessor.ResolveDropLocation = ResolveDropLocationContext;
        }

        return service;
    }

    public PlacedLocationContext ResolveDropLocationContext() =>
        _sessionController.IsSurfaceMode
            ? PlacedLocationContext.Surface
            : PlacedLocationContext.Dungeon;
}
