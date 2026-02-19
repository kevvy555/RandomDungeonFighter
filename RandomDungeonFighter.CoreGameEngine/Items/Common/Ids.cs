using System;

namespace RandomDungeonFighter.CoreGameEngine.Items.Common
{
    public readonly record struct EntityId(Guid Value)
    {
        public static EntityId New() => new(Guid.NewGuid());
        public override string ToString() => Value.ToString("D");
    }

    public readonly record struct DefinitionId(string Value)
    {
        public override string ToString() => Value;
    }

    public readonly record struct SchemaVersion(int Value);
    public readonly record struct DefinitionVersion(string Value);
}
