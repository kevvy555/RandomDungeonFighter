using WorldEngine.Generation;
using NUnit.Framework;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.WorldEngine;

public sealed class LabSubstanceLoaderTest
{
    [Test]
    public void MissingContentFailsExplicitlyInsteadOfCreatingAnEmptyCatalogue()
    {
        var root=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        Assert.Throws<InvalidDataException>(()=>LabSubstanceLoader.Load(root,root));
    }
}
