namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto
{
    /// <summary>
    /// Serialisable DTO for <see cref="WorldObjects.ResourceChunkEntity"/>.
    /// Stored in world state (CelestialBodyState) and character inventory.
    /// </summary>
    public sealed class ResourceChunkEntityDto
    {
        public string Id { get; set; } = string.Empty;

        public RandomDungeonFighter.CoreGameEngine.Models.SpatialCoordinateDto? Position { get; set; }
        // Legacy raw coordinates retained for older saves
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }

        // Dimensions
        public double Width { get; set; }
        public double Height { get; set; }
        public double Depth { get; set; }

        // Material
        public string MaterialId { get; set; } = string.Empty;
        public double Purity { get; set; }
        public double Yield { get; set; }
        public RandomDungeonFighter.CoreGameEngine.Items.Processing.Records.MaterialProcessingState? ProcessingState { get; set; }
    }
}
