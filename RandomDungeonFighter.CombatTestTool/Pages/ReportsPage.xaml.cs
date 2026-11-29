using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using RandomDungeonFighter.CoreGameEngine.Arena;

namespace RandomDungeonFighter.CombatTestTool.Pages;

public sealed partial class ReportsPage : Page
{
    private List<string> _allReportPaths = new();

    public ReportsPage()
    {
        InitializeComponent();
        Loaded += (_, _) => RefreshList();
    }

    private void RefreshList(string? filter = null)
    {
        CombatTestToolPaths.EnsureDirectoriesExist();
        _allReportPaths = Directory.Exists(CombatTestToolPaths.ReportsDirectory)
            ? Directory.GetFiles(CombatTestToolPaths.ReportsDirectory, "*.json").OrderByDescending(File.GetLastWriteTimeUtc).ToList()
            : new List<string>();

        if (!string.IsNullOrWhiteSpace(filter))
            _allReportPaths = _allReportPaths.Where(p => Path.GetFileName(p).Contains(filter, StringComparison.OrdinalIgnoreCase)).ToList();

        ReportsList.ItemsSource = _allReportPaths.Select(p => Path.GetFileName(p));
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) =>
        RefreshList(SearchBox.Text);

    private void ReopenButton_Click(object sender, RoutedEventArgs e)
    {
        if (ReportsList.SelectedIndex < 0 || ReportsList.SelectedIndex >= _allReportPaths.Count)
            return;

        var path = _allReportPaths[ReportsList.SelectedIndex];
        App.Session.LastReport = CombatTestReportExporter.ImportFromFile(path);
    }

    private void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (ReportsList.SelectedIndex < 0 || ReportsList.SelectedIndex >= _allReportPaths.Count)
            return;

        var path = _allReportPaths[ReportsList.SelectedIndex];
        File.Delete(path);
        RefreshList(SearchBox.Text);
    }

    private void ReportsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
    }
}
