using System.IO;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Services.Mining;

[TestFixture]
public sealed class MiningYieldServiceTest
{
    [Test]
    public void CreateChunkYield_unsuccessful_result_returns_null()
    {
        var store = CreateStore();
        var sut = new MiningYieldService(store);
        var result = new MineVoxelResult(false, default, 0, 0, 0);

        Assert.That(sut.CreateChunkYield(result), Is.Null);
    }

    [Test]
    public void CreateChunkYield_zero_volume_returns_null()
    {
        var store = CreateStore();
        var sut = new MiningYieldService(store);
        var result = new MineVoxelResult(true, new DefinitionId("mat_iron_ore"), 8, 16, 4, RemovedVolume: 0);

        Assert.That(sut.CreateChunkYield(result), Is.Null);
    }

    [Test]
    public void CreateChunkYield_success_produces_chunk_with_deterministic_purity()
    {
        var store = CreateStore();
        var sut = new MiningYieldService(store);
        var result = new MineVoxelResult(true, new DefinitionId("mat_iron_ore"), 24, 32, 8,
            RemovedVolume: 0.001);

        var chunkA = sut.CreateChunkYield(result);
        var chunkB = sut.CreateChunkYield(result);

        Assert.Multiple(() =>
        {
            Assert.That(chunkA, Is.Not.Null);
            Assert.That(chunkB!.Purity, Is.EqualTo(chunkA!.Purity));
            Assert.That(chunkB.Yield, Is.EqualTo(chunkA.Yield));
            Assert.That(chunkA.MaterialId.Value, Is.EqualTo("mat_iron_ore"));
            Assert.That(chunkA.Mass, Is.GreaterThan(0));
        });
    }

    [Test]
    public void CreateChunkYield_unknown_material_uses_definition_store_fallback()
    {
        var store = CreateStore();
        var unknownId = new DefinitionId($"missing_{Guid.NewGuid():N}");
        Assert.That(store.TryGetMaterial(unknownId, out var fallback), Is.True);

        var sut = new MiningYieldService(store);
        var result = new MineVoxelResult(true, unknownId, 1, 1, 1, RemovedVolume: 0.001);
        var chunk = sut.CreateChunkYield(result);

        Assert.Multiple(() =>
        {
            Assert.That(chunk, Is.Not.Null);
            Assert.That(chunk!.MaterialId, Is.EqualTo(unknownId));
            Assert.That(chunk.Name, Is.EqualTo(fallback.DisplayName));
        });
    }

    private static GameDefinitionStore CreateStore()
    {
        var dir = Path.Combine(Path.GetTempPath(), "rdf-yield-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var libPath = Path.Combine(dir, "part-library.json");
        File.WriteAllText(libPath, """{"Version":1,"Parts":[]}""");
        var partSvc = new StubPartDefinitionService(new PartLibraryStorage(libPath));
        return new GameDefinitionStore(GameDataSeeder.CreateSeedDocument(), partSvc);
    }
}
