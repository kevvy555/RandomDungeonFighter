namespace RandomDungeonFighter.CoreGameEngine.Models;

public sealed class PhysicalRuntimeSave
{
    public ulong CombatRandomState {get;set;}
    public ulong RewardRandomState {get;set;}
    public float PlayerCooldown {get;set;}
    public List<PhysicalSwingSave> Swings {get;set;}=new();
    public PhysicalKickSave? Kick {get;set;}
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
