using System;
using System.Collections.Generic;

namespace Astralum.Astronomy.Physics.Systems.Hierarchy
{
  /// <summary>
  /// Evaluates every stellar node in a physical system relative to its root barycenter.
  /// </summary>
  public static class StellarHierarchySolver
  {
    public static StellarHierarchyState SolveAtPhysicalTime(PhysicalStellarSystem system, double elapsedPhysicalYears)
    {
      if (system == null)
        throw new ArgumentNullException(nameof(system));

      if (double.IsNaN(elapsedPhysicalYears) || double.IsInfinity(elapsedPhysicalYears))
      {
        throw new ArgumentOutOfRangeException(nameof(elapsedPhysicalYears));
      }

      Dictionary<string, CartesianState> nodeStates = new(system.NodeCount, StringComparer.Ordinal);
      Dictionary<string, CartesianState> parentRelativeStates = new(system.NodeCount, StringComparer.Ordinal);

      ResolveNode(system.Root, CartesianState.Zero, CartesianState.Zero, elapsedPhysicalYears, nodeStates, 
        parentRelativeStates);

      return new StellarHierarchyState(system, elapsedPhysicalYears, nodeStates, parentRelativeStates);
    }

    public static StellarHierarchyState SolveAtAbsoluteTicks(PhysicalStellarSystem system, long absoluteTicks)
    {
      if (system == null)
        throw new ArgumentNullException(nameof(system));

      double elapsedPhysicalYears = system.Clock.ElapsedPhysicalYearsAt(absoluteTicks);

      return SolveAtPhysicalTime(system, elapsedPhysicalYears);
    }

    private static void ResolveNode(StellarNode node, CartesianState nodeState, CartesianState parentRelativeState,
      double elapsedPhysicalYears, Dictionary<string, CartesianState> nodeStates, 
      Dictionary<string, CartesianState> parentRelativeStates)
    {
      nodeStates.Add(node.NodeId, nodeState);

      parentRelativeStates.Add(node.NodeId, parentRelativeState);

      if (node is not StellarBinaryNode binary)
        return;

      BinaryOrbitalState binaryState = BinaryOrbitSolver.SolveAtPhysicalTime(binary, elapsedPhysicalYears);

      ResolveNode(binary.Primary, nodeState + binaryState.PrimaryState, binaryState.PrimaryState,
        elapsedPhysicalYears, nodeStates, parentRelativeStates);

      ResolveNode(binary.Secondary, nodeState + binaryState.SecondaryState, binaryState.SecondaryState,
        elapsedPhysicalYears, nodeStates, parentRelativeStates);
    }
  }
}