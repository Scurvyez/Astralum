using System;
using Astralum.Astronomy.Physics.Orbits;

namespace Astralum.Astronomy.Physics.Observer
{
  /// <summary>
  /// Defines the unrotated astronomical observer basis relative to the planetary orbital plane.
  /// </summary>
  public readonly struct ObserverFrameOrientation
  {
    public AstronomicalVector3 ReferenceXDirection { get; }

    public AstronomicalVector3 NorthDirection { get; }

    public AstronomicalVector3 ReferenceZDirection { get; }

    public ObserverFrameOrientation(ObserverFrameData observer, KeplerianOrbitalElements planetaryOrbit)
    {
      if (observer == null)
        throw new ArgumentNullException(nameof(observer));

      OrbitalOrientation orbitalOrientation = new(planetaryOrbit);

      AstronomicalVector3 p = orbitalOrientation.PeriapsisDirection;
      AstronomicalVector3 q = orbitalOrientation.TransverseDirection;
      AstronomicalVector3 n = -orbitalOrientation.AngularMomentumDirection;

      double cosAxial = Math.Cos(observer.AxialOrientationRadians);
      double sinAxial = Math.Sin(observer.AxialOrientationRadians);

      double cosObliquity = Math.Cos(observer.ObliquityRadians);
      double sinObliquity = Math.Sin(observer.ObliquityRadians);

      AstronomicalVector3 tiltDirection = p * cosAxial + q * sinAxial;

      NorthDirection = n * cosObliquity + tiltDirection * sinObliquity;

      ReferenceXDirection = tiltDirection * cosObliquity - n * sinObliquity;
      ReferenceZDirection = p * -sinAxial + q * cosAxial;
    }
  }
}