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

    [JsonConverter(typeof(DefinitionIdJsonConverter))]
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

    /// <summary>
    /// Serializes <see cref="DefinitionId"/> as a plain string for JSON compatibility.
    /// </summary>
    public sealed class DefinitionIdJsonConverter : JsonConverter<DefinitionId>
    {
        public override DefinitionId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            return new DefinitionId(reader.GetString() ?? string.Empty);
        }

        public override void Write(Utf8JsonWriter writer, DefinitionId value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.Value);
        }
    }
}
