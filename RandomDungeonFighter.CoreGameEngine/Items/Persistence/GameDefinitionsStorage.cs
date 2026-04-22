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

        public GameDefinitionsDocument Load()
        {
            if (!File.Exists(_filePath))
                return new GameDefinitionsDocument();

            var json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<GameDefinitionsDocument>(json, Options)
                   ?? new GameDefinitionsDocument();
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
