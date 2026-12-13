using UnityEngine;
using Verse;

namespace Astralum.API
{
  /// <summary>
  /// Provides utility methods and constants for celestial coordinate conversions, hemisphere categorization,
  /// latitude projections, and coordinate formatting in equatorial astronomical systems.
  /// </summary>
  public static class SkyCoordUtil
  {
    /// <summary>
    /// The normalized vertical direction threshold above which a position is considered part of the northern celestial hemisphere.
    /// </summary>
    public const float NorthernSkyThreshold = 0.15f;

    /// <summary>
    /// The normalized vertical direction threshold below which a position is considered part of the southern celestial hemisphere.
    /// </summary>
    public const float SouthernSkyThreshold = -0.15f;
    
    /// <summary>
    /// Converts a direction in the canonical celestial reference frame into astronomical sky coordinates.
    /// </summary>
    /// <param name="direction">The direction expressed in canonical celestial space.</param>
    /// <returns>The corresponding celestial coordinates.</returns>
    /// <exception cref="System.ArgumentException">Thrown when the supplied direction is invalid.</exception>
    public static SkyCoord DirectionToSkyCoord(Vector3 direction)
    {
      if (float.IsNaN(direction.sqrMagnitude) 
          || float.IsInfinity(direction.sqrMagnitude) || direction.sqrMagnitude < 1e-12f)
        throw new System.ArgumentException("A valid celestial direction is required.", nameof(direction));
      
      direction.Normalize();
      
      float x = Vector3.Dot(direction, CelestialBasis.ZeroLongitude);
      float y = Vector3.Dot(direction, CelestialBasis.NorthPole);
      float z = Vector3.Dot(direction, CelestialBasis.PositiveLongitude90);
      
      float raDegrees = x * x + z * z < 1e-12f
        ? 0f
        : Mathf.Atan2(z, x) * Mathf.Rad2Deg;
      
      raDegrees = Mathf.Repeat(raDegrees, 360f);
      
      float declinationDegrees = Mathf.Asin(Mathf.Clamp(y, -1f, 1f)) * Mathf.Rad2Deg;
      
      return new SkyCoord(raDegrees / 15f, declinationDegrees);
    }
    
    /// <summary>
    /// Converts astronomical sky coordinates into a normalized direction in the canonical celestial reference frame.
    /// </summary>
    /// <param name="coordinate">The celestial coordinates to convert.</param>
    /// <returns>A normalized direction in canonical celestial space.</returns>
    public static Vector3 SkyCoordToDirection(SkyCoord coordinate)
    {
      float ra = Mathf.Repeat(coordinate.RightAscensionHours, 24f) * 15f * Mathf.Deg2Rad;
      float dec = Mathf.Clamp(coordinate.DeclinationDegrees, -90f, 90f) * Mathf.Deg2Rad;

      float cosDec = Mathf.Cos(dec);

      return (CelestialBasis.ZeroLongitude * (cosDec * Mathf.Cos(ra)) + 
              CelestialBasis.NorthPole * Mathf.Sin(dec) +
              CelestialBasis.PositiveLongitude90 * (cosDec * Mathf.Sin(ra))
      ).normalized;
    }
    
    /// <summary>
    /// Calculates the normalized vertical celestial sphere height for a given latitude or declination angle.
    /// </summary>
    /// <param name="degrees">The latitude or declination angle in degrees.</param>
    /// <returns>The normalized vertical height along the Y axis.</returns>
    public static float SkyLatitudeHeight(float degrees)
    {
      return Mathf.Sin(degrees * Mathf.Deg2Rad);
    }

    /// <summary>
    /// Determines the localized celestial hemisphere of a direction expressed in the canonical celestial reference frame.
    /// </summary>
    public static string SkyHemisphere(Vector3 direction)
    {
      direction.Normalize();

      float height = Vector3.Dot(direction, CelestialBasis.NorthPole);
      
      return height switch
      {
        > NorthernSkyThreshold => "Astra_Hemisphere_NorthernSky".Translate(),
        < SouthernSkyThreshold => "Astra_Hemisphere_SouthernSky".Translate(),
        _ => "Astra_Hemisphere_EquatorialSky".Translate()
      };
    }
    
    /// <summary>
    /// Formats a right ascension value into a standardized astronomical hours and minutes string (e.g., <c>"14h 30m"</c>).
    /// </summary>
    /// <param name="hours">The right ascension value in hours (automatically wrapped within [0, 24) hours).</param>
    /// <returns>A formatted string representing right ascension in hours and minutes.</returns>
    public static string FormatRightAscension(float hours)
    {
      hours = Mathf.Repeat(hours, 24f);
      
      int h = Mathf.FloorToInt(hours);
      int m = FractionalMinutes(hours, h);
      
      return $"{h:00}h {m:00}m";
    }
    
    /// <summary>
    /// Formats a declination value into a standardized astronomical degrees and arcminutes string with sign prefix (e.g., <c>"+45° 15'"</c>).
    /// </summary>
    /// <param name="degrees">The declination value in degrees.</param>
    /// <returns>A formatted string representing declination in degrees and arcminutes with explicit sign.</returns>
    public static string FormatDeclination(float degrees)
    {
      string sign = degrees >= 0f ? "+" : "-";
      degrees = Mathf.Abs(degrees);
      
      int d = Mathf.FloorToInt(degrees);
      int m = FractionalMinutes(degrees, d);
      
      return $"{sign}{d:00}° {m:00}'";
    }
    
    /// <summary>
    /// Extracts the fractional component of a floating-point unit value and converts it into whole minutes of arc or time.
    /// </summary>
    /// <param name="value">The full floating-point value.</param>
    /// <param name="wholeUnits">The integer floor unit component.</param>
    /// <returns>The calculated fractional minutes as an integer.</returns>
    private static int FractionalMinutes(float value, int wholeUnits)
    {
      return Mathf.FloorToInt((value - wholeUnits) * 60f);
    }
    
    public static void DebugValidateCoordinates()
    {
      Vector3[] directions =
      {
        Vector3.right,
        Vector3.forward,
        Vector3.left,
        Vector3.back,
        Vector3.up,
        Vector3.down,
        new Vector3(1f, 1f, 0f).normalized,
        new Vector3(1f, 0f, 1f).normalized,
        new Vector3(-1f, -1f, -1f).normalized
      };

      foreach (Vector3 original in directions)
      {
        SkyCoord coordinate = DirectionToSkyCoord(original);
        Vector3 reconstructed = SkyCoordToDirection(coordinate);

        float error = Vector3.Distance(original, reconstructed);
        bool passed = error < 1e-5f;

        Log.Message(
          $"[Astralum] {(passed ? "PASS" : "FAIL")} | " +
          $"Direction: {original.ToString("F6")} | " +
          $"RA: {coordinate.RightAscensionHours:F4}h | " +
          $"Dec: {coordinate.DeclinationDegrees:F4}° | " +
          $"Reconstructed: {reconstructed.ToString("F6")} | " +
          $"Error: {error:E3}"
        );
      }
    }
  }
}