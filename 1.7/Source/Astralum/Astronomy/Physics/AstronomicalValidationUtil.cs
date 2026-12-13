using System;
using Astralum.Debugging;

namespace Astralum.Astronomy.Physics
{
  public static class AstronomicalValidationUtil
  {
    public static void DebugValidateUnitsAndVectors()
    {
      int passed = 0;
      int failed = 0;

      void Check(string name, double actual, double expected, double tolerance = 1e-12d)
      {
        double error = Math.Abs(actual - expected);
        double scale = Math.Max(Math.Abs(expected), 1d);
        double relativeError = error / scale;

        bool success = !double.IsNaN(actual) && !double.IsInfinity(actual) && relativeError <= tolerance;

        if (success)
          passed++;
        else
          failed++;

        AstraLog.Message(
          $"{(success ? "PASS" : "FAIL")} | " +
          $"{name} | " +
          $"Actual: {actual:G17} | " +
          $"Expected: {expected:G17} | " +
          $"Scaled error: {relativeError:E3}"
        );
      }

      // Fundamental unit conversions
      Check("AU to meters", AstronomicalUnits.AUToMeters(1d), 149_597_870_700d);
      Check("AU to kilometers", AstronomicalUnits.AUToKilometers(1d), 149_597_870.7d);
      Check("Solar radius to meters", AstronomicalUnits.SolarRadiiToMeters(1d), 695_700_000d);
      Check("Solar luminosity to watts", AstronomicalUnits.SolarLuminositiesToWatts(1d), 3.828e26d);
      Check("Julian year to seconds", AstronomicalUnits.YearsToSeconds(1d), 31_557_600d);
      Check("Degrees to radians", AstronomicalUnits.DegreesToRadians(180d), Math.PI);

      // Round-trip unit conversions
      Check("Distance round trip", AstronomicalUnits.MetersToAU(AstronomicalUnits.AUToMeters(12.345d)), 12.345d);
      Check("Radius round trip", AstronomicalUnits.AUToSolarRadii(AstronomicalUnits.SolarRadiiToAU(2.5d)), 2.5d);
      Check("Mass round trip", AstronomicalUnits.KilogramsToSolarMasses(AstronomicalUnits.SolarMassesToKilograms(3.75d)), 3.75d);
      Check("Luminosity round trip", AstronomicalUnits.WattsToSolarLuminosities(AstronomicalUnits.SolarLuminositiesToWatts(0.025d)), 0.025d);
      Check("Time round trip", AstronomicalUnits.SecondsToYears(AstronomicalUnits.YearsToSeconds(42.5d)), 42.5d);
      Check("Angle round trip", AstronomicalUnits.RadiansToDegrees(AstronomicalUnits.DegreesToRadians(123.45d)), 123.45d);

      // Vector mathematics
      AstronomicalVector3 a = new(3d, 4d, 0d);
      AstronomicalVector3 b = new(1d, 2d, 3d);

      Check("Vector magnitude", a.Magnitude, 5d);
      Check("Vector normalization", a.Normalized.Magnitude, 1d);
      Check("Vector dot product", AstronomicalVector3.Dot(a, b), 11d);
      Check("Vector cross product", AstronomicalVector3.Distance(AstronomicalVector3.Cross(a, b), new AstronomicalVector3(12d, -9d, 2d)), 0d);
      Check("Vector addition", AstronomicalVector3.Distance(a + b, new AstronomicalVector3(4d, 6d, 3d)), 0d);
      Check("Vector subtraction", AstronomicalVector3.Distance(a - b, new AstronomicalVector3(2d, 2d, -3d)), 0d);
      Check("Vector scalar multiplication", AstronomicalVector3.Distance(a * 2d, new AstronomicalVector3(6d, 8d, 0d)), 0d);
      Check("Vector scalar division", AstronomicalVector3.Distance(a / 2d, new AstronomicalVector3(1.5d, 2d, 0d)), 0d);
      Check("Vector distance", AstronomicalVector3.Distance(a, b), Math.Sqrt(17d));

      // Physical reference values
      Check("Solar radius in AU", AstronomicalConstants.SolarRadiusAU, 0.00465046726d, 1e-10d);
      Check("Solar gravitational parameter in AU/year units", AstronomicalConstants.SolarGravitationalParameterAU, 39.4769264d, 1e-7d);
      Check("Solar irradiance at one AU", AstronomicalConstants.SolarIrradianceAtOneAU, 1361.166d, 1e-6d);

      AstraLog.Message(
        $"ASTRONOMICAL VALIDATION\n" +
        $"Tests: {passed + failed}\n" +
        $"Passed: {passed}\n" +
        $"Failed: {failed}"
      );
    }
  }
}