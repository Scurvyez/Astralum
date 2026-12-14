using System;

namespace Astralum.Astronomy.Physics.Orbits
{
  /// <summary>
  /// Orthonormal basis describing the orientation of a Keplerian orbital plane in the inertial reference frame
  /// </summary>
  public readonly struct OrbitalOrientation
  {
    /// <summary>
    /// Unit vector pointing toward periapsis.
    /// </summary>
    public AstronomicalVector3 PeriapsisDirection { get; }

    /// <summary>
    /// unit vector pointing 90 degrees beyond periapsis in the direction of orbital motion.
    /// </summary>
    public AstronomicalVector3 TransverseDirection { get; }

    /// <summary>
    /// Direction of specific orbital angular momentum.
    /// </summary>
    public AstronomicalVector3 AngularMomentumDirection => AstronomicalVector3
      .Cross(PeriapsisDirection, TransverseDirection);

    public OrbitalOrientation(KeplerianOrbitalElements elements)
    {
      if (elements == null)
        throw new ArgumentNullException(nameof(elements));

      double inclination = elements.InclinationRadians;
      double ascendingNode = elements.LongitudeOfAscendingNodeRadians;
      double periapsis = elements.ArgumentOfPeriapsisRadians;

      double sinI = Math.Sin(inclination);
      double cosI = Math.Cos(inclination);

      double sinO = Math.Sin(ascendingNode);
      double cosO = Math.Cos(ascendingNode);

      double sinW = Math.Sin(periapsis);
      double cosW = Math.Cos(periapsis);

      AstronomicalVector3 p = new(cosO, 0d, sinO);
      AstronomicalVector3 q = new(-sinO * cosI, sinI, cosO * cosI);

      PeriapsisDirection = p * cosW + q * sinW;
      TransverseDirection = p * -sinW + q * cosW;
    }

    /// <summary>
    /// Transforms XZ orbital-plane coordinates into the common inertial reference frame.
    /// </summary>
    public AstronomicalVector3 ToInertial(double x, double z)
    {
      return PeriapsisDirection * x + TransverseDirection * z;
    }
  }
}
