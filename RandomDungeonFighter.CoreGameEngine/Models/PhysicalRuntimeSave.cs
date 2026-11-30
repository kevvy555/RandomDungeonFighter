using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Models;

public sealed class PhysicalRuntimeSave
{
    public ulong CombatRandomState {get;set;}
    public ulong RewardRandomState {get;set;}
    public float PlayerCooldown {get;set;}
    public List<PhysicalSwingSave> Swings {get;set;}=new();
    public PhysicalKickSave? Kick {get;set;}
    public PhysicalNodSave? Nod {get;set;}
    public PhysicalAiSave? Ai {get;set;}
    public List<PhysicalAiSave> InactiveAi {get;set;}=new();
    public Dictionary<Guid,long> ScrapCleanupDays {get;set;}=new();
}

public sealed class PhysicalSwingSave
{
    public Guid AttackerId {get;set;}
    public Guid BodyId {get;set;}
    public Guid? WeaponId {get;set;}
    public Guid ActionId {get;set;}
    public float X {get;set;}
    public float Y {get;set;}
    public float Z {get;set;}
    public float Duration {get;set;}
    public float ImpactFraction {get;set;}
    public float Elapsed {get;set;}
    public bool ImpactConsumed {get;set;}
    public int? GripStyle {get;set;}
    public List<Guid> Hands {get;set;}=new();
}

public sealed record PhysicalKickSave(Guid Creature,Guid Body,int Side,float Elapsed);
public sealed record PhysicalNodSave(Guid Creature,Guid Body,float Elapsed);

public sealed class PhysicalAiSave
{
    public Guid BodyId {get;set;}
    public ulong RandomState {get;set;}
    public float Accumulator {get;set;}
    public List<PhysicalBrainSave> Brains {get;set;}=new();
}

public sealed class PhysicalBrainSave
{
    public Guid ActorId {get;set;}
    public SpatialCoordinate? LastKnown {get;set;}
    public VoxelAddress[]? Path {get;set;}
    public int Next {get;set;}
    public float Repath {get;set;}
    public float Wander {get;set;}
    public float BlockedTime {get;set;}
}
