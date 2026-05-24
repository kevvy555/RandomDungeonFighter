using RandomDungeonFighter.CoreGameEngine.Gameplay.Mappers;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Mappers;

[TestFixture]
public sealed class PlacedObjectMapperTest
{
    [Test]
    public void Serialize_and_deserialize_round_trip_preserves_fields()
    {
        var objectId = Guid.NewGuid();
        var placed = new PlacedObject
        {
            ObjectId = objectId,
            Category = PlacedObjectCategory.Item,
            Location = PlacedLocationContext.Dungeon,
            Position = new LocalPosition(12.5f, 7.25f, 0f),
            DepthLevel = 2,
            DungeonIndex = 1,
            Mass = 3.5f,
            VisualScale = 1.2f,
            DisplayName = "Iron chunk",
            IsActive = true,
            IsScrap = false,
            IsDeferredContent = true,
            GameSecondsCreated = 500.0,
            PhysicalLifecycleState = LifecycleState.Active,
            MaterialId = new DefinitionId("mat_iron"),
            PartType = "chunk",
            SpeciesId = new DefinitionId("species_none"),
            LinkedItemId = EntityId.New(),
            LinkedContainerId = EntityId.New(),
        };

        var dto = PlacedObjectMapper.Serialize(placed);
        var restored = PlacedObjectMapper.Deserialize(dto);

        Assert.Multiple(() =>
        {
            Assert.That(restored.ObjectId, Is.EqualTo(objectId));
            Assert.That(restored.Category, Is.EqualTo(PlacedObjectCategory.Item));
            Assert.That(restored.Position.X, Is.EqualTo(12.5f).Within(1e-5f));
            Assert.That(restored.DepthLevel, Is.EqualTo(2));
            Assert.That(restored.DisplayName, Is.EqualTo("Iron chunk"));
            Assert.That(restored.IsDeferredContent, Is.True);
            Assert.That(restored.MaterialId.Value, Is.EqualTo("mat_iron"));
            Assert.That(dto.LinkedItemId, Is.EqualTo(placed.LinkedItemId.Value));
        });
    }

    [Test]
    public void Serialize_null_placed_throws()
    {
        Assert.Throws<ArgumentNullException>(() => PlacedObjectMapper.Serialize(null!));
    }
}
