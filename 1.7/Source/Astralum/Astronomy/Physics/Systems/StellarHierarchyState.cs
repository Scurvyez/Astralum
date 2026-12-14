using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Astralum.Astronomy.Physics.Systems
{
  /// <summary>
  /// Instantaneous physical state of an entire stellar hierarchy in its root barycentric reference frame.
  /// </summary>
  public sealed class StellarHierarchyState
  {
    public PhysicalStellarSystem System { get; }

    public double ElapsedPhysicalYears { get; }

    public IReadOnlyDictionary<string, CartesianState> NodeStates { get; }

    public int NodeCount => NodeStates.Count;

    public int StarCount => System.StarCount;

    public CartesianState RootState => GetNodeState(System.Root.NodeId);

    internal StellarHierarchyState(PhysicalStellarSystem system, double elapsedPhysicalYears,
      Dictionary<string, CartesianState> nodeStates)
    {
      System = system;
      ElapsedPhysicalYears = elapsedPhysicalYears;

      NodeStates = new ReadOnlyDictionary<string, CartesianState>(nodeStates);
    }

    public bool TryGetNodeState(string nodeId, out CartesianState state)
    {
      state = default;

      return !string.IsNullOrEmpty(nodeId) && NodeStates.TryGetValue(nodeId, out state);
    }

    public CartesianState GetNodeState(string nodeId)
    {
      if (TryGetNodeState(nodeId, out CartesianState state))
        return state;

      throw new KeyNotFoundException($"No stellar node state exists for '{nodeId}'.");
    }

    public bool TryGetStarState(string starId, out CartesianState state)
    {
      state = default;

      StellarBodyNode star = System.FindStar(starId);

      return star != null && TryGetNodeState(star.NodeId, out state);
    }

    public CartesianState GetStarState(string starId)
    {
      if (TryGetStarState(starId, out CartesianState state))
        return state;

      throw new KeyNotFoundException($"No stellar state exists for '{starId}'.");
    }
  }
}