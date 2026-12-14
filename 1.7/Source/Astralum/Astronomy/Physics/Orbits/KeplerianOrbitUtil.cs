using Astralum.Astronomy.Physics.Time;
using System;

namespace Astralum.Astronomy.Physics.Orbits
{
  /// <summary>
  /// Calculates derived physical quantities for bound Keplerian relative orbits.
  /// </summary>
  public static class KeplerianOrbitUtil
  {
    public static double OrbitalPeriodYears(KeplerianOrbitalElements elements, double totalMassSolar)
    {
      return AstronomicalConstants.TwoPi / MeanMotionRadiansPerYear(elements, totalMassSolar);
    }

    public static double MeanMotionRadiansPerYear(KeplerianOrbitalElements elements, double totalMassSolar)
    {
      if (elements == null)
        throw new ArgumentNullException(nameof(elements));

      double mu = GravitationalParameterAU(totalMassSolar);
      double a = elements.SemiMajorAxisAU;
      double meanMotion = Math.Sqrt(mu / (a * a * a));

      if (double.IsNaN(meanMotion) || double.IsInfinity(meanMotion) || meanMotion <= 0d)
        throw new ArithmeticException("The calculated mean motion is invalid.");

      return meanMotion;
    }

    public static double GravitationalParameterAU(double totalMassSolar)
    {
      if (double.IsNaN(totalMassSolar) || double.IsInfinity(totalMassSolar) || totalMassSolar <= 0d)
        throw new ArgumentOutOfRangeException(nameof(totalMassSolar), "The total orbital mass must be finite and positive.");

      double mu = AstronomicalConstants.SolarGravitationalParameterAU * totalMassSolar;

      if (double.IsInfinity(mu) || mu <= 0d)
        throw new ArithmeticException("The calculated gravitational parameter is invalid.");

      return mu;
    }
    
    public static double NormalizeAngleRadians(double radians)
    {
      if (double.IsNaN(radians) || double.IsInfinity(radians))
        throw new ArgumentOutOfRangeException(nameof(radians), "Orbital angles must be finite.");

      double normalized = radians % AstronomicalConstants.TwoPi;

      if (normalized < 0d)
        normalized += AstronomicalConstants.TwoPi;

      // protect against rounding to exactly 2*pi
      if (normalized >= AstronomicalConstants.TwoPi)
        normalized = 0d;

      return normalized == 0d ? 0d : normalized;
    }
    
    /// <summary>
    /// Calculates the normalized mean anomaly at an elapsed physical time relative to the astronomical epoch.
    /// </summary>
    public static double MeanAnomalyAtPhysicalTime(KeplerianOrbitalElements elements, double meanMotionRadiansPerYear,
      double elapsedPhysicalYears)
    {
      if (elements == null)
        throw new ArgumentNullException(nameof(elements));

      if (double.IsNaN(meanMotionRadiansPerYear) || double.IsInfinity(meanMotionRadiansPerYear) ||
          meanMotionRadiansPerYear <= 0d)
        throw new ArgumentOutOfRangeException(nameof(meanMotionRadiansPerYear));

      if (double.IsNaN(elapsedPhysicalYears) || double.IsInfinity(elapsedPhysicalYears))
        throw new ArgumentOutOfRangeException(nameof(elapsedPhysicalYears));

      double periodYears = AstronomicalConstants.TwoPi / meanMotionRadiansPerYear;

      if (double.IsInfinity(periodYears) || periodYears <= 0d)
        throw new ArithmeticException("The calculated orbital period is invalid.");

      double reducedTime = elapsedPhysicalYears % periodYears;

      return NormalizeAngleRadians(elements.MeanAnomalyAtEpochRadians + meanMotionRadiansPerYear * reducedTime);
    }
    
    /// <summary>
    /// Calculates the normalized mean anomaly at an absolute game tick using the system's shared astronomical clock.
    /// </summary>
    public static double MeanAnomalyAtAbsoluteTicks(KeplerianOrbitalElements elements, double meanMotionRadiansPerYear,
      AstronomicalClock clock, long absoluteTicks)
    {
      if (clock == null)
        throw new ArgumentNullException(nameof(clock));

      return MeanAnomalyAtPhysicalTime(elements, meanMotionRadiansPerYear, clock.ElapsedPhysicalYearsAt(absoluteTicks));
    }
    
    /// <summary>
    /// Converts a mean anomaly into a normalized orbital phase measured from periapsis, in the interval [0, 1).
    /// </summary>
    public static double OrbitalPhase01(double meanAnomalyRadians)
    {
      double phase = NormalizeAngleRadians(meanAnomalyRadians) / AstronomicalConstants.TwoPi;
      
      return phase >= 1d ? 0d : phase;
    }
  }
}