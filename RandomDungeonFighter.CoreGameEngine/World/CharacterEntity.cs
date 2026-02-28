using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.World;

/// <summary>
/// Lightweight simulation entity — wraps an <see cref="EntityId"/> with spatial state
/// for in-world presence. This is NOT the <see cref="Models.Character"/> data model;
/// use <see cref="WorldAdapter"/> to create one from a Character.
/// </summary>
public sealed class CharacterEntity
{
    public EntityId Id { get; }
    public float X { get; set; }
    public float Y { get; set; }
    public float CollisionRadius { get; set; } = 0.35f;

    public CharacterEntity(EntityId id, float x, float y)
    {
        Id = id;
        X = x;
        Y = y;
    }
}
