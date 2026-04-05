using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Items.Definitions
{
    /// <summary>
    /// Data-driven part definition. Effects are bindings to EffectDef ids.
    /// </summary>
    public sealed record PartDef(
        DefinitionId Id,
        string DisplayName,
        PartCategory Category,
        double DefaultWidth,
        double DefaultHeight,
        double DefaultDepth,
        IReadOnlyList<AnchorDef> Anchors,
        IReadOnlyList<EffectBinding> Effects,
        SpriteRef? DefaultSprite,
        IReadOnlySet<MaterialCategory>? AllowedMaterialCategories = null);

    /// <summary>
    /// Defines an attachment slot on a part.
    /// </summary>
    public sealed record AnchorDef(
        string AnchorSlotId,
        AnchorKind Kind,
        bool AllowsMultipleChildren,
        int MaxChildren,
        AnchorVisualDef? Visual = null
    );

    public sealed record SpriteRef(string AssetPath);

    public sealed record EffectBinding(
        DefinitionId EffectDefId,
        DurationSpec? DurationOverride = null);

    public sealed record DurationSpec(double Seconds, bool RefreshOnReapply);
}
