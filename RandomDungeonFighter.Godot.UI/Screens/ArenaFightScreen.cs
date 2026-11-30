using Godot;
using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

/// <summary>Terminal fight presentation. The runtime owns result, log and repeat policy.</summary>
public sealed class ArenaFightScreen
{
    private readonly Label _status=GameControls.Text("",18);
    private readonly Label _log=GameControls.Text("",14,GameTheme.Muted);
    private readonly CenterContainer _result=new(){Visible=false,MouseFilter=Control.MouseFilterEnum.Stop};
    private readonly Label _outcome=GameControls.Text("",36,GameTheme.Gold);
    private string? _restartError;
    public DungeonHud Hud {get;}
    public Control Root {get;}
    public ArenaFightScreen(RandomDungeonFighter.CoreGameEngine.Items.Definitions.IDefinitionStore definitions,
        Action abandon,Action repeat,Action setup,Action menu)
    {
        Hud=new DungeonHud(abandon,()=>{},()=>{},()=>{},definitions,arena:true);
        Root=Hud.Root;
        _result.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        Root.AddChild(_result);
        var card=GameControls.Card(_result);
        card.CustomMinimumSize=new Vector2(420,0);
        card.AddChild(_outcome);card.AddChild(_status);card.AddChild(_log);
        _log.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        card.AddChild(GameControls.ActionButton("Fight again",()=>
        {
            try{repeat();}
            catch(Exception error){_restartError="Unable to restart: "+error.Message;_log.Text=_restartError;GD.PushError(error.ToString());}
        }));
        card.AddChild(GameControls.ActionButton("Back to setup",setup));
        card.AddChild(GameControls.ActionButton("Main menu",menu));
    }

    public void Refresh(string? outcome,int remaining,int hits,string? path,string? error)
    {
        Hud.RefreshDungeons($"Arena | {remaining} opponents remaining", $"Recorded hits: {hits}");
        if(outcome is null)return;
        _outcome.Text=outcome;
        _status.Text=$"Recorded hits: {hits}";
        _log.Text=_restartError??(path is not null?"Combat log: "+path:"Combat log export failed: "+(error??"Unknown error"));
        _result.Visible=true;
    }
}
