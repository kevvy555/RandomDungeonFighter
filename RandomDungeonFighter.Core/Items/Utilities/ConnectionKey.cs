using System;
using RandomDungeonFighter.Core.Items.Common;
using RandomDungeonFighter.Core.Items.Instances;

namespace RandomDungeonFighter.Core.Items.Utilities
{
    public static class ConnectionKey
    {
        public static string Of(ConnectionInstance c)
            => Of(c.ParentPartId.Value.ToString(), c.ChildPartId.Value.ToString(), c.AnchorKind.ToString(), c.AnchorSlotId);

        public static string Of(string parentId, string childId, string kind, string? slot)
            => string.Concat(parentId, "|", childId, "|", kind, "|", slot ?? string.Empty);

        public static bool Matches(ConnectionInstance c, string key)
            => string.Equals(Of(c), key, StringComparison.Ordinal);
    }
}
