using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.GraphicsEngine.Services.Models;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Services;

internal static class HeldBodyPartDisplayMapper
{
    public static DroppedLimb ToDroppedLimb(HeldBodyPart part) =>
        new()
        {
            SourceObjectId = part.ObjectId,
            PartType = part.PartType,
            Mass = part.PickupMassKg > 0 ? part.PickupMassKg : part.Mass,
            DrawSize = SeveredLimbManager.PartTypeToSize(part.PartType)
        };

    public static IReadOnlyList<DroppedLimb> ToDroppedLimbs(IReadOnlyList<HeldBodyPart> parts) =>
        parts.Select(ToDroppedLimb).ToList();
}
