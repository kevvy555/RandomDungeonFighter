using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;

namespace RandomDungeonFighter.Desktop.Screens
{
    /// <summary>
    /// Assembly Canvas Screen - User interaction and input handling
    /// </summary>
    public sealed partial class AssemblyCanvasScreen : IScreen
    {
        public void Update(GameTime gameTime)
        {
            var mouse = Mouse.GetState();
            var mousePos = new Vector2(mouse.X, mouse.Y);

            // Handle UI buttons
            if (mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released)
            {
                if (_backButtonRect.Contains(mousePos))
                {
                    _onBack();
                    return;
                }
                else if (_saveButtonRect.Contains(mousePos) && _currentItem != null)
                {
                    // Use Core's FinalizeItem before saving
                    var ctx = CreateValidationContext();
                    var result = _itemFacade.FinalizeItem(_currentItem, _definitionStore, _validationService, ctx);

                    if (result.Validation.IsValid)
                    {
                        _onItemComplete(result.Item);
                        return;
                    }
                    else
                    {
                        // Update validation errors for display
                        UpdateValidationErrors(result.Validation);
                        // Don't save - show errors to user
                    }
                }
                else if (_addStructuralButtonRect.Contains(mousePos))
                {
                    AddPartByCategory(PartCategory.Structural, ref _structuralIndex);
                }
                else if (_addFinishingButtonRect.Contains(mousePos))
                {
                    AddPartByCategory(PartCategory.Finishing, ref _finishingIndex);
                }
                else if (_addAugmentButtonRect.Contains(mousePos))
                {
                    AddPartByCategory(PartCategory.Augment, ref _augmentIndex);
                }
                else if (_saveTemplateButtonRect.Contains(mousePos) && _placedParts.Count > 0)
                {
                    SaveAsTemplate();
                }
                else if (_canvasRect.Contains(mousePos))
                {
                    HandleCanvasClick(mousePos);
                }
            }

            // Handle dragging
            if (mouse.LeftButton == ButtonState.Pressed && _draggedPart != null)
            {
                var canvasPos = ScreenToCanvas(mousePos);
                var newPosition = canvasPos - _dragOffset;
                var delta = newPosition - _draggedPart.Position;
                
                // Move the dragged part
                _draggedPart.Position = newPosition;

                // Update Core transform for dragged part
                if (_currentItem.Parts.TryGetValue(_draggedPart.Id, out var partInstance))
                {
                    partInstance.Transform = new Transform2D(
                        newPosition.X,
                        newPosition.Y,
                        partInstance.Transform.RotationDeg,
                        partInstance.Transform.ScaleX,
                        partInstance.Transform.ScaleY
                    );
                }
                
                // Move all connected parts
                UpdateConnectedPartPositions(_draggedPart, delta, new System.Collections.Generic.HashSet<EntityId> { _draggedPart.Id });
                
                // Check for snap targets
                FindSnapTarget(_draggedPart);
            }
            else if (mouse.LeftButton == ButtonState.Released && _draggedPart != null)
            {
                // Apply snap if found
                if (_snapTargetPart != null && _snapTargetAnchor != null)
                {
                    SnapToAnchor(_draggedPart, _snapTargetPart, _snapTargetAnchor);
                }
                
                _draggedPart = null;
                _snapTargetPart = null;
                _snapTargetAnchor = null;
            }

            // Handle keyboard shortcuts
            var keyboard = Keyboard.GetState();
            
            // Quality adjustments (always available)
            float qualityStep = 0.05f;
            
            // Q/A = Adjust Manufacturing Quality
            if (keyboard.IsKeyDown(Keys.Q) && !_prevKeyboard.IsKeyDown(Keys.Q))
            {
                _manufacturingQuality = Math.Clamp(_manufacturingQuality + qualityStep, 0f, 1f);
            }
            if (keyboard.IsKeyDown(Keys.A) && !_prevKeyboard.IsKeyDown(Keys.A))
            {
                _manufacturingQuality = Math.Clamp(_manufacturingQuality - qualityStep, 0f, 1f);
            }
            
            // W/S = Adjust Assembly Quality
            if (keyboard.IsKeyDown(Keys.W) && !_prevKeyboard.IsKeyDown(Keys.W))
            {
                _assemblyQuality = Math.Clamp(_assemblyQuality + qualityStep, 0f, 1f);
            }
            if (keyboard.IsKeyDown(Keys.S) && !_prevKeyboard.IsKeyDown(Keys.S))
            {
                _assemblyQuality = Math.Clamp(_assemblyQuality - qualityStep, 0f, 1f);
            }
            
            // Part-specific shortcuts
            if (_selectedPart != null)
            {
                // R = Rotate
                if (keyboard.IsKeyDown(Keys.R))
                {
                    _selectedPart.Rotation += 1.0f * (float)gameTime.ElapsedGameTime.TotalSeconds * 100f;
                }
                // M = Cycle material
                if (keyboard.IsKeyDown(Keys.M) && !_prevKeyboard.IsKeyDown(Keys.M))
                {
                    CycleMaterial(_selectedPart);
                }
                // Delete = Remove part (only once per key press)
                if (keyboard.IsKeyDown(Keys.Delete) && !_prevKeyboard.IsKeyDown(Keys.Delete))
                {
                    // Use Core's Detach service
                    var ctx = CreateValidationContext();
                    var result = _itemFacade.Detach(
                        _currentItem,
                        _selectedPart.Id,
                        _definitionStore,
                        _validationService,
                        ctx
                    );

                    _currentItem = result.Item;
                    _selectedPart = null;
                    
                    // Sync UI from Core result
                    SyncUIFromItemInstance();
                    UpdateDerivedStats();
                }
            }

            _prevMouse = mouse;
            _prevKeyboard = keyboard;
        }

        private void HandleCanvasClick(Vector2 screenPos)
        {
            var canvasPos = ScreenToCanvas(screenPos);

            // Check if clicking on existing part
            for (int i = _placedParts.Count - 1; i >= 0; i--)
            {
                var part = _placedParts[i];
                var width = (float)(part.Definition.DefaultWidth * part.Scale);
                var height = (float)(part.Definition.DefaultHeight * part.Scale);

                // Ensure minimum clickable size for very small parts (like augments)
                const float minClickableSize = 20f;
                var clickWidth = Math.Max(width, minClickableSize);
                var clickHeight = Math.Max(height, minClickableSize);

                var partRect = new RectangleF(
                    (float)(part.Position.X - clickWidth / 2),
                    (float)(part.Position.Y - clickHeight / 2),
                    clickWidth,
                    clickHeight);

                if (partRect.Contains(canvasPos.X, canvasPos.Y))
                {
                    _selectedPart = part;
                    _draggedPart = part;
                    _dragOffset = canvasPos - part.Position;
                    return;
                }
            }

            // Clicked on empty space
            _selectedPart = null;
        }
    }
}
