using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Items;

/// <summary>
/// Standard two-part sword for assembly layout and parity tests (struct_handle + finish_blade_short).
/// </summary>
internal static class ItemAssemblyTestFixture
{
    internal static readonly SchemaVersion TestSchema = new(1);
    internal static readonly DefinitionVersion TestDefinitionVersion = new("v1.0");

    internal static IDefinitionStore CreateDefinitionStore() =>
        new StubDefinitionStore(new StubPartDefinitionService(), new StubMaterialDefinitionService());

    internal static ItemInstance CreateTwoPartSword()
    {
        var itemId = new EntityId(Guid.Parse("a1000000-0000-0000-0000-000000000001"));
        var rootId = new EntityId(Guid.Parse("a1000000-0000-0000-0000-000000000002"));
        var bladeId = new EntityId(Guid.Parse("a2000000-0000-0000-0000-000000000002"));

        var item = new ItemInstance(TestSchema, TestDefinitionVersion, itemId, rootId);

        item.Parts[rootId] = new ItemPartComponent(
            rootId,
            new DefinitionId("struct_handle"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0,
            height: 0,
            depth: 0);

        item.Parts[bladeId] = new ItemPartComponent(
            bladeId,
            new DefinitionId("finish_blade_short"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            new Transform3D(0, 0.3, 0, 0, 1, 1, 1),
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0,
            height: 0,
            depth: 0);

        return item;
    }

    internal static ItemInstance CreateEmptyItem()
    {
        var itemId = EntityId.New();
        var rootId = EntityId.New();
        return new ItemInstance(TestSchema, TestDefinitionVersion, itemId, rootId);
    }

    /// <summary>Legacy HEAD layout formulas for parity comparison (no GPU).</summary>
    internal static bool TryComputeLegacyHeadLayout(
        ItemInstance item,
        IDefinitionStore defs,
        int targetWidth,
        int targetHeight,
        out List<(float ScreenX, float ScreenY, float WidthPx, float HeightPx)> parts)
    {
        parts = new List<(float, float, float, float)>();
        if (!RandomDungeonFighter.CoreGameEngine.Items.Assembly.WeaponAssemblyBounds.TryGetUnionAabbPx(
                item, defs, out var minX, out var minY, out var maxX, out var maxY))
            return false;

        var boundsW = maxX - minX;
        var boundsH = maxY - minY;
        var centreX = (minX + maxX) / 2f;
        var centreY = (minY + maxY) / 2f;
        const float padded = 1f;
        var scale = MathF.Min(targetWidth * padded / boundsW, targetHeight * padded / boundsH);
        var halfW = targetWidth / 2f;
        var halfH = targetHeight / 2f;

        foreach (var (_, part) in item.Parts)
        {
            if (part is null)
                continue;

            var (w, h, _) = RandomDungeonFighter.CoreGameEngine.Items.Utilities.ItemPartDisplayExtents.ResolveMetres(part, defs);
            var screenX = halfW + (float)(part.Transform.X - centreX) * scale;
            var screenY = halfH + (float)(part.Transform.Y - centreY) * scale;
            var pw = MathF.Max((float)(w * part.Transform.ScaleX) * scale, 4f);
            var ph = MathF.Max((float)(h * part.Transform.ScaleY) * scale, 4f);
            parts.Add((screenX, screenY, pw, ph));
        }

        return parts.Count > 0;
    }
}
