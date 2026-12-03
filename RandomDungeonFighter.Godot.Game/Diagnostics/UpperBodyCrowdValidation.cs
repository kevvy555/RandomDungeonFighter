using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Hair;
using RandomDungeonFighter.Godot.GraphicsEngine.BodyGeneration;

namespace RandomDungeonFighter.Godot.Game.Diagnostics;

/// <summary>Software renderer smoke at the target 50 actors, separate from
/// native mesh parity; representative GPU performance remains manual.</summary>
public partial class UpperBodyCrowdValidation : Node
{
    public override async void _Ready()
    {
        var crowd=new UpperBodyCrowdPreview();
        AddChild(crowd.Root);
        crowd.Root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        try
        {
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            GD.Print("UPPER_BODY_CROWD_PREP "+crowd.Prepare(50,42,HairDetail.Combat));
            GD.Print("UPPER_BODY_CROWD_METRIC "+await crowd.Compare());
            GD.Print("UPPER_BODY_CROWD_PASS");
            GD.Print("ARACHNID_CROWD_PREP "+crowd.Prepare(50,42,HairDetail.Combat,true,CreatureCrowdKind.Arachnid));
            GD.Print("ARACHNID_CROWD_METRIC "+await crowd.Compare());
            GD.Print("ARACHNID_CROWD_PASS");
            GD.Print("MIXED_CROWD_PREP "+crowd.Prepare(10,42,HairDetail.Combat,true,CreatureCrowdKind.Mixed));
            GD.Print("MIXED_CROWD_METRIC "+await crowd.Compare());
            GD.Print("MIXED_CROWD_PASS");
            GD.Print("MONSTER_CROWD_PREP "+crowd.Prepare(50,42,HairDetail.Combat,true,CreatureCrowdKind.DaemonFull));
            GD.Print("MONSTER_CROWD_METRIC "+await crowd.Compare());
            GD.Print("MONSTER_CROWD_PASS");
            GD.Print("MIXED_MONSTER_CROWD_PREP "+crowd.Prepare(10,42,HairDetail.Combat,true,CreatureCrowdKind.MixedMonsters));
            GD.Print("MIXED_MONSTER_CROWD_METRIC "+await crowd.Compare());
            GD.Print("MIXED_MONSTER_CROWD_PASS");
            GetTree().Quit(0);
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
