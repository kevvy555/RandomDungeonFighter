using Godot;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

/// <summary>Native equivalents of the old atlas button/selectbox test screens.
/// No game state is changed by these diagnostic controls.</summary>
public static class ControlTestingScreen
{
    public static Control Create(Action back)
    {
        var root=new MarginContainer();root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        foreach(var side in new[]{"left","right","top","bottom"})root.AddThemeConstantOverride("margin_"+side,24);
        var stack=GameControls.Stack();root.AddChild(stack);
        stack.AddChild(GameControls.Text("Native control testing",32));
        var tabs=new TabContainer{SizeFlagsVertical=Control.SizeFlags.ExpandFill};stack.AddChild(tabs);
        var result=GameControls.Text("Select a control to observe its event.",16,GameTheme.Muted);
        BuildButtons(tabs,result);BuildOptions(tabs,result);
        stack.AddChild(result);stack.AddChild(GameControls.ActionButton("Back to main menu",back));
        return root;
    }

    private static void BuildButtons(TabContainer tabs,Label result)
    {
        var grid=new GridContainer{Columns=2};
        var scroll=GameControls.Scroll(grid);scroll.Name="Buttons";tabs.AddChild(scroll);
        foreach(var (name,width,height,font) in new[]
        {
            ("Standard",0,40,16),("Wide fixed",300,40,16),("Small font",0,40,12),
            ("Large font",0,40,26),("Fill width",0,40,16),("Expand",0,40,16),
            ("Tall",0,80,16),("Short",0,40,16),("Very long button label for layout testing",0,40,14),
            ("Long fixed-width label",250,40,16),("Heavy padding",0,68,16),("Minimal padding",0,32,16),
            ("Large shadow",0,40,16),("Red shadow",0,40,16),("Disabled",0,40,16),
            ("Checked",0,40,16),("Wide and tall",350,70,16),("Small",100,30,12)
        })
        {
            var button=GameControls.ActionButton(name,()=>result.Text="Pressed: "+name);
            button.CustomMinimumSize=new Vector2(width,height);
            button.AddThemeFontSizeOverride("font_size",font);
            button.Disabled=name=="Disabled";
            button.ToggleMode=name=="Checked";button.ButtonPressed=button.ToggleMode;
            button.SizeFlagsHorizontal=name=="Expand"||name=="Fill width"?Control.SizeFlags.ExpandFill:Control.SizeFlags.ShrinkBegin;
            if(name.Contains("shadow"))
            {
                button.AddThemeColorOverride("font_shadow_color",name=="Red shadow"?Colors.DarkRed:Colors.Black);
                button.AddThemeConstantOverride("shadow_offset_x",4);button.AddThemeConstantOverride("shadow_offset_y",4);
            }
            grid.AddChild(button);
        }
    }

    private static void BuildOptions(TabContainer tabs,Label result)
    {
        var list=GameControls.Stack(12);var scroll=GameControls.Scroll(list);scroll.Name="Selection controls";tabs.AddChild(scroll);
        AddOption(list,result,"Empty",[],0,40,false);
        AddOption(list,result,"Default placeholder",["Copper","Iron","Steel","Gold","Platinum"],0,40,true);
        AddOption(list,result,"Choose weapon",["Sword","Shield","Bow","Staff"],0,40,true);
        AddOption(list,result,"No placeholder",["Fire","Water","Earth","Air"],0,40,false);
        AddOption(list,result,"Few items",["Copper","Iron","Steel","Gold","Platinum"],0,40,false);
        AddOption(list,result,"Many items",Enumerable.Range(1,30).Select(i=>$"Material #{i}").ToArray(),0,40,false);
        AddOption(list,result,"Narrow",["Yes","No","Maybe"],80,44,false);
        AddOption(list,result,"Wide",["Process type A","Process type B","Process type C"],250,44,false);
        AddOption(list,result,"Custom size",["Light","Medium","Heavy"],200,50,false);
        AddOption(list,result,"Fixed height",["Alpha","Beta"],140,70,false);
        AddOption(list,result,"Small",["A","B"],80,30,false);
        AddOption(list,result,"Numeric tiers",Enumerable.Range(0,10).Select(i=>$"Tier {i}").ToArray(),140,40,false);
        AddOption(list,result,"Long text",["A long option label for testing text clipping and popup sizing","Short"],250,40,false);
    }

    private static void AddOption(VBoxContainer parent,Label result,string name,string[] items,int width,int height,bool placeholder)
    {
        var row=new HBoxContainer();parent.AddChild(row);
        var label=GameControls.Text(name);label.CustomMinimumSize=new Vector2(220,0);row.AddChild(label);
        var option=new OptionButton{CustomMinimumSize=new Vector2(width,height),FitToLongestItem=false};
        if(placeholder){option.AddItem("Select...");option.SetItemDisabled(0,true);}
        foreach(var item in items)option.AddItem(item);
        if(option.ItemCount>0)option.Select(0);else option.Disabled=true;
        option.ItemSelected+=i=>result.Text=$"{name}: {option.GetItemText((int)i)}";
        row.AddChild(option);
    }
}
