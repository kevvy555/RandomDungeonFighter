using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using RandomDungeonFighter.Application.Characters;
using RandomDungeonFighter.Desktop.Api;
using RandomDungeonFighter.Desktop.Input;
using RandomDungeonFighter.Desktop.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RandomDungeonFighter.Desktop.Screens;

public sealed class CharacterCreationAndSelection : IScreen
{
    private enum ScreenMode
    {
        Neutral,
        Create,
        Edit
    }

    private readonly SpriteFont? _font;
    private readonly Action _onBack;
    private readonly DesktopApiClient _api;
    private readonly CharacterService _characterService;
    private readonly GraphicsDevice _graphicsDevice;
    private readonly ControlDrawer _controlDrawer = new();
    private readonly MouseManager _mouse = new();
    private readonly KeyboardManager _keyboard = new();

    private Texture2D? _backgroundTexture;
    private List<Character> _characters = new();
    private Character? _selectedCharacter;
    private ScreenMode _mode = ScreenMode.Neutral;

    // UI Bounds
    private Rectangle _backButtonRect;
    private Rectangle _createNewButtonRect;
    private Rectangle _createButtonRect;
    private Rectangle _updateButtonRect;
    private Rectangle _setCurrentButtonRect;
    private Rectangle _deleteButtonRect;
    private List<Rectangle> _characterListRects = new();
    private Rectangle _imagePreviewRect;
    private Rectangle _raceDropdownButtonRect;
    private Rectangle _classDropdownButtonRect;

    // Form state
    private DropDown _raceDropdown = new();
    private DropDown _classDropdown = new();
    private TextEdit _characterNameEdit = new();
    private Texture2D? _previewImage;
    private int _lastOpenedDropdown = -1; // -1 = none, 0 = race, 1 = class

    // Input tracking
    private KeyboardState _prevKeyboard = Keyboard.GetState();
    private MouseState _prevMouse = Mouse.GetState();
    private int _selectedCharacterIndex = -1;
    private bool _charactersLoaded = false;

    public Character? CurrentCharacter => _characterService.GetCurrentCharacter();

    public CharacterCreationAndSelection(SpriteFont? font, DesktopApiClient api, CharacterService characterService, GraphicsDevice graphicsDevice, Action onBack)
    {
        _font = font;
        _api = api;
        _characterService = characterService;
        _graphicsDevice = graphicsDevice;
        _onBack = onBack;
        
        InitializeDropdowns();
        
        // Load characters asynchronously
        _ = LoadCharactersAsync();
        
        // If no characters loaded yet, start in Create mode
        if (_characters.Count == 0)
        {
            CreateNewCharacter();
        }
        
        // Initialize rectangles with safe defaults
        _raceDropdownButtonRect = new Rectangle(700, 112, 150, 24);
        _classDropdownButtonRect = new Rectangle(700, 152, 150, 24);
    }

    private void InitializeDropdowns()
    {
        _raceDropdown.Items.AddRange(new[] { "Elf", "Human", "Dwarf" });
        _raceDropdown.SelectedIndex = 1; // Default to Human
        
        _classDropdown.Items.AddRange(new[] { "Wizard", "Warrior" });
        _classDropdown.SelectedIndex = 1; // Default to Warrior
    }

    private async Task LoadCharactersAsync()
    {
        try
        {
            var doc = await _api.CharacterStore.GetAsync();
            _characters = doc.Characters ?? new();
            System.Diagnostics.Debug.WriteLine($"Loaded {_characters.Count} characters");
            
            // If no characters loaded, start in Create mode
            if (_characters.Count == 0)
            {
                CreateNewCharacter();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading characters: {ex.Message}");
            _characters = new();
            CreateNewCharacter();
        }
        finally
        {
            _charactersLoaded = true;
        }
    }

    public void Update(GameTime gameTime)
    {
        var k = Keyboard.GetState();
        var m = Mouse.GetState();

        _keyboard.Update(k);
        _mouse.Update(m);

        // Handle keyboard input for text edit
        if (_characterNameEdit.IsFocused)
        {
            HandleAllPressedKeys(k);
        }

        // Handle back button and escape key
        if (_keyboard.WasPressed(k, Keys.Escape))
        {
            _onBack();
            return;
        }

        if (_mouse.WasClicked(m))
        {
            var clickPos = m.Position;

            // Check back button first
            if (_backButtonRect.Contains(clickPos))
            {
                _onBack();
                goto ClickHandled;
            }

            // Check character list clicks BEFORE text field blur
            for (var i = 0; i < _characterListRects.Count; i++)
            {
                if (_characterListRects[i].Contains(clickPos))
                {
                    SelectCharacter(i);
                    goto ClickHandled;
                }
            }

            // Check dropdown items FIRST (if expanded) - BEFORE text field blur
            if (_raceDropdown.IsExpanded)
            {
                for (var i = 0; i < _raceDropdown.ItemRects.Count; i++)
                {
                    if (_raceDropdown.ItemRects[i].Contains(clickPos))
                    {
                        _raceDropdown.SelectedIndex = i;
                        _raceDropdown.IsExpanded = false;
                        _classDropdown.IsExpanded = false;
                        UpdateImagePreview();
                        goto ClickHandled;
                    }
                }
            }

            if (_classDropdown.IsExpanded)
            {
                for (var i = 0; i < _classDropdown.ItemRects.Count; i++)
                {
                    if (_classDropdown.ItemRects[i].Contains(clickPos))
                    {
                        _classDropdown.SelectedIndex = i;
                        _classDropdown.IsExpanded = false;
                        _raceDropdown.IsExpanded = false;
                        UpdateImagePreview();
                        goto ClickHandled;
                    }
                }
            }

            // Check dropdown buttons to toggle them - BEFORE text field blur
            if (_raceDropdownButtonRect.Contains(clickPos))
            {
                _raceDropdown.IsExpanded = !_raceDropdown.IsExpanded;
                if (_raceDropdown.IsExpanded)
                {
                    _classDropdown.IsExpanded = false;
                    _lastOpenedDropdown = 0; // Track race dropdown opened
                }
                goto ClickHandled;
            }

            if (_classDropdownButtonRect.Contains(clickPos))
            {
                _classDropdown.IsExpanded = !_classDropdown.IsExpanded;
                if (_classDropdown.IsExpanded)
                {
                    _raceDropdown.IsExpanded = false;
                    _lastOpenedDropdown = 1; // Track class dropdown opened
                }
                goto ClickHandled;
            }

            // Check form action buttons BEFORE text field blur
            if (_mode != ScreenMode.Create && _characters.Count > 0 && _createNewButtonRect.Contains(clickPos))
            {
                _raceDropdown.IsExpanded = false;
                _classDropdown.IsExpanded = false;
                CreateNewCharacter();
                goto ClickHandled;
            }

            if (_mode == ScreenMode.Create && _createButtonRect.Contains(clickPos))
            {
                _raceDropdown.IsExpanded = false;
                _classDropdown.IsExpanded = false;
                _ = CreateCharacter();
                goto ClickHandled;
            }

            if (_mode == ScreenMode.Edit && _updateButtonRect.Contains(clickPos))
            {
                _raceDropdown.IsExpanded = false;
                _classDropdown.IsExpanded = false;
                _ = UpdateCharacter();
                goto ClickHandled;
            }
            else if (_updateButtonRect.Contains(clickPos))
            {
                goto ClickHandled;
            }

            // Check character action buttons BEFORE text field blur
            if (_setCurrentButtonRect.Contains(clickPos) && _mode == ScreenMode.Edit)
            {
                SetAsCurrentCharacter();
                goto ClickHandled;
            }

            if (_deleteButtonRect.Contains(clickPos) && _mode == ScreenMode.Edit)
            {
                _raceDropdown.IsExpanded = false;
                _classDropdown.IsExpanded = false;
                _ = DeleteCharacter();
                goto ClickHandled;
            }

            // NOW check text edit focus - clicking on text edit focuses it
            if (_characterNameEdit.Bounds.Contains(clickPos))
            {
                _characterNameEdit.IsFocused = true;
                goto ClickHandled;
            }

            // Blur text edit if clicking elsewhere
            if (_characterNameEdit.IsFocused)
            {
                _characterNameEdit.IsFocused = false;
                goto ClickHandled;
            }

            // Close dropdowns if clicking elsewhere
            if (_raceDropdown.IsExpanded || _classDropdown.IsExpanded)
            {
                _raceDropdown.IsExpanded = false;
                _classDropdown.IsExpanded = false;
                _lastOpenedDropdown = -1; // Reset tracking
            }

            ClickHandled:;
        }

        _prevKeyboard = k;
        _prevMouse = m;
    }

    private void HandleAllPressedKeys(KeyboardState k)
    {
        for (var i = 0; i < k.GetPressedKeys().Length; i++)
        {
            var key = k.GetPressedKeys()[i];
            if (!_prevKeyboard.IsKeyDown(key))
            {
                _controlDrawer.HandleTextInput(_characterNameEdit, key, k);
            }
        }
    }

    private void SelectCharacter(int index)
    {
        if (index < 0 || index >= _characters.Count)
        {
            System.Diagnostics.Debug.WriteLine($"SelectCharacter: Invalid index {index}");
            return;
        }

        _selectedCharacterIndex = index;
        _selectedCharacter = _characters[index];
        _mode = ScreenMode.Edit;

        System.Diagnostics.Debug.WriteLine($"SelectCharacter: Selected character {_selectedCharacter.Name}");
        System.Diagnostics.Debug.WriteLine($"SelectCharacter: Mode set to {_mode}");

        // Populate form
        _characterNameEdit.Text = _selectedCharacter.Name;
        _characterNameEdit.IsFocused = false;
        
        var raceIndex = (int)_selectedCharacter.Race;
        var classIndex = (int)_selectedCharacter.Class;
        
        _raceDropdown.SelectedIndex = raceIndex;
        _classDropdown.SelectedIndex = classIndex;
        _raceDropdown.IsExpanded = false;
        _classDropdown.IsExpanded = false;
        _lastOpenedDropdown = -1;

        System.Diagnostics.Debug.WriteLine($"SelectCharacter: Form populated - Name: {_selectedCharacter.Name}, Race: {_selectedCharacter.Race}, Class: {_selectedCharacter.Class}");

        UpdateImagePreview();
    }

    private void CreateNewCharacter()
    {
        _characterNameEdit.Text = "";
        _characterNameEdit.IsFocused = true;
        _characterNameEdit.CursorPosition = 0;
        
        _raceDropdown.SelectedIndex = 1; // Human
        _classDropdown.SelectedIndex = 1; // Warrior
        _raceDropdown.IsExpanded = false;
        _classDropdown.IsExpanded = false;
        _lastOpenedDropdown = -1;

        _selectedCharacter = null;
        _selectedCharacterIndex = -1;
        _mode = ScreenMode.Create;

        UpdateImagePreview();
    }

    private async Task CreateCharacter()
    {
        if (string.IsNullOrWhiteSpace(_characterNameEdit.Text))
        {
            System.Diagnostics.Debug.WriteLine("Cannot create character - name is empty");
            return;
        }

        var newChar = new Character
        {
            Id = Guid.NewGuid(),
            Name = _characterNameEdit.Text.Trim(),
            Race = (CharacterRace)_raceDropdown.SelectedIndex,
            Class = (CharacterClass)_classDropdown.SelectedIndex
        };

        _characters.Add(newChar);
        System.Diagnostics.Debug.WriteLine($"Created character: {newChar.Name}");
        
        // Save to API first before changing UI state
        try
        {
            var doc = new CharactersDocument { Characters = _characters };
            await _api.CharacterStore.SaveAsync(doc);
            System.Diagnostics.Debug.WriteLine("Character saved");
            
            // Only update UI state after successful save
            SelectCharacter(_characters.Count - 1);
            
            // Auto-set newly created character as current
            SetAsCurrentCharacter();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error saving character: {ex.Message}");
            // Remove the character if save failed
            _characters.RemoveAt(_characters.Count - 1);
        }
    }

    private async Task UpdateCharacter()
    {
        if (_selectedCharacter == null)
        {
            System.Diagnostics.Debug.WriteLine("Cannot update - no character selected");
            return;
        }

        _selectedCharacter.Name = _characterNameEdit.Text.Trim();
        _selectedCharacter.Race = (CharacterRace)_raceDropdown.SelectedIndex;
        _selectedCharacter.Class = (CharacterClass)_classDropdown.SelectedIndex;

        System.Diagnostics.Debug.WriteLine($"Updated character: {_selectedCharacter.Name}");

        // Save to API
        try
        {
            var doc = new CharactersDocument { Characters = _characters };
            await _api.CharacterStore.SaveAsync(doc);
            System.Diagnostics.Debug.WriteLine("Character updated and saved");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error updating character: {ex.Message}");
        }
    }

    private async Task DeleteCharacter()
    {
        if (_selectedCharacter == null || _selectedCharacterIndex < 0)
        {
            System.Diagnostics.Debug.WriteLine("Cannot delete - no character selected");
            return;
        }

        System.Diagnostics.Debug.WriteLine($"Deleting character: {_selectedCharacter.Name}");

        // If deleting the current character, clear it
        if (_characterService.GetCurrentCharacter()?.Id == _selectedCharacter.Id)
            _characterService.SetCurrentCharacter(null);

        _characters.RemoveAt(_selectedCharacterIndex);
        _selectedCharacter = null;
        _selectedCharacterIndex = -1;
        _characterNameEdit.Text = "";
        
        // Save to API
        try
        {
            var doc = new CharactersDocument { Characters = _characters };
            await _api.CharacterStore.SaveAsync(doc);
            System.Diagnostics.Debug.WriteLine("Character deleted and saved");
            
            // Only change state after successful save
            if (_characters.Count == 0)
            {
                System.Diagnostics.Debug.WriteLine("No characters left, switching to Create mode");
                CreateNewCharacter();
            }
            else
            {
                _mode = ScreenMode.Neutral;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error deleting character: {ex.Message}");
        }
    }

    private void SetAsCurrentCharacter()
    {
        if (_selectedCharacter == null)
        {
            System.Diagnostics.Debug.WriteLine("Cannot set current - no character selected");
            return;
        }

        _characterService.SetCurrentCharacter(_selectedCharacter);
        System.Diagnostics.Debug.WriteLine($"Set current character: {_selectedCharacter.Name}");
    }

    private void UpdateImagePreview()
    {
        var race = (CharacterRace)_raceDropdown.SelectedIndex;
        var charClass = (CharacterClass)_classDropdown.SelectedIndex;

        var imagePath = GetImagePathForCharacter(race, charClass);
        
        // Try Content Pipeline first
        _previewImage = ContentCache.TryGet<Texture2D>(imagePath);
        
        // If not found, try direct file loading
        if (_previewImage == null)
        {
            _previewImage = LoadImageFromFile(imagePath);
        }
        
        if (_previewImage == null)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to load image: {imagePath}");
            if (!string.IsNullOrEmpty(ContentCache.LastError))
            {
                System.Diagnostics.Debug.WriteLine($"ContentCache Error: {ContentCache.LastError}");
            }
        }
    }

    private Texture2D? LoadImageFromFile(string imagePath)
    {
        try
        {
            // Convert content path to file path
            // Content paths are like "Players/Dwarf1"
            // We need to find the actual PNG file
            var possiblePaths = new[]
            {
                System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, $"images\\{imagePath}.png"),
                System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..\\..\\..\\images\\" + imagePath + ".png"),
                $"C:\\Users\\Kevin\\source\\repos\\RandomDungeonFighter2\\RandomDungeonFighter.Desktop\\images\\{imagePath}.png"
            };

            foreach (var filePath in possiblePaths)
            {
                if (System.IO.File.Exists(filePath))
                {
                    using (var stream = System.IO.File.OpenRead(filePath))
                    {
                        var texture = Texture2D.FromStream(_graphicsDevice, stream);
                        System.Diagnostics.Debug.WriteLine($"Loaded image from file: {filePath}");
                        return texture;
                    }
                }
            }

            System.Diagnostics.Debug.WriteLine($"Image file not found at any of these paths:");
            foreach (var path in possiblePaths)
            {
                System.Diagnostics.Debug.WriteLine($"  - {path}");
            }
            return null;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading image file {imagePath}: {ex.Message}");
            return null;
        }
    }

    private string GetImagePathForCharacter(CharacterRace race, CharacterClass charClass)
    {
        return charClass switch
        {
            CharacterClass.Warrior => race switch
            {
                CharacterRace.Dwarf => "images/Players/DwarfWarriorFront",
                CharacterRace.Elf => "images/Players/ElfWarriorFront",
                CharacterRace.Human => "images/Players/HumanWarriorFront",
                _ => "images/Players/DwarfWarriorFront"
            },
            CharacterClass.Wizard => "images/Old/Wizard",
            _ => "images/Old/Wizard"
        };
    }

    private string GetImagePathForCharacter(CharacterRace race, CharacterClass charClass, bool useBackImage)
    {
        if (!useBackImage)
        {
            return GetImagePathForCharacter(race, charClass);
        }

        return charClass switch
        {
            CharacterClass.Warrior => race switch
            {
                CharacterRace.Dwarf => "images/Players/DwarfWarriorBack",
                CharacterRace.Elf => "images/Players/ElfWarriorBack",
                CharacterRace.Human => "images/Players/HumanWarriorBack",
                _ => "images/Players/DwarfWarriorBack"
            },
            CharacterClass.Wizard => "images/Old/Wizard",
            _ => "images/Old/Wizard"
        };
    }

    public string? GetCurrentCharacterBackImagePath()
    {
        if (_characterService.GetCurrentCharacter() == null)
            return null;

        return GetImagePathForCharacter(_characterService.GetCurrentCharacter().Race, _characterService.GetCurrentCharacter().Class, useBackImage: true);
    }

    public void Draw(GameTime gameTime, SpriteBatch spriteBatch)
    {
        if (_font is null)
            return;

        EnsureBackground();

        var viewport = spriteBatch.GraphicsDevice.Viewport;
        spriteBatch.Begin();

        // Calculate centered content area based on background aspect ratio (1024x1536)
        const float bgAspectRatio = 1024f / 1536f; // ~0.667
        var viewportHeight = viewport.Height;
        var contentWidth = (int)(viewportHeight * bgAspectRatio);
        var contentHeight = viewportHeight;
        var contentStartX = (viewport.Width - contentWidth) / 2;

        // Draw black bars on sides to maintain aspect ratio
        var leftBarRect = new Rectangle(0, 0, contentStartX, viewportHeight);
        var rightBarRect = new Rectangle(contentStartX + contentWidth, 0, viewport.Width - (contentStartX + contentWidth), viewportHeight);
        
        var blackPixel = new Texture2D(spriteBatch.GraphicsDevice, 1, 1);
        blackPixel.SetData(new[] { Color.Black });
        spriteBatch.Draw(blackPixel, leftBarRect, Color.Black);
        spriteBatch.Draw(blackPixel, rightBarRect, Color.Black);

        // Draw background image in the centered content area
        if (_backgroundTexture is not null)
        {
            spriteBatch.Draw(_backgroundTexture, new Rectangle(contentStartX, 0, contentWidth, contentHeight), Color.White);
        }

        // Draw title (centered) with background
        var titleText = "Character Creation and Selection";
        var titleSize = _font.MeasureString(titleText);
        var titleX = contentStartX + (contentWidth - titleSize.X) * 0.5f;
        var titleBg = new Rectangle((int)titleX - 10, 15, (int)titleSize.X + 20, (int)titleSize.Y + 10);
        var semiTransparent = new Texture2D(spriteBatch.GraphicsDevice, 1, 1);
        semiTransparent.SetData(new[] { new Color(0, 0, 0, 180) });
        spriteBatch.Draw(semiTransparent, titleBg, new Color(0, 0, 0, 180));
        _controlDrawer.DrawTitle(spriteBatch, _font, titleText, new Vector2(titleX, 20));

        var m = Mouse.GetState();

        // Left side - Character list with background
        var listX = contentStartX + 20f;
        var listY = 100f;
        
        var listLabelPos = new Vector2(listX, listY);
        _controlDrawer.DrawLabel(spriteBatch, _font, "Your Characters", listLabelPos);
        listY += 32;

        // Draw character list with background
        _characterListRects = new List<Rectangle>();
        var listStartY = (int)listY;
        var listWidth = 280;
        var listBorderThickness = 3;
        
        // Calculate list background size
        var listItemCount = Math.Max(_characters.Count, 1);
        var listHeight = listItemCount * 32 + 10;
        var listRect = new Rectangle((int)listX - 10, listStartY - 5, listWidth, listHeight);
        
        // Draw list background (semi-transparent dark)
        var listBg = new Texture2D(spriteBatch.GraphicsDevice, 1, 1);
        listBg.SetData(new[] { new Color(20, 20, 30, 200) });
        spriteBatch.Draw(listBg, listRect, new Color(20, 20, 30, 200));
        
        // Draw fancy border (golden/bronze color)
        var borderPixel = new Texture2D(spriteBatch.GraphicsDevice, 1, 1);
        borderPixel.SetData(new[] { new Color(184, 134, 11) }); // Darker golden
        
        // Top border
        spriteBatch.Draw(borderPixel, new Rectangle(listRect.X, listRect.Y, listRect.Width, listBorderThickness), new Color(184, 134, 11));
        // Bottom border
        spriteBatch.Draw(borderPixel, new Rectangle(listRect.X, listRect.Bottom - listBorderThickness, listRect.Width, listBorderThickness), new Color(184, 134, 11));
        // Left border
        spriteBatch.Draw(borderPixel, new Rectangle(listRect.X, listRect.Y, listBorderThickness, listRect.Height), new Color(184, 134, 11));
        // Right border
        spriteBatch.Draw(borderPixel, new Rectangle(listRect.Right - listBorderThickness, listRect.Y, listBorderThickness, listRect.Height), new Color(184, 134, 11));
        
        if (_characters.Count > 0)
        {
            for (var i = 0; i < _characters.Count; i++)
            {
                var character = _characters[i];
                var itemText = $"> {character.Name} ({character.Race} {character.Class})";
                var textSize = _font.MeasureString(itemText);
                var itemRect = new Rectangle((int)listX - 5, (int)listY, (int)textSize.X + 10, 32);
                _characterListRects.Add(itemRect);

                // Highlight selected item
                var isSelected = i == _selectedCharacterIndex;
                var isCurrent = _characterService.GetCurrentCharacter()?.Id == character.Id;
                var color = isSelected ? Color.Yellow : (isCurrent ? Color.LimeGreen : Color.White);
                spriteBatch.DrawString(_font, itemText, new Vector2(listX, listY), color);

                listY += 32;
            }
        }
        else
        {
            // Show "No characters" message
            spriteBatch.DrawString(_font, "No characters yet", new Vector2(listX, listY), Color.Gray);
        }

        // Character action buttons - only visible in Edit mode
        if (_mode == ScreenMode.Edit)
        {
            var buttonX = listX;
            var buttonY = listRect.Bottom + 15;

            var setCurrentButtonText = "Set As Current";
            var deleteButtonText = "Delete";
            var setCurrentSize = _font.MeasureString(setCurrentButtonText);
            var deleteSize = _font.MeasureString(deleteButtonText);

            var padding = 12;
            var setCurrentButtonWidth = setCurrentSize.X + padding * 2;
            var setCurrentButtonHeight = setCurrentSize.Y + padding * 2;
            var deleteButtonWidth = deleteSize.X + padding * 2;
            var deleteButtonHeight = deleteSize.Y + padding * 2;

            _setCurrentButtonRect = new Rectangle((int)buttonX, (int)buttonY, (int)setCurrentButtonWidth, (int)setCurrentButtonHeight);
            _deleteButtonRect = new Rectangle((int)buttonX + (int)setCurrentButtonWidth + 10, (int)buttonY, (int)deleteButtonWidth, (int)deleteButtonHeight);

            _controlDrawer.DrawButton(spriteBatch, _font, _setCurrentButtonRect, setCurrentButtonText, m);
            _controlDrawer.DrawButton(spriteBatch, _font, _deleteButtonRect, deleteButtonText, m);
        }

        // Center area - Character form centered around image
        var centerX = contentStartX + (contentWidth * 0.5f);
        var formY = 100f;

        // Character Details label (centered)
        var detailsLabel = "Character Details";
        var detailsSize = _font.MeasureString(detailsLabel);
        var detailsX = centerX - detailsSize.X * 0.5f;
        _controlDrawer.DrawLabel(spriteBatch, _font, detailsLabel, new Vector2(detailsX, formY));
        formY += 40;

        // Controls ABOVE the image (centered)
        // Name field
        var nameLabel = "Name:";
        var nameLabelSize = _font.MeasureString(nameLabel);
        var nameFieldWidth = 250;
        var controlStartX = centerX - (nameLabelSize.X + nameFieldWidth + 10) * 0.5f;
        
        _controlDrawer.DrawLabel(spriteBatch, _font, nameLabel, new Vector2(controlStartX, formY));
        _characterNameEdit.Bounds = new Rectangle((int)(controlStartX + nameLabelSize.X + 10), (int)formY, nameFieldWidth, 28);
        _controlDrawer.DrawTextEdit(spriteBatch, _font, _characterNameEdit, new Vector2(controlStartX + nameLabelSize.X + 10, formY), nameFieldWidth, 28, m);
        formY += 40;

        // Race dropdown
        var raceLabel = "Race:";
        var raceLabelSize = _font.MeasureString(raceLabel);
        var dropdownWidth = 180;
        var raceStartX = centerX - (raceLabelSize.X + dropdownWidth + 10) * 0.5f;
        
        _controlDrawer.DrawLabel(spriteBatch, _font, raceLabel, new Vector2(raceStartX, formY));
        _raceDropdownButtonRect = new Rectangle((int)(raceStartX + raceLabelSize.X + 10), (int)formY, dropdownWidth, 24);
        var raceFormY = formY;
        formY += 40;

        // Class dropdown
        var classLabel = "Class:";
        var classLabelSize = _font.MeasureString(classLabel);
        var classStartX = centerX - (classLabelSize.X + dropdownWidth + 10) * 0.5f;
        
        _controlDrawer.DrawLabel(spriteBatch, _font, classLabel, new Vector2(classStartX, formY));
        _classDropdownButtonRect = new Rectangle((int)(classStartX + classLabelSize.X + 10), (int)formY, dropdownWidth, 24);
        var classFormY = formY;
        formY += 50;

        // Large centered image - maintain aspect ratio
        var maxImageWidth = 350;
        var maxImageHeight = 500;
        
        Rectangle _imagePreviewRect;
        if (_previewImage is not null)
        {
            // Calculate dimensions maintaining aspect ratio
            var imageAspectRatio = (float)_previewImage.Width / _previewImage.Height;
            var targetAspectRatio = (float)maxImageWidth / maxImageHeight;
            
            float displayWidth, displayHeight;
            if (imageAspectRatio > targetAspectRatio)
            {
                // Image is wider than target, fit to width
                displayWidth = maxImageWidth;
                displayHeight = maxImageWidth / imageAspectRatio;
            }
            else
            {
                // Image is taller than target, fit to height
                displayHeight = maxImageHeight;
                displayWidth = maxImageHeight * imageAspectRatio;
            }
            
            _imagePreviewRect = new Rectangle(
                (int)(centerX - displayWidth * 0.5f),
                (int)formY,
                (int)displayWidth,
                (int)displayHeight
            );
            
            spriteBatch.Draw(_previewImage, _imagePreviewRect, Color.White);
        }
        else
        {
            // Draw simple placeholder with correct aspect ratio
            _imagePreviewRect = new Rectangle(
                (int)(centerX - maxImageWidth * 0.5f),
                (int)formY,
                maxImageWidth,
                maxImageHeight
            );
            
            var pixelTex = new Texture2D(spriteBatch.GraphicsDevice, 1, 1);
            pixelTex.SetData(new[] { new Color(60, 60, 80) });
            spriteBatch.Draw(pixelTex, _imagePreviewRect, new Color(60, 60, 80));
            
            // Draw "No Image" text
            var noImageText = "No Image";
            var textSize = _font.MeasureString(noImageText);
            var textX = _imagePreviewRect.X + (_imagePreviewRect.Width - textSize.X) * 0.5f;
            var textY = _imagePreviewRect.Y + (_imagePreviewRect.Height - textSize.Y) * 0.5f;
            spriteBatch.DrawString(_font, noImageText, new Vector2(textX, textY), Color.Gray);
        }

        formY = _imagePreviewRect.Bottom + 20;

        // Form action buttons BELOW the image (centered and properly spaced)
        var padding2 = 12;
        var createNewButtonText = "Create New";
        var createButtonText = "Create";
        var updateButtonText = "Update";

        var createNewSize = _font.MeasureString(createNewButtonText);
        var createSize = _font.MeasureString(createButtonText);
        var updateSize = _font.MeasureString(updateButtonText);

        var createNewButtonWidth = createNewSize.X + padding2 * 2;
        var createNewButtonHeight = createNewSize.Y + padding2 * 2;
        var createButtonWidth = createSize.X + padding2 * 2;
        var createButtonHeight = createSize.Y + padding2 * 2;
        var updateButtonWidth = updateSize.X + padding2 * 2;
        var updateButtonHeight = updateSize.Y + padding2 * 2;

        // Calculate total button width for centering
        var totalButtonWidth = 0f;
        var buttonSpacing = 10f;
        
        if (_mode != ScreenMode.Create && _characters.Count > 0)
            totalButtonWidth += createNewButtonWidth + buttonSpacing;
        if (_mode == ScreenMode.Create)
            totalButtonWidth += createButtonWidth;
        if (_mode == ScreenMode.Edit)
            totalButtonWidth += updateButtonWidth;
        
        var buttonStartX = centerX - totalButtonWidth * 0.5f;
        var currentButtonX = buttonStartX;

        // Position buttons side by side based on mode
        if (_mode != ScreenMode.Create && _characters.Count > 0)
        {
            _createNewButtonRect = new Rectangle((int)currentButtonX, (int)formY, (int)createNewButtonWidth, (int)createNewButtonHeight);
            _controlDrawer.DrawButton(spriteBatch, _font, _createNewButtonRect, createNewButtonText, m);
            currentButtonX += createNewButtonWidth + buttonSpacing;
        }
        
        if (_mode == ScreenMode.Create)
        {
            _createButtonRect = new Rectangle((int)currentButtonX, (int)formY, (int)createButtonWidth, (int)createButtonHeight);
            _controlDrawer.DrawButton(spriteBatch, _font, _createButtonRect, createButtonText, m);
        }
        
        if (_mode == ScreenMode.Edit)
        {
            _updateButtonRect = new Rectangle((int)currentButtonX, (int)formY, (int)updateButtonWidth, (int)updateButtonHeight);
            _controlDrawer.DrawButton(spriteBatch, _font, _updateButtonRect, updateButtonText, m);
        }

        // Back button (bottom left)
        var backText = "Back";
        var backSize = _font.MeasureString(backText);
        var backButtonWidth = backSize.X + padding2 * 2;
        var backButtonHeight = backSize.Y + padding2 * 2;

        _backButtonRect = new Rectangle((int)listX, viewport.Height - (int)backButtonHeight - 30, (int)backButtonWidth, (int)backButtonHeight);
        _controlDrawer.DrawButton(spriteBatch, _font, _backButtonRect, backText, m);

        // Draw dropdowns LAST so they render on top of everything else
        if (_lastOpenedDropdown == 1)
        {
            _controlDrawer.DrawDropDown(spriteBatch, _font, _raceDropdown, new Vector2(raceStartX + raceLabelSize.X + 10, raceFormY), dropdownWidth, 24, m);
            _controlDrawer.DrawDropDown(spriteBatch, _font, _classDropdown, new Vector2(classStartX + classLabelSize.X + 10, classFormY), dropdownWidth, 24, m);
        }
        else
        {
            _controlDrawer.DrawDropDown(spriteBatch, _font, _classDropdown, new Vector2(classStartX + classLabelSize.X + 10, classFormY), dropdownWidth, 24, m);
            _controlDrawer.DrawDropDown(spriteBatch, _font, _raceDropdown, new Vector2(raceStartX + raceLabelSize.X + 10, raceFormY), dropdownWidth, 24, m);
        }

        spriteBatch.End();
    }

    private void EnsureBackground()
    {
        if (_backgroundTexture is not null)
            return;

        _backgroundTexture = ContentCache.TryGet<Texture2D>("images/MenuBackgrounds/CharacterCreation");
        
        // If not found, try direct file loading
        if (_backgroundTexture == null)
        {
            _backgroundTexture = LoadImageFromFile("MenuBackgrounds/CharacterCreation");
        }
        
        if (_backgroundTexture == null)
        {
            System.Diagnostics.Debug.WriteLine("Failed to load background image");
            if (!string.IsNullOrEmpty(ContentCache.LastError))
            {
                System.Diagnostics.Debug.WriteLine($"ContentCache Error: {ContentCache.LastError}");
            }
        }
    }
}
