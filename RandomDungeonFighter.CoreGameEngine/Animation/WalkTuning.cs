namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>Live per-session walk tuning with the retained legacy ranges and defaults.</summary>
public sealed class WalkTuning
{
    private float _referenceSpeed=9f,_stride=.12f,_bob=.018f;
    public float ReferenceSpeed { get=>_referenceSpeed; set=>_referenceSpeed=Bound(value,1,20); }
    public float StrideAmplitude { get=>_stride; set=>_stride=Bound(value,0,1); }
    public float BobAmplitude { get=>_bob; set=>_bob=Bound(value,0,1); }
    public void Reset(){ReferenceSpeed=9f;StrideAmplitude=.12f;BobAmplitude=.018f;}
    private static float Bound(float value,float min,float max)
        =>float.IsFinite(value)?Math.Clamp(value,min,max):throw new ArgumentOutOfRangeException(nameof(value));
}
