using Godot;
using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.Godot.UI.Controls;

namespace RandomDungeonFighter.Godot.UI.Screens;

public static class ArenaSetupScreen
{
    private static readonly string[] Species=["human","elf","dwarf","orc","orc_boss","orc_spider"];
    private static readonly string[] Metals=["mat_iron","mat_steel","mat_bronze","mat_mithril","mat_blacksteel","mat_platinum"];
    public static Control Create(ArenaConfig initial,Action<ArenaConfig> start,Action back,IDefinitionStore definitions,IDerivedStatsService derived)
    {
        var config=initial;
        var root=new MarginContainer();root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        foreach(var side in new[]{"left","right","top","bottom"})root.AddThemeConstantOverride("margin_"+side,20);
        var layout=GameControls.Stack();root.AddChild(layout);
        layout.AddChild(GameControls.Text("Arena setup",32));
        layout.AddChild(GameControls.Text("Temporary fighters and equipment. Campaign saves are not changed.",14,GameTheme.Muted));
        var columns=new HBoxContainer{SizeFlagsVertical=Control.SizeFlags.ExpandFill};layout.AddChild(columns);
        var player=GameControls.Stack();var monster=GameControls.Stack();
        GameControls.Card(columns).AddChild(GameControls.Scroll(player));
        GameControls.Card(columns).AddChild(GameControls.Scroll(monster));
        var playerStats=GameControls.Text("",14,GameTheme.Muted);
        var monsterStats=GameControls.Text("",14,GameTheme.Muted);
        void RefreshStats()
        {
            playerStats.Text=WeaponStats(config.PlayerWeaponArchetype,config.PlayerWeaponMaterial,definitions,derived);
            monsterStats.Text=config.MonsterWeaponMode==ArenaWeaponMode.Random?"Weapon generated from fight seed":
                WeaponStats(config.MonsterWeaponArchetype,config.MonsterWeaponMaterial,definitions,derived);
        }
        BuildPlayer(player,initial,c=>{config=c(config);RefreshStats();},playerStats);
        BuildMonster(monster,initial,c=>{config=c(config);RefreshStats();},monsterStats);
        RefreshStats();
        var fight=GameControls.Card(layout);
        var row=new HBoxContainer();fight.AddChild(row);
        Number(row,"Seed",initial.Seed,0,99999,1,v=>config=config with{Seed=(int)v});
        Choice(row,"Seed mode",Enum.GetNames<ArenaSeedMode>(),initial.SeedMode.ToString(),v=>config=config with{SeedMode=Enum.Parse<ArenaSeedMode>(v)});
        Number(row,"Room size",initial.RoomSize,10,60,1,v=>config=config with{RoomSize=(int)v});
        var error=GameControls.Text("",14,GameTheme.Red);layout.AddChild(error);
        var actions=new HBoxContainer();layout.AddChild(actions);
        actions.AddChild(GameControls.ActionButton("Back",back));
        actions.AddChild(GameControls.ActionButton("Start fight",()=>
        {
            try{start(config);}
            catch(Exception e){error.Text=e.Message;GD.PushError(e.ToString());}
        }));
        return root;
    }

    private static void BuildPlayer(VBoxContainer box,ArenaConfig c,Action<Func<ArenaConfig,ArenaConfig>> edit,Label stats)
    {
        box.AddChild(GameControls.Text("Player",23,GameTheme.Gold));
        Choice(box,"Species",Species,c.PlayerSpeciesId,v=>edit(a=>a with{PlayerSpeciesId=v}));
        Number(box,"Strength",c.PlayerStrength,1,100,1,v=>edit(a=>a with{PlayerStrength=v}));
        Number(box,"Dexterity",c.PlayerDexterity,1,100,1,v=>edit(a=>a with{PlayerDexterity=v}));
        Number(box,"Blood volume (0 = species default)",c.PlayerMaxBloodVolume,0,200,1,v=>edit(a=>a with{PlayerMaxBloodVolume=v}));
        Number(box,"Stamina",c.PlayerStaminaMax,10,500,1,v=>edit(a=>a with{PlayerStaminaMax=v}));
        Choice(box,"Weapon",DefaultWeaponCatalog.GetAllEntries().Select(e=>e.DisplayName).ToArray(),c.PlayerWeaponArchetype,v=>edit(a=>a with{PlayerWeaponArchetype=v}));
        Choice(box,"Weapon material",Metals,c.PlayerWeaponMaterial,v=>edit(a=>a with{PlayerWeaponMaterial=v}));
        box.AddChild(stats);
        Armour(box,c.PlayerArmour??new(),v=>edit(a=>a with{PlayerArmour=v}));
    }
    private static void BuildMonster(VBoxContainer box,ArenaConfig c,Action<Func<ArenaConfig,ArenaConfig>> edit,Label stats)
    {
        box.AddChild(GameControls.Text("Opponents",23,GameTheme.Gold));
        Choice(box,"Species",Species,c.MonsterSpeciesId,v=>edit(a=>a with{MonsterSpeciesId=v}));
        Choice(box,"Tier",["Normal","Boss"],c.MonsterTier.ToString(),v=>edit(a=>a with{MonsterTier=Enum.Parse<MonsterTier>(v)}));
        Number(box,"Count",c.MonsterCount,1,100,1,v=>edit(a=>a with{MonsterCount=(int)v}));
        Number(box,"Speed",c.MonsterSpeed,1,20,1,v=>edit(a=>a with{MonsterSpeed=(float)v}));
        Number(box,"Strength",c.MonsterStrength,1,100,1,v=>edit(a=>a with{MonsterStrength=v}));
        Number(box,"Dexterity",c.MonsterDexterity,1,100,1,v=>edit(a=>a with{MonsterDexterity=v}));
        Number(box,"Blood volume (0 = species default)",c.MonsterMaxBloodVolume,0,200,1,v=>edit(a=>a with{MonsterMaxBloodVolume=v}));
        Number(box,"Stamina",c.MonsterStaminaMax,10,500,1,v=>edit(a=>a with{MonsterStaminaMax=v}));
        Number(box,"Health regeneration",c.MonsterHealthRegen,0,20,1,v=>edit(a=>a with{MonsterHealthRegen=(float)v}));
        Choice(box,"Weapon mode",Enum.GetNames<ArenaWeaponMode>(),c.MonsterWeaponMode.ToString(),v=>edit(a=>a with{MonsterWeaponMode=Enum.Parse<ArenaWeaponMode>(v)}));
        Choice(box,"Specific weapon",DefaultWeaponCatalog.GetAllEntries().Select(e=>e.DisplayName).ToArray(),c.MonsterWeaponArchetype,v=>edit(a=>a with{MonsterWeaponArchetype=v}));
        Choice(box,"Specific material",Metals,c.MonsterWeaponMaterial,v=>edit(a=>a with{MonsterWeaponMaterial=v}));
        box.AddChild(stats);
        Armour(box,c.MonsterArmour??new(),v=>edit(a=>a with{MonsterArmour=v}));
    }

    private static void Armour(VBoxContainer box,ArenaArmourConfig initial,Action<ArenaArmourConfig> changed)
    {
        var a=initial;
        box.AddChild(GameControls.Text("Armour layers",20,GameTheme.Gold));
        Choice(box,"Cloth",["mat_cloth"],a.ClothMaterialId,v=>changed(a=a with{ClothMaterialId=v}));
        Choice(box,"Leather",["mat_leather"],a.LeatherMaterialId,v=>changed(a=a with{LeatherMaterialId=v}));
        Choice(box,"Metal",Metals,a.MetalMaterialId,v=>changed(a=a with{MetalMaterialId=v}));
        var grid=new GridContainer{Columns=3};box.AddChild(grid);
        void Toggle(string label,bool value,Func<ArenaArmourConfig,bool,ArenaArmourConfig> set)
        {
            var check=new CheckBox{Text=label,ButtonPressed=value};
            check.Toggled+=v=>changed(a=set(a,v));grid.AddChild(check);
        }
        Toggle("Torso cloth",a.TorsoCloth,(x,v)=>x with{TorsoCloth=v});
        Toggle("Torso leather",a.TorsoLeather,(x,v)=>x with{TorsoLeather=v});
        Toggle("Torso metal",a.TorsoMetal,(x,v)=>x with{TorsoMetal=v});
        Toggle("Head cloth",a.HeadCloth,(x,v)=>x with{HeadCloth=v});
        Toggle("Head leather",a.HeadLeather,(x,v)=>x with{HeadLeather=v});
        Toggle("Head metal",a.HeadMetal,(x,v)=>x with{HeadMetal=v});
        Toggle("Upper arm cloth",a.UpperArmCloth,(x,v)=>x with{UpperArmCloth=v});
        Toggle("Upper arm leather",a.UpperArmLeather,(x,v)=>x with{UpperArmLeather=v});
        Toggle("Lower arm cloth",a.LowerArmCloth,(x,v)=>x with{LowerArmCloth=v});
        Toggle("Lower arm leather",a.LowerArmLeather,(x,v)=>x with{LowerArmLeather=v});
        Toggle("Upper leg cloth",a.UpperLegCloth,(x,v)=>x with{UpperLegCloth=v});
        Toggle("Upper leg leather",a.UpperLegLeather,(x,v)=>x with{UpperLegLeather=v});
        Toggle("Upper leg metal",a.UpperLegMetal,(x,v)=>x with{UpperLegMetal=v});
        Toggle("Foot cloth",a.FootCloth,(x,v)=>x with{FootCloth=v});
        Toggle("Foot leather",a.FootLeather,(x,v)=>x with{FootLeather=v});
    }
    private static string WeaponStats(string name,string material,IDefinitionStore definitions,IDerivedStatsService derived)
    {
        try
        {
            var item=DefaultWeaponCatalog.Build(name,definitions,EntityId.New(),new DefinitionId(material));
            if(item is null)return "Weapon unavailable";
            var stats=derived.ComputeItem(item,null,definitions);
            var damageType=stats.DamagePotentialByPart?.Values.FirstOrDefault() is { } profile?profile.DamageType.ToString():"Mixed";
            return $"Damage {stats.DamagePotential:F1} | {damageType} | Reach {stats.WeaponReachTiles:F2}\nSpeed {stats.AttackSpeedFactor:F2} | Mass {stats.TotalMass:F1}";
        }
        catch(Exception e){return "Stats unavailable: "+e.Message;}
    }
    private static void Choice(Container parent,string label,string[] options,string selected,Action<string> changed)
    {
        var row=new HBoxContainer();parent.AddChild(row);row.AddChild(GameControls.Text(label,14));
        var field=new OptionButton{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        foreach(var option in options)field.AddItem(option);
        field.Select(Math.Max(0,Array.IndexOf(options,selected)));
        field.ItemSelected+=i=>changed(options[(int)i]);row.AddChild(field);
    }
    private static void Number(Container parent,string label,double value,double min,double max,double step,Action<double> changed)
    {
        var row=new HBoxContainer();parent.AddChild(row);row.AddChild(GameControls.Text(label,14));
        var field=new SpinBox{MinValue=min,MaxValue=max,Step=step,Value=value,SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        field.ValueChanged+=v=>changed(v);row.AddChild(field);
    }
}
