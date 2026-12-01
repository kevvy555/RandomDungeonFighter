using System;
using System.IO;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay.Mappers;

/// <summary>Maps optional physical movement metadata without duplicating the saved coordinate.</summary>
public static class PhysicalMovementSaveMapper
{
    public static PhysicalMovementSaveDto? Capture(GameSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        var snapshot = session.LastControllerSnapshot?.Physical;
        if (snapshot is null) return null;
        return Capture(snapshot, session.World.Player.Position, session.Config.SegmentSizeTiles,
            id => session.SphereDigStates.ContainsKey(id));
    }

    public static PhysicalMovementSaveDto Capture(PhysicalMovementSnapshot snapshot,
        SpatialCoordinate position, int size, Func<Guid, bool> bodyExists)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.Position != position)
            throw new InvalidDataException("Physical movement snapshot is stale. Capture it before saving.");
        var dto = new PhysicalMovementSaveDto
        {
            Context = (int)snapshot.Context, BodyId = snapshot.BodyId,
            VelocityX = snapshot.VelocityX, VelocityY = snapshot.VelocityY, VelocityZ = snapshot.VelocityZ,
            FacingAngle = snapshot.FacingAngle, ReentryGraceSeconds = snapshot.ReentryGraceSeconds,
            FallSpeed=snapshot.FallSpeed,Jump=snapshot.Jump,MetresPerTile=snapshot.MetresPerTile
        };
        Restore(dto, position, size, bodyExists);
        return dto;
    }

    public static PhysicalMovementSnapshot? Restore(PhysicalMovementSaveDto? dto,
        SpatialCoordinate position, int size, Func<Guid, bool> bodyExists)
    {
        if (dto is null) return null;
        ArgumentNullException.ThrowIfNull(bodyExists);
        var context = (PhysicalMovementContext)dto.Context;
        if (context is not (PhysicalMovementContext.Space or PhysicalMovementContext.Surface or PhysicalMovementContext.Underground))
            throw new InvalidDataException("Unknown physical movement context.");
        if (context == PhysicalMovementContext.Space ? dto.BodyId.HasValue :
            !dto.BodyId.HasValue || !bodyExists(dto.BodyId.Value))
            throw new InvalidDataException("Physical movement body does not match its context.");
        if (!double.IsFinite(dto.VelocityX) || !double.IsFinite(dto.VelocityY) || !double.IsFinite(dto.VelocityZ) ||
            !float.IsFinite(dto.FacingAngle) || !double.IsFinite(dto.ReentryGraceSeconds) || dto.ReentryGraceSeconds < 0)
            throw new InvalidDataException("Physical movement values must be finite and valid.");
        if(dto.MetresPerTile is { } scale&&(!float.IsFinite(scale)||scale<=0||!float.IsFinite(1f/scale)))
            throw new InvalidDataException("Invalid physical anatomy calibration.");
        if(!float.IsFinite(dto.FallSpeed)||dto.FallSpeed<0||dto.FallSpeed>GroundGravity.TerminalFallSpeed)
            throw new InvalidDataException("Invalid physical fall speed.");
        if(dto.Jump is { } jump&&(context==PhysicalMovementContext.Space||!float.IsFinite(jump.Elapsed)||
            !float.IsFinite(jump.Duration)||jump.Duration<=0||jump.Elapsed<0||jump.Elapsed>=jump.Duration||
            !float.IsFinite(jump.Height)||!float.IsFinite(jump.Facing)))
            throw new InvalidDataException("Invalid physical jump state.");
        if(dto.Jump is { } velocityJump&&
            (velocityJump.UpwardSpeed.HasValue!=velocityJump.HorizontalSpeed.HasValue||
             velocityJump.UpwardSpeed is { } up&&(!float.IsFinite(up)||up<0||up>GroundGravity.JumpLaunchSpeed||up>0&&dto.FallSpeed>0)||
             velocityJump.HorizontalSpeed is { } horizontal&&(!float.IsFinite(horizontal)||horizontal<=0)))
            throw new InvalidDataException("Invalid physical jump velocity.");
        if (!position.IsValid||SpatialCoordinateMath.Normalize(position, size) != position)
            throw new InvalidDataException("Physical save position is not normalized.");
        return new PhysicalMovementSnapshot(position, context, dto.BodyId, dto.VelocityX, dto.VelocityY,
            dto.VelocityZ, dto.FacingAngle, dto.ReentryGraceSeconds){FallSpeed=dto.FallSpeed,Jump=dto.Jump,MetresPerTile=dto.MetresPerTile};
    }
}
