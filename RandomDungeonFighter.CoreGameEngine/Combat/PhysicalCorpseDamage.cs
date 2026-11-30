using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>Restore the documented 50 HP corpse-destruction threshold independently of living blood.</summary>
public static class PhysicalCorpseDamage
{
    public static void Apply(CreatureEntity creature,double damage)
    {
        if(!creature.IsCorpseAttackable||creature.DeathState is not { } death||!double.IsFinite(damage)||damage<=0)return;
        death.HitCount++;
        death.CorpseIntegrity=Math.Max(0,death.CorpseIntegrity-damage);
        if(death.CorpseIntegrity<=0)creature.IsActive=false;
    }
}
