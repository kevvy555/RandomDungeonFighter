using System;

namespace RandomDungeonFighter.CoreGameEngine.WorldObjects;

public abstract class WorldObjectBase
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string ObjectType { get; set; } = "";
    public string ImageSource { get; set; } = "";

    public float X { get; set; }
    public float Y { get; set; }
    public float Z { get; set; }

    public float Rotation { get; set; }
    public float Scale { get; set; } = 1f;

    public float Width { get; set; }
    public float Height { get; set; }
    public float Depth { get; set; }
    public float CollisionRadius { get; set; }

    public float Health { get; set; }
    public float MaxHealth { get; set; }
    public float Durability { get; set; }
    public float MaxDurability { get; set; }
    public bool IsDestructible { get; set; }

    public bool IsActive { get; set; } = true;
    public bool IsVisible { get; set; } = true;
}
