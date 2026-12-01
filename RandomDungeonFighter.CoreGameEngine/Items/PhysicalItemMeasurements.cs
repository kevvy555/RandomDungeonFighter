using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Items;

/// <summary>Physical projection of the authored assembly. Editing coordinates remain in
/// authoring units; dimensions, volume and mass at the simulation boundary use SI.</summary>
public static class PhysicalItemMeasurements
{
    public const float CatalogueMetresPerUnit=.005f;

    public static bool TryGetScale(ItemPartComponent part,IDefinitionStore defs,out double scale)
    {
        scale=1;
        if(!defs.TryGetPart(part.DefinitionId,out var definition) ||
            definition.MetresPerAuthoringUnit is not { } value)return false;
        if(!double.IsFinite(value)||value<=0)throw new InvalidOperationException("Invalid physical catalogue scale.");
        scale=value;
        return true;
    }

    public static double Density(MaterialDef material)
        => material.PhysicalDensityKgPerM3??material.BaseProps.Density;

    public static Vector3 Size(ItemPartComponent part,double scale)
        => new((float)(Math.Abs(part.Width*part.Transform.ScaleX)*scale),
            (float)(Math.Abs(part.Height*part.Transform.ScaleY)*scale),
            (float)(Math.Abs(part.Depth*part.Transform.ScaleZ)*scale));

    public static double Volume(ItemPartComponent part,double scale)
        => Math.Abs(part.Width*part.Height*part.Depth*part.Transform.ScaleX*
            part.Transform.ScaleY*part.Transform.ScaleZ)*scale*scale*scale;

    public static double Mass(ItemPartComponent part,double scale,MaterialDef material)
        => Volume(part,scale)*Density(material);

    public static double MaterialCost(PartDef part,MaterialDef material)
    {
        var scale=part.MetresPerAuthoringUnit??1;
        return part.DefaultWidth*part.DefaultHeight*part.DefaultDepth*scale*scale*scale*Density(material);
    }

    /// <summary>Longest distance from the actual grip to an intact non-augment part corner.</summary>
    public static double Reach(ItemInstance item,IDefinitionStore defs)
    {
        if(!item.Parts.TryGetValue(item.RootPartId,out var root))return 0;
        double reach=0;
        foreach(var part in item.Parts.Values)
        {
            if(part.Durability.Current01<=0||!defs.TryGetPart(part.DefinitionId,out var definition)||
                definition.Category==PartCategory.Augment||!TryGetScale(part,defs,out var scale))continue;
            var offset=new Vector3((float)((part.Transform.X-root.Transform.X)*scale),
                (float)((part.Transform.Y-root.Transform.Y)*scale),(float)((part.Transform.Z-root.Transform.Z)*scale));
            var half=Size(part,scale)/2;
            var orientation=part.Transform.Orientation();
            for(var x=-1;x<=1;x+=2)
            for(var y=-1;y<=1;y+=2)
            for(var z=-1;z<=1;z+=2)
                reach=Math.Max(reach,(offset+Vector3.Transform(new Vector3(x*half.X,y*half.Y,z*half.Z),orientation)).Length());
        }
        return reach;
    }
}
