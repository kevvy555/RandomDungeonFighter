using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto
{
    public sealed class SessionDto
    {
        public int SchemaVersion { get; set; }
        public string DefinitionVersion { get; set; } = string.Empty;

        public string SessionId { get; set; } = string.Empty;
        public long Tick { get; set; }

        public List<string> CharacterIds { get; set; } = new();
        public List<string> ItemIds { get; set; } = new();
    }
}
