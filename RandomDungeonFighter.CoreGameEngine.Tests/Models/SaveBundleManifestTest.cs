using RandomDungeonFighter.CoreGameEngine.Models;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Models;

[TestFixture]
public sealed class SaveBundleManifestTest
{
    [Test]
    public void Default_file_names_match_split_save_convention()
    {
        var manifest = new SaveBundleManifest();

        Assert.Multiple(() =>
        {
            Assert.That(manifest.SessionFileName, Is.EqualTo("savegame-session.json"));
            Assert.That(manifest.WorldFileName, Is.EqualTo("savegame-world.json"));
            Assert.That(manifest.GenerationId, Is.EqualTo(Guid.Empty));
        });
    }
}
