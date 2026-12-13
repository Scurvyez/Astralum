using System;

namespace Astralum.Astronomy.Physics
{
  /// <summary>
  /// Physical constants and nominal astronomical reference values used throughout Astralum's astronomical calculations.
  /// </summary>
  public static class AstronomicalConstants
  {
    // mathematical constants
    public const double TwoPi = 2d * Math.PI;
    public const double DegreesToRadians = Math.PI / 180d;
    public const double RadiansToDegrees = 180d / Math.PI;

    // physical constants (SI)
    public const double GravitationalConstant = 6.67430e-11d;
    public const double SpeedOfLight = 299_792_458d;
    public const double StefanBoltzmannConstant = 5.670374419e-8d;

    // distance
    public const double MetersPerAstronomicalUnit = 149_597_870_700d;

    // physical time
    public const double SecondsPerDay = 86_400d;
    public const double DaysPerJulianYear = 365.25d;
    public const double SecondsPerJulianYear = SecondsPerDay * DaysPerJulianYear;

    // solar reference values
    public const double SolarRadiusMeters = 695_700_000d;
    public const double SolarLuminosityWatts = 3.828e26d;
    public const double SolarEffectiveTemperatureKelvin = 5772d;

    // nominal solar gravitational parameter (m³/s²)
    public const double SolarGravitationalParameter = 1.3271244e20d;

    // approximate solar mass derived from GM and G
    public const double SolarMassKilograms = SolarGravitationalParameter / GravitationalConstant;

    // derived astronomical constants
    public const double SolarRadiusAU = SolarRadiusMeters / MetersPerAstronomicalUnit;

    // solar gravitational parameter in AU³/year²
    public const double SolarGravitationalParameterAU =
      SolarGravitationalParameter * SecondsPerJulianYear * SecondsPerJulianYear /
      (MetersPerAstronomicalUnit * MetersPerAstronomicalUnit * MetersPerAstronomicalUnit);

    // irradiance from one solar luminosity at one AU (W/m²)
    public const double SolarIrradianceAtOneAU =
      SolarLuminosityWatts / (4d * Math.PI * MetersPerAstronomicalUnit * MetersPerAstronomicalUnit);
  }
}