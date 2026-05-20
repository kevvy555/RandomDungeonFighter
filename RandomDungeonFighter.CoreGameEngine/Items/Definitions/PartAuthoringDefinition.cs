using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Items.Definitions
{
    public sealed record PartAuthoringDefinition(
        DefinitionId Id,
        string DisplayName,
        PartCategory Category,
        double DefaultWidth,
        double DefaultHeight,
        double DefaultDepth,
        IReadOnlyList<AnchorAuthoringDef> Anchors,
        SpriteRef? DefaultSprite,
        IReadOnlyList<SpriteRef>? VisualVariants = null,
        IReadOnlySet<MaterialCategory>? AllowedMaterialCategories = null,
        StructuralAssemblyRole StructuralAssemblyRole = StructuralAssemblyRole.Unspecified,
        FinishingAssemblyRole FinishingAssemblyRole = FinishingAssemblyRole.Unspecified,
        WeaponType CombatDamageType = WeaponType.Blunt,
        double ContactWeight = 0.2,
        double Thickness = 0.0,
        double? CompartmentMaxVolume = null,
        double? CompartmentMaxWeight = null,
        IReadOnlyList<BodyPartType>? WearableOnBodyParts = null)
    {
        public PartDef ToPartDef()
        {
            var anchors = Anchors.Select(a =>
            {
                var gripX = a.Kind == AnchorKind.Grip ? (a.NormalizedX - 0.5) * DefaultWidth : 0.0;
                var gripY = a.Kind == AnchorKind.Grip ? (a.NormalizedY - 0.5) * DefaultHeight : 0.0;
                return new AnchorDef(
                    AnchorSlotId: a.AnchorSlotId,
                    Kind: a.Kind,
                    AllowsMultipleChildren: a.AllowsMultipleChildren,
                    MaxChildren: a.MaxChildren,
                    Visual: a.Kind == AnchorKind.Grip
                        ? null
                        : new AnchorVisualDef(
                            LocalX: (a.NormalizedX - 0.5) * DefaultWidth,
                            LocalY: (a.NormalizedY - 0.5) * DefaultHeight,
                            SnapRotationDeg: a.SnapRotationDeg,
                            SnapRadiusLocal: a.SnapRadiusLocal,
                            Label: a.Label,
                            ChildLocalSnapX: a.ChildLocalSnapX,
                            ChildLocalSnapY: a.ChildLocalSnapY),
                    GripLocalXMetres: gripX,
                    GripLocalYMetres: gripY,
                    IsPrimaryGrip: a.IsPrimaryGrip);
            }).ToList();

            return new PartDef(
                Id: Id,
                DisplayName: DisplayName,
                Category: Category,
                DefaultWidth: DefaultWidth,
                DefaultHeight: DefaultHeight,
                DefaultDepth: DefaultDepth,
                Anchors: anchors,
                Effects: Array.Empty<EffectBinding>(),
                DefaultSprite: DefaultSprite,
                VisualVariants: VisualVariants,
                AllowedMaterialCategories: AllowedMaterialCategories,
                StructuralAssemblyRole: StructuralAssemblyRole,
                FinishingAssemblyRole: FinishingAssemblyRole,
                CombatDamageType: CombatDamageType,
                ContactWeight: ContactWeight,
                Thickness: Thickness,
                CompartmentMaxVolume: CompartmentMaxVolume,
                CompartmentMaxWeight: CompartmentMaxWeight,
                WearableOnBodyParts: WearableOnBodyParts);
        }

        public override string ToString() => DisplayName;
    }

    public sealed record AnchorAuthoringDef(
        string AnchorSlotId,
        AnchorKind Kind,
        double NormalizedX,
        double NormalizedY,
        bool AllowsMultipleChildren,
        int MaxChildren,
        double SnapRotationDeg = 0.0,
        double SnapRadiusLocal = 20.0,
        string? Label = null,
        double? ChildLocalSnapX = null,
        double? ChildLocalSnapY = null,
        /// <summary>When <see cref="Kind"/> is <see cref="AnchorKind.Grip"/>: marks the pivot used for melee and held-weapon rendering.</summary>
        bool IsPrimaryGrip = false);
}
