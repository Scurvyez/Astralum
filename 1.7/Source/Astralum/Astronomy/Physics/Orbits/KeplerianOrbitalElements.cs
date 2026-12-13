using System;

namespace Astralum.Astronomy.Physics.Orbits
{
  /// <summary>
  /// Describes a bound Keplerian relative orbit using the six classical orbital elements.
  /// Distances are expressed in astronomical units. Angles are expressed in radians.
  /// The canonical reference plane is the XZ plane, with +Y representing celestial north.
  /// All elements are expressed relative to the same inertial reference frame and astronomical epoch.
  /// </summary>
  public sealed class KeplerianOrbitalElements
  {
    public double SemiMajorAxisAU { get; }
    public double Eccentricity { get; }
    public double InclinationRadians { get; }
    public double LongitudeOfAscendingNodeRadians { get; }
    public double ArgumentOfPeriapsisRadians { get; }
    public double MeanAnomalyAtEpochRadians { get; }

    // derived orbital geometry
    public double SemiMinorAxisAU => SemiMajorAxisAU * Math.Sqrt(1d - Eccentricity * Eccentricity);
    public double PeriapsisDistanceAU => SemiMajorAxisAU * (1d - Eccentricity);
    public double ApoapsisDistanceAU => SemiMajorAxisAU * (1d + Eccentricity);
    public double SemiLatusRectumAU => SemiMajorAxisAU * (1d - Eccentricity * Eccentricity);
    public bool IsCircular => Eccentricity == 0d;

    public KeplerianOrbitalElements(double semiMajorAxisAU, double eccentricity, double inclinationRadians,
      double longitudeOfAscendingNodeRadians, double argumentOfPeriapsisRadians, double meanAnomalyAtEpochRadians)
    {
      if (!IsFinite(semiMajorAxisAU) || semiMajorAxisAU <= 0d)
        throw new ArgumentOutOfRangeException(nameof(semiMajorAxisAU), "The semimajor axis must be finite and positive.");

      if (!IsFinite(eccentricity) || eccentricity < 0d || eccentricity >= 1d)
        throw new ArgumentOutOfRangeException(nameof(eccentricity), "A bound elliptical orbit requires 0 <= e < 1.");

      if (!IsFinite(inclinationRadians) || inclinationRadians < 0d || inclinationRadians > Math.PI)
        throw new ArgumentOutOfRangeException(nameof(inclinationRadians), "Inclination must be between zero and pi radians.");

      SemiMajorAxisAU = semiMajorAxisAU;
      Eccentricity = eccentricity;
      InclinationRadians = inclinationRadians;

      LongitudeOfAscendingNodeRadians = NormalizeAngle(longitudeOfAscendingNodeRadians, 
        nameof(longitudeOfAscendingNodeRadians));

      ArgumentOfPeriapsisRadians = NormalizeAngle(argumentOfPeriapsisRadians,
          nameof(argumentOfPeriapsisRadians));

      MeanAnomalyAtEpochRadians = NormalizeAngle(meanAnomalyAtEpochRadians,
          nameof(meanAnomalyAtEpochRadians));
    }

    private static bool IsFinite(double value)
    {
      return !double.IsNaN(value) && !double.IsInfinity(value);
    }

    private static double NormalizeAngle(double radians, string parameterName)
    {
      if (!IsFinite(radians))
        throw new ArgumentOutOfRangeException(parameterName, "Orbital angles must be finite.");

      double normalized = radians % AstronomicalConstants.TwoPi;

      if (normalized < 0d)
        normalized += AstronomicalConstants.TwoPi;

      // protect against rounding to exactly 2*pi
      if (normalized >= AstronomicalConstants.TwoPi)
        normalized = 0d;

      return normalized == 0d ? 0d : normalized;
    }

    public override string ToString()
    {
      return
        $"a={SemiMajorAxisAU:G8} AU, " +
        $"e={Eccentricity:G8}, " +
        $"i={AstronomicalUnits.RadiansToDegrees(InclinationRadians):F4}°, " +
        $"Omega={AstronomicalUnits.RadiansToDegrees(LongitudeOfAscendingNodeRadians):F4}°, " +
        $"omega={AstronomicalUnits.RadiansToDegrees(ArgumentOfPeriapsisRadians):F4}°, " +
        $"M0={AstronomicalUnits.RadiansToDegrees(MeanAnomalyAtEpochRadians):F4}°";
    }
  }
}