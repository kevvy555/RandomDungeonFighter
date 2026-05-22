namespace RandomDungeonFighter.CoreGameEngine.Tests.Support;

/// <summary>
/// Creates a unique directory under %TEMP% and deletes it on dispose.
/// </summary>
public sealed class TempDirectoryFixture : IDisposable
{
    public string Path { get; }

    public TempDirectoryFixture(string prefix = "rdf-unit-")
    {
        Path = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            prefix + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(Path))
                Directory.Delete(Path, recursive: true);
        }
        catch
        {
            // Best-effort cleanup for test temp dirs.
        }
    }
}
