using System;
using Astralum.Debugging;

namespace Astralum.Astronomy.Physics.Orbits;

public static class KeplerianOrbitValidationUtil
{
  public static void DebugValidateOrbitalElements()
    {
      int passed = 0;
      int failed = 0;

      void Report(bool success, string message)
      {
        if (success)
          passed++;
        else
          failed++;

        AstraLog.Message($"{(success ? "PASS" : "FAIL")} | " + message);
      }

      void Check(string name, double actual, double expected, double tolerance = 1e-12d)
      {
        double error = Math.Abs(actual - expected);
        double scale = Math.Max(Math.Abs(expected), 1d);

        double scaledError = error / scale;

        Report(
          !double.IsNaN(actual) &&
          !double.IsInfinity(actual) &&
          scaledError <= tolerance,
          $"{name} | " +
          $"Actual: {actual:G17} | " +
          $"Expected: {expected:G17} | " +
          $"Scaled error: {scaledError:E3}"
        );
      }

      void CheckRejected(string name, Action action)
      {
        bool rejected = false;

        try
        {
          action();
        }
        catch (ArgumentOutOfRangeException)
        {
          rejected = true;
        }

        Report(rejected, $"{name} | Invalid input rejected: {rejected}");
      }

      KeplerianOrbitalElements CreateOrbit(double a = 1d, double e = 0d, double i = 0d, double node = 0d,
        double periapsis = 0d, double anomaly = 0d)
      {
        return new KeplerianOrbitalElements(a, e, i, node, periapsis, anomaly);
      }

      // circular orbit geometry
      KeplerianOrbitalElements circular = CreateOrbit(a: 2d);

      Check("Circular semimajor axis", circular.SemiMajorAxisAU, 2d);
      Check("Circular semiminor axis", circular.SemiMinorAxisAU, 2d);
      Check("Circular periapsis", circular.PeriapsisDistanceAU, 2d);
      Check("Circular apoapsis", circular.ApoapsisDistanceAU, 2d);

      Report(circular.IsCircular, "Circular orbit classification");

      // elliptical orbit geometry
      KeplerianOrbitalElements elliptical = CreateOrbit(a: 4d, e: 0.5d);

      Check("Elliptical periapsis", elliptical.PeriapsisDistanceAU, 2d);
      Check("Elliptical apoapsis", elliptical.ApoapsisDistanceAU, 6d);
      Check("Elliptical semiminor axis", elliptical.SemiMinorAxisAU, Math.Sqrt(12d));
      Check("Elliptical semi-latus rectum", elliptical.SemiLatusRectumAU, 3d);

      Report(!elliptical.IsCircular, "Elliptical orbit classification");

      // angular normalization
      KeplerianOrbitalElements wrapped = CreateOrbit(node: -Math.PI / 2d, periapsis: 5d * Math.PI, anomaly: 4d * Math.PI);

      Check("Negative ascending node normalization", wrapped.LongitudeOfAscendingNodeRadians, 1.5d * Math.PI);
      Check("Argument of periapsis normalization", wrapped.ArgumentOfPeriapsisRadians, Math.PI);
      Check("Mean anomaly normalization", wrapped.MeanAnomalyAtEpochRadians, 0d);
      Check("Retrograde inclination", CreateOrbit(i: Math.PI).InclinationRadians, Math.PI);

      // derived orbital periods
      KeplerianOrbitalElements reference = CreateOrbit();
      double referencePeriod = KeplerianOrbitUtil.OrbitalPeriodYears(reference, 1d);

      Check("One AU solar orbital period", referencePeriod, 1d, 1e-4d);
      Check("Eight AU period scaling", KeplerianOrbitUtil.OrbitalPeriodYears(
          CreateOrbit(a: 8d), 1d), referencePeriod * Math.Sqrt(512d));
      Check("Four solar mass period scaling", KeplerianOrbitUtil.OrbitalPeriodYears
        (reference, 4d), referencePeriod / 2d);
      Check("Eccentricity-independent period", KeplerianOrbitUtil.OrbitalPeriodYears(
          CreateOrbit(e: 0.9d), 1d), referencePeriod);
      Check("Mean motion and period consistency", KeplerianOrbitUtil.MeanMotionRadiansPerYear(
        reference, 1d) * referencePeriod, AstronomicalConstants.TwoPi);
      Check("Gravitational parameter mass scaling", KeplerianOrbitUtil.GravitationalParameterAU(
          3d), AstronomicalConstants.SolarGravitationalParameterAU * 3d);

      // invalid orbital geometry
      CheckRejected("Zero semimajor axis", () => CreateOrbit(a: 0d));
      CheckRejected("Negative semimajor axis", () => CreateOrbit(a: -1d));
      CheckRejected("Infinite semimajor axis", () => CreateOrbit(a: double.PositiveInfinity));
      CheckRejected("Negative eccentricity", () => CreateOrbit(e: -0.1d));
      CheckRejected("Parabolic eccentricity", () => CreateOrbit(e: 1d));
      CheckRejected("Hyperbolic eccentricity", () => CreateOrbit(e: 1.5d));
      CheckRejected("NaN eccentricity", () => CreateOrbit(e: double.NaN));
      CheckRejected("Negative inclination", () => CreateOrbit(i: -0.1d));
      CheckRejected("Inclination greater than pi", () => CreateOrbit(i: Math.PI + 0.1d));
      CheckRejected("NaN ascending node", () => CreateOrbit(node: double.NaN));
      CheckRejected("Infinite argument of periapsis", () => CreateOrbit(periapsis: double.PositiveInfinity));
      CheckRejected("NaN mean anomaly", () => CreateOrbit(anomaly: double.NaN));

      // invalid orbital masses
      CheckRejected("Zero orbital mass", () => KeplerianOrbitUtil.OrbitalPeriodYears(
        reference, 0d));
      CheckRejected("Negative orbital mass", () => KeplerianOrbitUtil.OrbitalPeriodYears(
        reference, -1d));
      CheckRejected("NaN orbital mass", () => KeplerianOrbitUtil.OrbitalPeriodYears(
        reference, double.NaN));
      CheckRejected("Infinite orbital mass", () => KeplerianOrbitUtil.OrbitalPeriodYears(
        reference, double.PositiveInfinity));

      AstraLog.Message(
        $"KEPLERIAN ORBIT VALIDATION\n" +
        $"Tests: {passed + failed}\n" +
        $"Passed: {passed}\n" +
        $"Failed: {failed}"
      );
    }
}