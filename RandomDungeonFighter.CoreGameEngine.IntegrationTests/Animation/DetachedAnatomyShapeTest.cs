using System.Numerics;
using System.Text.Json;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Mappers;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Animation;

public sealed class DetachedAnatomyShapeTest
{
    [TestCase(BodyPartType.Head)]
    [TestCase(BodyPartType.UpperArm)]
    [TestCase(BodyPartType.LowerArm)]
    [TestCase(BodyPartType.UpperLeg)]
    [TestCase(BodyPartType.Finger)]
    public void BranchShapePersistsAsOneObjectWithActualPoseAndExcludesPriorLoss(BodyPartType type)
    {
        var species=InitialSpeciesData.Human.Definition;
        var creature=new Character();creature.SetBodyParts(new SpeciesBodyGenerator().Generate(species,42));
        var layout=CreatureRigLayout.Build(creature.BodyParts);
        var root=layout.Parts.First(p=>p.Part.PartType==type);
        var ids=new HashSet<EntityId>{root.Part.ComponentId};
        foreach(var p in layout.Parts)
            if(p.ParentId is { } id&&ids.Contains(id))ids.Add(p.Part.ComponentId);
        var prior=layout.Parts.LastOrDefault(p=>ids.Contains(p.Part.ComponentId)&&p!=root);
        if(prior is not null){prior.Part.IsSevered=true;ids.Remove(prior.Part.ComponentId);}
        var pose=new NativeCreaturePose();
        pose.Set(BodyPartType.LowerArm,root.PoseIndex,new(.8f));
        var snapshot=PhysicalRigSnapshot.Create(creature,layout,species,null,nativePose:pose);
        root.Part.IsSevered=true;
        var shape=DetachedAnatomyShape.Capture(creature,root.Part,snapshot)!;
        Assert.That(shape.IsValid(),Is.True);
        Assert.That(shape.Parts.Select(p=>new EntityId(p.ComponentId)),Is.EquivalentTo(ids));
        var basePart=shape.Parts.Single(p=>p.ComponentId==root.Part.ComponentId.Value);
        Assert.That(basePart.Center().Length(),Is.LessThan(.00001f));
        var pos=VoxelAddress.FromAbsolute(-8,2,3,8).Center;
        var obj=new PlacedObject{ObjectId=Guid.NewGuid(),Category=PlacedObjectCategory.BodyPart,PartType=type.ToString(),
            PhysicalPosition=pos,PhysicalWidth=root.Part.Width,PhysicalHeight=root.Part.Height,PhysicalDepth=root.Part.Depth,
            Mass=2,MaterialId=root.Part.MaterialId,DetachedAnatomy=shape};
        var json=JsonSerializer.Serialize(PlacedObjectMapper.Serialize(obj));
        var restored=PlacedObjectMapper.Deserialize(JsonSerializer.Deserialize<PlacedObjectDto>(json)!);
        Assert.That(restored.DetachedAnatomy!.Parts,Is.EqualTo(shape.Parts));
        Assert.That(restored.DetachedAnatomy.TilesPerMetre,Is.EqualTo(shape.TilesPerMetre));
        var held=HeldBodyPart.FromPlaced(restored)!;
        Assert.That(held.ObjectId.Value,Is.EqualTo(obj.ObjectId));
        Assert.That(held.Mass,Is.EqualTo(2));
        var redrop=held.ToPlaced(pos);
        Assert.That(redrop.DetachedAnatomy!.Parts,Is.EqualTo(shape.Parts));
        var origin=SpatialCoordinateMath.Translate(pos,8,-2,0,0);
        Assert.That(PhysicalObjectBox.FromPlaced(redrop).TryHit(origin,Vector3.UnitX,3,8,out _),Is.True);
        Assert.That(PhysicalObjectBox.FromPlaced(redrop).TryHit(SpatialCoordinateMath.Translate(origin,8,0,0,2),Vector3.UnitX,3,8,out _),Is.False);
    }

    [Test]
    public void MalformedPersistedGeometryIsRejectedRatherThanSilentlyReinterpreted()
    {
        var dto=new PlacedObjectDto{DetachedAnatomy=new(Guid.NewGuid(),float.NaN,Array.Empty<DetachedPartShape>())};
        Assert.Throws<InvalidDataException>(()=>PlacedObjectMapper.Deserialize(dto));
    }
}
