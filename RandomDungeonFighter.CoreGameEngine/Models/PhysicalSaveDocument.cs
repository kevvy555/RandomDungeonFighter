using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;

namespace RandomDungeonFighter.CoreGameEngine.Models;

/// <summary>One committed physical save slot. Session, world, player and item
/// records are captured together; live profile/settings files are not resume sources.</summary>
public sealed class PhysicalSaveDocument
{
    public int FormatVersion {get;set;}=1;
    public Guid GenerationId {get;set;}
    public SessionSaveDocument Session {get;set;}=new();
    public WorldSaveDocument World {get;set;}=new();
    public CharacterDto Character {get;set;}=new();
    public ItemsDocument Items {get;set;}=new();
}
