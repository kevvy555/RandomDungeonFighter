using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RandomDungeonFighter.CoreGameEngine.Items.Common
{
    [JsonConverter(typeof(EntityIdJsonConverter))]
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

    /// <summary>
    /// Serializes <see cref="EntityId"/> as a plain GUID string for JSON compatibility.
    /// </summary>
    public sealed class EntityIdJsonConverter : JsonConverter<EntityId>
    {
        public override EntityId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var guid = reader.GetGuid();
            return new EntityId(guid);
        }

        public override void Write(Utf8JsonWriter writer, EntityId value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.Value);
        }
    }
}
