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
  }
}