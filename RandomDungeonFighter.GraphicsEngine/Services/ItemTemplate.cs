using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;

namespace RandomDungeonFighter.GraphicsEngine.Services
{
    /// <summary>
    /// Represents a saved item template that can be loaded and modified
    /// </summary>
    public sealed class ItemTemplate
    {
        public string Name { get; set; } = string.Empty;
        public DateTime CreatedDate { get; set; }
        public float ManufacturingQuality { get; set; }
        public float AssemblyQuality { get; set; }
        public List<TemplatePart> Parts { get; set; } = new();
    }

    /// <summary>
    /// Represents a part in a saved template
    /// </summary>
    public sealed class TemplatePart
    {
        public string PartDefinitionId { get; set; } = string.Empty;
        public float PositionX { get; set; }
        public float PositionY { get; set; }
        public float Rotation { get; set; }
        public float Scale { get; set; }
        public string? MaterialId { get; set; }
        public List<TemplateAnchorConnection> Connections { get; set; } = new();
    }

    /// <summary>
    /// Represents an anchor connection in a template
    /// </summary>
    public sealed class TemplateAnchorConnection
    {
        public int AnchorIndex { get; set; }
        public int ConnectedPartIndex { get; set; }
        public int ConnectedAnchorIndex { get; set; }
    }
}
