using System;
using System.Collections.Generic;
using Astralum.API;
using Astralum.Astronomy;
using Astralum.Astronomy.LocalStars;
using Astralum.Astronomy.Physics;
using Astralum.Astronomy.Physics.Observation;
using Astralum.UI.Information;
using UnityEngine;
using Verse;

using HoverLine = Astralum.UI.Hover.CelestialObjectHoverInfoLine;

namespace Astralum.UI.Hover
{
  public static class CelestialObjectHoverDynamicInfoUtil
  {
    private const double AUPerYearToKmPerSecond =
      AstronomicalConstants.MetersPerAstronomicalUnit / AstronomicalConstants.SecondsPerJulianYear / 1000d;

    private const double RadialVelocityThreshold = 0.005d;

    public static void AddLocalStarLines(string starId, List<HoverLine> lines)
    {
      if (!CelestialSpatialUtil.TryGetLocalStarObservation(starId, out var star))
        return;

      AddObservationLines(star, lines);
      AddCoordinateLines(star.InertialDirection.ToVector3(), lines);
    }

    private static void AddObservationLines(ObservedStellarState star, List<HoverLine> lines)
    {
      double relativeSpeed = star.RelativeState.SpeedAUPerYear * AUPerYearToKmPerSecond;

      double radialVelocity = AstronomicalVector3.Dot(
        star.RelativeState.VelocityAUPerYear,
        star.InertialDirection) * AUPerYearToKmPerSecond;

      double renderedDiameter = LocalStarRenderUtil.VisualAngularRadiusFor(star) * 2d;

      double lightTravelSeconds = AstronomicalUnits.AUToMeters(star.DistanceAU) / AstronomicalConstants.SpeedOfLight;

      lines.Add(HoverLine.Section("Astra_Hover_CurrentObservation".Translate()));

      lines.Add(HoverLine.Property("Astra_Hover_Distance".Translate(), $"{star.DistanceAU:G5} AU"));
      lines.Add(HoverLine.Property("Astra_Hover_RelativeSpeed".Translate(), $"{relativeSpeed:N2} km/s"));
      lines.Add(HoverLine.Property("Astra_Hover_RadialVelocity".Translate(), $"{radialVelocity:+0.00;-0.00;0.00} km/s"));
      lines.Add(HoverLine.Property("Astra_Hover_RadialMotion".Translate(), RadialMotionFor(radialVelocity)));
      lines.Add(HoverLine.Property("Astra_Hover_AngularDiameter".Translate(), FormatAngularDiameter(star.AngularDiameterRadians)));
      lines.Add(HoverLine.Property("Astra_Hover_RenderedAngularDiameter".Translate(), FormatAngularDiameter(renderedDiameter)));
      lines.Add(HoverLine.Property("Astra_Hover_LightTravelTime".Translate(), FormatLightTravelTime(lightTravelSeconds)));
    }

    private static void AddCoordinateLines(Vector3 direction, List<HoverLine> lines)
    {
      SkyCoord coord = SkyCoordUtil.DirectionToSkyCoord(direction);

      lines.Add(HoverLine.Section("Astra_Hover_CelestialCoordinates".Translate()));

      lines.Add(HoverLine.Property("Astra_Hover_Region".Translate(), SkyCoordUtil.SkyHemisphere(direction)));
      lines.Add(HoverLine.Property("Astra_Hover_RightAscension".Translate(), SkyCoordUtil.FormatRightAscension(coord.RightAscensionHours)));
      lines.Add(HoverLine.Property("Astra_Hover_Declination".Translate(), SkyCoordUtil.FormatDeclination(coord.DeclinationDegrees)));
    }
    
    public static void AddCometLines(string cometId, List<HoverLine> lines)
    {
      if (!CelestialSpatialUtil.TryGetCometObservation(cometId, out var comet))
        return;

      var system = comet.PhysicalState.System;
      var host = system.FindNode(comet.Comet.hostNodeId);

      string hostName = host != null
        ? CelestialOrbitalInfoUtil.NodeNameFor(host)
        : "Astra_Hover_UnknownValue".Translate().ToString();

      string illuminatingStar = LocalStarDataUtil.GetById(comet.DominantStarId)?.DisplayName 
                                ?? "Astra_Hover_UnknownValue".Translate().ToString();

      double periodGameYears = comet.OrbitalPeriodYears / system.PlanetaryPeriodYears;
      double periapsisGameDays = comet.TimeUntilPeriapsisYears / system.PlanetaryPeriodYears * 60d;

      string orbitalMotion = comet.IsInbound
        ? "Astra_Comets_Inbound".Translate()
        : "Astra_Comets_Outbound".Translate();

      lines.AddRange(
      [
        HoverLine.Property("Astra_Comets_OrbitalHost".Translate(), hostName),
        HoverLine.Property("Astra_Info_OrbitalPeriod".Translate(), $"{periodGameYears:G4} " + "Astra_Comets_GameYears".Translate()),

        HoverLine.Section("Astra_Hover_CurrentObservation".Translate()),

        HoverLine.Property("Astra_Comets_Activity".Translate(), ActivityFor(comet.Activity)),
        HoverLine.Property("Astra_Comets_OrbitalMotion".Translate(), orbitalMotion),
        HoverLine.Property("Astra_Hover_Distance".Translate(), $"{comet.DistanceAU:G5} AU"),
        HoverLine.Property("Astra_Comets_HostDistance".Translate(), $"{comet.HostDistanceAU:G5} AU"),
        HoverLine.Property("Astra_Comets_DominantStar".Translate(), illuminatingStar),
        HoverLine.Property("Astra_Comets_NextPeriapsis".Translate(), $"{periapsisGameDays:G4} " + "Astra_Comets_GameDays".Translate())
      ]);

      AddCoordinateLines(comet.InertialDirection.ToVector3(), lines);
    }
    
    private static string ActivityFor(double activity)
    {
      return activity switch
      {
        <= 0d => "Astra_Comets_Dormant".Translate(),
        < 0.25d => "Astra_Comets_WeaklyActive".Translate(),
        < 0.75d => "Astra_Comets_Active".Translate(),
        _ => "Astra_Comets_HighlyActive".Translate()
      };
    }

    private static string RadialMotionFor(double velocity)
    {
      if (Math.Abs(velocity) < RadialVelocityThreshold)
        return "Astra_Hover_RadialMotionStable".Translate();

      return velocity < 0d
        ? "Astra_Hover_RadialMotionApproaching".Translate()
        : "Astra_Hover_RadialMotionReceding".Translate();
    }

    private static string FormatAngularDiameter(double radians)
    {
      double totalArcseconds = AstronomicalUnits.RadiansToDegrees(radians) * 3600d;

      if (totalArcseconds < 1d)
        return $"{totalArcseconds:G3}″";

      totalArcseconds = Math.Round(totalArcseconds, 1);

      int degrees = (int)(totalArcseconds / 3600d);
      int minutes = (int)(totalArcseconds % 3600d / 60d);
      double seconds = totalArcseconds % 60d;

      if (degrees > 0)
        return $"{degrees}° {minutes:00}′ {seconds:00.0}″";

      if (minutes > 0)
        return $"{minutes}′ {seconds:00.0}″";

      return $"{seconds:0.0}″";
    }

    private static string FormatLightTravelTime(double seconds)
    {
      if (seconds < 60d)
        return $"{seconds:G4} s";

      seconds = Math.Round(seconds, 1);

      if (seconds < 3600d)
        return $"{(int)(seconds / 60d)}m {seconds % 60d:00.0}s";

      if (seconds < AstronomicalConstants.SecondsPerDay)
        return $"{(int)(seconds / 3600d)}h " +
               $"{(int)(seconds % 3600d / 60d):00}m";

      double days = seconds / AstronomicalConstants.SecondsPerDay;

      if (days < AstronomicalConstants.DaysPerJulianYear)
        return $"{days:G4} d";

      return $"{days / AstronomicalConstants.DaysPerJulianYear:G4} yr";
    }
  }
}