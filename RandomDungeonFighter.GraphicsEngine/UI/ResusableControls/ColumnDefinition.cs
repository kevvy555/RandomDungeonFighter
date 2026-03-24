using Microsoft.Xna.Framework;
using System;

namespace RandomDungeonFighter.GraphicsEngine.UI.ResusableControls
{
    /// <summary>
    /// Defines a single column in a generic <see cref="InventoryTableComponent{TRow}"/>.
    /// </summary>
    /// <typeparam name="TRow">The data type each row represents.</typeparam>
    public sealed class ColumnDefinition<TRow>
    {
        /// <summary>Column header label text.</summary>
        public string Label { get; }

        /// <summary>Minimum pixel width for the column.</summary>
        public int MinWidth { get; }

        /// <summary>Extracts the display string for this column from a row item.</summary>
        public Func<TRow, string> GetValue { get; }

        /// <summary>
        /// Optional: extracts a comparable value used for sorting this column.
        /// If null, the column header is rendered as plain text (not clickable for sort).
        /// </summary>
        public Func<TRow, IComparable>? GetSortKey { get; }

        /// <summary>
        /// Optional: returns a per-cell text colour override.
        /// Return null to use the default row text colour.
        /// </summary>
        public Func<TRow, Color?>? GetColor { get; }

        public ColumnDefinition(
            string label,
            int minWidth,
            Func<TRow, string> getValue,
            Func<TRow, IComparable>? getSortKey = null,
            Func<TRow, Color?>? getColor = null)
        {
            Label = label ?? throw new ArgumentNullException(nameof(label));
            MinWidth = minWidth;
            GetValue = getValue ?? throw new ArgumentNullException(nameof(getValue));
            GetSortKey = getSortKey;
            GetColor = getColor;
        }
    }
}
