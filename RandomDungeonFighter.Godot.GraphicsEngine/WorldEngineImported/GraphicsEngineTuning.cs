namespace MineIT.Godot.GraphicsEngine;

// Exact subset of source tuning needed by the neutral rendering import.
public static class GraphicsEngineTuning
{
    public static class Rendering
    {
        public const double UnderwaterDepthThresholdMeters = 0.5d;
        public static class TerrainMasks
        {
            public const float SlopeRockStart=0.42f, SlopeRockFull=0.70f;
            public const float SnowElevationStart=0.80f, SnowElevationFull=0.94f;
            public const float BeachBackshoreWeight=0.45f;
        }
    }
    public static class SolarSystemOverview
    {
        public const double AuToKilometers=149_597_870.7d;
        public const float OrbitLineOpacity=0.35f;
    }
}
