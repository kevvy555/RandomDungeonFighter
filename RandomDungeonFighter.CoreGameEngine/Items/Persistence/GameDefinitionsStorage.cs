using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Models;

namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence
{
    public sealed class GameDefinitionsStorage
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            AllowTrailingCommas = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Converters =
            {
                new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)
            }
        };

        private readonly string _filePath;

        public GameDefinitionsStorage(string filePath)
        {
            _filePath = filePath;
        }

        public GameDefinitionsDocument Load(bool requireValidDocument = false)
        {
            if (!File.Exists(_filePath))
                return new GameDefinitionsDocument();

            var json = File.ReadAllText(_filePath);
            if(requireValidDocument)
            {
                using var parsed=JsonDocument.Parse(json,new JsonDocumentOptions
                {
                    AllowTrailingCommas=true,CommentHandling=JsonCommentHandling.Skip
                });
                var root=parsed.RootElement;
                if(root.ValueKind!=JsonValueKind.Object||
                    new[]{"materials","recipes","stations"}.Any(key=>!root.TryGetProperty(key,out var array)||array.ValueKind!=JsonValueKind.Array))
                    throw new InvalidDataException("Definitions document must contain materials, recipes and stations arrays.");
            }
            var result=JsonSerializer.Deserialize<GameDefinitionsDocument>(json,Options);
            return result??(requireValidDocument?throw new InvalidDataException("Definitions document is null."):new GameDefinitionsDocument());
        }

        public void Save(GameDefinitionsDocument doc)
        {
            var json = JsonSerializer.Serialize(doc, Options);
            AtomicFileWriter.WriteAllTextAtomic(_filePath, json);
        }

        public static string GetDefaultPath()
            => Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "RandomDungeonFighter",
                "definitions.json");
    }
}
