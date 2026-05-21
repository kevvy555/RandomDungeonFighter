using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Items.Utilities;

[TestFixture]
public sealed class ItemPartFlatSpritePathResolverKeyTest
{
    [Test]
    public void ResolveDungeonKeySpritePath_UsesKeyGraphicTag()
    {
        var path = ItemPartFlatSpritePathResolver.ResolveDungeonKeySpritePath(["KeyGraphic:2"]);
        Assert.That(path, Is.EqualTo("Images/Dungeon/Items/Keys/Key3"));
    }

    [Test]
    public void ResolveSpriteAssetPath_KeyPart_UsesTagPath()
    {
        var partDef = new PartDef(
            new DefinitionId("key"),
            "Key",
            PartCategory.Finishing,
            0.02,
            0.03,
            0.005,
            [],
            [],
            DefaultSprite: null);
        var part = new ItemPartComponent(
            EntityId.New(),
            new DefinitionId("key"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            0.02, 0.03, 0.005);

        var path = ItemPartFlatSpritePathResolver.ResolveSpriteAssetPath(
            partDef, part, defs: null, itemTags: ["key", "KeyGraphic:1"]);

        Assert.That(path, Is.EqualTo("Images/Dungeon/Items/Keys/Key2"));
    }
}
