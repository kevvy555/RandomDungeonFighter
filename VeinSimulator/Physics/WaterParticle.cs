namespace VeinSimulator.Physics
{
    /// <summary>
    /// Represents a single pixel-sized water particle in the simulation.
    /// </summary>
    public struct WaterParticle
    {
        public PhysicsProperties Physics;

        public static WaterParticle Create() => new()
        {
            Physics = new PhysicsProperties
            {
                Mass = 1f,
                Density = 997f
            }
        };
    }
}
