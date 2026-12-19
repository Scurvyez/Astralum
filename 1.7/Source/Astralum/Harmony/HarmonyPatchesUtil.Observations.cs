using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Astralum.API.Coordinates;
using Astralum.API.Objects;
using Astralum.API.Observation;
using Astralum.API.Twilight;
using Astralum.Astronomy.Constellations;
using Astralum.Astronomy.Constellations.Data;
using Astralum.Astronomy.Nebulae;
using Astralum.WorldComponents;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Astralum.Harmony
{
  public static partial class HarmonyPatchesUtil
  {
    public const float ConstellationReportChance = 0.25f; // TODO: extension somewhere?
    
    public static readonly ConditionalWeakTable<Job, TelescopeReportData> TelescopeReports = new();
    
    private static readonly CelestialObjectType[] SkygazeObjectTypes =
    [
      CelestialObjectType.Constellation,
      CelestialObjectType.ConstellationStar,
      CelestialObjectType.Nebulae
    ];
    
    public static TelescopeReportData CreateTelescopeReportData(Pawn pawn)
    {
      if (!Rand.Chance(ConstellationReportChance))
        return new TelescopeReportData(false, null);
      
      SavedConstellation constellation = ConstellationObservationUtil.BestObservableConstellationFor(pawn);
      
      if (constellation?.DisplayName.NullOrEmpty() != false)
        return new TelescopeReportData(false, null);
      
      string report = BuildTelescopeReport(constellation);
      
      return report.NullOrEmpty() 
        ? new TelescopeReportData(false, null) 
        : new TelescopeReportData(true, report);
    }
    
    private static string BuildTelescopeReport(SavedConstellation constellation)
    {
      List<SavedConstellationStar> stars = constellation.stars;
      
      bool hasOneStar = stars is { Count: >= 1 };
      bool hasTwoStars = stars is { Count: >= 2 };

      Vector3 dir = constellation.centerDir.normalized;

      string hemisphere = SkyCoordUtil.SkyHemisphere(dir);
      SkyCoord coord = SkyCoordUtil.DirectionToSkyCoord(dir);
      string ra = SkyCoordUtil.FormatRightAscension(coord.RightAscensionHours);
      string dec = SkyCoordUtil.FormatDeclination(coord.DeclinationDegrees);

      int maxPattern = hasTwoStars ? 8 : hasOneStar ? 6 : 2;
      int pattern = Rand.RangeInclusive(0, maxPattern);
      
      switch (pattern)
      {
        case 0:
          return "Astra_TelescopeReport_Constellation".Translate(constellation.DisplayName);
        case 1:
          return "Astra_TelescopeReport_ConstellationHemisphere".Translate(constellation.DisplayName, hemisphere);
        case 2:
          return "Astra_TelescopeReport_ConstellationCoords".Translate(constellation.DisplayName, ra, dec);
        case 3:
        {
          SavedConstellationStar star = stars.RandomElement();
          return "Astra_TelescopeReport_ConstellationStar".Translate(constellation.DisplayName, star.DisplayName);
        }
        case 4:
        {
          SavedConstellationStar star = stars.RandomElement();
          return "Astra_TelescopeReport_TracesStar".Translate(constellation.DisplayName, star.DisplayName);
        }
        case 5:
        {
          SavedConstellationStar star = stars.RandomElement();
          return "Astra_TelescopeReport_StarClass".Translate(constellation.DisplayName, star.DisplayName,
            star.spectralClass.ToString());
        }
        case 6:
        {
          SavedConstellationStar star = stars.RandomElement();
          string starHemisphere = SkyCoordUtil.SkyHemisphere(star.LocalSkyPosition);
          return "Astra_TelescopeReport_StarHemisphere".Translate(constellation.DisplayName,
            star.DisplayName, starHemisphere);
        }
        case 7:
        {
          GetTwoDifferentStars(stars, out SavedConstellationStar a, out SavedConstellationStar b);
          return "Astra_TelescopeReport_ConstellationTwoStars".Translate(constellation.DisplayName, 
            a.DisplayName, b.DisplayName);
        }
        default:
        {
          GetTwoDifferentStars(stars, out SavedConstellationStar a, out SavedConstellationStar b);
          return "Astra_TelescopeReport_TwoStarClasses".Translate(constellation.DisplayName, a.DisplayName,
            a.spectralClass.ToString(), b.DisplayName, b.spectralClass.ToString());
        }
      }
    }
    
    private static void GetTwoDifferentStars(List<SavedConstellationStar> stars, out SavedConstellationStar a, 
      out SavedConstellationStar b)
    {
      a = stars.RandomElement();
      b = stars.RandomElement();
      
      for (int i = 0; i < 8 && ReferenceEquals(a, b); i++)
        b = stars.RandomElement();
      
      if (ReferenceEquals(a, b))
        b = stars[(stars.IndexOf(a) + 1) % stars.Count];
    }
    
    public static void NotifySkygazeObservation(Pawn pawn)
    {
      Map map = pawn.MapHeld;
      bool darkEnoughOutside = TwilightUtil.SunAltitude(map) < TwilightUtil.CivilTwilightAltitude;
      
      if (map.TileInfo.Layer.Def.isSpace || darkEnoughOutside)
      {
        if (TryGetSkygazeObservation(pawn, out CelestialObjectInfo observation))
        {
          ObservationUtil.Notify_PawnObservedCelestialObject(pawn, observation);
        }
      }
      
      if (map.gameConditionManager.ConditionIsActive(GameConditionDefOf.Eclipse))
      {
        ObservationUtil.Notify_PawnObservedDistantStarsDuringEclipse(pawn);
      }
    }
    
    private static bool TryGetSkygazeObservation(Pawn pawn, out CelestialObjectInfo observation)
    {
      CelestialObjectType type = SkygazeObjectTypes.RandomElementByWeight(SkygazeWeightFor);
      
      return type switch
      {
        CelestialObjectType.Constellation => TryGetConstellationObservation(pawn, out observation),
        CelestialObjectType.ConstellationStar => TryGetConstellationStarObservation(pawn, out observation),
        CelestialObjectType.Nebulae => TryGetNebulaObservation(out observation),
        _ => Fail(out observation)
      };
    }
    
    private static float SkygazeWeightFor(CelestialObjectType type)
    {
      return type switch
      {
        CelestialObjectType.Constellation => CelestialObjectAvailability.HasConstellations() ? 0.75f : 0f,
        CelestialObjectType.ConstellationStar => CelestialObjectAvailability.HasConstellationStars() ? 0.50f : 0f,
        CelestialObjectType.Nebulae => CelestialObjectAvailability.HasNebulae() ? 0.05f : 0f,
        _ => 0f
      };
    }
    
    private static bool TryGetConstellationObservation(Pawn pawn, out CelestialObjectInfo observation)
    {
      SavedConstellation constellation = ConstellationObservationUtil.BestObservableConstellationFor(pawn);
      
      if (constellation == null)
      {
        observation = default;
        return false;
      }
      
      observation = CelestialObjectInfoUtil.FromConstellation(constellation);
      
      return true;
    }
    
    private static bool TryGetConstellationStarObservation(Pawn pawn, out CelestialObjectInfo observation)
    {
      SavedConstellation constellation = ConstellationObservationUtil.BestObservableConstellationFor(pawn);
      
      if (constellation == null || constellation.stars.NullOrEmpty())
      {
        observation = default;
        return false;
      }
      
      SavedConstellationStar star = constellation.stars.RandomElement();
      observation = CelestialObjectInfoUtil.FromConstellationStar(star);
      
      return true;
    }
    
    private static bool TryGetNebulaObservation(out CelestialObjectInfo observation)
    {
      var comp = Find.World.GetComponent<WorldComponent_CelestialObjectDataCache>();
      
      if (comp?.Nebulae.NullOrEmpty() != false)
      {
        observation = default;
        return false;
      }
      
      SavedNebula nebula = comp.Nebulae.RandomElement();
      observation = CelestialObjectInfoUtil.FromNebula(nebula);
      
      return true;
    }
    
    private static bool Fail(out CelestialObjectInfo observation)
    {
      observation = default;
      return false;
    }
  }
}