using Godot;
namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

public partial class LabCharacter : CharacterBody3D
{
    public const float Height=1.8f,Radius=.35f;
    private MeshInstance3D _model=null!;
    private SpotLight3D _lamp=null!;
    public override void _Ready()
    {
        CollisionLayer=2;CollisionMask=1;FloorSnapLength=.35f;FloorMaxAngle=Mathf.DegToRad(48);
        AddChild(new CollisionShape3D {Shape=new CapsuleShape3D {Radius=Radius,Height=Height}});
        _model=new MeshInstance3D {Mesh=new CapsuleMesh {Radius=Radius,Height=Height},
            MaterialOverride=new StandardMaterial3D {AlbedoColor=new Color("#4b86b9")}};
        AddChild(_model);
        _lamp=new SpotLight3D {Position=new(0,.6f,0),SpotRange=18,SpotAngle=50,LightEnergy=3,ShadowEnabled=true};
        AddChild(_lamp);
    }
    public void View(bool first,Vector3 direction,bool lamp)
    {
        _model.Visible=!first;_lamp.Visible=lamp;
        if(direction.LengthSquared()>.001f)_lamp.LookAt(_lamp.GlobalPosition+direction,Vector3.Up);
    }
    public void Step(Vector3 direction,float speed,bool jump,Vector3 gravity,float delta)
    {
        var up=gravity.LengthSquared()>.00001f?-gravity.Normalized():Vector3.Up;
        UpDirection=up;
        var vertical=Velocity.Dot(up);
        if(IsOnFloor()&&vertical<0)vertical=0;
        if(IsOnFloor()&&jump)vertical=5;
        vertical+=gravity.Dot(up)*delta;
        var tangent=direction-up*direction.Dot(up);
        if(tangent.LengthSquared()>1)tangent=tangent.Normalized();
        Velocity=tangent*speed+up*vertical;MoveAndSlide();
    }
}
