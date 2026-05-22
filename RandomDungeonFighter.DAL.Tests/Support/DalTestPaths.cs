namespace RandomDungeonFighter.DAL.Tests.Support;

/// <summary>
/// Builds repository roots that mirror <c>RandomDungeonFighter.DAL/App_Data</c> layout.
/// </summary>
internal static class DalTestPaths
{
    public static string SolutionRootFromTemp(string tempRoot) => tempRoot;

    public static string AppDataFolder(string tempRoot) =>
        System.IO.Path.Combine(tempRoot, "RandomDungeonFighter.DAL", "App_Data");
}
