using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Physical;

/// <summary>
/// Contract for any object composed of physical components.
/// The composite's mass equals the sum of its component masses.
/// </summary>
/// <typeparam name="T">The component type — must itself be physical.</typeparam>
public interface IComposite<T> where T : IPhysical
{
    /// <summary>The components that make up this composite object.</summary>
    IReadOnlyList<T> Components { get; }
}
