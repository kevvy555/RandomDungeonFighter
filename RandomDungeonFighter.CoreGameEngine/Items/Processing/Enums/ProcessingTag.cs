namespace RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums
{
    /// <summary>
    /// Processing tags that mark material transformation history and special states.
    /// </summary>
    [Flags]
    public enum ProcessingTag
    {
        None = 0,
        Warped = 1 << 0,
        Stabilized = 1 << 1,
        Purified = 1 << 2,
        Drained = 1 << 3,
        Condensed = 1 << 4,
        Waste = 1 << 5
    }
}
