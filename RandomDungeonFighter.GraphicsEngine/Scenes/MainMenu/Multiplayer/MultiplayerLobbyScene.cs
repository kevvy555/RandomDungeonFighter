using Microsoft.Xna.Framework;
using Nez;
using Nez.Sprites;
using Nez.UI;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Flow;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Player;
using RandomDungeonFighter.CoreGameEngine.Gameplay.RunEnd;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Networking;
using RandomDungeonFighter.CoreGameEngine.Storage;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;
using System;
using System.Linq;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Multiplayer;

public sealed class MultiplayerLobbyScene : BaseScene
{
    private readonly ICharacterStore _characterStore;
    private readonly MultiplayerManager _multiplayer;
    private readonly Action<EntityId> _startDungeonGeneration;
    private readonly Action _onCancel;
    private readonly IDefinitionStore? _definitionStore;

    private MultiplayerLobbyController _controller;
    private SpriteAtlas _forgeAtlas;

    private LabelStyle _font22Style;
    private LabelStyle _font28Style;
    private LabelStyle _font48Style;

    // Dynamic UI elements
    private Table _characterListTable;
    private Table _gameListTable;
    private Table _playerListTable;
    private Label _statusLabel;
    private Table _actionButtonTable;

    // List item styles
    private TextButtonStyle _listItemStyle;
    private TextButtonStyle _listItemSelectedStyle;

    // Refresh timing
    private float _refreshTimer;
    private const float RefreshInterval = 2f;

    public MultiplayerLobbyScene(
        ICharacterStore characterStore,
        MultiplayerManager multiplayer,
        Action<EntityId> startDungeonGeneration,
        Action onCancel,
        IDefinitionStore? definitionStore = null)
    {
        _characterStore = characterStore;
        _multiplayer = multiplayer;
        _startDungeonGeneration = startDungeonGeneration;
        _onCancel = onCancel;
        _definitionStore = definitionStore;
    }

    public override void Initialize()
    {
        base.Initialize();
    }

    public override void OnStart()
    {
        base.OnStart();
        InitializeMenuScene();

        _controller = new MultiplayerLobbyController(_characterStore, _multiplayer, _definitionStore);

        try
        {
            _forgeAtlas = UiAtlasManager.GetAtlas("Content/Images/UI/ForgeAtlas.atlas");
        }
        catch (Exception ex)
        {
            Debug.Error($"Failed to load ForgeAtlas: {ex.Message}");
        }

        try
        {
            var font22 = Content.LoadBitmapFont("Content/Fonts/CormorantRegular_22.fnt");
            var font28 = Content.LoadBitmapFont("Content/Fonts/CormorantRegular_28.fnt");
            var font48 = Content.LoadBitmapFont("Content/Fonts/CormorantBold_48.fnt");

            _font22Style = font22 != null ? new LabelStyle { Font = font22 } : new LabelStyle();
            _font28Style = font28 != null ? new LabelStyle { Font = font28 } : new LabelStyle();
            _font48Style = font48 != null ? new LabelStyle { Font = font48 } : new LabelStyle();
        }
        catch (Exception ex)
        {
            Debug.Error($"Error loading fonts: {ex.Message}");
            _font22Style = new LabelStyle();
            _font28Style = new LabelStyle();
            _font48Style = new LabelStyle();
        }

        BuildListItemStyles();
        SetupUI();
    }

    public override void Update()
    {
        base.Update();

        _refreshTimer += Time.DeltaTime;
        if (_refreshTimer >= RefreshInterval)
        {
            _refreshTimer = 0f;
            _controller.UpdateDiscoveredGames();
            RefreshGameList();
            RefreshPlayerList();
            UpdateStatus();
            UpdateActionButtons();
        }
    }

    private void BuildListItemStyles()
    {
        var transparent = new PrimitiveDrawable(new Color(0, 0, 0, 0));
        var hoverBg = new PrimitiveDrawable(new Color(255, 255, 255, 30));

        _listItemStyle = new TextButtonStyle
        {
            Font = _font22Style.Font,
            FontColor = Color.White,
            Up = transparent,
            Over = hoverBg,
            Down = hoverBg
        };

        _listItemSelectedStyle = new TextButtonStyle
        {
            Font = _font22Style.Font,
            FontColor = Color.Yellow,
            Up = transparent,
            Over = hoverBg,
            Down = hoverBg
        };
    }

    private void SetupUI()
    {
        var ui = CreateMenuUi(_forgeAtlas, fontIndex: 1, renderLayer: 999);
        var stage = ui.Stage;
        var skin = ui.Skin;
        var buttonStyle = ui.ButtonStyle;

        var mainBorder = UIDrawableManager.GetNineSlice(
            "Content/Images/UI/ForgeAtlas.atlas", "ColumnBorder", 87, 97, 87, 97);

        var mainTable = stage.AddElement(new Table());
        mainTable.SetFillParent(true);
        mainTable.Top();

        // ===== TITLE =====
        mainTable.Add(new Label("MULTIPLAYER LOBBY", _font48Style));
        mainTable.Row().SetPadTop(5);

        _statusLabel = new Label(_controller.Status, _font22Style);
        _statusLabel.SetColor(Color.LightGray);
        mainTable.Add(_statusLabel);
        mainTable.Row().SetPadTop(5);

        var helpLabel = new Label("Select a character, then host or join a game", _font22Style);
        helpLabel.SetColor(Color.Gray);
        mainTable.Add(helpLabel);
        mainTable.Row().SetPadTop(10);

        // ===== CONTENT ROW: [Characters] [Games & Players] =====
        var contentRow = new Table();

        var characterPanel = CreateCharacterPanel(skin, buttonStyle, mainBorder);
        contentRow.Add(characterPanel).SetExpandY().Fill().SetMinWidth(400);

        var lobbyPanel = CreateLobbyPanel(skin, buttonStyle, mainBorder);
        contentRow.Add(lobbyPanel).SetExpandY().Fill().SetMinWidth(500).SetPadLeft(10);

        mainTable.Add(contentRow).Expand().Fill();
        mainTable.Row().SetPadTop(10);

        // ===== BUTTON BAR =====
        var buttonBar = new Table();

        var backButton = new AtlasTextButton("Back", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
        backButton.OnClicked += _ => _onCancel();
        buttonBar.Add(backButton).SetMinWidth(200).SetMinHeight(60).Left().SetPadRight(20);

        var startButton = new AtlasTextButton("Configure & Start", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
        startButton.OnClicked += _ => _startDungeonGeneration(_controller.SelectedCharacterId);
        buttonBar.Add(startButton).SetMinWidth(300).SetMinHeight(60).SetExpandX().Right();

        mainTable.Add(buttonBar).Fill();

        // Initial population
        RefreshCharacterList();
        RefreshGameList();
        RefreshPlayerList();
        UpdateActionButtons();
    }

    private Table CreateCharacterPanel(Skin skin, TextButtonStyle buttonStyle, NinePatchDrawable border)
    {
        var box = new Table();
        box.Pad(15).PadTop(25);
        if (border != null) box.SetBackground(border);

        var titleLabel = new Label("Select Character", _font28Style);
        titleLabel.SetColor(Color.Gold);
        box.Add(titleLabel).Left();
        box.Row().SetPadTop(10);

        _characterListTable = new Table();
        _characterListTable.Top().Left();

        var scrollPane = new ScrollPane(_characterListTable, skin);
        scrollPane.SetFadeScrollBars(false);
        box.Add(scrollPane).Expand().Fill();

        return box;
    }

    private Table CreateLobbyPanel(Skin skin, TextButtonStyle buttonStyle, NinePatchDrawable border)
    {
        var box = new Table();
        box.Pad(15).PadTop(25);
        if (border != null) box.SetBackground(border);

        // Available Games section
        var gamesTitle = new Label("Available Games", _font28Style);
        gamesTitle.SetColor(Color.Gold);
        box.Add(gamesTitle).Left().SetColspan(3);
        box.Row().SetPadTop(10);

        _gameListTable = new Table();
        _gameListTable.Top().Left();

        var gamesScrollPane = new ScrollPane(_gameListTable, skin);
        gamesScrollPane.SetFadeScrollBars(false);
        box.Add(gamesScrollPane).Expand().Fill().SetColspan(3).SetMinHeight(150);
        box.Row().SetPadTop(10);

        // Action buttons row
        _actionButtonTable = new Table();
        box.Add(_actionButtonTable).Left().SetColspan(3);
        box.Row().SetPadTop(15);

        // Players section
        var playersTitle = new Label("Players", _font28Style);
        playersTitle.SetColor(Color.Gold);
        box.Add(playersTitle).Left().SetColspan(3);
        box.Row().SetPadTop(10);

        _playerListTable = new Table();
        _playerListTable.Top().Left();

        var playersScrollPane = new ScrollPane(_playerListTable, skin);
        playersScrollPane.SetFadeScrollBars(false);
        box.Add(playersScrollPane).Expand().Fill().SetColspan(3).SetMinHeight(100);

        return box;
    }

    private void RefreshCharacterList()
    {
        _characterListTable.Clear();

        if (_controller.Characters is null)
        {
            var loadingLabel = new Label("Loading...", _font22Style);
            loadingLabel.SetColor(Color.Gray);
            _characterListTable.Add(loadingLabel).Left();
            return;
        }

        if (_controller.Characters.Count == 0)
        {
            var emptyLabel = new Label("No characters found — create one first", _font22Style);
            emptyLabel.SetColor(Color.Gray);
            _characterListTable.Add(emptyLabel).Left();
            return;
        }

        for (var i = 0; i < _controller.Characters.Count; i++)
        {
            var character = _controller.Characters[i];
            var index = i;
            var isSelected = i == _controller.SelectedCharacterIndex;

            var itemText = $"> {character.Name} ({character.Race} {character.Class})";
            var style = isSelected ? _listItemSelectedStyle : _listItemStyle;

            var itemButton = new TextButton(itemText, style.Clone());
            itemButton.GetLabel().SetAlignment(Align.Left);
            itemButton.OnClicked += _ =>
            {
                _controller.SelectCharacterAt(index);
                RefreshCharacterList();
            };

            _characterListTable.Add(itemButton).SetExpandX().Fill().Left().SetPadBottom(2);
            _characterListTable.Row();
        }
    }

    private void RefreshGameList()
    {
        _gameListTable.Clear();

        var games = _controller.AvailableGames.ToList();
        if (games.Count == 0)
        {
            var emptyLabel = new Label("No games available", _font22Style);
            emptyLabel.SetColor(Color.Gray);
            _gameListTable.Add(emptyLabel).Left();
            return;
        }

        for (var i = 0; i < games.Count; i++)
        {
            var game = games[i];
            var index = i;
            var isSelected = i == _controller.SelectedGameIndex;

            var itemText = $"> {game.HostName} ({game.PlayerCount}/{game.MaxPlayers})";
            var style = isSelected ? _listItemSelectedStyle : _listItemStyle;

            var itemButton = new TextButton(itemText, style.Clone());
            itemButton.GetLabel().SetAlignment(Align.Left);
            itemButton.OnClicked += _ =>
            {
                _controller.SelectGameAt(index);
                RefreshGameList();
            };

            _gameListTable.Add(itemButton).SetExpandX().Fill().Left().SetPadBottom(2);
            _gameListTable.Row();
        }
    }

    private void RefreshPlayerList()
    {
        _playerListTable.Clear();

        var players = _controller.Players;
        if (players.Count == 0)
        {
            var emptyLabel = new Label("No players connected", _font22Style);
            emptyLabel.SetColor(Color.Gray);
            _playerListTable.Add(emptyLabel).Left();
            return;
        }

        foreach (var player in players)
        {
            var nameLabel = new Label($"• {player.Name}", _font22Style);
            nameLabel.SetColor(Color.White);
            _playerListTable.Add(nameLabel).Left().SetPadBottom(4);
            _playerListTable.Row();
        }
    }

    private void UpdateActionButtons()
    {
        if (_actionButtonTable is null)
            return;

        _actionButtonTable.Clear();

        var skin = CustomSkinHelper.CreateGameSkin(Content);
        var buttonStyle = skin.Get<TextButtonStyle>();

        if (!_controller.IsConnected)
        {
            var hostButton = new AtlasTextButton("Host Game", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            hostButton.OnClicked += _ =>
            {
                _controller.StartHosting(maxPlayers: 4);
                RefreshPlayerList();
                UpdateActionButtons();
            };
            _actionButtonTable.Add(hostButton).SetMinWidth(140).SetMinHeight(45).SetPadRight(10);

            var joinButton = new AtlasTextButton("Join Game", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            joinButton.OnClicked += btn =>
            {
                _controller.JoinSelectedGameAsync();
                RefreshPlayerList();
                UpdateActionButtons();
            };
            _actionButtonTable.Add(joinButton).SetMinWidth(140).SetMinHeight(45);
        }
        else
        {
            var leaveButton = new AtlasTextButton("Leave Game", buttonStyle, Color.Black, new Vector2(3f, 3f), enableChecked: false);
            leaveButton.OnClicked += _ =>
            {
                _controller.LeaveGame();
                RefreshPlayerList();
                UpdateActionButtons();
            };
            _actionButtonTable.Add(leaveButton).SetMinWidth(140).SetMinHeight(45);
        }
    }

    private void UpdateStatus()
    {
        _statusLabel?.SetText(_controller.Status);
    }
}
