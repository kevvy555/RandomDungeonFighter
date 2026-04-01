namespace VeinSimulator.Simulation
{
    /// <summary>
    /// Contract for all physics simulations, allowing the engine to run
    /// different simulation types through a common interface.
    /// </summary>
    public interface ISimulation
    {
        void Update(float deltaTime);
        void Reset();
    }
}
