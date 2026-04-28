namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto
{
    public sealed class ConnectionDto
    {
        public string ParentPartId { get; set; } = string.Empty;
        public string ChildPartId { get; set; } = string.Empty;

        public string AnchorKind { get; set; } = "Major";
        public string? AnchorSlotId { get; set; }
    }
}
