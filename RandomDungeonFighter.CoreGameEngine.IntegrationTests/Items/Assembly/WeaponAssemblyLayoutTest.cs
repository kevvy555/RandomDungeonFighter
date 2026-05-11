using System;
using System.IO;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Items.Assembly;

[TestFixture]
public sealed class WeaponAssemblyLayoutTest
{
    private static readonly DefinitionId StructHandle = new("struct_handle");
    private static readonly DefinitionId FinishBladeShort = new("finish_blade_short");

    private static StubDefinitionStore CreateStubDefinitions()
    {
        var dir = Path.Combine(Path.GetTempPath(), "rdf-wal-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var libPath = Path.Combine(dir, "part-library.json");
        File.WriteAllText(libPath, """{"Version":1,"Parts":[]}""");
        var partSvc = new StubPartDefinitionService(new PartLibraryStorage(libPath));
        return new StubDefinitionStore(partSvc, new StubMaterialDefinitionService());
    }

    [Test]
    public void TryResolvePrimaryGripItemSpaceMetres_singleHeadHandle_usesPrimaryGripAnchor()
    {
        var defs = CreateStubDefinitions();
        Assert.That(
            WeaponItemAssembler.TryBuildSingleHead(
                defs,
                EntityId.New(),
                StructHandle,
                FinishBladeShort,
                new DefinitionId("mat_iron"),
                mq: 60,
                aq: 50,
                out var item),
            Is.True);
        Assert.That(item, Is.Not.Null);

        Assert.That(
            WeaponAssemblyLayout.TryResolvePrimaryGripItemSpaceMetres(item!, defs, out var gx, out var gy),
            Is.True);

        // struct_handle: height 0.13 m, grip normalized Y=0.88 -> local Y = (0.88 - 0.5) * 0.13
        var expectedLocalY = (0.88 - 0.5) * 0.13;
        Assert.That(gx, Is.EqualTo(0.0).Within(1e-7));
        Assert.That(gy, Is.EqualTo(expectedLocalY).Within(1e-7));
    }

    [Test]
    public void TryResolvePrimaryGripItemSpaceMetres_nullDefinitions_fallsBackToUnionBottomGrip()
    {
        var defs = CreateStubDefinitions();
        Assert.That(
            WeaponItemAssembler.TryBuildSingleHead(
                defs,
                EntityId.New(),
                StructHandle,
                FinishBladeShort,
                new DefinitionId("mat_iron"),
                mq: 60,
                aq: 50,
                out var item),
            Is.True);

        Assert.That(
            WeaponAssemblyLayout.TryResolvePrimaryGripItemSpaceMetres(item!, defs: null, out var gx, out var gy),
            Is.True);

        Assert.That(WeaponAssemblyBounds.TryGetUnionAabbPx(item, out var minX, out var minY, out var maxX, out var maxY), Is.True);
        var fallbackY = maxY - Math.Max(1e-4f, (maxY - minY) * 0.02f);
        var fallbackX = (minX + maxX) * 0.5;
        Assert.That(gx, Is.EqualTo(fallbackX).Within(1e-5));
        Assert.That(gy, Is.EqualTo(fallbackY).Within(1e-5));
    }

    [Test]
    public void TryResolvePrimaryGripTexturePixels_returnsFinitePixelsInsideTexture()
    {
        var defs = CreateStubDefinitions();
        Assert.That(
            WeaponItemAssembler.TryBuildSingleHead(
                defs,
                EntityId.New(),
                StructHandle,
                FinishBladeShort,
                new DefinitionId("mat_iron"),
                mq: 60,
                aq: 50,
                out var item),
            Is.True);

        const int w = 256;
        const int h = 256;
        Assert.That(
            WeaponAssemblyLayout.TryResolvePrimaryGripTexturePixels(item!, defs, w, h, out var px, out var py),
            Is.True);
        Assert.That(px, Is.GreaterThanOrEqualTo(0f).And.LessThanOrEqualTo(w));
        Assert.That(py, Is.GreaterThanOrEqualTo(0f).And.LessThanOrEqualTo(h));
    }

    [Test]
    public void RotateItemDeltaToWorldTiles_facingZero_preservesVector()
    {
        WeaponAssemblyLayout.RotateItemDeltaToWorldTiles(1.2f, -0.7f, 0f, out var wx, out var wy);
        Assert.That(wx, Is.EqualTo(1.2f).Within(1e-5f));
        Assert.That(wy, Is.EqualTo(-0.7f).Within(1e-5f));
    }

    [Test]
    public void RotateItemDeltaToWorldTiles_quarterTurn_rotatesAsExpected()
    {
        var a = (float)(Math.PI * 0.5);
        WeaponAssemblyLayout.RotateItemDeltaToWorldTiles(1f, 0f, a, out var wx, out var wy);
        Assert.That(wx, Is.EqualTo(0f).Within(1e-5f));
        Assert.That(wy, Is.EqualTo(1f).Within(1e-5f));
    }
}
