namespace RandomDungeonFighter.CoreGameEngine.Creatures.Persistence.Dto;

/// <summary>
/// Persisted severed body part held in character inventory.
/// </summary>
public sealed class HeldBodyPartDto
{
    public string ObjectId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public int PartType { get; set; }
    public string SpeciesId { get; set; } = string.Empty;
    public string PrimaryMaterialId { get; set; } = string.Empty;
    public double SurfaceHardness { get; set; }
    public double PickupMassKg { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
    public double Depth { get; set; }
}
