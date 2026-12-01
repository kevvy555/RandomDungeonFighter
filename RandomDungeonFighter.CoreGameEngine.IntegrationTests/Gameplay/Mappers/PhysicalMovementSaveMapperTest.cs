using NUnit.Framework;
using System.IO;
using System.Text.Json;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Mappers;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay.Mappers;

public sealed class PhysicalMovementSaveMapperTest
{
    [TestCase(PhysicalMovementContext.Space)]
    [TestCase(PhysicalMovementContext.Surface)]
    [TestCase(PhysicalMovementContext.Underground)]
    public void MetadataRoundTripsWithCanonicalPosition(PhysicalMovementContext context)
    {
        var position = new SpatialCoordinate(-2, 7, -1, 7.5f, .25f, 3f);
        Guid? id = context == PhysicalMovementContext.Space ? null : Guid.NewGuid();
        var snapshot = new PhysicalMovementSnapshot(position, context, id, .5, -2, 3, 1.25f, .2);
        var dto = PhysicalMovementSaveMapper.Capture(snapshot, position, 8, body => body == id);
        var encoded = JsonSerializer.Serialize(dto);
        var decoded = JsonSerializer.Deserialize<PhysicalMovementSaveDto>(encoded);
        Assert.That(PhysicalMovementSaveMapper.Restore(decoded, position, 8, body => body == id),
            Is.EqualTo(snapshot));
    }

    [Test]
    public void LegacyDocumentWithoutMovementDoesNotInventPhysicalState()
    {
        var doc = JsonSerializer.Deserialize<SessionSaveDocument>("{}");
        Assert.That(PhysicalMovementSaveMapper.Restore(doc!.PhysicalMovement, SpatialCoordinate.None, 8, _ => false),
            Is.Null);
    }

    [Test]
    public void StaleSnapshotIsRejectedRatherThanSavingMismatchedPosition()
    {
        var position = new SpatialCoordinate(0, 0, 0, 1, 1, 1);
        var snapshot = new PhysicalMovementSnapshot(position, PhysicalMovementContext.Space, null, 0, 0, 0, 0, 0);
        Assert.Throws<InvalidDataException>(() => PhysicalMovementSaveMapper.Capture(snapshot,
            SpatialCoordinateMath.Translate(position, 8, 1, 0, 0), 8, _ => false));
    }

    [Test]
    public void MissingBodyAndNonFiniteVelocityAreRejected()
    {
        var position = new SpatialCoordinate(0, 0, 0, 1, 1, 1);
        var dto = new PhysicalMovementSaveDto { Context = (int)PhysicalMovementContext.Surface, BodyId = Guid.NewGuid() };
        Assert.Throws<InvalidDataException>(() => PhysicalMovementSaveMapper.Restore(dto, position, 8, _ => false));
        dto.VelocityX = double.NaN;
        Assert.Throws<InvalidDataException>(() => PhysicalMovementSaveMapper.Restore(dto, position, 8, _ => true));
    }
    [Test]
    public void JumpAndGravityStateRoundTripWithoutReset()
    {
        var p=new SpatialCoordinate(-1,2,3,1,2,3);
        var id=Guid.NewGuid();
        var snapshot=new PhysicalMovementSnapshot(p,PhysicalMovementContext.Underground,id,0,0,0,1,0)
        {
            FallSpeed=2.5f,Jump=new PhysicalJumpSnapshot(.2f,.7f,.3f,1.2f,new InputState(true,false,false,false))
        };
        var dto=PhysicalMovementSaveMapper.Capture(snapshot,p,8,_=>true);
        var restored=PhysicalMovementSaveMapper.Restore(JsonSerializer.Deserialize<PhysicalMovementSaveDto>(JsonSerializer.Serialize(dto)),p,8,_=>true);
        Assert.That(restored,Is.EqualTo(snapshot));
        dto.FallSpeed=10;
        Assert.Throws<InvalidDataException>(()=>PhysicalMovementSaveMapper.Restore(dto,p,8,_=>true));
        dto.FallSpeed=0;dto.Jump=snapshot.Jump with {Duration=0};
        Assert.Throws<InvalidDataException>(()=>PhysicalMovementSaveMapper.Restore(dto,p,8,_=>true));
    }

    [Test]
    public void SignedJumpVelocityRoundTripsAndRejectsSimultaneousAscentAndFall()
    {
        var p=new SpatialCoordinate(0,0,0,1,1,1);
        var id=Guid.NewGuid();
        var snapshot=new PhysicalMovementSnapshot(p,PhysicalMovementContext.Underground,id,0,0,0,0,0)
        {
            Jump=new PhysicalJumpSnapshot(.05f,GroundGravity.NominalJumpDuration,.2f,0,InputState.None)
            {UpwardSpeed=2f,HorizontalSpeed=5f}
        };
        var dto=PhysicalMovementSaveMapper.Capture(snapshot,p,8,_=>true);
        Assert.That(PhysicalMovementSaveMapper.Restore(JsonSerializer.Deserialize<PhysicalMovementSaveDto>(JsonSerializer.Serialize(dto)),p,8,_=>true),
            Is.EqualTo(snapshot));
        dto.FallSpeed=1;
        Assert.Throws<InvalidDataException>(()=>PhysicalMovementSaveMapper.Restore(dto,p,8,_=>true));
        dto.FallSpeed=0;dto.Jump=snapshot.Jump! with {HorizontalSpeed=null};
        Assert.Throws<InvalidDataException>(()=>PhysicalMovementSaveMapper.Restore(dto,p,8,_=>true));
    }

    [Test]
    public void ExplicitCalibrationRoundTripsAndInvalidScaleIsRejected()
    {
        var p=new SpatialCoordinate(0,0,0,1,1,1);
        var snapshot=new PhysicalMovementSnapshot(p,PhysicalMovementContext.Space,null,0,0,0,0,0){MetresPerTile=3};
        var dto=PhysicalMovementSaveMapper.Capture(snapshot,p,8,_=>false);
        Assert.That(PhysicalMovementSaveMapper.Restore(JsonSerializer.Deserialize<PhysicalMovementSaveDto>(JsonSerializer.Serialize(dto)),p,8,_=>false),
            Is.EqualTo(snapshot));
        dto.MetresPerTile=-1;
        Assert.Throws<InvalidDataException>(()=>PhysicalMovementSaveMapper.Restore(dto,p,8,_=>false));
    }
}
