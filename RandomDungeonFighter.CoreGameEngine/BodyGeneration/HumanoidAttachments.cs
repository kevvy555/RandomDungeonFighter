namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public enum HornForm { Straight,Swept,Ram,Spiral }

public sealed record CurvedAttachmentSettings(bool Enabled=false,float Length=.5f,
    float Thickness=.5f,float Curvature=.5f,float Ridge=.5f)
{
    public void Validate()=>LowerBodyMorphRange.Validate(Length,Thickness,Curvature,Ridge);
}
public sealed record HornSettings(CurvedAttachmentSettings Shape,HornForm Form=HornForm.Ram)
{
    public static HornSettings Disabled {get;}=new(new CurvedAttachmentSettings());
    public void Validate(){ArgumentNullException.ThrowIfNull(Shape);Shape.Validate();if(!Enum.IsDefined(Form))throw new ArgumentOutOfRangeException(nameof(Form));}
}
public sealed record TailSettings(bool Enabled=false,int Segments=8,float Length=.5f,float Thickness=.5f,float Bend=.5f)
{
    public void Validate()
    {
        if(Segments is <3 or >20)throw new ArgumentOutOfRangeException(nameof(Segments));
        LowerBodyMorphRange.Validate(Length,Thickness,Bend);
    }
}
public sealed record SurfaceAttachmentSettings(bool Enabled=false,int Count=24,float Size=.5f,float Thickness=.5f,string Region="*")
{
    public void Validate()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(Region);
        if(Count is <0 or >128)throw new ArgumentOutOfRangeException(nameof(Count));
        LowerBodyMorphRange.Validate(Size,Thickness);
    }
}
public sealed record HumanoidAttachments(HornSettings LeftHorn,HornSettings RightHorn,TailSettings Tail,
    CurvedAttachmentSettings LeftClaws,CurvedAttachmentSettings RightClaws,
    CurvedAttachmentSettings LeftFangs,CurvedAttachmentSettings RightFangs,
    CurvedAttachmentSettings LeftTusks,CurvedAttachmentSettings RightTusks,
    SurfaceAttachmentSettings Spikes,SurfaceAttachmentSettings Plates)
{
    public static HumanoidAttachments None {get;}=new(HornSettings.Disabled,HornSettings.Disabled,new(),
        new(),new(),new(),new(),new(),new(),new(),new());

    public void Validate()
    {
        ArgumentNullException.ThrowIfNull(LeftHorn);ArgumentNullException.ThrowIfNull(RightHorn);
        ArgumentNullException.ThrowIfNull(Tail);ArgumentNullException.ThrowIfNull(Spikes);ArgumentNullException.ThrowIfNull(Plates);
        LeftHorn.Validate();RightHorn.Validate();Tail.Validate();Spikes.Validate();Plates.Validate();
        foreach(var s in new[]{LeftClaws,RightClaws,LeftFangs,RightFangs,LeftTusks,RightTusks})
        {ArgumentNullException.ThrowIfNull(s);s.Validate();}
    }
}
