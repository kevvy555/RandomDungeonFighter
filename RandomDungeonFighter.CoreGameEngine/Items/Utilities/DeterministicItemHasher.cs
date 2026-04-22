using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Items.Utilities
{
    /// <summary>
    /// Deterministic hash of the item's structural state (parts + connections + transforms + material + quality).
    /// Useful for caching derived stats.
    /// </summary>
    public static class DeterministicItemHasher
    {
        public static string Hash(ItemInstance item)
        {
            var sb = new StringBuilder();

            sb.Append(item.SchemaVersion.Value).Append('|');
            sb.Append(item.DefinitionVersion.Value).Append('|');
            sb.Append(item.ItemId.Value).Append('|');
            sb.Append(item.RootPartId.Value).Append('|');

            foreach (var p in item.Parts.Values.OrderBy(p => p.PartId.Value))
            {
                sb.Append("P:");
                sb.Append(p.PartId.Value).Append(',');
                sb.Append(p.DefinitionId.Value).Append(',');
                sb.Append(p.MaterialId.Value).Append(',');
                sb.Append(p.MQ).Append(',');
                sb.Append(p.AQ).Append(',');
                sb.Append(p.Transform.X.ToString("R")).Append(',');
                sb.Append(p.Transform.Y.ToString("R")).Append(',');
                sb.Append(p.Transform.RotationDeg.ToString("R")).Append(',');
                sb.Append(p.Transform.ScaleX.ToString("R")).Append(',');
                sb.Append(p.Transform.ScaleY.ToString("R")).Append('|');
            }

            foreach (var c in item.Connections
                .OrderBy(c => c.AnchorKind)
                .ThenBy(c => c.ParentPartId.Value)
                .ThenBy(c => c.ChildPartId.Value)
                .ThenBy(c => c.AnchorSlotId, StringComparer.Ordinal))
            {
                sb.Append("C:");
                sb.Append(c.AnchorKind).Append(',');
                sb.Append(c.ParentPartId.Value).Append(',');
                sb.Append(c.ChildPartId.Value).Append(',');
                sb.Append(c.AnchorSlotId ?? "").Append('|');
            }

            using var sha = SHA256.Create();
            var bytes = Encoding.UTF8.GetBytes(sb.ToString());
            var hash = sha.ComputeHash(bytes);
            return Convert.ToHexString(hash);
        }
    }
}
