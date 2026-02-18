namespace RandomDungeonFighter.Desktop.Screens
{
    /// <summary>
    /// Helper struct for rectangle collision detection with floats
    /// </summary>
    public struct RectangleF
    {
        public float X, Y, Width, Height;

        public RectangleF(float x, float y, float width, float height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public bool Contains(float x, float y)
        {
            return x >= X && x <= X + Width && y >= Y && y <= Y + Height;
        }
    }
}
