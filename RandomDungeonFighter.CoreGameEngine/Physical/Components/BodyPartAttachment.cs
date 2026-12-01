namespace RandomDungeonFighter.CoreGameEngine.Physical.Components;

/// <summary>Stable external anatomical attachment. This is not organ
/// containment. Slot identity survives removal of other siblings.</summary>
public sealed record BodyPartAttachment(Guid? ParentId,int PoseIndex,int LateralIndex,
    int LateralCount,int SiblingIndex,int SiblingCount)
{
    public bool IsValid=>ParentId!=Guid.Empty&&PoseIndex>=0&&LateralCount>0&&
        LateralIndex>=0&&LateralIndex<LateralCount&&SiblingCount>0&&
        SiblingIndex>=0&&SiblingIndex<SiblingCount;
}
