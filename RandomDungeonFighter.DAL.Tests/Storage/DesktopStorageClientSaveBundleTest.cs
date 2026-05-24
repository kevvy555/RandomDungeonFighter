using System;
using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.DAL.Storage;

namespace RandomDungeonFighter.DAL.Tests.Storage;

[TestFixture]
public sealed class DesktopStorageClientSaveBundleTest
{
    [Test]
    public async Task SaveSessionBundleAsync_PublishesManifestAndLoadsValidBundle()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "rdf-bundle-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        var client = new DesktopStorageClient(tempDir);
        var sessionDoc = new SessionSaveDocument
        {
            CharacterId = Guid.NewGuid(),
            SessionConfigJson = "{\"Seed\":1}",
            TotalGameSeconds = 99,
        };
        var worldDoc = new WorldSaveDocument();
        var legacyPath = Path.Combine(tempDir, "savegame.json");
        await File.WriteAllTextAsync(legacyPath, "{}");

        await client.SaveSessionBundleAsync(sessionDoc, worldDoc);

        Assert.That(File.Exists(Path.Combine(tempDir, "savegame-manifest.json")), Is.True);

        var loaded = await client.TryLoadValidSplitSaveAsync();
        Assert.That(loaded, Is.Not.Null);
        Assert.That(loaded!.Value.Session.TotalGameSeconds, Is.EqualTo(99).Within(1e-6));
        Assert.That(File.Exists(legacyPath), Is.False);
        Assert.That(File.Exists(legacyPath + ".legacy"), Is.True);
    }

    [Test]
    public async Task TryLoadSplitSavePairAsync_LoadsWithoutManifest()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "rdf-bundle-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        var client = new DesktopStorageClient(tempDir);
        var sessionDoc = new SessionSaveDocument
        {
            CharacterId = Guid.NewGuid(),
            SessionConfigJson = "{\"Seed\":1}",
            TotalGameSeconds = 42,
        };
        await client.SaveSessionSaveAsync(sessionDoc);
        await client.SaveWorldSaveAsync(new WorldSaveDocument());

        var loaded = await client.TryLoadSplitSavePairAsync();
        Assert.That(loaded, Is.Not.Null);
        Assert.That(loaded!.Value.Session.TotalGameSeconds, Is.EqualTo(42).Within(1e-6));
    }

    [Test]
    public async Task TryLoadValidSplitSaveAsync_ReturnsNull_WhenOnlySessionFileExists()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "rdf-bundle-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        var client = new DesktopStorageClient(tempDir);
        await client.SaveSessionSaveAsync(new SessionSaveDocument { CharacterId = Guid.NewGuid(), SessionConfigJson = "{}" });

        var loaded = await client.TryLoadValidSplitSaveAsync();
        Assert.That(loaded, Is.Null);
    }
}
