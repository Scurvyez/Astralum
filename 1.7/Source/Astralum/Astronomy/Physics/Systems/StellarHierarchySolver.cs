using System;
using System.Collections.Generic;

namespace Astralum.Astronomy.Physics.Systems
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

      ResolveNode(system.Root, CartesianState.Zero, elapsedPhysicalYears, nodeStates);

      return new StellarHierarchyState(system, elapsedPhysicalYears, nodeStates);
    }

    public static StellarHierarchyState SolveAtAbsoluteTicks(PhysicalStellarSystem system, long absoluteTicks)
    {
      if (system == null)
        throw new ArgumentNullException(nameof(system));

      double elapsedPhysicalYears = system.Clock.ElapsedPhysicalYearsAt(absoluteTicks);

      return SolveAtPhysicalTime(system, elapsedPhysicalYears);
    }

    private static void ResolveNode(StellarNode node, CartesianState nodeState, double elapsedPhysicalYears,
      Dictionary<string, CartesianState> nodeStates)
    {
      nodeStates.Add(node.NodeId, nodeState);

      if (node is not StellarBinaryNode binary)
        return;

      BinaryOrbitalState binaryState = BinaryOrbitSolver.SolveAtPhysicalTime(binary, elapsedPhysicalYears);

      ResolveNode(binary.Primary, nodeState + binaryState.PrimaryState, elapsedPhysicalYears,
        nodeStates);

      ResolveNode(binary.Secondary, nodeState + binaryState.SecondaryState, elapsedPhysicalYears,
        nodeStates);
    }
  }
}