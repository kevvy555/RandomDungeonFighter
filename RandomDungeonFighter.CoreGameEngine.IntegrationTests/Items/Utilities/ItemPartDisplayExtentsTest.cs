using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Items.Utilities;

[TestFixture]
public sealed class ItemPartDisplayExtentsTest
{
    private static IDefinitionStore CreateStubDefinitionStore() =>
        new StubDefinitionStore(new StubPartDefinitionService(), new StubMaterialDefinitionService());

    [Test]
    public void ResolveMetres_ZeroInstanceExtents_UsesPartLibraryDefaults()
    {
        var defs = CreateStubDefinitionStore();
        var part = new ItemPartComponent(
            EntityId.New(),
            new DefinitionId("finish_blade_short"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0,
            height: 0,
            depth: 0);

        Assert.That(defs.TryGetPart(part.DefinitionId, out var def), Is.True);

        var (w, h, d) = ItemPartDisplayExtents.ResolveMetres(part, defs);

        Assert.That(w, Is.EqualTo(def.DefaultWidth).Within(1e-6));
        Assert.That(h, Is.EqualTo(def.DefaultHeight).Within(1e-6));
        Assert.That(d, Is.EqualTo(def.DefaultDepth).Within(1e-6));
    }
}
