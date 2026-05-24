namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto
{
    /// <summary>
    /// Serialisable DTO for <see cref="WorldObjects.ResourceChunkEntity"/>.
    /// Stored in world state (CelestialBodyState) and character inventory.
    /// </summary>
    public sealed class ResourceChunkEntityDto
    {
        public string Id { get; set; } = string.Empty;

        // Position (serialised as raw floats; SpatialCoordinate rebuilt on load)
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

        /// <summary>False when picked up or destroyed. Defaults to true for legacy saves.</summary>
        public bool IsActive { get; set; } = true;
    }
}
