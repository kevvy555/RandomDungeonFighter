using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;

namespace RandomDungeonFighter.Desktop.Screens
{
    /// <summary>
    /// Assembly Canvas Screen - UI synchronization with Core item model
    /// </summary>
    public sealed partial class AssemblyCanvasScreen : IScreen
    {
        private void InitializeItem(PartAuthoringDefinition? initialPart, ItemTemplate? template)
        {
            // Load from template if provided
            if (template != null)
            {
                LoadFromTemplate(template);
                return;
            }

            // Create empty item using Core service
            if (initialPart != null)
            {
                // Create first part as PartInstance
                var rootPart = CreatePartInstanceFromUI(initialPart, Vector2.Zero);
                
                // Use Core service to create item
                var result = _itemFacade.CreateEmptyItem(
                    rootPart, 
                    new SchemaVersion(1), 
                    _definitionStore.DefinitionVersion
                );
                
                _currentItem = result.Item;
                
                // Sync UI from Core item
                SyncUIFromItemInstance();
                
                // Compute initial stats
                UpdateDerivedStats();
            }
            else
            {
                // No initial part - create completely empty item
                var itemId = EntityId.New();
                var rootPartId = EntityId.New();
                _currentItem = new ItemInstance(
                    new SchemaVersion(1),
                    _definitionStore.DefinitionVersion,
                    itemId,
                    rootPartId
                );
            }
        }

        private void LoadFromTemplate(ItemTemplate template)
        {
            // Set quality values from template
            _manufacturingQuality = template.ManufacturingQuality;
            _assemblyQuality = template.AssemblyQuality;

            // Create first part and initialize item
            if (template.Parts.Count == 0)
                return;

            var firstTemplatePart = template.Parts[0];
            var firstPartDef = _partService.GetPartById(firstTemplatePart.PartDefinitionId);
            if (firstPartDef == null)
                return;

            // Create root part
            var rootPart = new PartInstance(
                partId: EntityId.New(),
                definitionId: new DefinitionId(firstTemplatePart.PartDefinitionId),
                materialId: !string.IsNullOrEmpty(firstTemplatePart.MaterialId) 
                    ? new DefinitionId(firstTemplatePart.MaterialId)
                    : new DefinitionId("mat_iron"),
                mq: (int)(_manufacturingQuality * 100),
                aq: (int)(_assemblyQuality * 100),
                transform: new Transform2D(
                    firstTemplatePart.PositionX,
                    firstTemplatePart.PositionY,
                    firstTemplatePart.Rotation,
                    firstTemplatePart.Scale,
                    firstTemplatePart.Scale
                ),
                durability: new DurabilityState(1.0),
                instability: new InstabilityState(0)
            );

            // Create item with root part
            var createResult = _itemFacade.CreateEmptyItem(
                rootPart,
                new SchemaVersion(1),
                _definitionStore.DefinitionVersion
            );
            _currentItem = createResult.Item;

            // Track part mapping for connections
            var partIndexToEntityId = new Dictionary<int, EntityId>();
            partIndexToEntityId[0] = rootPart.PartId;

            var ctx = CreateValidationContext();

            // Add remaining parts using AttachPart
            for (int i = 1; i < template.Parts.Count; i++)
            {
                var templatePart = template.Parts[i];
                var partDef = _partService.GetPartById(templatePart.PartDefinitionId);
                if (partDef == null)
                    continue;

                // Create PartInstance
                var partInstance = new PartInstance(
                    partId: EntityId.New(),
                    definitionId: new DefinitionId(templatePart.PartDefinitionId),
                    materialId: !string.IsNullOrEmpty(templatePart.MaterialId)
                        ? new DefinitionId(templatePart.MaterialId)
                        : new DefinitionId("mat_iron"),
                    mq: (int)(_manufacturingQuality * 100),
                    aq: (int)(_assemblyQuality * 100),
                    transform: new Transform2D(
                        templatePart.PositionX,
                        templatePart.PositionY,
                        templatePart.Rotation,
                        templatePart.Scale,
                        templatePart.Scale
                    ),
                    durability: new DurabilityState(1.0),
                    instability: new InstabilityState(0)
                );

                // Add part to item (not connected yet)
                _currentItem.Parts[partInstance.PartId] = partInstance;
                partIndexToEntityId[i] = partInstance.PartId;
            }

            // Restore connections using Core's AttachPart
            foreach (var templatePart in template.Parts)
            {
                var partIndex = template.Parts.IndexOf(templatePart);
                if (!partIndexToEntityId.TryGetValue(partIndex, out var childPartId))
                    continue;

                foreach (var connection in templatePart.Connections)
                {
                    if (!partIndexToEntityId.TryGetValue(connection.ConnectedPartIndex, out var parentPartId))
                        continue;

                    // Use AttachPart to create proper connection
                    var attachRequest = new AttachPartRequest(
                        _currentItem.ItemId,
                        parentPartId,
                        childPartId,
                        AnchorKind.Major, // Template doesn't store kind, default to Major
                        null
                    );

                    // This will properly validate and create the connection
                    var result = _itemFacade.AttachPart(_currentItem, attachRequest, _definitionStore, _validationService, ctx);
                    if (result.Validation.IsValid)
                    {
                        _currentItem = result.Item;
                    }
                }
            }

            // Sync UI from loaded item
            SyncUIFromItemInstance();
            UpdateDerivedStats();
        }

        private void SyncUIFromItemInstance()
        {
            _placedParts.Clear();

            if (_currentItem == null)
                return;

            var placedById = new Dictionary<EntityId, PlacedPart>();

            foreach (var partInstance in _currentItem.Parts.Values)
            {
                var partDef = _partService.GetPartById(partInstance.DefinitionId.Value);
                if (partDef == null)
                    continue;

                var placedPart = new PlacedPart
                {
                    Id = partInstance.PartId,
                    Definition = partDef,
                    Position = new Vector2((float)partInstance.Transform.X, (float)partInstance.Transform.Y),
                    Rotation = (float)partInstance.Transform.RotationDeg,
                    Scale = (float)partInstance.Transform.ScaleX,
                    AssignedMaterial = _materialService.GetMaterialById(partInstance.MaterialId)
                };

                GenerateAnchors(placedPart);

                _placedParts.Add(placedPart);
                placedById[placedPart.Id] = placedPart;
            }

            // Create a dict to track which child anchors have been used (for child parts with multiple major anchors)
            var usedChildAnchors = new Dictionary<EntityId, HashSet<int>>();

            foreach (var connection in _currentItem.Connections)
            {
                if (!placedById.TryGetValue(connection.ParentPartId, out var parentPart))
                    continue;
                if (!placedById.TryGetValue(connection.ChildPartId, out var childPart))
                    continue;

                // Find parent anchor by AnchorSlotId (e.g., "major_0", "augment_2")
                var parentAnchorIndex = -1;
                var childAnchorIndex = -1;

                if (!string.IsNullOrEmpty(connection.AnchorSlotId))
                {
                    // Use the Core's AnchorSlotId to find the exact anchor on the parent
                    parentAnchorIndex = FindAnchorIndexBySlotId(parentPart, connection.AnchorSlotId);
                    
                    if (parentAnchorIndex >= 0)
                    {
                        // Successfully found by slot ID
                    }
                }
                
                if (parentAnchorIndex < 0)
                {
                    // Fallback: find first available anchor of the right kind
                    parentAnchorIndex = FindAvailableAnchorIndex(parentPart, connection.AnchorKind);
                }
                
                if (parentAnchorIndex < 0)
                {
                    // Could not find parent anchor - skip this connection
                    continue;
                }

                // For child, find the first available anchor of the same kind that hasn't been used for this child
                // But only if the child part actually has anchors (augments have none)
                if (childPart.Anchors.Count > 0)
                {
                    if (!usedChildAnchors.ContainsKey(childPart.Id))
                        usedChildAnchors[childPart.Id] = new HashSet<int>();
                        
                    childAnchorIndex = FindAvailableAnchorIndexExcluding(childPart, connection.AnchorKind, usedChildAnchors[childPart.Id]);

                    if (childAnchorIndex >= 0)
                    {
                        // Mark this child anchor as used
                        usedChildAnchors[childPart.Id].Add(childAnchorIndex);
                    }
                }
                // If child has no anchors (like augments), that's OK - we still set the parent anchor connection

                var parentAnchor = parentPart.Anchors[parentAnchorIndex];

                // Set connection metadata on parent anchor
                parentAnchor.ConnectedToPartId = childPart.Id;
                parentAnchor.ConnectedToAnchorIndex = childAnchorIndex; // May be -1 for parts with no anchors

                // Only set child anchor connection if child has anchors
                if (childAnchorIndex >= 0)
                {
                    var childAnchor = childPart.Anchors[childAnchorIndex];
                    childAnchor.ConnectedToPartId = parentPart.Id;
                    childAnchor.ConnectedToAnchorIndex = parentAnchorIndex;
                }
            }
        }

        private void UpdateDerivedStats()
        {
            if (_currentItem == null)
            {
                _currentDerivedStats = null;
                return;
            }

            _currentDerivedStats = _itemFacade.ComputeDerived(_currentItem, null, _definitionStore);
        }

        private void UpdateValidationErrors(ValidationResult validation)
        {
            _validationErrors = validation.Violations.ToList();
        }
    }
}
