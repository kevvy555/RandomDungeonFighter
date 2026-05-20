using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto
{
    public sealed class PartLibraryDto
    {
        public int Version { get; set; } = 2;
        public List<PartDefinitionDto> Parts { get; set; } = new();
    }

    public sealed class PartDefinitionDto
    {
        public string Id { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public double DefaultWidth { get; set; }
        public double DefaultHeight { get; set; }
        public double DefaultDepth { get; set; } = 1.0;
        public string? SpriteAssetPath { get; set; }
        public List<string>? VisualVariantAssetPaths { get; set; }
        public List<string>? AllowedMaterialCategories { get; set; }
        public string StructuralAssemblyRole { get; set; } = "Unspecified";
        public string FinishingAssemblyRole { get; set; } = "Unspecified";
        public List<AnchorDefinitionDto> Anchors { get; set; } = new();
        public string CombatDamageType { get; set; } = "Blunt";
        public double ContactWeight { get; set; } = 0.2;
    }

    public sealed class AnchorDefinitionDto
    {
        public string AnchorSlotId { get; set; } = string.Empty;
        public string Kind { get; set; } = string.Empty;
        public double NormalizedX { get; set; }
        public double NormalizedY { get; set; }
        public bool AllowsMultipleChildren { get; set; }
        public int MaxChildren { get; set; }
        public double SnapRotationDeg { get; set; }
        public double SnapRadiusLocal { get; set; }
        public string? Label { get; set; }
        public double? ChildLocalSnapX { get; set; }
        public double? ChildLocalSnapY { get; set; }
        public bool IsPrimaryGrip { get; set; }
    }
}
