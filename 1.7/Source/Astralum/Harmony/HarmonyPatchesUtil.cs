using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Astralum.API;
using Astralum.Astronomy;
using Astralum.Astronomy.Constellations;
using Astralum.Astronomy.Nebulae;
using Astralum.Debugging;
using Astralum.Materials;
using Astralum.Settings;
using Astralum.UI;
using Astralum.WorldComponents;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Astralum.Harmony
{
  public static class HarmonyPatchesUtil
  {
    public const float ConstellationReportChance = 0.25f; // TODO: extension somewhere?
    
    public static readonly ConditionalWeakTable<Job, TelescopeReportData> TelescopeReports = new();
    
    public static MethodInfo Method(Type type, string methodName, string patchDescription)
    {
      MethodInfo method = AccessTools.Method(type, methodName);

      if (method == null)
        AstraLog.Warning($"Could not find {type.Name}.{methodName}. {patchDescription} was not applied.");

      return method;
    }

    public static MethodInfo RequiredMethod(Type type, string methodName, string patchDescription)
    {
      MethodInfo method = Method(type, methodName, patchDescription);

      if (method == null) AstraLog.Warning("Required Harmony patch target was missing. Patch setup will stop.");

      return method;
    }

    public static MethodInfo EnumeratorMoveNext(MethodInfo enumerableMethod, string ownerDescription,
      string patchDescription)
    {
      if (enumerableMethod == null)
      {
        AstraLog.Warning($"Could not find {ownerDescription}. {patchDescription} was not applied.");
        return null;
      }

      MethodInfo moveNext = AccessTools.EnumeratorMoveNext(enumerableMethod);

      if (moveNext == null)
        AstraLog.Warning($"Could not find {ownerDescription} MoveNext. {patchDescription} was not applied.");

      return moveNext;
    }

    public static bool Missing(MethodInfo method)
    {
      return method == null;
    }
    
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
    
    private static void GetTwoDifferentStars(List<SavedConstellationStar> stars,
      out SavedConstellationStar a, out SavedConstellationStar b)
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
      WorldComponent_CelestialObjectDataCache comp = Find.World.GetComponent<WorldComponent_CelestialObjectDataCache>();
      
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
    
    public static void AddCometInfoToggle(WidgetRow row)
    {
      if (!AstraSettings.RenderComets)
        return;

      string tooltip = CelestialDisplaySettings.ShowCometInfo
        ? "Astra_DisableCometInfoToggleLabel".Translate()
        : "Astra_EnableCometInfoToggleLabel".Translate();

      row.ToggleableIcon(
        ref CelestialDisplaySettings.ShowCometInfo,
        UIMatsUtil.ShowCometInfoIcon,
        tooltip,
        SoundDefOf.Mouseover_ButtonToggle);
    }
    
    public static void AddSkyGridToggle(WidgetRow row)
    {
      string tooltip = CelestialDisplaySettings.DrawSkyCoordGrid
        ? "Astra_DisableSkyGridToggleLabel".Translate()
        : "Astra_EnableSkyGridToggleLabel".Translate();
      
      row.ToggleableIcon(
        ref CelestialDisplaySettings.DrawSkyCoordGrid,
        UIMatsUtil.ShowSkyGridIcon,
        tooltip, 
        SoundDefOf.Mouseover_ButtonToggle
      );
    }
    
    public static void AddConstellationLinesToggle(WidgetRow row)
    {
      if (!AstraSettings.RenderConstellations)
        return;
      
      string constellationLinesTooltip = CelestialDisplaySettings.DrawConstellationLines
        ? "Astra_DisableConstellationLinesToggleLabel".Translate()
        : "Astra_EnableConstellationLinesToggleLabel".Translate();
      
      row.ToggleableIcon(
        ref CelestialDisplaySettings.DrawConstellationLines,
        UIMatsUtil.ShowConstellationLinesIcon,
        constellationLinesTooltip,
        SoundDefOf.Mouseover_ButtonToggle
      );
    }
    
    public static void AddBlackHoleInfoToggle(WidgetRow row)
    {
      if (!AstraSettings.RenderBlackholes)
        return;
      
      string blackHoleTooltip = CelestialDisplaySettings.DrawBlackHoleInfo
        ? "Astra_DisableBlackHoleInfoToggleLabel".Translate()
        : "Astra_EnableBlackHoleInfoToggleLabel".Translate();
      
      row.ToggleableIcon(
        ref CelestialDisplaySettings.DrawBlackHoleInfo,
        UIMatsUtil.ShowBlackHoleInfoIcon,
        blackHoleTooltip,
        SoundDefOf.Mouseover_ButtonToggle);
    }
    
    public static void AddPulsarInfoToggle(WidgetRow row)
    {
      if (!AstraSettings.RenderPulsars)
        return;
      
      string pulsarTooltip = CelestialDisplaySettings.DrawPulsarInfo
        ? "Astra_DisablePulsarInfoToggleLabel".Translate()
        : "Astra_EnablePulsarInfoToggleLabel".Translate();
      
      row.ToggleableIcon(
        ref CelestialDisplaySettings.DrawPulsarInfo,
        UIMatsUtil.ShowPulsarInfoIcon,
        pulsarTooltip,
        SoundDefOf.Mouseover_ButtonToggle
      );
    }
    
    public static void AddNebulaInfoToggle(WidgetRow row)
    {
      if (!AstraSettings.RenderNebulae)
        return;
      
      string nebulaTooltip = CelestialDisplaySettings.DrawNebulaInfo
        ? "Astra_DisableNebulaInfoToggleLabel".Translate()
        : "Astra_EnableNebulaInfoToggleLabel".Translate();

      row.ToggleableIcon(
        ref CelestialDisplaySettings.DrawNebulaInfo,
        UIMatsUtil.ShowNebulaInfoIcon,
        nebulaTooltip,
        SoundDefOf.Mouseover_ButtonToggle
      );
    }
    
    public static void AddLocalStarInfoToggle(WidgetRow row)
    {
      if (!AstraSettings.OverrideVanillaSun)
        return;
      
      string localStarInfoTooltip = CelestialDisplaySettings.ShowLocalStarInfo
        ? "Astra_DisableLocalStarInfoToggleLabel".Translate()
        : "Astra_EnableLocalStarInfoToggleLabel".Translate();
      
      row.ToggleableIcon(
        ref CelestialDisplaySettings.ShowLocalStarInfo,
        UIMatsUtil.ShowLocalStarInfoIcon,
        localStarInfoTooltip,
        SoundDefOf.Mouseover_ButtonToggle
      );
    }

    public static void AddSiderealCameraToggle(WidgetRow row)
    {
      bool enabled = SiderealCameraUtil.Enabled;

      string siderealCameraTooltip = enabled
        ? "Astra_DisableSiderealCameraToggleLabel".Translate()
        : "Astra_EnableSiderealCameraToggleLabel".Translate();

      row.ToggleableIcon(
        ref enabled,
        UIMatsUtil.SiderealCameraIcon,
        siderealCameraTooltip,
        SoundDefOf.Mouseover_ButtonToggle
      );

      if (enabled != SiderealCameraUtil.Enabled)
        SiderealCameraUtil.SetEnabled(enabled);
    }
    
    public static void AddLocalStarTrajectoriesToggle(WidgetRow row)
    {
      if (!AstraSettings.OverrideVanillaSun)
        return;
      
      string tooltip = CelestialDisplaySettings.DrawLocalStarTrajectories
        ? "Astra_DisableLocalStarTrajectoriesToggleLabel".Translate()
        : "Astra_EnableLocalStarTrajectoriesToggleLabel".Translate();

      row.ToggleableIcon(
        ref CelestialDisplaySettings.DrawLocalStarTrajectories,
        UIMatsUtil.ShowLocalStarTrajectoriesIcon,
        tooltip,
        SoundDefOf.Mouseover_ButtonToggle
      );
    }
  }
}