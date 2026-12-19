using System;
using Astralum.Astronomy.Physics;

namespace Astralum.Astronomy.StellarTrajectories.Sampling
{
  /// <summary>
  /// Represents an instantaneous sample of a star's apparent direction relative to the planetary observer, expressed along inertial axes.
  /// The direction does not include the observer's axial rotation or any world-space rendering transformation.
  /// </summary>
  public readonly struct StellarTrajectorySample
  {
    public double ElapsedPhysicalYears { get; }

    public AstronomicalVector3 InertialDirection { get; }

    public double DistanceAU { get; }

    public StellarTrajectorySample(double elapsedPhysicalYears, AstronomicalVector3 inertialDirection, double distanceAU)
    {
      if (!double.IsFinite(elapsedPhysicalYears))
        throw new ArgumentOutOfRangeException(nameof(elapsedPhysicalYears), "The sample time must be finite.");

      if (!inertialDirection.IsFinite)
        throw new ArgumentException("The sample direction must be finite.", nameof(inertialDirection));

      double magnitude = inertialDirection.Magnitude;

      if (!double.IsFinite(magnitude) || Math.Abs(magnitude - 1d) > 1e-10)
      {
        throw new ArgumentException("The sample direction must be normalized.", nameof(inertialDirection));
      }

      if (!double.IsFinite(distanceAU) || distanceAU <= 0d)
        throw new ArgumentOutOfRangeException(nameof(distanceAU), "The stellar distance must be finite and positive.");

      ElapsedPhysicalYears = elapsedPhysicalYears;
      InertialDirection = inertialDirection;
      DistanceAU = distanceAU;
    }

    /// <summary>
    /// Creates a trajectory sample from a physical stellar state relative to the planetary observer.
    /// </summary>
    public static StellarTrajectorySample FromRelativeState(double elapsedPhysicalYears, CartesianState relativeState)
    {
      double distanceAU = relativeState.DistanceAU;

      if (!double.IsFinite(distanceAU) || distanceAU <= 0d)
        throw new ArgumentException("The relative stellar state has an invalid distance.", nameof(relativeState));

      AstronomicalVector3 direction = relativeState.PositionAU / distanceAU;

      return new StellarTrajectorySample(elapsedPhysicalYears, direction, distanceAU);
    }

    public override string ToString()
    {
      return
        $"Time: {ElapsedPhysicalYears:G10} yr | " +
        $"Direction: {InertialDirection} | " +
        $"Distance: {DistanceAU:G10} AU";
    }
  }
}