using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Astralum.Astronomy.Physics.Systems.Hierarchy
{
  /// <summary>
  /// Instantaneous physical state of an entire stellar hierarchy in its root barycentric reference frame.
  /// </summary>
  public sealed class StellarHierarchyState
  {
    public PhysicalStellarSystem System { get; }

    public double ElapsedPhysicalYears { get; }

    public IReadOnlyDictionary<string, CartesianState> NodeStates { get; }
    public IReadOnlyDictionary<string, CartesianState> ParentRelativeStates { get; }

    public int NodeCount => NodeStates.Count;

    public int StarCount => System.StarCount;

    public CartesianState RootState => GetNodeState(System.Root.NodeId);

    internal StellarHierarchyState(PhysicalStellarSystem system, double elapsedPhysicalYears,
      Dictionary<string, CartesianState> nodeStates, Dictionary<string, CartesianState> parentRelativeStates)
    {
      System = system;
      ElapsedPhysicalYears = elapsedPhysicalYears;
      
      NodeStates = new ReadOnlyDictionary<string, CartesianState>(nodeStates);
      ParentRelativeStates = new ReadOnlyDictionary<string, CartesianState>(parentRelativeStates);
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
    
    public CartesianState GetParentRelativeNodeState(string nodeId)
    {
      if (!string.IsNullOrEmpty(nodeId) && ParentRelativeStates.TryGetValue(nodeId, out CartesianState state))
      {
        return state;
      }

      throw new KeyNotFoundException($"No parent-relative state exists for '{nodeId}'.");
    }
    
    /// <summary>
    /// Returns the target node's state relative to the reference node, expressed along inertial axes.
    /// Shared ancestral motion is excluded.
    /// </summary>
    public CartesianState GetRelativeNodeState(string targetNodeId, string referenceNodeId)
    {
      StellarNode target = System.FindNode(targetNodeId);
      StellarNode reference = System.FindNode(referenceNodeId);

      if (target == null)
      {
        throw new KeyNotFoundException($"No stellar node exists for '{targetNodeId}'.");
      }

      if (reference == null)
      {
        throw new KeyNotFoundException($"No stellar node exists for '{referenceNodeId}'.");
      }

      if (ReferenceEquals(target, reference))
        return CartesianState.Zero;

      StellarNode commonAncestor = System.Root;

      while (commonAncestor is StellarBinaryNode binary)
      {
        if (StellarHierarchyUtil.ContainsNode(binary.Primary, targetNodeId) &&
            StellarHierarchyUtil.ContainsNode(binary.Primary, referenceNodeId))
        {
          commonAncestor = binary.Primary;
          continue;
        }

        if (StellarHierarchyUtil.ContainsNode(binary.Secondary, targetNodeId) &&
            StellarHierarchyUtil.ContainsNode(binary.Secondary, referenceNodeId))
        {
          commonAncestor = binary.Secondary;
          continue;
        }

        break;
      }

      CartesianState targetState = GetStateRelativeToAncestor(target, commonAncestor);
      CartesianState referenceState = GetStateRelativeToAncestor(reference, commonAncestor);

      return targetState - referenceState;
    }
    
    private CartesianState GetStateRelativeToAncestor(StellarNode node, StellarNode ancestor)
    {
      CartesianState state = CartesianState.Zero;

      while (!ReferenceEquals(node, ancestor))
      {
        state += GetParentRelativeNodeState(node.NodeId);
        node = StellarHierarchyUtil.FindParent(System.Root, node.NodeId);
      }

      return state;
    }
  }
}