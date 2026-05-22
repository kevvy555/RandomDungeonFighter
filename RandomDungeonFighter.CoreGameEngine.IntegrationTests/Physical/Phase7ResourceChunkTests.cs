using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Creatures;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Physical;

// ═══════════════════════════════════════════════════════════════════
//  Phase 7 — Resource Chunk Entity Tests
// ═══════════════════════════════════════════════════════════════════

[TestFixture]
public class ResourceChunkEntityTests
{
    [Test]
    public void Chunk_Has_Correct_Mass_From_Dimensions_And_Density()
    {
        // Density = 7800 kg/m³ (iron), dimensions 0.1 × 0.1 × 0.1 = 0.001 m³
        var chunk = new ResourceChunkEntity(
            new DefinitionId("mat_iron"), 0.1, 0.1, 0.1,
            purity: 0.7, yield: 0.9,
            densityResolver: _ => 7800.0);

        Assert.That(chunk.Mass, Is.EqualTo(7.8).Within(0.01));
    }

    [Test]
    public void Chunk_MaterialId_Is_Set_Correctly()
    {
        var id = new DefinitionId("mat_gold");
        var chunk = new ResourceChunkEntity(id, 0.05, 0.05, 0.05, 0.95, 0.8);

        Assert.That(chunk.MaterialId, Is.EqualTo(id));
    }

    [Test]
    public void Chunk_Purity_And_Yield_Are_Set()
    {
        var chunk = new ResourceChunkEntity(
            new DefinitionId("mat_iron"), 0.1, 0.1, 0.1,
            purity: 0.85, yield: 0.72);

        Assert.That(chunk.Purity, Is.EqualTo(0.85));
        Assert.That(chunk.Yield, Is.EqualTo(0.72));
    }

    [Test]
    public void Chunk_Implements_IDamageable()
    {
        var chunk = new ResourceChunkEntity(
            new DefinitionId("mat_iron"), 0.1, 0.1, 0.1,
            purity: 0.7, yield: 0.9);

        chunk.Health = 100f;
        chunk.MaxHealth = 100f;

        var dealt = chunk.ApplyDamage(30.0);

        Assert.That(dealt, Is.EqualTo(30.0).Within(0.1));
        Assert.That(chunk.Health, Is.EqualTo(70f).Within(0.1f));
        Assert.That(chunk.IsTargetable, Is.True);
    }

    [Test]
    public void Chunk_Dies_When_Health_Reaches_Zero()
    {
        var chunk = new ResourceChunkEntity(
            new DefinitionId("mat_iron"), 0.1, 0.1, 0.1,
            purity: 0.7, yield: 0.9);

        chunk.Health = 10f;
        chunk.MaxHealth = 100f;

        chunk.ApplyDamage(15.0);

        Assert.That(chunk.Health, Is.EqualTo(0f));
        Assert.That(chunk.IsActive, Is.False);
        Assert.That(chunk.IsTargetable, Is.False);
    }
}

// ═══════════════════════════════════════════════════════════════════
//  Phase 7 — Resource Chunk Service Merge Tests
// ═══════════════════════════════════════════════════════════════════

[TestFixture]
public class ResourceChunkServiceTests
{
    private static ResourceChunkEntity MakeChunk(
        string materialId, double side, double purity = 0.7, double yield = 0.9, double density = 7800.0)
    {
        return new ResourceChunkEntity(
            new DefinitionId(materialId), side, side, side,
            purity, yield, densityResolver: _ => density);
    }

    [Test]
    public void CanMerge_Same_Material_Close_Purity_Returns_True()
    {
        var a = MakeChunk("mat_iron", 0.1, purity: 0.70);
        var b = MakeChunk("mat_iron", 0.1, purity: 0.75);

        Assert.That(ResourceChunkService.CanMerge(a, b), Is.True);
    }

    [Test]
    public void CanMerge_Same_Material_Far_Purity_Returns_False()
    {
        var a = MakeChunk("mat_iron", 0.1, purity: 0.70);
        var b = MakeChunk("mat_iron", 0.1, purity: 0.90);

        Assert.That(ResourceChunkService.CanMerge(a, b), Is.False);
    }

    [Test]
    public void CanMerge_Different_Material_Returns_False()
    {
        var a = MakeChunk("mat_iron", 0.1, purity: 0.70);
        var b = MakeChunk("mat_gold", 0.1, purity: 0.70);

        Assert.That(ResourceChunkService.CanMerge(a, b), Is.False);
    }

    [Test]
    public void CanMerge_Exact_Boundary_10_Percent_Returns_True()
    {
        var a = MakeChunk("mat_iron", 0.1, purity: 0.50);
        var b = MakeChunk("mat_iron", 0.1, purity: 0.60);

        Assert.That(ResourceChunkService.CanMerge(a, b), Is.True);
    }

    [Test]
    public void CanMerge_Just_Beyond_Boundary_Returns_False()
    {
        var a = MakeChunk("mat_iron", 0.1, purity: 0.50);
        var b = MakeChunk("mat_iron", 0.1, purity: 0.61);

        Assert.That(ResourceChunkService.CanMerge(a, b), Is.False);
    }

    [Test]
    public void Merge_Doubles_Volume_For_Equal_Chunks()
    {
        var target = MakeChunk("mat_iron", 0.1, purity: 0.70, yield: 0.90);
        var source = MakeChunk("mat_iron", 0.1, purity: 0.70, yield: 0.90);

        var originalVolume = 0.1 * 0.1 * 0.1;

        ResourceChunkService.Merge(target, source);

        var newVolume = target.Width * target.Height * target.Depth;
        Assert.That(newVolume, Is.EqualTo(originalVolume * 2).Within(0.0001));
    }

    [Test]
    public void Merge_Mass_Weighted_Average_Purity()
    {
        // Same dimensions → same density → same mass → average purity
        var target = MakeChunk("mat_iron", 0.1, purity: 0.60);
        var source = MakeChunk("mat_iron", 0.1, purity: 0.70);

        ResourceChunkService.Merge(target, source);

        Assert.That(target.Purity, Is.EqualTo(0.65).Within(0.01));
    }

    [Test]
    public void Merge_Mass_Weighted_Average_Yield()
    {
        var target = MakeChunk("mat_iron", 0.1, yield: 0.80);
        var source = MakeChunk("mat_iron", 0.1, yield: 0.90);

        ResourceChunkService.Merge(target, source);

        Assert.That(target.Yield, Is.EqualTo(0.85).Within(0.01));
    }

    [Test]
    public void Merge_Produces_Cubic_Shape()
    {
        var target = MakeChunk("mat_iron", 0.1);
        var source = MakeChunk("mat_iron", 0.1);

        ResourceChunkService.Merge(target, source);

        Assert.That(target.Width, Is.EqualTo(target.Height).Within(0.001));
        Assert.That(target.Height, Is.EqualTo(target.Depth).Within(0.001));
    }

    [Test]
    public void ConsumeMass_Partial_Shrinks_Chunk()
    {
        var chunk = MakeChunk("mat_iron", 0.1, density: 7800.0);
        var originalMass = chunk.Mass;

        var consumed = ResourceChunkService.ConsumeMass(chunk, originalMass / 2.0);

        Assert.That(consumed, Is.EqualTo(originalMass / 2.0).Within(0.01));
        Assert.That(chunk.Mass, Is.EqualTo(originalMass / 2.0).Within(0.1));
        Assert.That(chunk.IsActive, Is.True);
    }

    [Test]
    public void ConsumeMass_Full_Deactivates_Chunk()
    {
        var chunk = MakeChunk("mat_iron", 0.1, density: 7800.0);
        var originalMass = chunk.Mass;

        var consumed = ResourceChunkService.ConsumeMass(chunk, originalMass + 10.0);

        Assert.That(consumed, Is.EqualTo(originalMass).Within(0.01));
        Assert.That(chunk.IsActive, Is.False);
        Assert.That(chunk.Width, Is.EqualTo(0f));
    }

    [Test]
    public void ConsumeMass_Zero_Request_Returns_Zero()
    {
        var chunk = MakeChunk("mat_iron", 0.1);

        var consumed = ResourceChunkService.ConsumeMass(chunk, 0.0);

        Assert.That(consumed, Is.EqualTo(0.0));
    }
}

// ═══════════════════════════════════════════════════════════════════
//  Phase 7 — Creature Resource Chunk Inventory Tests
// ═══════════════════════════════════════════════════════════════════

[TestFixture]
public class CreatureResourceChunkTests
{
    private static ResourceChunkEntity MakeChunk(string materialId = "mat_iron", double purity = 0.7)
    {
        return new ResourceChunkEntity(
            new DefinitionId(materialId), 0.1, 0.1, 0.1,
            purity, 0.9, densityResolver: _ => 7800.0);
    }

    [Test]
    public void AddResourceChunk_Adds_To_Storage_And_Inventory()
    {
        var creature = new CreatureEntity();
        var chunk = MakeChunk();

        creature.AddResourceChunk(chunk);

        Assert.That(creature.ResourceChunks.ContainsKey(chunk.Id), Is.True);
        Assert.That(creature.OwnsItem(chunk.Id), Is.True);
    }

    [Test]
    public void GetResourceChunk_Returns_Correct_Chunk()
    {
        var creature = new CreatureEntity();
        var chunk = MakeChunk();
        creature.AddResourceChunk(chunk);

        var retrieved = creature.GetResourceChunk(chunk.Id);

        Assert.That(retrieved, Is.SameAs(chunk));
    }

    [Test]
    public void GetResourceChunk_Returns_Null_For_Unknown_Id()
    {
        var creature = new CreatureEntity();

        var retrieved = creature.GetResourceChunk(EntityId.New());

        Assert.That(retrieved, Is.Null);
    }

    [Test]
    public void RemoveResourceChunk_Removes_From_Storage_And_Inventory()
    {
        var creature = new CreatureEntity();
        var chunk = MakeChunk();
        creature.AddResourceChunk(chunk);

        var removed = creature.RemoveResourceChunk(chunk.Id);

        Assert.That(removed, Is.True);
        Assert.That(creature.ResourceChunks.ContainsKey(chunk.Id), Is.False);
        Assert.That(creature.OwnsItem(chunk.Id), Is.False);
    }

    [Test]
    public void ClearResourceChunks_Empties_Storage_And_Inventory()
    {
        var creature = new CreatureEntity();
        creature.AddResourceChunk(MakeChunk());
        creature.AddResourceChunk(MakeChunk("mat_gold"));

        creature.ClearResourceChunks();

        Assert.That(creature.ResourceChunks.Count, Is.EqualTo(0));
        Assert.That(creature.OwnedItemCount, Is.EqualTo(0));
    }

    [Test]
    public void Multiple_Chunks_Tracked_Separately()
    {
        var creature = new CreatureEntity();
        var iron = MakeChunk("mat_iron");
        var gold = MakeChunk("mat_gold");

        creature.AddResourceChunk(iron);
        creature.AddResourceChunk(gold);

        Assert.That(creature.ResourceChunks.Count, Is.EqualTo(2));
        Assert.That(creature.OwnedItemCount, Is.EqualTo(2));
        Assert.That(creature.GetResourceChunk(iron.Id), Is.SameAs(iron));
        Assert.That(creature.GetResourceChunk(gold.Id), Is.SameAs(gold));
    }
}

// ═══════════════════════════════════════════════════════════════════
//  Phase 7.11 — Integration Tests
// ═══════════════════════════════════════════════════════════════════

[TestFixture]
public class MiningYieldIntegrationTests
{
    [Test]
    public void VoxelVolumeCubicMetres_matches_cube_of_DefinitionMetresPerWorldTile()
    {
        var edge = (double)WorldLayoutConstants.DefinitionMetresPerWorldTile;
        var expected = edge * edge * edge;
        Assert.That(WorldLayoutConstants.VoxelVolumeCubicMetres, Is.EqualTo(expected).Within(1e-12));
        Assert.That(WorldLayoutConstants.VoxelVolumeCubicMetres, Is.EqualTo(0.125).Within(1e-12));
    }

    [Test]
    public void Mine_Tile_Produces_Chunk_With_Correct_Material()
    {
        var defs = new Phase7DefinitionStore();
        var service = new MiningYieldService(defs);

        var result = new MineVoxelResult(
            Success: true,
            MaterialId: new DefinitionId("mat_iron"),
            AbsX: 10, AbsY: 20, AbsZ: 5,
            VoxelBroken: true,
            RemainingHp: 0.0,
            RemovedVolume: 0.02);

        var chunk = service.CreateChunkYield(result);

        Assert.That(chunk, Is.Not.Null);
        Assert.That(chunk!.MaterialId, Is.EqualTo(new DefinitionId("mat_iron")));
        Assert.That(chunk.Mass, Is.GreaterThan(0.0), "Chunk should have positive mass");
        Assert.That(chunk.Purity, Is.InRange(0.0, 1.0), "Purity should be in [0,1]");
        Assert.That(chunk.Yield, Is.InRange(0.0, 1.0), "Yield should be in [0,1]");
        Assert.That(chunk.Width, Is.GreaterThan(0f), "Chunk width should be positive");
    }

    [Test]
    public void Mine_Failed_Result_Returns_Null()
    {
        var defs = new Phase7DefinitionStore();
        var service = new MiningYieldService(defs);

        var result = new MineVoxelResult(Success: false, MaterialId: default,
            AbsX: 0, AbsY: 0, AbsZ: 0);

        var chunk = service.CreateChunkYield(result);

        Assert.That(chunk, Is.Null);
    }
}

[TestFixture]
public class CraftConsumeChunkIntegrationTests
{
    [Test]
    public void Craft_Consumes_Chunk_Mass_And_Produces_Part()
    {
        var defs = new Phase7DefinitionStore();
        var validation = new ValidationService();
        var fabrication = new PartFabricationService(validation);

        // Create a chunk with plenty of mass (iron, 0.2m cube)
        var ironId = new DefinitionId("mat_iron");
        var chunk = new ResourceChunkEntity(ironId, 0.2, 0.2, 0.2,
            purity: 0.8, yield: 0.9, densityResolver: _ => 7800.0);
        var originalMass = chunk.Mass;

        var request = new CraftPartRequest(
            CrafterId: EntityId.New(),
            PartDefId: new DefinitionId("struct_handle"),
            PrimaryMaterialId: ironId,
            MaterialMQ: 60,
            AdditionalChunkIds: new List<EntityId> { chunk.Id },
            StationItemId: null,
            OptionalMagicInfusionAmount: 0,
            BuildParameters: new PartBuildParameters(
                new Transform2D(0, 0, 0, 1, 1),
                Array.Empty<AnchorDefOverride>()));

        var result = fabrication.Craft(request, defs, chunkId => chunkId == chunk.Id ? chunk : null);

        Assert.That(result.Part, Is.Not.Null, "Crafting should produce a part");
        Assert.That(result.Part.DefinitionId, Is.EqualTo(new DefinitionId("struct_handle")));
        Assert.That(chunk.Mass, Is.LessThan(originalMass), "Chunk mass should be reduced after crafting");
    }
}

[TestFixture]
public class SaveLoadResourceChunkIntegrationTests
{
    [Test]
    public void SaveLoad_Preserves_ResourceChunks_In_CelestialBodyState()
    {
        // Arrange: populate a CelestialBodyState with resource chunks
        var state = new CelestialBodyState();
        var chunk1 = new ResourceChunkEntity(
            new DefinitionId("mat_iron"), 0.1, 0.1, 0.1,
            purity: 0.75, yield: 0.85, densityResolver: _ => 7800.0)
        {
            X = 5.0f, Y = 10.0f, Z = 3.0f
        };
        var chunk2 = new ResourceChunkEntity(
            new DefinitionId("mat_gold"), 0.05, 0.05, 0.05,
            purity: 0.95, yield: 0.70, densityResolver: _ => 19300.0);
        state.ResourceChunks.Add(chunk1);
        state.ResourceChunks.Add(chunk2);

        // Act: serialize then deserialize using reflection to access private methods
        var serializeMethod = typeof(SaveGameSerializer)
            .GetMethod("SerializeCelestialBodyState",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        var deserializeMethod = typeof(SaveGameSerializer)
            .GetMethod("DeserializeCelestialBodyState",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

        Assert.That(serializeMethod, Is.Not.Null, "SerializeCelestialBodyState should exist");
        Assert.That(deserializeMethod, Is.Not.Null, "DeserializeCelestialBodyState should exist");

        var dto = (Models.CelestialBodyStateDto)serializeMethod!.Invoke(null, new object[] { state })!;
        var restored = (CelestialBodyState)deserializeMethod!.Invoke(null, new object[] { dto, null! })!;

        // Assert
        Assert.That(restored.ResourceChunks.Count, Is.EqualTo(2));

        var restoredIron = restored.ResourceChunks.FirstOrDefault(
            rc => rc.MaterialId == new DefinitionId("mat_iron"));
        Assert.That(restoredIron, Is.Not.Null);
        Assert.That(restoredIron!.Purity, Is.EqualTo(0.75).Within(0.001));
        Assert.That(restoredIron.Yield, Is.EqualTo(0.85).Within(0.001));
        Assert.That(restoredIron.X, Is.EqualTo(5.0f).Within(0.01f));
        Assert.That(restoredIron.Y, Is.EqualTo(10.0f).Within(0.01f));

        var restoredGold = restored.ResourceChunks.FirstOrDefault(
            rc => rc.MaterialId == new DefinitionId("mat_gold"));
        Assert.That(restoredGold, Is.Not.Null);
        Assert.That(restoredGold!.Purity, Is.EqualTo(0.95).Within(0.001));
    }
}

/// <summary>
/// Minimal IDefinitionStore for Phase 7 integration tests — provides iron and gold materials
/// plus a structural part definition for crafting tests.
/// </summary>
file sealed class Phase7DefinitionStore : IDefinitionStore
{
    private const double IronDensity = 7800.0;
    private const double GoldDensity = 19300.0;

    public DefinitionVersion DefinitionVersion => new("v1.0-test");
    public HardLimitsDef Limits => DefaultHardLimits.Create();

    public MaterialDef GetMaterial(DefinitionId id) =>
        TryGetMaterial(id, out var mat) ? mat : throw new System.Collections.Generic.KeyNotFoundException(id.Value);

    public bool TryGetMaterial(DefinitionId id, out MaterialDef material)
    {
        switch (id.Value)
        {
            case "mat_iron":
                material = new MaterialDef(id, "Iron",
                    BaseProps: new MaterialProps(
                        Density: IronDensity, StructuralStrength: 200.0, Durability: 100.0,
                        Flexibility: 30.0, MagicalAffinity: 0.0, MagicalConductivity: 0.0,
                        Stability: 80.0, InherentEssence: 0.0));
                return true;
            case "mat_gold":
                material = new MaterialDef(id, "Gold",
                    BaseProps: new MaterialProps(
                        Density: GoldDensity, StructuralStrength: 50.0, Durability: 30.0,
                        Flexibility: 60.0, MagicalAffinity: 0.5, MagicalConductivity: 0.3,
                        Stability: 90.0, InherentEssence: 5.0));
                return true;
            default:
                material = default!;
                return false;
        }
    }

    public PartDef GetPart(DefinitionId id) =>
        TryGetPart(id, out var part) ? part : throw new System.Collections.Generic.KeyNotFoundException(id.Value);

    public bool TryGetPart(DefinitionId id, out PartDef part)
    {
        if (id.Value == "struct_handle")
        {
            part = new PartDef(
                Id: id,
                DisplayName: "Handle",
                Category: PartCategory.Structural,
                DefaultWidth: 0.03,
                DefaultHeight: 0.25,
                DefaultDepth: 0.03,
                Anchors: new[]
                {
                    new AnchorDef("top", AnchorKind.Major, AllowsMultipleChildren: false, MaxChildren: 1)
                },
                Effects: Array.Empty<EffectBinding>(),
                DefaultSprite: null,
                AllowedMaterialCategories: null);
            return true;
        }
        part = default!;
        return false;
    }

    public EffectDef GetEffect(DefinitionId id) => throw new NotImplementedException();
    public SkillDef GetSkill(DefinitionId id) => throw new NotImplementedException();
    public ProcessingRecipeDef GetProcessingRecipe(DefinitionId id) => throw new NotImplementedException();
    public ProcessingStationDef GetProcessingStation(DefinitionId id) => throw new NotImplementedException();
    public bool TryGetEffect(DefinitionId id, out EffectDef effect) { effect = default!; return false; }
    public bool TryGetSkill(DefinitionId id, out SkillDef skill) { skill = default!; return false; }
    public bool TryGetProcessingRecipe(DefinitionId id, out ProcessingRecipeDef recipe) { recipe = default!; return false; }
    public bool TryGetProcessingStation(DefinitionId id, out ProcessingStationDef station) { station = default!; return false; }
    public System.Collections.Generic.IReadOnlyList<MaterialDef> GetAllMaterials() => Array.Empty<MaterialDef>();
    public System.Collections.Generic.IReadOnlyList<PartDef> GetAllParts() => Array.Empty<PartDef>();
    public System.Collections.Generic.IEnumerable<ProcessingRecipeDef> GetRecipesForMaterial(DefinitionId materialId) => Enumerable.Empty<ProcessingRecipeDef>();
    public ProcessingRecipeDef GetRecipeForMaterialAndProcess(DefinitionId materialId, ProcessType processType) => throw new NotImplementedException();
    public System.Collections.Generic.IEnumerable<ProcessType> GetAvailableProcessTypesForMaterial(DefinitionId materialId) => Enumerable.Empty<ProcessType>();
}

[TestFixture]
public sealed class PhysicalMassRebalanceIntegrationTests
{
    private static GameDefinitionStore CreateDefinitionStoreWithFreshParts()
    {
        var dir = Path.Combine(Path.GetTempPath(), "rdf-mine-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var libPath = Path.Combine(dir, "part-library.json");
        File.WriteAllText(libPath, """{"Version":1,"Parts":[]}""");
        var partSvc = new StubPartDefinitionService(new PartLibraryStorage(libPath));
        return new GameDefinitionStore(GameDataSeeder.CreateSeedDocument(), partSvc);
    }

    [Test]
    public void Copper_ore_voxel_mass_equals_density_times_voxel_volume_contract()
    {
        var doc = GameDataSeeder.CreateSeedDocument();
        var store = new GameDefinitionStore(doc, new StubPartDefinitionService());
        var copperOre = store.GetMaterial(new DefinitionId("mat_copper_ore"));
        var expectedKg = copperOre.BaseProps.Density * WorldLayoutConstants.VoxelVolumeCubicMetres;
        Assert.That(WorldLayoutConstants.VoxelVolumeCubicMetres, Is.EqualTo(0.125).Within(1e-9));
        Assert.That(expectedKg, Is.EqualTo(4200.0 * 0.125).Within(0.0001));
    }

    [Test]
    public void MiningDamageService_Granite_resistance_exceeds_dirt()
    {
        var doc = GameDataSeeder.CreateSeedDocument();
        var store = new GameDefinitionStore(doc, new StubPartDefinitionService());
        var derived = new DerivedStatsService(new MaterialAggregationService());
        var mining = new MiningDamageService(store, derived);
        var rGranite = mining.ComputeOreResistance(new DefinitionId("mat_granite"));
        var rDirt = mining.ComputeOreResistance(new DefinitionId("mat_dirt"));
        Assert.That(rGranite, Is.GreaterThan(rDirt));
    }

    [Test]
    public void HitChance_heavy_handling_demand_reduces_hit_chance_vs_light_weapon()
    {
        var light = HitChanceCalculator.Compute(50, 10, 10, 1.0, handlingDemand: 8.0);
        var heavy = HitChanceCalculator.Compute(50, 10, 10, 1.0, handlingDemand: 95.0);
        Assert.That(heavy, Is.LessThan(light));
        Assert.That(heavy, Is.GreaterThanOrEqualTo(0.25));
    }

    [Test]
    public void GripCalculator_uses_MaxCarryMass_fractions_for_SI_weapon_mass()
    {
        var stats = new MinimalCreatureStats(EntityId.New())
        {
            Strength = 50,
            MaxCarryMass = 250
        };
        var hands = new List<BodyPartComponent>
        {
            new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"), BodyPartType.Hand, 0.08, 0.12, 0.04, _ => 1050.0) { SideIndex = 0 },
            new BodyPartComponent(EntityId.New(), new DefinitionId("mat_flesh"), BodyPartType.Hand, 0.08, 0.12, 0.04, _ => 1050.0) { SideIndex = 1 }
        };
        var grip = new GripCalculator();
        Assert.That(grip.DetermineGrip(stats, hands, 5f), Is.EqualTo(GripStyle.OneHandLight));
        Assert.That(grip.DetermineGrip(stats, hands, 25f), Is.EqualTo(GripStyle.OneHandMedium));
        Assert.That(grip.DetermineGrip(stats, hands, 55f), Is.EqualTo(GripStyle.OneHandHeavy));
        Assert.That(grip.DetermineGrip(stats, hands, 90f), Is.EqualTo(GripStyle.TwoHandLight));
        Assert.That(grip.DetermineGrip(stats, hands, 220f), Is.EqualTo(GripStyle.TwoHandHeavy));
    }

    [Test]
    public void War_pick_is_constructible_from_default_catalog()
    {
        var store = CreateDefinitionStoreWithFreshParts();
        var weapon = DefaultWeaponCatalog.BuildWarPick(store, EntityId.New(), new DefinitionId("mat_iron"));
        Assert.That(weapon, Is.Not.Null);
        Assert.That(weapon!.Parts.Values.Any(p => p.DefinitionId.Value == "finish_pick_head_medium"), Is.True);
    }

    [Test]
    public void Basic_starter_mining_pick_small_strength50_iron_ore_throughput_is_below_half_kg_per_minute()
    {
        var store = CreateDefinitionStoreWithFreshParts();
        var derived = new DerivedStatsService(new MaterialAggregationService());
        var mining = new MiningDamageService(store, derived);
        var weapon = StarterLoadoutItems.BuildStarterMiningPickSmall(store, EntityId.New());
        Assert.That(weapon, Is.Not.Null, "Starter mining pick should be constructible.");

        var wielder = new MinimalCreatureStats(EntityId.New()) { Strength = 50.0 };
        var damagePerSwing = mining.ComputeSwingDamage(weapon!, wielder);
        var intervalSec = mining.ComputeSwingInterval(weapon, wielder);
        var oreResistance = mining.ComputeOreResistance(new DefinitionId("mat_iron_ore"));
        var oreDensity = store.GetMaterial(new DefinitionId("mat_iron_ore")).BaseProps.Density;

        var massPerSwingKg = (damagePerSwing / oreResistance)
            * WorldLayoutConstants.VoxelVolumeCubicMetres
            * oreDensity;
        var swingsPerMinute = 60.0 / Math.Max(0.001, intervalSec);
        var throughputKgPerMinute = massPerSwingKg * swingsPerMinute;

        Assert.That(throughputKgPerMinute, Is.LessThanOrEqualTo(0.5),
            $"Mining throughput {throughputKgPerMinute:F3} kg/min exceeds design cap 0.5 for starter pick at STR 50 on iron ore.");
    }

    [Test]
    public void MiningDamageService_missing_material_throws_instead_of_fallback()
    {
        var store = CreateDefinitionStoreWithFreshParts();
        var derived = new DerivedStatsService(new MaterialAggregationService());
        var mining = new MiningDamageService(store, derived);

        Assert.Throws<InvalidOperationException>(() => mining.ComputeOreResistance(new DefinitionId("mat_missing")));
        Assert.Throws<InvalidOperationException>(() => mining.GetOreHardness(new DefinitionId("mat_missing")));
    }

    [Test]
    public void MiningYieldService_uses_exact_removed_volume_without_fallback_volume()
    {
        var store = CreateDefinitionStoreWithFreshParts();
        var yield = new MiningYieldService(store);
        var removedVolume = 0.000125;
        var result = new MineVoxelResult(
            Success: true,
            MaterialId: new DefinitionId("mat_iron_ore"),
            AbsX: 0,
            AbsY: 0,
            AbsZ: 0,
            VoxelBroken: false,
            RemainingHp: 10.0,
            RemovedVolume: removedVolume);

        var chunk = yield.CreateChunkYield(result);
        Assert.That(chunk, Is.Not.Null);
        Assert.That(chunk!.Volume, Is.EqualTo(removedVolume).Within(1e-9));

        var zeroRemoved = result with { RemovedVolume = 0.0 };
        Assert.That(yield.CreateChunkYield(zeroRemoved), Is.Null);
    }
}
