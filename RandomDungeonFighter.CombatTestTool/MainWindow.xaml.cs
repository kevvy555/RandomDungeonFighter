using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using RandomDungeonFighter.CombatTestTool.Pages;

namespace RandomDungeonFighter.CombatTestTool;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        var windowId = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(hwnd);
        var appWindow = Microsoft.UI.Windowing.AppWindow.GetFromWindowId(windowId);
        appWindow.Resize(new Windows.Graphics.SizeInt32(1400, 900));
        ContentFrame.Navigate(typeof(ScenarioPage));
        NavView.SelectedItem = NavView.MenuItems[0];
    }

    private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItem is not NavigationViewItem item || item.Tag is not string tag)
            return;

        Type? pageType = tag switch
        {
            "Scenario" => typeof(ScenarioPage),
            "Run" => typeof(RunPage),
            "Results" => typeof(ResultsPage),
            "Reports" => typeof(ReportsPage),
            _ => null
        };

        if (pageType is not null)
            ContentFrame.Navigate(pageType);
    }
}
