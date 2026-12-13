namespace Astralum.Astronomy.Physics
{
  /// <summary>
  /// Converts between Astralum's standard astronomical units and physical SI units.
  /// </summary>
  public static class AstronomicalUnits
  {
    // distance
    public static double AUToMeters(double au)
    {
      return au * AstronomicalConstants.MetersPerAstronomicalUnit;
    }

    public static double MetersToAU(double meters)
    {
      return meters / AstronomicalConstants.MetersPerAstronomicalUnit;
    }

    public static double AUToKilometers(double au)
    {
      return AUToMeters(au) / 1000d;
    }

    public static double KilometersToAU(double kilometers)
    {
      return MetersToAU(kilometers * 1000d);
    }

    // stellar radius
    public static double SolarRadiiToMeters(double solarRadii)
    {
      return solarRadii * AstronomicalConstants.SolarRadiusMeters;
    }

    public static double MetersToSolarRadii(double meters)
    {
      return meters / AstronomicalConstants.SolarRadiusMeters;
    }

    public static double SolarRadiiToAU(double solarRadii)
    {
      return solarRadii * AstronomicalConstants.SolarRadiusAU;
    }

    public static double AUToSolarRadii(double au)
    {
      return au / AstronomicalConstants.SolarRadiusAU;
    }

    // stellar mass
    public static double SolarMassesToKilograms(double solarMasses)
    {
      return solarMasses * AstronomicalConstants.SolarMassKilograms;
    }

    public static double KilogramsToSolarMasses(double kilograms)
    {
      return kilograms / AstronomicalConstants.SolarMassKilograms;
    }

    // stellar luminosity
    public static double SolarLuminositiesToWatts(double luminosities)
    {
      return luminosities * AstronomicalConstants.SolarLuminosityWatts;
    }

    public static double WattsToSolarLuminosities(double watts)
    {
      return watts / AstronomicalConstants.SolarLuminosityWatts;
    }

    // physical time
    public static double YearsToSeconds(double years)
    {
      return years * AstronomicalConstants.SecondsPerJulianYear;
    }

    public static double SecondsToYears(double seconds)
    {
      return seconds / AstronomicalConstants.SecondsPerJulianYear;
    }

    public static double YearsToDays(double years)
    {
      return years * AstronomicalConstants.DaysPerJulianYear;
    }

    public static double DaysToYears(double days)
    {
      return days / AstronomicalConstants.DaysPerJulianYear;
    }

    // angles
    public static double DegreesToRadians(double degrees)
    {
      return degrees * AstronomicalConstants.DegreesToRadians;
    }

    public static double RadiansToDegrees(double radians)
    {
      return radians * AstronomicalConstants.RadiansToDegrees;
    }
  }
}