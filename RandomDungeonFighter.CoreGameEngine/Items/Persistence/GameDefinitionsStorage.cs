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

        /// <summary>
        /// Loads definitions.json if present. Missing file returns an empty document.
        /// </summary>
        /// <remarks>
        /// When material density units or seed content change in code, delete or hand-edit
        /// definitions.json so persisted data matches the new SI kg/m3 contract (no migration layer).
        /// </remarks>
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
