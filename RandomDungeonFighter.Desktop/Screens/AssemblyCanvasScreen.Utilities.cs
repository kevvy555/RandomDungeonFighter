using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.Core.Items.Common;
using RandomDungeonFighter.Core.Items.Crafting;
using RandomDungeonFighter.Core.Items.Definitions;
using RandomDungeonFighter.Core.Items.Instances;
using RandomDungeonFighter.Core.Items.Validation;

namespace RandomDungeonFighter.Desktop.Screens
{
    /// <summary>
    /// Assembly Canvas Screen - Helper and utility methods
    /// </summary>
    public sealed partial class AssemblyCanvasScreen : IScreen
    {
        private void AddPartToCanvas(PartDefStub partDef, Vector2 position)
        {
            // If item is empty, create with this as root part
            if (_currentItem == null || _currentItem.Parts.Count == 0)
            {
                var rootPart = CreatePartInstanceFromUI(partDef, position);
                var result = _itemFacade.CreateEmptyItem(
                    rootPart,
                    new SchemaVersion(1),
                    _definitionStore.DefinitionVersion
                );
                _currentItem = result.Item;
            }
            else
            {
                // Create new part instance
                var newPart = CreatePartInstanceFromUI(partDef, position);
                
                // Add to item (not connected yet - user will snap it)
                _currentItem.Parts[newPart.PartId] = newPart;
            }

            // Sync UI
            SyncUIFromItemInstance();
            UpdateDerivedStats();
            
            // Select the newly added part
            _selectedPart = _placedParts.LastOrDefault();
        }

        private void GenerateAnchors(PlacedPart part)
        {
            part.Anchors.Clear();
            var width = part.Definition.DefaultWidth * part.Scale;
            var height = part.Definition.DefaultHeight * part.Scale;

            // Generate major anchors along the length (top and bottom for vertical parts)
            for (int i = 0; i < part.Definition.MajorAnchorCount; i++)
            {
                var t = part.Definition.MajorAnchorCount > 1 
                    ? i / (float)(part.Definition.MajorAnchorCount - 1) 
                    : 0.5f;
                
                var localY = (float)(-height / 2 + height * t);
                
                part.Anchors.Add(new AnchorPoint
                {
                    Type = AnchorType.Major,
                    LocalPosition = new Vector2(0, localY)
                });
            }

            // Generate augment anchors distributed around the part perimeter
            for (int i = 0; i < part.Definition.AugmentAnchorCount; i++)
            {
                // Distribute evenly around circle, starting at 45 degrees offset
                var angle = (MathHelper.PiOver4) + (i / (float)part.Definition.AugmentAnchorCount) * MathHelper.TwoPi;
                
                // Place anchors slightly outside the part boundary
                var radiusX = (float)(width / 2 + 8);  // 8 pixels outside
                var radiusY = (float)(height / 2 + 8);
                
                var localX = (float)(Math.Cos(angle) * radiusX);
                var localY = (float)(Math.Sin(angle) * radiusY);
                
                part.Anchors.Add(new AnchorPoint
                {
                    Type = AnchorType.Augment,
                    LocalPosition = new Vector2(localX, localY)
                });
            }
        }

        private void AddPartByCategory(PartCategory category, ref int cycleIndex)
        {
            var partsInCategory = _partService.GetPartsByCategory(category);
            if (partsInCategory.Count == 0)
                return;

            var part = partsInCategory[cycleIndex % partsInCategory.Count];
            cycleIndex++;

            var offset = new Vector2(
                (_placedParts.Count % 5 - 2) * 80,
                (_placedParts.Count / 5 - 1) * 80);
            
            AddPartToCanvas(part, offset);
        }

        private Vector2 CanvasToScreen(Vector2 canvasPos)
        {
            return _canvasCenter + (canvasPos * _canvasZoom);
        }

        private Vector2 ScreenToCanvas(Vector2 screenPos)
        {
            return (screenPos - _canvasCenter) / _canvasZoom;
        }

        private void FindSnapTarget(PlacedPart draggedPart)
        {
            _snapTargetPart = null;
            _snapTargetAnchor = null;

            float closestDistance = SnapDistance;

            // Check all other parts for nearby anchors
            foreach (var otherPart in _placedParts)
            {
                if (otherPart == draggedPart)
                    continue;

                foreach (var anchor in otherPart.Anchors)
                {
                    // Skip already connected anchors
                    if (anchor.ConnectedToPartId != null)
                        continue;

                    var anchorWorldPos = GetAnchorWorldPosition(otherPart, anchor);
                    var distance = Vector2.Distance(draggedPart.Position, anchorWorldPos);

                    if (distance < closestDistance)
                    {
                        closestDistance = distance;
                        _snapTargetPart = otherPart;
                        _snapTargetAnchor = anchor;
                    }
                }
            }
        }

        private void SnapToAnchor(PlacedPart part, PlacedPart targetPart, AnchorPoint targetAnchor)
        {
            // Determine anchor kind from type
            var anchorKind = targetAnchor.Type == AnchorType.Major 
                ? AnchorKind.Major 
                : AnchorKind.Augment;

            // Validation: Finishing parts can only attach to Major anchors, not Augment anchors
            if (anchorKind == AnchorKind.Augment && part.Definition.Category == PartCategory.Finishing)
            {
                // Reject this attachment - show visual feedback
                var violation = new ValidationViolation(
                    "FinishingPartToAugmentAnchor",
                    "Finishing parts can only attach to Major anchors, not Augment slots"
                );
                UpdateValidationErrors(new ValidationResult(
                    IsValid: false,
                    Violations: new[] { violation },
                    RepairPlan: null
                ));
                return;
            }

            // Find the anchor index in the target part so we can determine the slot ID
            var targetAnchorIndex = targetPart.Anchors.IndexOf(targetAnchor);
            if (targetAnchorIndex < 0)
            {
                // Anchor not found in part - shouldn't happen
                UpdateValidationErrors(new ValidationResult(
                    IsValid: false,
                    Violations: new[] { new ValidationViolation("AnchorNotFound", "Internal error: anchor not found in target part") },
                    RepairPlan: null
                ));
                return;
            }

            // Construct the anchor slot ID based on anchor type and index
            // Count how many anchors of this type come before this one to get the logical index
            var anchorTypePrefix = anchorKind == AnchorKind.Major ? "major" : "augment";
            var sameTypeIndex = 0;
            for (int i = 0; i < targetAnchorIndex; i++)
            {
                if (targetPart.Anchors[i].Type == targetAnchor.Type)
                    sameTypeIndex++;
            }
            var anchorSlotId = $"{anchorTypePrefix}_{sameTypeIndex}";

            // Move part to anchor position (visual feedback)
            var anchorWorldPos = GetAnchorWorldPosition(targetPart, targetAnchor);
            part.Position = anchorWorldPos;

            if (_currentItem != null && _currentItem.Parts.TryGetValue(part.Id, out var partInstance))
            {
                partInstance.Transform = new Transform2D(
                    anchorWorldPos.X,
                    anchorWorldPos.Y,
                    part.Rotation,
                    part.Scale,
                    part.Scale
                );
            }

            // Use Core's AttachPart service with the specific anchor slot ID
            var attachRequest = new AttachPartRequest(
                _currentItem.ItemId,
                targetPart.Id,
                part.Id,
                anchorKind,
                anchorSlotId
            );

            var ctx = CreateValidationContext();
            var result = _itemFacade.AttachPart(_currentItem, attachRequest, _definitionStore, _validationService, ctx);

            if (result.Validation.IsValid)
            {
                _currentItem = result.Item;
                
                // Clear previous errors since this succeeded
                _validationErrors.Clear();
                
                // Sync UI from Core result - this is critical for showing the connection
                SyncUIFromItemInstance();
                UpdateDerivedStats();
            }
            else
            {
                // Attachment failed - show why and revert
                UpdateValidationErrors(result.Validation);
                
                // Revert visual position change since attachment failed
                if (_currentItem.Parts.TryGetValue(part.Id, out var originalPartInstance))
                {
                    part.Position = new Vector2((float)originalPartInstance.Transform.X, (float)originalPartInstance.Transform.Y);
                }
            }
        }

        private Vector2 GetAnchorWorldPosition(PlacedPart part, AnchorPoint anchor)
        {
            // Rotate the local anchor position by the part's rotation
            var radians = MathHelper.ToRadians(part.Rotation);
            var cos = (float)Math.Cos(radians);
            var sin = (float)Math.Sin(radians);

            var rotatedX = anchor.LocalPosition.X * cos - anchor.LocalPosition.Y * sin;
            var rotatedY = anchor.LocalPosition.X * sin + anchor.LocalPosition.Y * cos;

            return new Vector2(
                part.Position.X + rotatedX,
                part.Position.Y + rotatedY);
        }

        private void UpdateConnectedPartPositions(PlacedPart movedPart, Vector2 delta, HashSet<EntityId> visited)
        {
            // Find all parts connected to this one (both children and parent)
            foreach (var anchor in movedPart.Anchors)
            {
                if (anchor.ConnectedToPartId == null)
                    continue;

                // Skip if we've already moved this part (prevents infinite recursion)
                if (visited.Contains(anchor.ConnectedToPartId.Value))
                    continue;

                // Find the connected part
                var connectedPart = _placedParts.Find(p => p.Id == anchor.ConnectedToPartId.Value);
                if (connectedPart == null)
                    continue;

                // Mark as visited
                visited.Add(connectedPart.Id);

                // Move the connected part by the same delta
                connectedPart.Position += delta;

                // Update Core transform for connected part
                if (_currentItem.Parts.TryGetValue(connectedPart.Id, out var partInstance))
                {
                    partInstance.Transform = new Transform2D(
                        connectedPart.Position.X,
                        connectedPart.Position.Y,
                        partInstance.Transform.RotationDeg,
                        partInstance.Transform.ScaleX,
                        partInstance.Transform.ScaleY
                    );
                }

                // Recursively update parts connected to this part
                UpdateConnectedPartPositions(connectedPart, delta, visited);
            }
        }

        private void CycleMaterial(PlacedPart part)
        {
            var materials = _materialService.GetAllMaterials();
            if (materials.Count == 0)
                return;

            MaterialDef? newMaterial = null;

            if (part.AssignedMaterial == null)
            {
                // Assign first material
                newMaterial = materials[0];
            }
            else
            {
                // Find current material index and move to next
                var currentIndex = -1;
                for (int i = 0; i < materials.Count; i++)
                {
                    if (materials[i].Id == part.AssignedMaterial.Id)
                    {
                        currentIndex = i;
                        break;
                    }
                }

                if (currentIndex >= 0)
                {
                    var nextIndex = (currentIndex + 1) % materials.Count;
                    newMaterial = materials[nextIndex];
                }
                else
                {
                    // Material not found, assign first
                    newMaterial = materials[0];
                }
            }

            if (newMaterial != null)
            {
                // Update UI part
                part.AssignedMaterial = newMaterial;

                // Update Core PartInstance
                if (_currentItem.Parts.TryGetValue(part.Id, out var partInstance))
                {
                    // Create new PartInstance with updated material (PartInstance is immutable)
                    var updatedPart = new PartInstance(
                        partInstance.PartId,
                        partInstance.DefinitionId,
                        newMaterial.Id, // Updated material
                        partInstance.MQ,
                        partInstance.AQ,
                        partInstance.Transform,
                        partInstance.Durability,
                        partInstance.Instability
                    );

                    _currentItem.Parts[part.Id] = updatedPart;
                    UpdateDerivedStats();
                }
            }
        }

        private void SaveAsTemplate()
        {
            if (_placedParts.Count == 0)
                return;

            // Generate a simple name based on timestamp
            var templateName = $"Item_{DateTime.Now:yyyyMMdd_HHmmss}";

            var template = new ItemTemplate
            {
                Name = templateName,
                ManufacturingQuality = _manufacturingQuality,
                AssemblyQuality = _assemblyQuality,
                Parts = new List<TemplatePart>()
            };

            // Create a mapping of part IDs to indices for connection references
            var partIndexMap = new Dictionary<EntityId, int>();
            for (int i = 0; i < _placedParts.Count; i++)
            {
                partIndexMap[_placedParts[i].Id] = i;
            }

            // Convert placed parts to template parts
            foreach (var part in _placedParts)
            {
                var templatePart = new TemplatePart
                {
                    PartDefinitionId = part.Definition.Id,
                    PositionX = part.Position.X,
                    PositionY = part.Position.Y,
                    Rotation = part.Rotation,
                    Scale = part.Scale,
                    MaterialId = part.AssignedMaterial?.Id.Value,
                    Connections = new List<TemplateAnchorConnection>()
                };

                // Save anchor connections
                for (int anchorIdx = 0; anchorIdx < part.Anchors.Count; anchorIdx++)
                {
                    var anchor = part.Anchors[anchorIdx];
                    if (anchor.ConnectedToPartId != null && partIndexMap.TryGetValue(anchor.ConnectedToPartId.Value, out var connectedPartIdx))
                    {
                        templatePart.Connections.Add(new TemplateAnchorConnection
                        {
                            AnchorIndex = anchorIdx,
                            ConnectedPartIndex = connectedPartIdx,
                            ConnectedAnchorIndex = anchor.ConnectedToAnchorIndex ?? 0
                        });
                    }
                }

                template.Parts.Add(templatePart);
            }

            _templateStorage.SaveTemplate(template);
        }

        private PartInstance CreatePartInstanceFromUI(PartDefStub partDef, Vector2 position)
        {
            // Find the first material by default (we can improve material selection later)
            var defaultMaterialId = new DefinitionId("mat_iron");
            var defaultMaterial = _materialService.GetMaterialById(defaultMaterialId);

            return new PartInstance(
                partId: EntityId.New(),
                definitionId: new DefinitionId(partDef.Id),
                materialId: defaultMaterial?.Id ?? new DefinitionId("mat_iron"),
                mq: (int)(_manufacturingQuality * 100),
                aq: (int)(_assemblyQuality * 100),
                transform: new Transform2D(
                    position.X,
                    position.Y,
                    0,
                    1,
                    1
                ),
                durability: new DurabilityState(1.0),
                instability: new InstabilityState(0)
            );
        }

        private int FindAnchorIndexBySlotId(PlacedPart part, string slotId)
        {
            // Extract the number from the slot ID (e.g., "major_0" -> 0, "augment_2" -> 2)
            var slotParts = slotId.Split('_');
            if (slotParts.Length == 2 && int.TryParse(slotParts[1], out var index))
            {
                if (index >= 0 && index < part.Anchors.Count)
                    return index;
            }
            return -1;
        }

        private int FindAvailableAnchorIndexExcluding(PlacedPart part, AnchorKind kind, HashSet<int> excludedIndices)
        {
            var targetType = kind == AnchorKind.Augment ? AnchorType.Augment : AnchorType.Major;

            for (var i = 0; i < part.Anchors.Count; i++)
            {
                if (excludedIndices.Contains(i))
                    continue;
                    
                var anchor = part.Anchors[i];
                if (anchor.Type == targetType && anchor.ConnectedToPartId == null)
                    return i;
            }

            return -1;
        }

        private int FindAvailableAnchorIndex(PlacedPart part, AnchorKind kind)
        {
            var targetType = kind == AnchorKind.Augment ? AnchorType.Augment : AnchorType.Major;

            for (var i = 0; i < part.Anchors.Count; i++)
            {
                var anchor = part.Anchors[i];
                if (anchor.Type == targetType && anchor.ConnectedToPartId == null)
                    return i;
            }

            return -1;
        }

        private ValidationContext CreateValidationContext()
        {
            return new ValidationContext(
                GameMode.PvE,
                _definitionStore.DefinitionVersion,
                _definitionStore.Limits,
                ValidationScope.Assembly
            );
        }

        private Vector2[] GetRotatedRectangleCorners(Vector2 center, float width, float height, float degrees)
        {
            var radians = MathHelper.ToRadians(degrees);
            var cos = (float)Math.Cos(radians);
            var sin = (float)Math.Sin(radians);
            
            var halfW = width / 2;
            var halfH = height / 2;

            return new[]
            {
                RotatePoint(new Vector2(-halfW, -halfH), cos, sin, center),
                RotatePoint(new Vector2(halfW, -halfH), cos, sin, center),
                RotatePoint(new Vector2(halfW, halfH), cos, sin, center),
                RotatePoint(new Vector2(-halfW, halfH), cos, sin, center)
            };
        }

        private Vector2 RotatePoint(Vector2 point, float cos, float sin, Vector2 center)
        {
            return new Vector2(
                point.X * cos - point.Y * sin + center.X,
                point.X * sin + point.Y * cos + center.Y
            );
        }
    }
}
