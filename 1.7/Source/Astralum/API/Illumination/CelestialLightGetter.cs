using System.Collections.Generic;
using Astralum.API.Objects;
using Astralum.Astronomy.CelestialObjects;
using Astralum.Astronomy.LocalStars.Data;
using Astralum.Astronomy.LocalStars.Eclipses;
using Astralum.Astronomy.Physics;
using Astralum.Astronomy.Physics.Observation;
using Astralum.WorldComponents;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Astralum.API.Illumination
{
  /// <summary>
  /// Provides utility methods for calculating illumination, visibility, and mutual eclipse states
  /// of local stars on maps and planet tiles.
  /// </summary>
  public static class CelestialLightGetter
  {
    private const float ReferenceLuminosity = 1f;

    /// <summary>
    /// Calculates the combined lighting contributed by all visible local stars on the specified map.
    /// </summary>
    /// <param name="map">The map to calculate star lighting for.</param>
    /// <param name="lightColor">Outputs the gamma-corrected weighted average light color of all visible stars.</param>
    /// <param name="lightIntensity">Outputs the total normalized light intensity clamped between 0 and 1.</param>
    /// <returns><c>true</c> if star lighting was successfully computed (even if total intensity is zero); otherwise, <c>false</c> if no star data is available.</returns>
    public static bool TryGetLocalStarLight(Map map, out Color lightColor, out float lightIntensity)
    {
      lightColor = Color.white;
      lightIntensity = 0f;
      
      var data = Find.World?.GetComponent<WorldComponent_CelestialObjectDataCache>();
      
      if (data?.LocalStars.NullOrEmpty() != false)
        return false;
      
      Color weightedColor = Color.black;
      float totalWeight = 0f;
      
      List<SavedLocalStar> stars = data.LocalStars;
      
      for (int i = 0; i < stars.Count; i++)
      {
        if (!TryGetLightFromStar(stars[i], stars, map.Tile, out LocalStarLightInfo light))
        {
          continue;
        }
        
        Color starColor = light.Color.linear;
        weightedColor += starColor * light.EffectiveLuminosity;
        totalWeight += light.EffectiveLuminosity;
      }
      
      if (totalWeight <= 0f)
      {
        lightColor = Color.white;
        lightIntensity = 0f;
        return true;
      }
      
      weightedColor /= totalWeight;
      weightedColor.a = 1f;
      lightColor = weightedColor.gamma;
      lightIntensity = Mathf.Clamp01(totalWeight / ReferenceLuminosity);
      
      return true;
    }
    
    /// <summary>
    /// Attempts to calculate the lighting information for a single local star at a given planet tile,
    /// taking into account altitude above the horizon, incidence angle, and mutual occlusions.
    /// </summary>
    /// <param name="star">The local star to calculate light for.</param>
    /// <param name="stars">The list of all local stars in the system.</param>
    /// <param name="tile">The observer's planet tile.</param>
    /// <param name="result">Outputs the calculated <see cref="LocalStarLightInfo"/> if the star is illuminating the tile.</param>
    /// <returns><c>true</c> if the star is above the horizon and provides light; otherwise, <c>false</c>.</returns>
    private static bool TryGetLightFromStar(SavedLocalStar star, List<SavedLocalStar> stars, PlanetTile tile,
      out LocalStarLightInfo result)
    {
      result = default;
      
      if (star == null)
        return false;
      
      float altitude = CelestialObjectFinder.AltitudeFor(star, tile);
      
      if (altitude <= 0f)
        return false;

      float incidence = Mathf.Sin(altitude * Mathf.Deg2Rad);
      float effectiveLuminosity = Mathf.Max(0f, star.luminosity) * incidence;
      
      if (effectiveLuminosity <= 0f)
        return false;
      
      CelestialObjectInfo starInfo = CelestialObjectInfoUtil.From(star);
      
      result = new LocalStarLightInfo(starInfo, altitude, incidence, 1f, effectiveLuminosity, star.corona);
      
      return true;
    }
    
    /// <summary>
    /// Gets a list of lighting information for all local stars currently shining on the specified map.
    /// </summary>
    /// <param name="map">The map to check.</param>
    /// <returns>A list of <see cref="LocalStarLightInfo"/> for each illuminating star.</returns>
    public static List<LocalStarLightInfo> GetLocalStarsShiningOn(Map map)
    {
      return GetLocalStarsShiningOn(map.Tile);
    }
    
    /// <summary>
    /// Gets a list of lighting information for all local stars currently shining on the specified planet tile.
    /// </summary>
    /// <param name="tile">The planet tile to check.</param>
    /// <returns>A list of <see cref="LocalStarLightInfo"/> for each illuminating star.</returns>
    public static List<LocalStarLightInfo> GetLocalStarsShiningOn(PlanetTile tile)
    {
      List<LocalStarLightInfo> results = [];
      GetLocalStarsShiningOn(tile, results);
      
      return results;
    }
    
    /// <summary>
    /// Populates a list with lighting information for all local stars currently shining on the specified map.
    /// </summary>
    /// <param name="map">The map to check.</param>
    /// <param name="results">The list to populate with <see cref="LocalStarLightInfo"/> items. Existing contents will be cleared.</param>
    public static void GetLocalStarsShiningOn(Map map, List<LocalStarLightInfo> results)
    {
      GetLocalStarsShiningOn(map.Tile, results);
    }
    
    /// <summary>
    /// Populates a list with lighting information for all local stars currently shining on the specified planet tile.
    /// </summary>
    /// <param name="tile">The planet tile to check.</param>
    /// <param name="results">The list to populate with <see cref="LocalStarLightInfo"/> items. Existing contents will be cleared.</param>
    public static void GetLocalStarsShiningOn(PlanetTile tile, List<LocalStarLightInfo> results)
    {
      results.Clear();
      
      var data = Find.World?.GetComponent<WorldComponent_CelestialObjectDataCache>();
      
      if (data?.LocalStars.NullOrEmpty() != false)
        return;
      
      List<SavedLocalStar> stars = data.LocalStars;
      
      for (int i = 0; i < stars.Count; i++)
      {
        if (TryGetLightFromStar(stars[i], stars, tile, out LocalStarLightInfo result))
        {
          results.Add(result);
        }
      }
    }
    
    /// <summary>
    /// Convenience alias for <see cref="TryGetLocalStarEclipse(Map, out LocalStarEclipseInfo)"/>.
    /// </summary>
    /// <param name="map">The map to check for an eclipse.</param>
    /// <param name="eclipse">Outputs eclipse information if an eclipse is currently occurring.</param>
    /// <returns><c>true</c> if a local star eclipse is currently active on the map; otherwise, <c>false</c>.</returns>
    public static bool TryGetEclipse(Map map, out LocalStarEclipseInfo eclipse)
    {
      return TryGetLocalStarEclipse(map, out eclipse);
    }
    
    /// <summary>
    /// Checks whether any local star eclipse is occurring on the specified map and calculates detailed eclipse metrics.
    /// </summary>
    /// <param name="map">The map to check for an eclipse.</param>
    /// <param name="result">Outputs detailed eclipse metrics in a <see cref="LocalStarEclipseInfo"/> structure.</param>
    /// <returns><c>true</c> if a local star eclipse is active; otherwise, <c>false</c>.</returns>
    public static bool TryGetLocalStarEclipse(Map map, out LocalStarEclipseInfo result)
    {
      return TryGetLocalStarEclipse(map.Tile, out result);
    }
    
    /// <summary>
    /// Checks whether any local star eclipse is occurring at the specified planet tile and calculates detailed eclipse metrics.
    /// </summary>
    /// <param name="tile">The planet tile to check for an eclipse.</param>
    /// <param name="result">Outputs detailed eclipse metrics in a <see cref="LocalStarEclipseInfo"/> structure.</param>
    /// <returns><c>true</c> if a local star eclipse is active; otherwise, <c>false</c>.</returns>
    public static bool TryGetLocalStarEclipse(PlanetTile tile, out LocalStarEclipseInfo result)
    {
      result = default;

      ObservedStellarSystemState observed = LocalStarDataUtil.Data?.GetCurrentObservedState();

      if (observed == null || observed.StarCount < 2)
        return false;

      AstronomicalVector3 tileNormal = AstronomicalVector3.FromVector3(Find.WorldGrid.GetTileCenter(tile).normalized);

      float maximumCoverage = 0f;
      List<CelestialObjectInfo> eclipsedStars = null;

      for (int i = 0; i < observed.StarCount; i++)
      {
        ObservedStellarState star = observed.Stars[i];

        // only consider background stars above the local horizon
        if (AstronomicalVector3.Dot(tileNormal, star.ObserverDirection) <= 0d)
          continue;

        float coverage = (float)LocalStarEclipseUtil.CoveredFractionFor(star, observed);

        if (coverage <= 0f)
          continue;

        SavedLocalStar savedStar = LocalStarDataUtil.GetById(star.StarId);

        if (savedStar == null)
          continue;

        maximumCoverage = Mathf.Max(maximumCoverage, coverage);
        eclipsedStars ??= new List<CelestialObjectInfo>(3);

        eclipsedStars.Add(new CelestialObjectInfo(
          CelestialObjectType.LocalStar,
          savedStar.Id,
          savedStar.DisplayName,
          star.InertialDirection.ToVector3() * CelestialObjectDataUtil.SkyDistance));
      }

      if (eclipsedStars == null)
        return false;

      result = new LocalStarEclipseInfo(maximumCoverage, eclipsedStars);

      return result.IsEclipse;
    }
  }
}