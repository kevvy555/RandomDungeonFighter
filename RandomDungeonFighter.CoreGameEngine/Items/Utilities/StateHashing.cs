using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Items.Utilities
{
    public static class StateHashing
    {
        /// <summary>
        /// Deterministic hash based on stable ordering and key mutable fields only.
        /// </summary>
        public static string ComputeItemHash(ItemInstance item, IDefinitionStore defs)
        {
            var sb = new StringBuilder();
            sb.Append("item|").Append(item.ItemId.Value).Append('|').Append(item.DefinitionVersion.Value)
              .Append('|').Append(item.RootPartId.Value);

            foreach (var p in DeterministicOrdering.PartsById(item))
            {
                sb.Append("p|")
                  .Append(p.PartId.Value).Append('|')
                  .Append(p.DefinitionId.Value).Append('|')
                  .Append(p.MaterialId.Value).Append('|')
                  .Append(p.MQ).Append('|')
                  .Append(p.AQ).Append('|')
                  .Append(p.Transform.X).Append('|')
                  .Append(p.Transform.Y).Append('|')
                  .Append(p.Transform.RotationDeg).Append('|')
                  .Append(p.Transform.ScaleX).Append('|')
                  .Append(p.Transform.ScaleY).Append('|')
                  .Append(p.Durability.Current01).Append('|')
                  .Append(p.Instability.Current);
            }

            foreach (var c in DeterministicOrdering.ConnectionsByKey(item))
            {
                sb.Append("c|")
                  .Append(c.ParentPartId.Value).Append('|')
                  .Append(c.ChildPartId.Value).Append('|')
                  .Append(c.AnchorKind).Append('|')
                  .Append(c.AnchorSlotId ?? string.Empty);
            }

            using var sha = SHA256.Create();
            var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()));
            return Convert.ToHexString(hash);
        }
    }
}
