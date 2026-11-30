using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Items.Definitions;

/// <summary>Validation and stable identity for authoring existing library definitions.
/// Draft edits do not affect the live library until a successful save.</summary>
public sealed class PartAuthoringEditor(StubPartDefinitionService library)
{
    public IReadOnlyList<PartAuthoringDefinition> Parts => library.GetAllParts();
    public PartAuthoringDefinition NewPart() => new(new DefinitionId($"custom_{Guid.NewGuid():N}"),
        "New Part",PartCategory.Structural,40,120,1,[],null);

    public void Save(PartAuthoringDefinition draft,bool creating)
    {
        ArgumentNullException.ThrowIfNull(draft);
        Validate(draft);
        var exists=library.GetPartById(draft.Id.Value) is not null;
        if(creating==exists)
            throw new InvalidOperationException(creating?"Part ID already exists.":"Part no longer exists.");
        library.SavePart(draft with { DisplayName=draft.DisplayName.Trim(),Anchors=draft.Anchors.ToArray(),
            AllowedMaterialCategories=draft.AllowedMaterialCategories?.ToHashSet() });
    }

    public void Delete(DefinitionId id)
    {
        if(library.GetPartById(id.Value) is null)throw new InvalidOperationException("Part no longer exists.");
        library.DeletePart(id);
    }

    public static AnchorAuthoringDef NewAnchor(PartAuthoringDefinition part,AnchorKind kind,
        double x=.5,double y=.5,double z=.5)
    {
        var prefix=kind==AnchorKind.Major?"major_":"augment_";
        var slots=part.Anchors.Select(a=>a.AnchorSlotId).ToHashSet(StringComparer.Ordinal);
        var index=0;
        while(slots.Contains(prefix+index))index++;
        return new AnchorAuthoringDef(prefix+index,kind,x,y,false,1,NormalizedZ:z);
    }

    public static void Validate(PartAuthoringDefinition part)
    {
        if(string.IsNullOrWhiteSpace(part.Id.Value)||string.IsNullOrWhiteSpace(part.DisplayName))
            throw new ArgumentException("Part ID and name are required.");
        if(!Enum.IsDefined(part.Category)||!Enum.IsDefined(part.CombatDamageType))
            throw new ArgumentException("Unknown part category or damage type.");
        if(!Positive(part.DefaultWidth)||!Positive(part.DefaultHeight)||!Positive(part.DefaultDepth))
            throw new ArgumentException("All three dimensions must be finite and positive.");
        if(!Nonnegative(part.ContactWeight)||!Nonnegative(part.Thickness))
            throw new ArgumentException("Contact weight and thickness must be finite and nonnegative.");
        if(part.AllowedMaterialCategories?.Any(c=>!Enum.IsDefined(c))==true)
            throw new ArgumentException("Unknown material category.");
        var slots=new HashSet<string>(StringComparer.Ordinal);
        foreach(var anchor in part.Anchors)
        {
            if(string.IsNullOrWhiteSpace(anchor.AnchorSlotId)||!slots.Add(anchor.AnchorSlotId))
                throw new ArgumentException("Anchor slot IDs must be nonempty and unique.");
            if(!Enum.IsDefined(anchor.Kind)||!Unit(anchor.NormalizedX)||!Unit(anchor.NormalizedY)||!Unit(anchor.NormalizedZ))
                throw new ArgumentException("Anchor XYZ must be between 0 and 1.");
            if(anchor.MaxChildren<1||(!anchor.AllowsMultipleChildren&&anchor.MaxChildren!=1)||
               !Positive(anchor.SnapRadiusLocal)||!double.IsFinite(anchor.SnapRotationDeg)||
               !OptionalFinite(anchor.ChildLocalSnapX)||!OptionalFinite(anchor.ChildLocalSnapY)||!OptionalFinite(anchor.ChildLocalSnapZ))
                throw new ArgumentException("Invalid anchor capacity or snap geometry.");
        }
    }

    private static bool Positive(double x)=>double.IsFinite(x)&&x>0;
    private static bool Nonnegative(double x)=>double.IsFinite(x)&&x>=0;
    private static bool Unit(double x)=>double.IsFinite(x)&&x>=0&&x<=1;
    private static bool OptionalFinite(double? x)=>!x.HasValue||double.IsFinite(x.Value);
}
