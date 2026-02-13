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
    private readonly GraphicsDevice _graphicsDevice;
    private readonly ControlDrawer _controlDrawer = new();
    private readonly MouseManager _mouse = new();
    private readonly KeyboardManager _keyboard = new();

    private Texture2D? _backgroundTexture;
    private List<Character> _characters = new();
    private Character? _currentCharacter;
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

    // Input tracking
    private KeyboardState _prevKeyboard = Keyboard.GetState();
    private MouseState _prevMouse = Mouse.GetState();
    private int _selectedCharacterIndex = -1;
    private bool _charactersLoaded = false;

    public CharacterCreationAndSelection(SpriteFont? font, DesktopApiClient api, GraphicsDevice graphicsDevice, Action onBack)
    {
        _font = font;
        _api = api;
        _graphicsDevice = graphicsDevice;
        _onBack = onBack;
        
        InitializeDropdowns();
        LoadCharactersSync();
        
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

    private void LoadCharactersSync()
    {
        try
        {
            // Fire and forget, but try to load synchronously if possible
            var task = _api.CharacterStore.GetAsync();
            if (task.IsCompleted)
            {
                var result = task.Result;
                _characters = result.Characters ?? new();
                _charactersLoaded = true;
            }
            else
            {
                // Handle async loading
                _characters = new();
                _ = LoadCharactersAsync();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading characters: {ex.Message}");
            _characters = new();
            _charactersLoaded = true;
        }
    }

    private async Task LoadCharactersAsync()
    {
        try
        {
            var doc = await _api.CharacterStore.GetAsync();
            _characters = doc.Characters ?? new();
            System.Diagnostics.Debug.WriteLine($"Loaded {_characters.Count} characters");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading characters async: {ex.Message}");
            _characters = new();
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
            System.Diagnostics.Debug.WriteLine($"Click detected at: {clickPos}");

            // Check back button first
            if (_backButtonRect.Contains(clickPos))
            {
                System.Diagnostics.Debug.WriteLine("Clicked back button");
                _onBack();
                goto ClickHandled;
            }

            // Check text edit focus - clicking on text edit focuses it
            if (_characterNameEdit.Bounds.Contains(clickPos))
            {
                System.Diagnostics.Debug.WriteLine("Clicked text edit");
                _characterNameEdit.IsFocused = true;
                goto ClickHandled;
            }

            // Blur text edit if clicking elsewhere
            if (_characterNameEdit.IsFocused)
            {
                System.Diagnostics.Debug.WriteLine("Blurring text edit");
                _characterNameEdit.IsFocused = false;
                goto ClickHandled;
            }

            // Check character list clicks
            for (var i = 0; i < _characterListRects.Count; i++)
            {
                if (_characterListRects[i].Contains(clickPos))
                {
                    System.Diagnostics.Debug.WriteLine($"Clicked character list item {i}");
                    SelectCharacter(i);
                    goto ClickHandled;
                }
            }

            // Check dropdown items FIRST (if expanded)
            if (_raceDropdown.IsExpanded)
            {
                for (var i = 0; i < _raceDropdown.ItemRects.Count; i++)
                {
                    if (_raceDropdown.ItemRects[i].Contains(clickPos))
                    {
                        System.Diagnostics.Debug.WriteLine($"Clicked race dropdown item {i}");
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
                        System.Diagnostics.Debug.WriteLine($"Clicked class dropdown item {i}");
                        _classDropdown.SelectedIndex = i;
                        _classDropdown.IsExpanded = false;
                        _raceDropdown.IsExpanded = false;
                        UpdateImagePreview();
                        goto ClickHandled;
                    }
                }
            }

            // Check dropdown buttons to toggle them
            if (_raceDropdownButtonRect.Contains(clickPos))
            {
                System.Diagnostics.Debug.WriteLine($"Clicked race dropdown button, expanding: {!_raceDropdown.IsExpanded}");
                _raceDropdown.IsExpanded = !_raceDropdown.IsExpanded;
                if (_raceDropdown.IsExpanded)
                    _classDropdown.IsExpanded = false;
                goto ClickHandled;
            }

            if (_classDropdownButtonRect.Contains(clickPos))
            {
                System.Diagnostics.Debug.WriteLine($"Clicked class dropdown button, expanding: {!_classDropdown.IsExpanded}");
                _classDropdown.IsExpanded = !_classDropdown.IsExpanded;
                if (_classDropdown.IsExpanded)
                    _raceDropdown.IsExpanded = false;
                goto ClickHandled;
            }

            // Check form action buttons
            if (_createNewButtonRect.Contains(clickPos))
            {
                System.Diagnostics.Debug.WriteLine("Clicked Create New button");
                _raceDropdown.IsExpanded = false;
                _classDropdown.IsExpanded = false;
                CreateNewCharacter();
                goto ClickHandled;
            }

            if (_createButtonRect.Contains(clickPos) && _mode == ScreenMode.Create)
            {
                System.Diagnostics.Debug.WriteLine("Clicked Create button");
                _raceDropdown.IsExpanded = false;
                _classDropdown.IsExpanded = false;
                CreateCharacter();
                goto ClickHandled;
            }

            if (_updateButtonRect.Contains(clickPos) && _mode == ScreenMode.Edit)
            {
                System.Diagnostics.Debug.WriteLine("Clicked Update button");
                _raceDropdown.IsExpanded = false;
                _classDropdown.IsExpanded = false;
                UpdateCharacter();
                goto ClickHandled;
            }

            // Check character action buttons
            if (_setCurrentButtonRect.Contains(clickPos) && _mode == ScreenMode.Edit)
            {
                System.Diagnostics.Debug.WriteLine("Clicked Set As Current button");
                SetAsCurrentCharacter();
                goto ClickHandled;
            }

            if (_deleteButtonRect.Contains(clickPos) && _mode == ScreenMode.Edit)
            {
                System.Diagnostics.Debug.WriteLine("Clicked Delete button");
                _raceDropdown.IsExpanded = false;
                _classDropdown.IsExpanded = false;
                DeleteCharacter();
                goto ClickHandled;
            }

            // Close dropdowns if clicking elsewhere
            if (_raceDropdown.IsExpanded || _classDropdown.IsExpanded)
            {
                System.Diagnostics.Debug.WriteLine("Closing dropdowns");
                _raceDropdown.IsExpanded = false;
                _classDropdown.IsExpanded = false;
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
            return;

        _selectedCharacterIndex = index;
        _selectedCharacter = _characters[index];
        _mode = ScreenMode.Edit;

        // Populate form
        _characterNameEdit.Text = _selectedCharacter.Name;
        _characterNameEdit.IsFocused = false;
        
        var raceIndex = (int)_selectedCharacter.Race;
        var classIndex = (int)_selectedCharacter.Class;
        
        _raceDropdown.SelectedIndex = raceIndex;
        _classDropdown.SelectedIndex = classIndex;
        _raceDropdown.IsExpanded = false;
        _classDropdown.IsExpanded = false;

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

        _selectedCharacter = null;
        _selectedCharacterIndex = -1;
        _mode = ScreenMode.Create;

        UpdateImagePreview();
    }

    private async void CreateCharacter()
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
        SelectCharacter(_characters.Count - 1);
        
        // Save to API
        try
        {
            var doc = new CharactersDocument { Characters = _characters };
            await _api.CharacterStore.SaveAsync(doc);
            System.Diagnostics.Debug.WriteLine("Character saved");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error saving character: {ex.Message}");
        }
    }

    private async void UpdateCharacter()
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

    private async void DeleteCharacter()
    {
        if (_selectedCharacter == null || _selectedCharacterIndex < 0)
        {
            System.Diagnostics.Debug.WriteLine("Cannot delete - no character selected");
            return;
        }

        System.Diagnostics.Debug.WriteLine($"Deleting character: {_selectedCharacter.Name}");

        // If deleting the current character, clear it
        if (_currentCharacter?.Id == _selectedCharacter.Id)
            _currentCharacter = null;

        _characters.RemoveAt(_selectedCharacterIndex);
        _selectedCharacter = null;
        _selectedCharacterIndex = -1;
        _characterNameEdit.Text = "";
        _mode = ScreenMode.Neutral;
        
        // Save to API
        try
        {
            var doc = new CharactersDocument { Characters = _characters };
            await _api.CharacterStore.SaveAsync(doc);
            System.Diagnostics.Debug.WriteLine("Character deleted and saved");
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

        _currentCharacter = _selectedCharacter;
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
                CharacterRace.Dwarf => "Players/Dwarf1",
                CharacterRace.Elf => "Players/ElfWarrior",
                CharacterRace.Human => "Players/Dwarf1", // Fallback
                _ => "Players/Dwarf1"
            },
            CharacterClass.Wizard => "Players/Wizard",
            _ => "Players/Wizard"
        };
    }

    public void Draw(GameTime gameTime, SpriteBatch spriteBatch)
    {
        if (_font is null)
            return;

        EnsureBackground();

        var viewport = spriteBatch.GraphicsDevice.Viewport;
        spriteBatch.Begin();

        if (_backgroundTexture is not null)
        {
            spriteBatch.Draw(_backgroundTexture, new Rectangle(0, 0, viewport.Width, viewport.Height), Color.White);
        }

        // Draw title
        _controlDrawer.DrawTitle(spriteBatch, _font, "Character Creation and Selection", new Vector2(20, 20));

        var m = Mouse.GetState();

        // Left side - Character list
        var listY = 80f;
        _controlDrawer.DrawLabel(spriteBatch, _font, "Your Characters", new Vector2(20, listY));
        listY += 32;

        _characterListRects = _controlDrawer.DrawListBox(spriteBatch, _font, 
            _characters.Select(c => $"{c.Name} ({c.Race} {c.Class})").ToList(),
            _selectedCharacterIndex, new Vector2(20, listY), 32);

        // Character action buttons
        var buttonX = 300f;
        var buttonY = listY + (_characters.Count * 32) + 20;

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

        // Right side - Form
        var formX = 600f;
        var formY = 80f;

        _controlDrawer.DrawLabel(spriteBatch, _font, "Character Details", new Vector2(formX, formY));
        formY += 32;

        _controlDrawer.DrawLabel(spriteBatch, _font, "Name:", new Vector2(formX, formY));
        _characterNameEdit.Bounds = new Rectangle((int)formX + 100, (int)formY, 200, 28);
        _controlDrawer.DrawTextEdit(spriteBatch, _font, _characterNameEdit, new Vector2(formX + 100, formY), 200, 28, m);
        formY += 40;

        _controlDrawer.DrawLabel(spriteBatch, _font, "Race:", new Vector2(formX, formY));
        _raceDropdownButtonRect = new Rectangle((int)formX + 100, (int)formY, 150, 24);
        _controlDrawer.DrawDropDown(spriteBatch, _font, _raceDropdown, new Vector2(formX + 100, formY), 150, 24, m);
        formY += 40;

        _controlDrawer.DrawLabel(spriteBatch, _font, "Class:", new Vector2(formX, formY));
        _classDropdownButtonRect = new Rectangle((int)formX + 100, (int)formY, 150, 24);
        _controlDrawer.DrawDropDown(spriteBatch, _font, _classDropdown, new Vector2(formX + 100, formY), 150, 24, m);
        formY += 50;

        // Image preview
        _imagePreviewRect = new Rectangle((int)formX + 100, (int)formY, 150, 150);
        if (_previewImage is not null)
        {
            spriteBatch.Draw(_previewImage, _imagePreviewRect, Color.White);
        }
        else
        {
            // Draw placeholder with text indicating no image
            var pixelTex = new Texture2D(spriteBatch.GraphicsDevice, 1, 1);
            pixelTex.SetData(new[] { new Color(40, 40, 60) });
            spriteBatch.Draw(pixelTex, _imagePreviewRect, new Color(40, 40, 60));
            
            // Draw border
            pixelTex.SetData(new[] { Color.Gray });
            spriteBatch.Draw(pixelTex, new Rectangle(_imagePreviewRect.X, _imagePreviewRect.Y, _imagePreviewRect.Width, 2), Color.Gray);
            spriteBatch.Draw(pixelTex, new Rectangle(_imagePreviewRect.X, _imagePreviewRect.Bottom - 2, _imagePreviewRect.Width, 2), Color.Gray);
            spriteBatch.Draw(pixelTex, new Rectangle(_imagePreviewRect.X, _imagePreviewRect.Y, 2, _imagePreviewRect.Height), Color.Gray);
            spriteBatch.Draw(pixelTex, new Rectangle(_imagePreviewRect.Right - 2, _imagePreviewRect.Y, 2, _imagePreviewRect.Height), Color.Gray);
            
            // Draw "No Image" text
            if (_font != null)
            {
                var noImageText = "No Image";
                var textSize = _font.MeasureString(noImageText);
                var textX = _imagePreviewRect.X + (_imagePreviewRect.Width - textSize.X) * 0.5f;
                var textY = _imagePreviewRect.Y + (_imagePreviewRect.Height - textSize.Y) * 0.5f;
                spriteBatch.DrawString(_font, noImageText, new Vector2(textX, textY), Color.Gray);
            }
        }

        formY += 160;

        // Form action buttons
        var createNewButtonText = "Create New";
        var createButtonText = "Create";
        var updateButtonText = "Update";

        var createNewSize = _font.MeasureString(createNewButtonText);
        var createSize = _font.MeasureString(createButtonText);
        var updateSize = _font.MeasureString(updateButtonText);

        var createNewButtonWidth = createNewSize.X + padding * 2;
        var createNewButtonHeight = createNewSize.Y + padding * 2;
        var createButtonWidth = createSize.X + padding * 2;
        var createButtonHeight = createSize.Y + padding * 2;
        var updateButtonWidth = updateSize.X + padding * 2;
        var updateButtonHeight = updateSize.Y + padding * 2;

        _createNewButtonRect = new Rectangle((int)formX, (int)formY, (int)createNewButtonWidth, (int)createNewButtonHeight);
        _createButtonRect = new Rectangle((int)formX + (int)createNewButtonWidth + 10, (int)formY, (int)createButtonWidth, (int)createButtonHeight);
        _updateButtonRect = new Rectangle((int)formX + (int)createNewButtonWidth + (int)createButtonWidth + 20, (int)formY, (int)updateButtonWidth, (int)updateButtonHeight);

        _controlDrawer.DrawButton(spriteBatch, _font, _createNewButtonRect, createNewButtonText, m);
        _controlDrawer.DrawButton(spriteBatch, _font, _createButtonRect, createButtonText, m);
        _controlDrawer.DrawButton(spriteBatch, _font, _updateButtonRect, updateButtonText, m);

        // Back button
        var backText = "Back";
        var backSize = _font.MeasureString(backText);
        var backButtonWidth = backSize.X + padding * 2;
        var backButtonHeight = backSize.Y + padding * 2;

        _backButtonRect = new Rectangle(20, viewport.Height - (int)backButtonHeight - 30, (int)backButtonWidth, (int)backButtonHeight);
        _controlDrawer.DrawButton(spriteBatch, _font, _backButtonRect, backText, m);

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
