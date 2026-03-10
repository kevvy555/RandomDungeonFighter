namespace RandomDungeonFighter.Stride3D;

internal static class Program
{
    private static void Main()
    {
        using var game = new DungeonGame();
        game.Run();
    }
}
