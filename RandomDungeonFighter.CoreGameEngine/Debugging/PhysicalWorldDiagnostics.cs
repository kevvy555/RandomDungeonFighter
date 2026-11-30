using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Debugging;

public sealed record PhysicalDiagnosticActor(EntityId Id,SpatialCoordinate Position,float Radius,
    bool IsCorpse,bool? CanSeePlayer,string CombatStatus);
public sealed record PhysicalDiagnosticSnapshot(SpatialCoordinate Player,float PlayerRadius,
    IReadOnlyList<PhysicalDiagnosticActor> Actors,IReadOnlyList<PhysicalDoorPanel> Doors,
    IReadOnlyList<VoxelAddress> BlockingStacks);

/// <summary>Bounded read-only view of the actual physical collision and AI rules.
/// No simulated actor or independently computed vision approximation.</summary>
public static class PhysicalWorldDiagnostics
{
    public static PhysicalDiagnosticSnapshot Capture(GameSessionController controller,WorldVolumeQueries world,bool includeVision)
    {
        var view=controller.GetPhysicalPlayerView();
        var actors=new List<PhysicalDiagnosticActor>();
        var doors=new List<PhysicalDoorPanel>();
        var stacks=new List<VoxelAddress>();
        if(view.Context==PhysicalMovementContext.Underground&&controller.CurrentDigState is { } body)
        {
            const float range=24;
            float Distance(SpatialCoordinate p)=>PhysicalSight.Difference(p,view.Position,world.SegmentSize).LengthSquared();
            var nav=new PhysicalMonsterNavigation(world,body,injuries:controller.GetInjuryModifiers);
            foreach(var m in body.Monsters.Concat(body.DeadMonsters)
                .Where(m=>m.UsesPhysicalPosition&&m.IsActive&&m.Position.IsValid&&Distance(m.Position)<=range*range)
                .OrderBy(m=>Distance(m.Position)).ThenBy(m=>m.Id.Value).Take(64))
            {
                var corpse=m.IsDead||m.State!=MonsterState.Alive;
                var radius=corpse?CollisionService.CorpseCollisionRadius:PhysicalActorCollision.Radius(m.CollisionRadius);
                bool? see=includeVision&&!corpse?nav.CanSee(m,view.Position):null;
                var status=corpse?"Corpse":$"{m.Behavior} | {m.Tier}\nHP {m.Health:F1}/{m.MaxHealth:F1} | Stamina {m.StaminaCurrent:F1}\nSwing {m.SwingTimer:F2}s | Cooldown {m.AttackCooldownRemaining:F2}s";
                actors.Add(new(m.Id,m.Position,radius,corpse,see,status));
            }
            foreach(var panel in body.Doors.AllDoors.Where(d=>d.IsAlive)
                .Select(d=>PhysicalDoorPanel.FromDoor(d,world.SegmentSize))
                .Where(p=>Distance(p.Hinge)<=(range+p.Width)*(range+p.Width))
                .OrderBy(p=>Distance(p.Hinge)).Take(64))
                doors.Add(panel);
            stacks.AddRange(PhysicalCorpseStacks.BlockingCells(body,world.SegmentSize)
                .Where(c=>Distance(c.Center)<=range*range).OrderBy(c=>Distance(c.Center)).Take(64));
        }
        return new(view.Position,controller.PhysicalCollisionRadius,actors,doors,stacks);
    }
}
