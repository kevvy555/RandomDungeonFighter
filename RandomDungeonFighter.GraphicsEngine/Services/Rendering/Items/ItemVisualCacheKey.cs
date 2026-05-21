using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Items;

/// <summary>
/// Stable hash of item state that affects assembled visuals (parts, transforms, materials).
/// </summary>
public static class ItemVisualCacheKey
{
    public static string Compute(ItemInstance? item)
    {
        if (item is null || item.Parts.Count == 0)
            return string.Empty;

        var parts = new List<(Guid PartId, string DefId, string MatId, double X, double Y, double Rot, double Sx, double Sy, double W, double H)>();
        foreach (var p in item.Parts.Values)
        {
            if (p is null)
                continue;

            parts.Add((
                p.PartId.Value,
                p.DefinitionId.Value,
                p.MaterialId.Value ?? string.Empty,
                p.Transform.X,
                p.Transform.Y,
                p.Transform.RotationDeg,
                p.Transform.ScaleX,
                p.Transform.ScaleY,
                p.Width,
                p.Height));
        }

        parts.Sort((a, b) => a.PartId.CompareTo(b.PartId));

        var tags = new List<string>();
        if (item.Tags.Count > 0)
        {
            foreach (var tag in item.Tags)
            {
                if (!string.IsNullOrEmpty(tag))
                    tags.Add(tag);
            }

            tags.Sort(StringComparer.Ordinal);
        }

        var sb = new StringBuilder(256);
        foreach (var tag in tags)
            sb.Append("tag:").Append(tag).Append(';');

        foreach (var t in parts)
        {
            sb.Append(t.PartId).Append('|')
                .Append(t.DefId).Append('|')
                .Append(t.MatId).Append('|')
                .Append(t.X).Append('|')
                .Append(t.Y).Append('|')
                .Append(t.Rot).Append('|')
                .Append(t.Sx).Append('|')
                .Append(t.Sy).Append('|')
                .Append(t.W).Append('|')
                .Append(t.H).Append(';');
        }

        var bytes = Encoding.UTF8.GetBytes(sb.ToString());
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash);
    }
}
