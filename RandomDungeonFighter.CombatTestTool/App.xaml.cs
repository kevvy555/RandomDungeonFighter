using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using RandomDungeonFighter.CombatTestTool.Pages;
using RandomDungeonFighter.CombatTestTool.Services;

namespace RandomDungeonFighter.CombatTestTool;

public sealed partial class App : Application
{
    public static AppSession Session { get; } = new();
    public static CombatTestDefinitionService Definitions { get; } = new();

    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        var window = new MainWindow();
        window.Activate();
    }
}
