using System;
using Astralum.Astronomy.Physics.Orbits;
using Astralum.Astronomy.Physics.Time;

namespace Astralum.Astronomy.Physics.Systems.Hierarchy
{
  /// <summary>
  /// Evaluates the physical motion of two stellar nodes relative to their shared barycenter.
  /// </summary>
  public static class BinaryOrbitSolver
  {
    /// <summary>
    /// Calculates a binary state at the supplied relative orbital mean anomaly.
    /// </summary>
    public static BinaryOrbitalState Solve(StellarBinaryNode binary, double meanAnomalyRadians)
    {
      if (binary == null)
        throw new ArgumentNullException(nameof(binary));

      KeplerianOrbitalState relative = KeplerianOrbitSolver
        .Solve(binary.RelativeOrbit, binary.MeanMotionRadiansPerYear, meanAnomalyRadians);

      return ResolveComponents(binary, relative);
    }

    /// <summary>
    /// Calculates a binary state at an elapsed physical time relative to the astronomical epoch.
    /// </summary>
    public static BinaryOrbitalState SolveAtPhysicalTime(StellarBinaryNode binary, double elapsedPhysicalYears)
    {
      if (binary == null)
        throw new ArgumentNullException(nameof(binary));

      KeplerianOrbitalState relative = KeplerianOrbitSolver
        .SolveAtPhysicalTime(binary.RelativeOrbit, binary.MeanMotionRadiansPerYear, elapsedPhysicalYears);

      return ResolveComponents(binary, relative);
    }

    /// <summary>
    /// Calculates a binary state at an absolute game tick using the shared astronomical clock.
    /// </summary>
    public static BinaryOrbitalState SolveAtAbsoluteTicks(StellarBinaryNode binary, AstronomicalClock clock,
      long absoluteTicks)
    {
      if (binary == null)
        throw new ArgumentNullException(nameof(binary));

      KeplerianOrbitalState relative = KeplerianOrbitSolver
        .SolveAtAbsoluteTicks(binary.RelativeOrbit, binary.MeanMotionRadiansPerYear, clock, absoluteTicks);

      return ResolveComponents(binary, relative);
    }

    /// <summary>
    /// Decomposes a relative Keplerian state into mass-weighted barycentric component states.
    /// </summary>
    private static BinaryOrbitalState ResolveComponents(StellarBinaryNode binary, KeplerianOrbitalState relative)
    {
      CartesianState relativeState = new(relative.PositionAU, relative.VelocityAUPerYear);

      CartesianState primary = relativeState * -binary.SecondaryMassFraction;
      CartesianState secondary = relativeState * binary.PrimaryMassFraction;

      return new BinaryOrbitalState(relative, primary, secondary);
    }
  }
}