using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Sound;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Animation.Clips;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Facade;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>Owns accepted actions and their single impact in the physical session.</summary>
public sealed class PhysicalCombatSession(IDefinitionStore definitions,IDerivedStatsService derived,
    ISpeciesDefinitionService species,ItemStorageService items,CombatService combat,PhysicalAnatomyCalibration? calibration=null)
{
    private sealed record Swing(CreatureEntity Attacker,Guid BodyId,EntityId? WeaponId,
        Vector3 Direction,PhysicalSwingTimeline Timeline,EquippedGripAssessment? Grip);
    private readonly Dictionary<EntityId,Swing> _swings=new();
    private readonly GripAssessmentService _grips=new(resolveWeaponMass:item=>derived.ComputeItem(item,null,definitions).TotalMass);
    private readonly PhysicalCreaturePoses _poses=new(species,items.GetItem,calibration);
    private readonly CombatAttackBuilder _builder=new(new CombatContactPartSelector(),derived);
    private readonly MiningDamageService _damage=new(definitions,derived);
    private readonly IMiningSwingOrchestrator _weaponImpact=ItemSystemFacadeFactory.CreateMiningOrchestrator(definitions,derived);
    private readonly PhysicalEnvironmentImpact _environment=new(definitions,derived,items);
    private PhysicalRandom _random=new(0);
    private Vector3? _request;
    private int? _kickRequest;
    private bool _nodRequest;
    private (EntityId Creature,Guid Body,float Elapsed)? _nod;
    private (EntityId Creature,Guid Body,int Side,float Elapsed)? _kick;
    private readonly List<PhysicalSoundCue> _soundCues=new();
    private readonly List<PhysicalCombatFeedback> _feedback=new();
    public IReadOnlyList<PhysicalCombatFeedback> DrainFeedback()
    {
        if(_feedback.Count==0)return Array.Empty<PhysicalCombatFeedback>();
        var result=_feedback.ToArray();_feedback.Clear();return result;
    }
    public IReadOnlyList<PhysicalSoundCue> DrainSoundCues()
    {
        if(_soundCues.Count==0)return Array.Empty<PhysicalSoundCue>();
        var result=_soundCues.ToArray();_soundCues.Clear();return result;
    }
    private float _playerCooldown;
    public PhysicalAnatomyCalibration? AnatomyCalibration=>calibration;
    public float PlayerCooldown=>_playerCooldown;
    public string LastAction {get;private set;}=string.Empty;
    public PhysicalRigSnapshot? GetPose(EntityId id)=>_poses.Get(id);
    public WalkTuning WalkTuning=>_poses.Tuning;
    public float GetStrideMultiplier(EntityId id)=>_poses.StrideMultiplier(id);

    public void Reset(int seed)
    {
        _swings.Clear();_poses.Clear();_soundCues.Clear();_feedback.Clear();_request=null;_kickRequest=null;_kick=null;_nodRequest=false;_nod=null;_playerCooldown=0;_random=new(unchecked((ulong)seed));LastAction=string.Empty;
    }

    public PhysicalRuntimeSave CaptureRuntime()=>new()
    {
        CombatRandomState=_random.State,PlayerCooldown=_playerCooldown,
        Swings=_swings.Values.Where(s=>!s.Timeline.IsComplete&&IsSwingValid(s)).Select(s=>new PhysicalSwingSave
        {
            AttackerId=s.Attacker.Id.Value,BodyId=s.BodyId,WeaponId=s.WeaponId?.Value,ActionId=s.Timeline.ActionId,
            X=s.Direction.X,Y=s.Direction.Y,Z=s.Direction.Z,Duration=s.Timeline.Duration,
            ImpactFraction=s.Timeline.ImpactFraction,Elapsed=s.Timeline.Elapsed,ImpactConsumed=s.Timeline.ImpactConsumed,
            GripStyle=s.Grip is { } grip?(int)grip.Style:null,
            Hands=s.Grip?.ParticipatingHandIds.Select(id=>id.Value).ToList()??new()
        }).ToList(),
        Kick=_kick is { } k?new(k.Creature.Value,k.Body,k.Side,k.Elapsed):null,
        Nod=_nod is { } n?new(n.Creature.Value,n.Body,n.Elapsed):null
    };

    public void RestoreRuntime(PhysicalRuntimeSave state,GameSession session,Character? player)
    {
        _random=new(state.CombatRandomState);
        _playerCooldown=state.PlayerCooldown;
        foreach(var saved in state.Swings)
        {
            if(!session.SphereDigStates.TryGetValue(saved.BodyId,out var body))continue;
            CreatureEntity? actor=player?.Id.Value==saved.AttackerId?player:
                body.Monsters.FirstOrDefault(m=>m.Id.Value==saved.AttackerId);
            if(actor is null)continue;
            var weapon=saved.WeaponId is { } id?new EntityId(id):(EntityId?)null;
            var grip=saved.GripStyle is { } style?new EquippedGripAssessment((GripStyle)style,
                saved.Hands.Select(h=>new EntityId(h)).ToArray()):null;
            var timeline=PhysicalSwingTimeline.Restore(saved.ActionId,saved.Duration,saved.ImpactFraction,saved.Elapsed,saved.ImpactConsumed);
            var swing=new Swing(actor,saved.BodyId,weapon,new Vector3(saved.X,saved.Y,saved.Z),timeline,grip);
            if(!IsSwingValid(swing))continue;
            _swings.Add(actor.Id,swing);
            if(actor is MonsterInstance m){m.SwingDuration=timeline.Duration;m.SwingTimer=timeline.Duration-timeline.Elapsed;}
        }
        if(state.Kick is { } kick&&player?.Id.Value==kick.Creature&&CanKick(player,kick.Side))
            _kick=(player.Id,kick.Body,kick.Side,kick.Elapsed);
        if(state.Nod is { } nod&&player?.Id.Value==nod.Creature&&CanNod(player))
            _nod=(player.Id,nod.Body,nod.Elapsed);
    }

    public void RequestPlayerAttack(Vector3 direction)
    {
        if(float.IsFinite(direction.LengthSquared())&&direction.LengthSquared()>.00001f)
            _request=Vector3.Normalize(direction);
    }

    public void RequestPlayerKick(int side)
    {
        if(side is 0 or 1)_kickRequest=side;
    }

    private EquippedGripAssessment? AssessGrip(CreatureEntity creature,EntityId? weapon) =>
        weapon.HasValue?_grips.AssessEquipped(creature,items.GetItem):_grips.AssessUnarmed(creature);

    private bool IsSwingValid(Swing swing)
    {
        if(swing.Attacker.IsDead||!swing.Attacker.IsActive)return false;
        if(swing.WeaponId is { } id&&(swing.Attacker.MainHandItemId!=id||
            items.GetItem(id) is not {LifecycleState:not ItemLifecycleState.Broken,PhysicalLifecycleState:not Items.LifecycleState.Destroyed}))return false;
        return GripAssessmentService.Matches(swing.Grip,AssessGrip(swing.Attacker,swing.WeaponId));
    }

    public void RequestPlayerNod()=>_nodRequest=true;

    private static bool CanNod(CreatureEntity creature)=>creature.BodyParts.Any(p=>
        p.PartType==Physical.Components.BodyPartType.Head&&!p.IsSevered);

    private static bool CanKick(CreatureEntity creature,int side)
    {
        var layout=CreatureRigLayout.Build(creature.BodyParts);
        var detached=layout.GetDetachedPartIds();
        return layout.Parts.Any(p=>p.Part.PartType==Physical.Components.BodyPartType.UpperLeg&&
            p.PoseIndex==side&&!detached.Contains(p.Part.ComponentId));
    }

    public void Advance(GameSessionController controller,Character? player,
        IReadOnlyList<MonsterInstance> attackers,float seconds,double gameSeconds)
    {
        var view=controller.GetPhysicalPlayerView();
        var body=controller.CurrentDigState;
        _playerCooldown=Math.Max(0,_playerCooldown-seconds);
        foreach(var pair in _swings.ToArray())
            if(view.Context==PhysicalMovementContext.Space||pair.Value.BodyId!=view.BodyId||!IsSwingValid(pair.Value))
            {
                pair.Value.Timeline.Cancel();
                if(pair.Value.Attacker is MonsterInstance invalid)invalid.SwingTimer=0;
                _swings.Remove(pair.Key);
            }
        if(player is {IsDead:false}&&body is not null&&view.BodyId is { } bodyId&&view.Context!=PhysicalMovementContext.Space)
        {
            if(_request is { } aim&&_playerCooldown<=0&&!_swings.ContainsKey(player.Id))
                BeginPlayer(player,bodyId,aim,controller.GetInjuryModifiers(player));
            if(_kickRequest is { } side&&CanKick(player,side)&&_kick is null)
                _kick=(player.Id,bodyId,side,0);
            if(_nodRequest&&_nod is null&&CanNod(player))_nod=(player.Id,bodyId,0);
            foreach(var monster in attackers)
                if(!_swings.ContainsKey(monster.Id)&&!monster.IsDead)
                    BeginMonster(monster,bodyId,view.Position,controller.Session.Config.SegmentSizeTiles,controller.GetInjuryModifiers(monster));
        }
        _request=null;_kickRequest=null;_nodRequest=false;
        AdvanceNod(player,view,seconds);
        if(_kick is { } kick)
        {
            if(player is null||player.IsDead||view.Context==PhysicalMovementContext.Space||kick.Creature!=player.Id||kick.Body!=view.BodyId||
                !CanKick(player,kick.Side)||kick.Elapsed+seconds>=LegKickClipFactory.DurationSeconds)
                _kick=null;
            else _kick=(kick.Creature,kick.Body,kick.Side,kick.Elapsed+seconds);
        }
        var impacts=new List<Swing>();
        foreach(var swing in _swings.Values.OrderBy(s=>s.Attacker.Id.Value))
        {
            if(swing.Timeline.Advance(seconds))impacts.Add(swing);
            if(swing.Attacker is MonsterInstance m)m.SwingTimer=Math.Max(0,swing.Timeline.Duration-swing.Timeline.Elapsed);
        }
        var progress=player is not null&&_swings.TryGetValue(player.Id,out var action)?action.Timeline.Progress:(float?)null;
        var impactActors=impacts.Select(s=>s.Attacker.Id).ToHashSet();
        // Long frames may cross the impact phase. Sample its exact pose once
        // for shared contact and presentation without rewinding gameplay time.
        var actionPoses=_swings.ToDictionary(p=>p.Key,p=>new PhysicalActionPose(
            impactActors.Contains(p.Key)?p.Value.Timeline.ImpactFraction:p.Value.Timeline.Progress,p.Value.Grip)
            {Direction=p.Value.Direction,ImpactFraction=p.Value.Timeline.ImpactFraction,WeaponId=p.Value.WeaponId});
        _poses.Advance(controller,player,seconds,progress,actionPoses,
            _kick is { } activeKick?activeKick.Side:null,
            _kick is { } kickPhase?kickPhase.Elapsed/LegKickClipFactory.DurationSeconds:null,
            _nod is { } nodPhase?nodPhase.Elapsed/NodDungeonClipFactory.DurationSeconds:null);
        if(body is not null&&player is not null)
        {
            var world=new WorldVolumeQueries(controller.Session.Config.SegmentSizeTiles,controller.Session.CreateVolume);
            foreach(var swing in impacts)
                if(IsSwingValid(swing))
                    Resolve(controller,player,body,world,controller.GetPhysicalPlayerView(),swing,gameSeconds);
        }
        foreach(var id in _swings.Where(p=>p.Value.Timeline.IsComplete).Select(p=>p.Key).ToArray())
            _swings.Remove(id);
    }

    private void AdvanceNod(Character? player,PhysicalPlayerView view,float seconds)
    {
        if(_nod is not { } nod)return;
        if(player is null||player.IsDead||view.Context==PhysicalMovementContext.Space||nod.Creature!=player.Id||
           nod.Body!=view.BodyId||!CanNod(player)||nod.Elapsed+seconds>=NodDungeonClipFactory.DurationSeconds)
            _nod=null;
        else _nod=(nod.Creature,nod.Body,nod.Elapsed+seconds);
    }

    private void BeginPlayer(Character player,Guid bodyId,Vector3 aim,Injuries.StatModifierSet injury)
    {
        var weapon=player.MainHandItemId is { } id?items.GetItem(id):null;
        if(weapon is null){LastAction="Equip a weapon first.";return;}
        if(weapon.LifecycleState==ItemLifecycleState.Broken||weapon.PhysicalLifecycleState==Items.LifecycleState.Destroyed){LastAction="Weapon is broken.";return;}
        var stats=derived.ComputeItem(weapon,player,definitions);
        if(player.Strength*injury.StrengthMultiplier/Math.Max(1e-9,stats.HandlingDemand)<definitions.Limits.MinHandlingRatioToInitiateAttack)
        {LastAction="Weapon is too heavy to handle.";return;}
        if(player.StaminaCurrent<SwingStaminaCost.Compute(player,stats,derived,definitions,CombatTuning.Default))
        {LastAction="Not enough stamina.";return;}
        var grip=AssessGrip(player,weapon.ItemId);
        if(grip is null){LastAction="No usable grip.";return;}
        _playerCooldown=_damage.ComputeSwingInterval(weapon,player)/Math.Max(.05f,(float)injury.AttackSpeedMultiplier);
        var timing=SwingClipFactory.Timing(grip.Style);
        _swings[player.Id]=new(player,bodyId,weapon.ItemId,aim,
            new(Math.Min(timing.Duration/Math.Max(.05f,(float)injury.AttackSpeedMultiplier),_playerCooldown),timing.ImpactFraction),grip);
        LastAction="Swing";
        _soundCues.Add(new(GameSoundId.PlayerSwing));
    }

    private void BeginMonster(MonsterInstance m,Guid bodyId,SpatialCoordinate target,int size,Injuries.StatModifierSet injury)
    {
        var delta=PhysicalSight.Difference(target,m.Position,size);
        if(delta.LengthSquared()<.00001f||m.StaminaCurrent<MonsterAI.AttackStaminaCost)return;
        var weapon=m.MainHandItemId is { } id?items.GetItem(id):null;
        var weaponId=weapon is {LifecycleState:not ItemLifecycleState.Broken,PhysicalLifecycleState:not Items.LifecycleState.Destroyed}?weapon.ItemId:(EntityId?)null;
        var grip=AssessGrip(m,weaponId);
        if(weaponId.HasValue&&grip is null)return;
        var timing=SwingClipFactory.Timing(grip?.Style??GripStyle.OneHandMedium);
        m.StaminaCurrent-=MonsterAI.AttackStaminaCost;
        var speed=Math.Max(.05f,(float)injury.AttackSpeedMultiplier);
        m.AttackCooldownRemaining=m.AttackCooldownDuration/speed;
        m.SwingDuration=m.SwingTimer=timing.Duration/speed;
        _swings[m.Id]=new(m,bodyId,weaponId,Vector3.Normalize(delta),
            new(m.SwingDuration,timing.ImpactFraction),grip);
        _soundCues.Add(new(GameSoundId.MonsterSwing,m.Position));
    }

    private void Resolve(GameSessionController controller,Character player,CelestialBodyState body,
        WorldVolumeQueries world,PhysicalPlayerView view,Swing swing,double gameSeconds)
    {
        var attacker=swing.Attacker;
        var monster=attacker as MonsterInstance;
        var origin=monster?.Position??view.Position;
        if(monster is not null)
        {
            if(player.IsDead||view.Context!=PhysicalMovementContext.Underground)return;
            var cell=VoxelAddress.FromPosition(view.Position,world.SegmentSize);
            var level=PhysicalDungeonLevel.Resolve(body,cell,world.SegmentSize);
            if(PhysicalMonsterSimulation.ResolveTier(monster,view.Position,world.SegmentSize,level?.DungeonIndex,level?.Index)==SimulationTier.Dormant||
                new PhysicalMonsterNavigation(world,body,resolveShape:controller.ResolveMonsterClearance,calibration:controller.AnatomyCalibration).AllyBlocks(monster,view.Position))return;
        }
        var weapon=swing.WeaponId is { } id&&attacker.MainHandItemId==id?items.GetItem(id):null;
        if(swing.WeaponId.HasValue&&(weapon is null||weapon.LifecycleState==ItemLifecycleState.Broken))return;
        var roll=weapon is not null?_random.Next():0;
        // The explicit anatomical calibration is installed atomically with
        // actor clearance. Legacy sessions retain their existing reach contract.
        var useGeometry=calibration is not null&&weapon is not null;
        var candidates=Candidates(body,player,view,attacker,world.SegmentSize).ToArray();
        var physicalContact=useGeometry?ResolveWeaponContact(controller,body,world,view,swing,origin,weapon!,candidates):null;
        var built=weapon is not null?_builder.Build(weapon,attacker,definitions,roll,physicalContact?.WeaponPartId):null;
        var injury=controller.GetInjuryModifiers(attacker);
        if(weapon is not null&&built is not null&&attacker.Strength*injury.StrengthMultiplier/Math.Max(1e-9,built.DerivedStats.HandlingDemand)<definitions.Limits.MinHandlingRatioToInitiateAttack)
        {if(monster is null)LastAction="Weapon is too heavy to handle.";return;}
        var reach=(float)(built?.DerivedStats.WeaponReachTiles??monster?.AttackRange??0);
        if(monster is not null)reach=Math.Min(reach,monster.AttackRange);
        if(!useGeometry&&(!float.IsFinite(reach)||reach<=0))return;
        var contact=useGeometry?physicalContact?.Creature:
            PhysicalMeleeTargeting.FirstContact(world,body,origin,swing.Direction,reach,candidates);
        if(contact is null&&monster is null&&weapon is not null)
        {
            GameSoundId? sound;
            var tick=_random.Next();
            LastAction=useGeometry?_environment.ResolvePhysical(controller,body,world,player,weapon,origin,physicalContact,tick,gameSeconds,out sound):
                _environment.Resolve(controller,body,world,player,weapon,origin,swing.Direction,reach,tick,gameSeconds,out sound);
            if(sound is { } cue)_soundCues.Add(new(cue));
            _feedback.Add(new(LastAction,sound==GameSoundId.WeaponMiss?PhysicalFeedbackKind.Miss:PhysicalFeedbackKind.Information));
            return;
        }
        if(monster is null&&built is not null)
        {
            var cost=SwingStaminaCost.Compute(attacker,built.DerivedStats,derived,definitions,CombatTuning.Default);
            if(attacker.StaminaCurrent<cost){LastAction="Not enough stamina.";return;}
            attacker.StaminaCurrent-=cost;
        }
        if(contact is not { } hit||monster is not null&&hit.Creature!=player)
        {
            _soundCues.Add(new(GameSoundId.WeaponMiss,monster?.Position));
            _feedback.Add(new("Miss!",PhysicalFeedbackKind.Miss,monster?.Position));return;
        }
        if(!hit.Creature.IsDead&&_random.NextDouble()>Math.Clamp((HitChanceCalculator.Compute(attacker.Strength*injury.StrengthMultiplier,
            attacker.Dexterity,hit.Creature.Dexterity,attacker.BloodStrengthMultiplier,built?.DerivedStats.HandlingDemand??0)-hit.Part.AimedStrikePenalty)*injury.AccuracyMultiplier,.05,.95))
        {if(monster is null)LastAction="Miss";_soundCues.Add(new(GameSoundId.WeaponMiss,monster?.Position));_feedback.Add(new("Miss!",PhysicalFeedbackKind.Miss,hit.Position));return;}
        var attack=built?.Attack??new AttackDefinition{RawDamage=attacker.BaseDamage*attacker.BloodStrengthMultiplier,
            StrikeIntensity=attacker.BloodStrengthMultiplier,WeaponSurfaceHardness=attacker.SurfaceHardness,WeaponType=WeaponType.Blunt};
        attack=new AttackDefinition{RawDamage=attack.RawDamage*injury.StrengthMultiplier,
            StrikeIntensity=attack.StrikeIntensity*injury.StrengthMultiplier,
            WeaponSurfaceHardness=attack.WeaponSurfaceHardness,WeaponType=attack.WeaponType};
        if(weapon is not null&&built is not null)
        {
            // Same selected part/roll, existing stress, magic, effects and durability.
            // Stamina has already been charged by the accepted action path.
            var impact=_weaponImpact.ExecuteSwing(new(attacker,weapon,hit.Part.MaterialId,
                hit.Creature.SurfaceHardness,roll,new(hit.Creature,attack,built.ContactPartId)));
            if(!impact.Succeeded){LastAction=impact.BlockReason.ToString();return;}
            items.StoreItem(impact.UpdatedWeapon);
            var retained=PhysicalCombatDrops.PlaceDetachedParts(body,origin,impact,items,gameSeconds,
                id=>definitions.TryGetMaterial(id,out var material)?material.BaseProps.Density:0,
                view.Context==PhysicalMovementContext.Surface?WorldObjects.PlacedLocationContext.Surface:WorldObjects.PlacedLocationContext.Dungeon);
            if(retained>0)_feedback.Add(new("Detached component retained - invalid contents",PhysicalFeedbackKind.Information,origin));
            attack=new AttackDefinition{RawDamage=impact.EffectiveDamage,StrikeIntensity=attack.StrikeIntensity,
                WeaponSurfaceHardness=attack.WeaponSurfaceHardness,WeaponType=attack.WeaponType};
            if(impact.WeaponBroken||impact.DetachedPartSnapshots.Count>0)
                _feedback.Add(new(impact.WeaponBroken?"Weapon broken":"Weapon part detached",PhysicalFeedbackKind.Information,origin));
        }
        var wasCorpse=hit.Creature.IsCorpseAttackable;
        var damageApplied=false;
        double dealt=0;
        var wornBefore=hit.Part.WornItems.Select(w=>w.ItemId).Distinct().ToArray();
        var brokenParts=new List<Pipeline.ArmourBreakEntry>();
        var report=combat.ResolveCombat(new CombatTarget{Target=hit.Creature,Attack=attack,ForcedHitLocation=hit.Part},
            CombatSource.FromCreature(attacker.Id,attacker.Name),species.GetDefinition(hit.Creature.SpeciesId),
            observeResult:r=>{dealt=r.DamageAfterArmour;damageApplied=dealt>0;
                brokenParts.AddRange(r.ArmourBreakEntries);
                if(wasCorpse)PhysicalCorpseDamage.Apply(hit.Creature,r.DamageAfterArmour);},randomOverride:_random);
        PhysicalEquipmentDrops.ApplyArmourDamage(body,hit,wornBefore,brokenParts,world.SegmentSize,gameSeconds,items,
            id=>definitions.TryGetMaterial(id,out var material)?material.BaseProps.Density:0);
        if(damageApplied && view.Context == PhysicalMovementContext.Underground)
            body.BloodMarks.Add(world, hit.Creature is MonsterInstance wounded ? wounded.Position : view.Position,
                MonsterService.SplatIntensityForDamage(dealt, hit.Creature.MaxHealth), hit.Creature.Blood.BloodColorPacked);
        _soundCues.Add(new(GameSoundId.WeaponHit,hit.Position));
        if(!wasCorpse&&damageApplied)_soundCues.Add(new(monster is null?GameSoundId.MonsterDamage:GameSoundId.PlayerDamage,
            monster is null?hit.Position:null));
        var message=wasCorpse?(!hit.Creature.IsActive?"Corpse destroyed!":$"Hit corpse! -{dealt:F0}"):
            monster is null?$"Hit! -{dealt:F0}":$"-{dealt:F0}";
        _feedback.Add(new(message,monster is null?PhysicalFeedbackKind.Hit:PhysicalFeedbackKind.Damage,
            monster is null?hit.Position:null));
        if(report is not null)
        {
            PhysicalCombatDrops.PlaceSeverance(body,hit,report,world.SegmentSize,gameSeconds,items,
                id=>definitions.TryGetMaterial(id,out var material)?material.BaseProps.Density:0,_poses.Get(hit.Creature.Id),world);
            if(report.CreatedPlacedObject is {DetachedAnatomy:{ } branch,PhysicalPosition:{ } anchor}&&
                !PhysicalDetachedPlacement.IsClear(world,body,anchor,branch.GroundExtent()))
                _feedback.Add(new("Detached limb retained - no clear placement",PhysicalFeedbackKind.Information,anchor));
            _feedback.Add(new($"{report.SeveredPart.PartType} severed!",PhysicalFeedbackKind.Severance,
                monster is null?hit.Position:null));
        }
        if(hit.Creature is MonsterInstance target&&!wasCorpse){target.WasRecentlyHit=true;target.AttackCooldownRemaining=Math.Max(.15f,target.AttackCooldownRemaining);}
        if(monster is not null&&hit.Creature==player&&!player.IsDead&&damageApplied)
            controller.ApplyPhysicalKnockback(monster.Position,MonsterAI.KnockbackDistance);
        if(monster is null)LastAction=$"Hit {hit.Creature.Name}: {hit.Part.PartType}";
    }

    private PhysicalWeaponContact? ResolveWeaponContact(GameSessionController controller,CelestialBodyState body,
        WorldVolumeQueries world,PhysicalPlayerView view,Swing swing,SpatialCoordinate origin,ItemInstance weapon,
        PhysicalMeleeCandidate[] candidates)
    {
        if(_poses.Get(swing.Attacker.Id) is not {UsesAnatomicalScale:true} rig||
            PhysicalHeldWeaponPose.Create(rig,weapon,swing.Grip) is not { } held)return null;
        var frame=swing.Attacker is MonsterInstance monster?PhysicalRigFrame.Underground(monster.FacingAngle):
            view.Context==PhysicalMovementContext.Surface&&controller.FindSphereShape() is { } sphere
                ?PhysicalRigFrame.Surface(origin,sphere,world.SegmentSize,view.FacingAngle)
                :PhysicalRigFrame.Underground(view.FacingAngle);
        PhysicalHeldWeaponPose Eligible(PhysicalHeldWeaponPose pose)=>pose with {Parts=pose.Parts.Where(p=>
            CombatContactPartSelector.IsPhysicalContactPart(weapon,definitions,p.PartId)).ToArray()};
        IEnumerable<(PhysicalRigSnapshot Rig,PhysicalHeldWeaponPose Weapon)> Samples()
        {
            foreach(var sample in _poses.GetStrike(swing.Attacker.Id))
            {
                if(ReferenceEquals(sample,rig))continue;
                if(PhysicalHeldWeaponPose.Create(sample,weapon,swing.Grip) is { } posed)
                    yield return (sample,Eligible(posed));
            }
            yield return (rig,Eligible(held));
        }
        return PhysicalWeaponTargeting.FirstStrikeContact(world,body,origin,frame,Samples(),candidates);
    }

    private IEnumerable<PhysicalMeleeCandidate> Candidates(CelestialBodyState body,Character player,
        PhysicalPlayerView view,CreatureEntity attacker,int worldSize)
    {
        if(player!=attacker&&_poses.Get(player.Id) is { } playerRig)
            yield return new(player,view.Position,view.FacingAngle,playerRig);
        foreach(var m in body.Monsters.Concat(body.DeadMonsters))
            if(m!=attacker&&m.UsesPhysicalPosition&&(!m.IsDead||body.DeadMonsters.Contains(m))&&_poses.Get(m.Id) is { } rig)
                yield return new(m,m.IsDead?(rig.UsesAnatomicalScale?PhysicalCorpseStacks.PosePosition(body,m,worldSize,rig.Scale):
                        PhysicalCorpseStacks.PosePosition(body,m,worldSize)):m.Position,
                    m.IsDead?m.DeathState?.FacingAngleAtDeath??m.FacingAngle:m.FacingAngle,rig);
    }
}
