using Astralum.Astronomy.Physics.Systems.Hierarchy;
using Astralum.Astronomy.Physics.Systems.Planetary;

namespace Astralum.Astronomy.Physics.Systems
{
  /// <summary>
  /// Evaluates a complete synchronized physical snapshot of a stellar system and its planet.
  /// </summary>
  public static class PhysicalStellarSystemSolver
  {
    public static PhysicalStellarSystemState SolveAtPhysicalTime(PhysicalStellarSystem system, 
      double elapsedPhysicalYears)
    {
      StellarHierarchyState stellarState = StellarHierarchySolver.SolveAtPhysicalTime(system, elapsedPhysicalYears);

      return CompleteState(stellarState, null);
    }

    public static PhysicalStellarSystemState SolveAtAbsoluteTicks(PhysicalStellarSystem system, long absoluteTicks)
    {
      StellarHierarchyState stellarState = StellarHierarchySolver.SolveAtAbsoluteTicks(system, absoluteTicks);

      return CompleteState(stellarState, absoluteTicks);
    }

    private static PhysicalStellarSystemState CompleteState(StellarHierarchyState stellarState, long? absoluteTicks)
    {
      PlanetaryOrbitalState planetaryState = PlanetaryOrbitSolver.Solve(stellarState);

      return new PhysicalStellarSystemState(planetaryState, absoluteTicks);
    }
  }
}