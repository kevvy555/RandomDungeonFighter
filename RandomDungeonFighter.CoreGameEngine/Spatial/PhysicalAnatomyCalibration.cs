using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical;
using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>Explicit common conversion of anatomical metres to canonical tiles.
/// No global switch and no dependency on presentation. The same layout supplies
/// both standing collision and rig scale; detached visibility does not resize it.</summary>
public sealed class PhysicalAnatomyCalibration
{
    public float MetresPerTile {get;}
    public float TilesPerMetre {get;}
    public PhysicalAnatomyCalibration(float metresPerTile)
    {
        if(!float.IsFinite(metresPerTile)||metresPerTile<=0||!float.IsFinite(1f/metresPerTile))
            throw new ArgumentOutOfRangeException(nameof(metresPerTile));
        MetresPerTile=metresPerTile;TilesPerMetre=1f/metresPerTile;
    }

    public AnatomicalCollisionEnvelope Envelope(CreatureRigLayout layout)
        =>AnatomicalCollisionEnvelope.FromStandingRig(layout,MetresPerTile);

    public PhysicalClearanceShape Shape(CreatureRigLayout layout,Vector3 up)
        =>new(Envelope(layout),up);

    public PhysicalClearanceShape StandingShape(CreatureEntity creature)
    {
        ArgumentNullException.ThrowIfNull(creature);
        return Shape(CreatureRigLayout.Build(creature.BodyParts),Vector3.UnitZ);
    }
}
