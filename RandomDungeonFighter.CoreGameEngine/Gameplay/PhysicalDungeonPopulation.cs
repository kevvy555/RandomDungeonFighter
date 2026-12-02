using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>Populates each body/dungeon/level once using existing seeded budget,
/// species, equipment and boss services. Body lists remain the physical authority.</summary>
public sealed class PhysicalDungeonPopulation(SpeciesDefinitionStore species, IDefinitionStore definitions,
    ItemStorageService items, EquipService equip)
{
    public bool EnsureCurrentLevel(GameSessionController controller)
    {
        var view = controller.GetPhysicalPlayerView();
        var body = controller.CurrentDigState;
        if (view.Context != PhysicalMovementContext.Underground ||
            body?.DungeonLayout is not { } layout || view.BodyId is not { } bodyId)
            return false;
        var session = controller.Session;
        var size = session.Config.SegmentSizeTiles;
        var cell = VoxelAddress.FromPosition(view.Position,size);
        if (PhysicalDungeonLevel.Resolve(body,cell,size) is not { } level) return false;
        var key = (level.DungeonIndex, level.Index);
        body.DungeonScenarios.TryGetValue(level.DungeonIndex,out var scenario);
        scenario?.Objective.Activate();
        var populated = body.PopulatedLevels.Contains(key);
        if (populated && !body.PendingKeyLevels.Contains(key)) return false;
        // Older saves with actual actors but no checkpoint are not respawned.
        if (!populated && body.Monsters.Concat(body.DeadMonsters).Any(m => m.DungeonIndex == key.DungeonIndex &&
            m.DepthLevel == key.Index))
        {
            body.PopulatedLevels.Add(key);
            return false;
        }

        var region = session.Spatial!.FindAllSphereRegions().Single(b => b.Region.Id == bodyId).Region;
        var seed = SeedDeriver.DeriveSegmentSeed(region.DerivedSeed,new SegmentAddress(level.DungeonIndex,level.Index,level.AbsZ));
        var config = session.Config;
        var service = new MonsterService(species, definitions, seed, items, equip,
            config.MaxMonstersPerRoom, config.MaxMonstersPerCorridor, config.MonsterBaseBudget,
            config.MonsterMaxPerLevel);
        var world = new WorldVolumeQueries(size, session.CreateVolume);
        var placement = controller.AnatomyCalibration is null
            ?new PhysicalPopulationPlacement(body,world,level,view.Position)
            :new PhysicalPopulationPlacement(body,world,level,view.Position,controller.ResolveMonsterClearance,controller.PhysicalClearance);
        if (populated)
        {
            service.LoadMonsters(body.Monsters.Where(m => m.UsesPhysicalPosition && m.DungeonIndex == key.DungeonIndex &&
                m.DepthLevel == key.Index));
            PlaceKeys(service,body,layout,level,seed,placement);
            return false;
        }
        var bossRoom = DungeonPopulationCoordinator.FindBossRoom(scenario,layout,level.Index);
        if (scenario is { BossSpawned: false, IsCompleted: false } && bossRoom is { } boss &&
            boss.DungeonIndex == level.DungeonIndex)
        {
            // Reserve the unique boss before ordinary spawns can fill its room.
            try { service.SpawnBossForScenario(scenario,boss,level.Index,placement.TryPlace); }
            catch (PhysicalSpawnPlacementException) { return false; }
        }
        service.SpawnForLevel(layout.Rooms.Where(r=>r.DungeonIndex==level.DungeonIndex).ToArray(),
            layout.Corridors.Where(c=>c.DungeonIndex==level.DungeonIndex).ToArray(),
            level.Index,bossRoom?.Id,placement.TryPlace);
        body.Monsters.AddRange(service.Monsters);
        body.PopulatedLevels.Add(key);
        PlaceKeys(service,body,layout,level,seed,placement);
        return true;
    }

    private void PlaceKeys(MonsterService service,CelestialBodyState body,
        RandomDungeonFighter.CoreGameEngine.DungeonGen.Models.SphereDungeonLayout layout,
        RandomDungeonFighter.CoreGameEngine.DungeonGen.Models.SphereDungeonLayout.LevelInfo level,
        int seed,PhysicalPopulationPlacement placement)
    {
        var key=(level.DungeonIndex,level.Index);
        if (service.SpawnKeysForLevel(body,layout,level.Index,items,level.DungeonIndex,seed,placement.TryPlaceDrop))
            body.PendingKeyLevels.Remove(key);
        else
            body.PendingKeyLevels.Add(key);
        body.DroppedItems.AddRange(service.DroppedItems);
    }
}
