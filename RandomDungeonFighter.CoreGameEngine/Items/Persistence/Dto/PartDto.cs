namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto
{
    public sealed class PartDto
    {
        public string PartId { get; set; } = string.Empty;
        public string DefinitionId { get; set; } = string.Empty;
        public string MaterialId { get; set; } = string.Empty;

        public int MQ { get; set; }
        public int AQ { get; set; }

        /// <summary>Physical width in metres. Defaults to 1.0 for saves created before Phase 2.</summary>
        public double Width { get; set; } = 1.0;
        /// <summary>Physical height in metres. Defaults to 1.0 for saves created before Phase 2.</summary>
        public double Height { get; set; } = 1.0;
        /// <summary>Physical depth in metres. Defaults to 1.0 for saves created before Phase 2.</summary>
        public double Depth { get; set; } = 1.0;

        public TransformDto Transform { get; set; } = new();
        public DurabilityDto Durability { get; set; } = new();
        public InstabilityDto Instability { get; set; } = new();

        public CompartmentDto? Compartment { get; set; }
    }
}
