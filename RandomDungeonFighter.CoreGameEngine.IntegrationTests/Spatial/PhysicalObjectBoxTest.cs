using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Mappers;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Spatial;

public sealed class PhysicalObjectBoxTest
{
    [Test]
    public void RayHitsRecordedExtentsAcrossNegativeSegmentBoundary()
    {
        var center=VoxelAddress.FromAbsolute(-8,3,2,8).Center;
        var box=PhysicalObjectBox.FromDimensions(center,.8,.2,.4);
        var origin=SpatialCoordinateMath.Translate(center,8,-1,0,0);
        Assert.That(box.TryHit(origin,Vector3.UnitX,2,8,out var distance),Is.True);
        Assert.That(distance,Is.EqualTo(.6).Within(.0001));
        Assert.That(box.TryHit(SpatialCoordinateMath.Translate(origin,8,0,0,.11),
            Vector3.UnitX,2,8,out _),Is.False);
        Assert.That(box.TryHit(origin,Vector3.UnitX,.5f,8,out _),Is.False);
    }

    [Test]
    public void SaveRoundTripKeepsPlacedIdentityDimensionsAndDeferredKey()
    {
        var obj=new PlacedObject
        {
            ObjectId=Guid.NewGuid(),Category=PlacedObjectCategory.Container,
            PhysicalPosition=VoxelAddress.FromAbsolute(-12,5,9,8).Center,
            PhysicalWidth=.65,PhysicalHeight=.3,PhysicalDepth=.42,MaterialId=new DefinitionId("mat_iron"),
            SpeciesId=new DefinitionId(""),DisplayName="Recorded container",
            IsDeferredContent=true,DeferredContentTypeKey="fixture"
        };
        var restored=PlacedObjectMapper.Deserialize(PlacedObjectMapper.Serialize(obj));
        Assert.That(restored.ObjectId,Is.EqualTo(obj.ObjectId));
        Assert.That(restored.DeferredContentTypeKey,Is.EqualTo("fixture"));
        Assert.That(restored.IsDeferredContent,Is.True);
        Assert.That(PhysicalObjectBox.FromPlaced(restored),Is.EqualTo(PhysicalObjectBox.FromPlaced(obj)));
    }
}
