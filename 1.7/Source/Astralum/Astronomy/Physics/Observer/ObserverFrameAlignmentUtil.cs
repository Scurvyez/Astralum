using System;
using Astralum.Astronomy.Physics.Orbits;
using Astralum.Astronomy.Physics.Time;

namespace Astralum.Astronomy.Physics.Observer
{
  /// <summary>
  /// Establishes the observer's epoch phase by aligning an inertial reference direction with a desired observer-space longitude.
  /// </summary>
  public static class ObserverFrameAlignmentUtil
  {
    private const double MinimumEquatorialProjection = 1e-12;

    public static ObserverFrameData AlignAtAbsoluteTicks(ObserverFrameData observer,
      KeplerianOrbitalElements planetaryOrbit, AstronomicalEpoch epoch, long absoluteTicks,
      AstronomicalVector3 inertialReferenceDirection, AstronomicalVector3 desiredObserverDirection)
    {
      ObserverFrameOrientation orientation = new(observer, planetaryOrbit);

      double currentPhase = ObserverRotationUtil.RotationalPhaseAtAbsoluteTicks(observer, epoch, absoluteTicks);

      ObserverFrameTransform transform = new(orientation, currentPhase);
      AstronomicalVector3 currentObserverDirection = transform.ToObserver(inertialReferenceDirection.Normalized);

      double currentLongitude = EquatorialLongitude(currentObserverDirection);
      double desiredLongitude = EquatorialLongitude(desiredObserverDirection.Normalized);

      double phaseCorrection = currentLongitude - desiredLongitude;

      return new ObserverFrameData(observer.ObliquityRadians, observer.AxialOrientationRadians,
        observer.RotationalPhaseAtEpochRadians + phaseCorrection);
    }

    private static double EquatorialLongitude(AstronomicalVector3 direction)
    {
      double equatorialProjectionSquared = direction.X * direction.X + direction.Z * direction.Z;

      if (equatorialProjectionSquared <= MinimumEquatorialProjection * MinimumEquatorialProjection)
      {
        throw new ArgumentException("Cannot align the longitude of a polar direction.");
      }

      return Math.Atan2(direction.Z, direction.X);
    }
  }
}