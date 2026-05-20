using System;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Items.Utilities;

[TestFixture]
public sealed class ItemPartFlatSpritePathResolverTest
{
    private static IDefinitionStore CreateStubDefinitionStore() =>
        new StubDefinitionStore(new StubPartDefinitionService(), new StubMaterialDefinitionService());

    [Test]
    public void ResolveStructuralMaterialSpriteAssetPath_Iron_ReturnsStructuralIronPath()
    {
        var defs = CreateStubDefinitionStore();
        var partId = Guid.Parse("a1000000-0000-0000-0000-000000000001");
        var path = ItemPartFlatSpritePathResolver.ResolveStructuralMaterialSpriteAssetPath("mat_iron", partId, defs);
        Assert.That(path, Is.EqualTo("Images/Items/Parts/Structural/Iron"));
    }

    [Test]
    public void ResolveStructuralMaterialSpriteAssetPath_Gold_IsDeterministicForPartAndMaterial()
    {
        var defs = CreateStubDefinitionStore();
        var partId = Guid.Parse("b2000000-0000-0000-0000-000000000002");
        var a = ItemPartFlatSpritePathResolver.ResolveStructuralMaterialSpriteAssetPath("mat_gold_ingot", partId, defs);
        var b = ItemPartFlatSpritePathResolver.ResolveStructuralMaterialSpriteAssetPath("mat_gold_ingot", partId, defs);
        Assert.That(b, Is.EqualTo(a));
        Assert.That(a, Does.StartWith("Images/Items/Parts/Structural/Gold"));
    }

    [Test]
    public void ResolveSpriteAssetPath_StructuralPrefersMaterialOverPartDefaultSprite()
    {
        var defs = CreateStubDefinitionStore();
        var partDef = new PartDef(
            Id: new DefinitionId("armour_test"),
            DisplayName: "Test chest",
            Category: PartCategory.Structural,
            DefaultWidth: 0.5,
            DefaultHeight: 0.5,
            DefaultDepth: 0.1,
            Anchors: Array.Empty<AnchorDef>(),
            Effects: Array.Empty<EffectBinding>(),
            DefaultSprite: new SpriteRef("Images/Items/Parts/Structural/WrongPartSprite"));

        var partInst = new ItemPartComponent(
            new EntityId(Guid.Parse("c3000000-0000-0000-0000-000000000003")),
            partDef.Id,
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0.5,
            height: 0.5,
            depth: 0.1);

        var path = ItemPartFlatSpritePathResolver.ResolveSpriteAssetPath(partDef, partInst, defs);
        Assert.That(path, Is.EqualTo("Images/Items/Parts/Structural/Iron"));
    }

    [Test]
    public void ResolveSpriteAssetPath_FinishingUsesDefaultSpriteWhenNoVariants()
    {
        var defs = CreateStubDefinitionStore();
        var partDef = new PartDef(
            Id: new DefinitionId("finish_test"),
            DisplayName: "Test blade",
            Category: PartCategory.Finishing,
            DefaultWidth: 0.3,
            DefaultHeight: 0.8,
            DefaultDepth: 0.05,
            Anchors: Array.Empty<AnchorDef>(),
            Effects: Array.Empty<EffectBinding>(),
            DefaultSprite: new SpriteRef("Images/Items/Parts/Finishing/CustomBlade"));

        var partInst = new ItemPartComponent(
            new EntityId(Guid.Parse("d4000000-0000-0000-0000-000000000004")),
            partDef.Id,
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0.3,
            height: 0.8,
            depth: 0.05);

        var path = ItemPartFlatSpritePathResolver.ResolveSpriteAssetPath(partDef, partInst, defs);
        Assert.That(path, Is.EqualTo("Images/Items/Parts/Finishing/CustomBlade"));
    }

    [Test]
    public void ResolveSpriteAssetPath_FinishingUsesVisualVariantDeterministically()
    {
        var variants = new[]
        {
            new SpriteRef("Images/Items/Parts/Finishing/SwordBlade1"),
            new SpriteRef("Images/Items/Parts/Finishing/SwordBlade2"),
            new SpriteRef("Images/Items/Parts/Finishing/SwordBlade3"),
        };
        var partDef = new PartDef(
            Id: new DefinitionId("finish_test_variants"),
            DisplayName: "Variant blade",
            Category: PartCategory.Finishing,
            DefaultWidth: 0.3,
            DefaultHeight: 0.8,
            DefaultDepth: 0.05,
            Anchors: Array.Empty<AnchorDef>(),
            Effects: Array.Empty<EffectBinding>(),
            DefaultSprite: new SpriteRef("Images/Items/Parts/Finishing/SwordBlade9"),
            VisualVariants: variants);

        var partId = Guid.Parse("aabbccdd-1111-2222-3333-444455556666");
        var partInst = new ItemPartComponent(
            new EntityId(partId),
            partDef.Id,
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0.3,
            height: 0.8,
            depth: 0.05);

        var a = ItemPartFlatSpritePathResolver.ResolveSpriteAssetPath(partDef, partInst, defs: null);
        var b = ItemPartFlatSpritePathResolver.ResolveSpriteAssetPath(partDef, partInst, defs: null);
        Assert.That(b, Is.EqualTo(a));
        Assert.That(a, Is.Not.Null.And.Not.Empty);
        Assert.That(variants.Any(v => v.AssetPath == a), Is.True);
        Assert.That(a, Is.Not.EqualTo("Images/Items/Parts/Finishing/SwordBlade9"));
    }

    [Test]
    public void ResolveSpriteAssetPath_StructuralUnknownMaterialFallsBackToDefaultSprite()
    {
        var defs = CreateStubDefinitionStore();
        var partDef = new PartDef(
            Id: new DefinitionId("struct_unknown_mat"),
            DisplayName: "Odd",
            Category: PartCategory.Structural,
            DefaultWidth: 1,
            DefaultHeight: 1,
            DefaultDepth: 1,
            Anchors: Array.Empty<AnchorDef>(),
            Effects: Array.Empty<EffectBinding>(),
            DefaultSprite: new SpriteRef("Images/Items/Parts/Structural/FallbackTex"));

        var partInst = new ItemPartComponent(
            new EntityId(Guid.Parse("e5000000-0000-0000-0000-000000000005")),
            partDef.Id,
            new DefinitionId("mat_not_in_stub_xyz"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 1,
            height: 1,
            depth: 1);

        var path = ItemPartFlatSpritePathResolver.ResolveSpriteAssetPath(partDef, partInst, defs);
        Assert.That(path, Is.EqualTo("Images/Items/Parts/Structural/FallbackTex"));
    }

    [Test]
    public void ResolveStructuralMaterialSpriteAssetPath_NullDefs_ReturnsNull()
    {
        var path = ItemPartFlatSpritePathResolver.ResolveStructuralMaterialSpriteAssetPath(
            "mat_iron",
            Guid.Parse("f6000000-0000-0000-0000-000000000006"),
            defs: null);
        Assert.That(path, Is.Null);
    }
}
