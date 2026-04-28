using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;

namespace RandomDungeonFighter.CoreGameEngine.Creatures.Persistance.Dto
{
    public sealed class InventoryDto
    {
        public List<string> ItemIds { get; set; } = new();
        public List<MaterialStackDto> Materials { get; set; } = new();
        public List<ResourceChunkEntityDto> ResourceChunks { get; set; } = new();
    }
}
