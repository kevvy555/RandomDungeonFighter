using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.Godot.GraphicsEngine.Creatures;

/// <summary>Read-only diagnostic sampling of the same native clips as the physical
/// host. Manual offsets affect only this isolated preview, never the session.</summary>
public static class LimbInspectionPose
{
    public static PhysicalRigSnapshot Sample(CreatureEntity creature,CreatureRigLayout layout,
        SpeciesDefinition? species,CreaturePosePlayer player,CreatureMotionFrame? frame,
        EquippedGripAssessment? grip,IReadOnlyDictionary<EntityId,(float Rotation,float Pitch,float Roll)> offsets)
    {
        var legacy=frame is { } motion?player.Step(motion,grip):new AnimationPose();
        var native=frame is { } active?player.SampleNativeLocomotion(active,grip):new NativeCreaturePose();
        foreach(var part in layout.Parts)
        {
            if(!offsets.TryGetValue(part.Part.ComponentId,out var offset))continue;
            var type=part.Part.PartType;
            var side=part.PoseIndex;
            if(native is not null&&native.TryGet(type,side,out var angles))
            {
                var sign=side%2==0?1f:-1f;
                native.Set(type,side,new NativeJointAngles(
                    angles.Flexion+offset.Pitch*(type==BodyPartType.LowerLeg?-1:1),
                    angles.Abduction+offset.Roll*sign,angles.Twist+offset.Rotation*sign));
            }
            else
            {
                // Kick/nod intentionally retain their canonical legacy tracks.
                legacy.TryGetPartPose(type,side,out var sample);
                legacy.SetPartPose(type,side,sample.RotationRadians+offset.Rotation,
                    sample.OffsetX,sample.OffsetY,sample.PitchRadians+offset.Pitch,
                    sample.YawRadians,sample.RollRadians+offset.Roll);
            }
        }
        return PhysicalRigSnapshot.Create(creature,layout,species,legacy,
            frame.HasValue?player.GroundContact:null,frame?.KickSide,nativePose:native);
    }
}
