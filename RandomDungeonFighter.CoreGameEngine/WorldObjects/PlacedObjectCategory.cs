namespace RandomDungeonFighter.CoreGameEngine.WorldObjects;

/// <summary>
/// Categorises the type of object represented by a <see cref="PlacedObject"/>.
/// Flags allow a single object to belong to multiple categories (e.g., a wearable container).
/// </summary>
[System.Flags]
public enum PlacedObjectCategory
{
    None      = 0,
    Material  = 1 << 0,
    BodyPart  = 1 << 1,
    Item      = 1 << 2,
    Container = 1 << 3,
    Debris    = 1 << 4
}
