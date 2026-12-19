using System;
using Astralum.Astronomy.Physics.Orbits;
using Astralum.Astronomy.Physics.Systems.Hierarchy;

namespace Astralum.Astronomy.Physics.Systems.Planetary
{
  /// <summary>
  /// Evaluates the planet's orbit using an existing instantaneous stellar hierarchy state.
  /// </summary>
  public static class PlanetaryOrbitSolver
  {
    public static PlanetaryOrbitalState Solve(StellarHierarchyState stellarState)
    {
      if (stellarState == null)
        throw new ArgumentNullException(nameof(stellarState));

      PlanetaryOrbitalData planet = stellarState.System.Planet;
      CartesianState hostState = stellarState.GetNodeState(planet.HostNodeId);

      KeplerianOrbitalState relativeOrbitState = KeplerianOrbitSolver
        .SolveAtPhysicalTime(planet.Orbit, planet.MeanMotionRadiansPerYear, stellarState.ElapsedPhysicalYears);

      return new PlanetaryOrbitalState(stellarState, hostState, relativeOrbitState);
    }
  }
}