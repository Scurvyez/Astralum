using System.Collections.Generic;
using Astralum.API;
using Astralum.Astronomy;
using Astralum.Astronomy.BlackHoles;
using Astralum.Astronomy.Comets;
using Astralum.Astronomy.Constellations;
using Astralum.Astronomy.LocalStars;
using Astralum.Astronomy.Nebulae;
using Astralum.Astronomy.Physics;
using Astralum.Astronomy.Physics.Orbits;
using Astralum.Astronomy.Pulsars;
using UnityEngine;
using Verse;
using HoverLine = Astralum.UI.Hover.CelestialObjectHoverInfoLine;

namespace Astralum.UI.Hover
{
  public static class CelestialObjectHoverInfoLineCache
  {
    private static readonly Dictionary<string, List<CelestialObjectHoverInfoLine>> LinesByObject = [];

    public static List<CelestialObjectHoverInfoLine> GetLines(
      CelestialObjectInteractionRegistry.HoverCelestialObject obj)
    {
      if (obj.Type == CelestialObjectType.LocalStar)
        return GetLocalStarLines(obj.ID, obj.Name);
      
      string key = CacheKeyFor(obj);

      if (LinesByObject.TryGetValue(key, out List<CelestialObjectHoverInfoLine> lines))
        return lines;

      lines = BuildLines(obj);
      LinesByObject[key] = lines;

      return lines;
    }

    public static void Clear()
    {
      LinesByObject.Clear();
    }

    public static void Clear(CelestialObjectInteractionRegistry.HoverCelestialObject obj)
    {
      LinesByObject.Remove(CacheKeyFor(obj));
    }

    private static List<CelestialObjectHoverInfoLine> BuildLines(
      CelestialObjectInteractionRegistry.HoverCelestialObject obj)
    {
      return obj.Type switch
      {
        CelestialObjectType.BlackHole => BuildBlackHoleLines(obj),
        CelestialObjectType.Pulsar => BuildPulsarLines(obj),
        CelestialObjectType.ConstellationStar => BuildConstellationStarLines(obj),
        CelestialObjectType.Constellation => BuildConstellationLines(obj),
        CelestialObjectType.Nebulae => BuildNebulaLines(obj),
        CelestialObjectType.Comet => BuildCometLines(obj),
        _ => []
      };
    }

    private static List<CelestialObjectHoverInfoLine> BuildLocalStarLines(string starId, string fallbackName)
    {
      SavedLocalStar star = LocalStarDataUtil.GetById(starId);
      string displayName = star?.DisplayName ?? fallbackName;

      if (displayName.NullOrEmpty())
        displayName = "Astra_Stars_Unknown".Translate();

      if (star == null)
        return [HoverLine.Title(displayName)];

      Color titleColor = Color.Lerp(star.chromaticity, Color.white, 0.35f);

      List<CelestialObjectHoverInfoLine> lines =
      [
        HoverLine.Title(displayName, titleColor),

        HoverLine.Subtitle("Astra_Hover_LocalStarSubtitle".Translate(star.spectralClass.ToString()))
      ];

      if (!star.systemName.NullOrEmpty())
      {
        lines.Add(HoverLine.Subtitle("Astra_Hover_StellarSystemName".Translate(star.systemName)));
      }

      lines.AddRange(
      [
        HoverLine.Section("Astra_Hover_StellarCharacteristics".Translate()),

        HoverLine.Property("Astra_Stars_Temperature".Translate(), LocalStarGenerationUtil.FormatTemperature(star.temperatureKelvin)),
        HoverLine.Property("Astra_Stars_Mass".Translate(), LocalStarGenerationUtil.FormatMass(star.mass)),
        HoverLine.Property("Astra_Stars_Radius".Translate(), LocalStarGenerationUtil.FormatRadius(star.radius)),
        HoverLine.Property("Astra_Stars_Luminosity".Translate(), LocalStarGenerationUtil.FormatLuminosity(star.luminosity)),
        HoverLine.Property("Astra_Stars_Age".Translate(), LocalStarGenerationUtil.FormatAge(star.age)),
        HoverLine.Property("Astra_Stars_Rotation".Translate(), star.rotationsPerDay > 0f 
          ? LocalStarGenerationUtil.FormatRotation(star.rotationsPerDay) 
          : "Astra_Hover_UnknownValue".Translate().ToString()),

        HoverLine.Section("Astra_Hover_StellarActivity".Translate()),

        HoverLine.Property("Astra_Stars_Variability".Translate(), LocalStarGenerationUtil.FormatVariability(star.variabilityType, star.variabilityAmount)),
        HoverLine.Property("Astra_Stars_Magnetic_Field".Translate(), LocalStarGenerationUtil.FormatMagneticField(star.magneticField)),

        HoverLine.Section("Astra_Hover_ChemicalComposition".Translate()),

        HoverLine.Property("Astra_Stars_Metallicity".Translate(), LocalStarGenerationUtil.FormatMetallicity(star.metallicity)),
        HoverLine.Property("Astra_Stars_Composition".Translate(), LocalStarGenerationUtil.FormatComposition(star.composition, 5)),

        HoverLine.Section("Astra_Hover_VisualCharacteristics".Translate()),

        HoverLine.Property("Astra_Hover_PhotosphereColor".Translate(), LocalStarGenerationUtil.FormatChromaticity(star.chromaticity), star.chromaticity),
        HoverLine.Property("Astra_Hover_CoronaColor".Translate(), LocalStarGenerationUtil.FormatChromaticity(star.corona), star.corona),
        HoverLine.Property("Astra_Stars_Corona_Intensity".Translate(), LocalStarGenerationUtil.FormatCoronaIntensity(star.coronaIntensity))
      ]);

      return lines;
    }
    
    public static List<CelestialObjectHoverInfoLine> GetLocalStarLines(string starId, string fallbackName = null)
    {
      string key = $"{CelestialObjectType.LocalStar}:{starId}";

      if (LinesByObject.TryGetValue(key, out var lines))
        return lines;

      lines = BuildLocalStarLines(starId, fallbackName);
      LinesByObject[key] = lines;

      return lines;
    }

    private static List<CelestialObjectHoverInfoLine> BuildBlackHoleLines(
      CelestialObjectInteractionRegistry.HoverCelestialObject obj)
    {
      SavedBlackHole saved = BlackHoleDataUtil.GetById(obj.ID);
      string displayName = saved?.DisplayName ?? obj.Name;

      List<CelestialObjectHoverInfoLine> lines =
      [
        HoverLine.Title(displayName.NullOrEmpty()
          ? "Astra_Blackholes_Unknown".Translate().ToString()
          : displayName),

        HoverLine.Subtitle("Astra_Hover_BlackHoleSubtitle".Translate())
      ];

      AddCelestialCoordinates(lines, obj);

      return lines;
    }

    private static List<CelestialObjectHoverInfoLine> BuildPulsarLines(
      CelestialObjectInteractionRegistry.HoverCelestialObject obj)
    {
      SavedPulsar saved = PulsarDataUtil.GetById(obj.ID);
      string displayName = saved?.DisplayName ?? obj.Name;

      List<CelestialObjectHoverInfoLine> lines =
      [
        HoverLine.Title(displayName.NullOrEmpty()
          ? "Astra_Pulsar_Unknown".Translate().ToString()
          : displayName),

        HoverLine.Subtitle("Astra_Hover_PulsarSubtitle".Translate())
      ];

      AddCelestialCoordinates(lines, obj);

      return lines;
    }
    
    private static List<CelestialObjectHoverInfoLine> BuildConstellationLines(
      CelestialObjectInteractionRegistry.HoverCelestialObject obj)
    {
      SavedConstellation saved = ConstellationDataUtil.GetById(obj.ID);
      string displayName = saved?.DisplayName ?? obj.Name;

      List<CelestialObjectHoverInfoLine> lines =
      [
        HoverLine.Title(displayName.NullOrEmpty()
          ? "Astra_Hover_UnknownConstellation".Translate().ToString()
          : displayName),

        HoverLine.Subtitle("Astra_Hover_ConstellationSubtitle".Translate())
      ];

      if (saved != null)
      {
        lines.AddRange(
        [
          HoverLine.Section("Astra_Hover_ConstellationCharacteristics".Translate()),

          HoverLine.Property("Astra_Hover_ConstituentStars".Translate(), saved.stars.Count.ToString())
        ]);
      }

      AddCelestialCoordinates(lines, obj);

      return lines;
    }

    private static List<CelestialObjectHoverInfoLine> BuildConstellationStarLines(
      CelestialObjectInteractionRegistry.HoverCelestialObject obj)
    {
      SavedConstellationStar saved = ConstellationDataUtil.GetStarById(obj.ID);
      SavedConstellation constellation = ConstellationDataUtil.GetConstellationForStar(obj.ID);

      string displayName = saved?.DisplayName ?? obj.Name;
      string constellationDisplayName = constellation?.DisplayName ?? obj.ConstellationName;
      SpectralClass? spectralClass = saved?.spectralClass ?? obj.SpectralClass;
      string spectralClassName = spectralClass?.ToString() ?? "Astra_Hover_UnknownValue".Translate().ToString();

      Color starColor = spectralClass.HasValue
        ? CelestialColorGetter.TryGetStarColorFor(spectralClass.Value)
        : Color.white;

      Color titleColor = Color.Lerp(starColor, Color.white, 0.35f);

      List<CelestialObjectHoverInfoLine> lines =
      [
        HoverLine.Title(displayName.NullOrEmpty()
          ? "Astra_Stars_Unknown".Translate().ToString()
          : displayName, titleColor),

        HoverLine.Subtitle("Astra_Hover_ConstellationStarSubtitle".Translate(spectralClassName))
      ];

      lines.AddRange(
      [
        HoverLine.Section("Astra_Hover_StellarCharacteristics".Translate()),

        HoverLine.Property("Astra_Stars_Class".Translate(), spectralClassName),
        HoverLine.Property("Astra_Stars_Constellation".Translate(), constellationDisplayName.NullOrEmpty() 
          ? "Astra_Hover_UnknownValue".Translate().ToString()
          : constellationDisplayName)
      ]);

      if (spectralClass.HasValue)
      {
        lines.AddRange(
        [
          HoverLine.Section("Astra_Hover_VisualCharacteristics".Translate()),

          HoverLine.Property("Astra_Hover_StellarColor".Translate(), 
            LocalStarGenerationUtil.FormatChromaticity(starColor), starColor)
        ]);
      }

      AddCelestialCoordinates(lines, obj);

      return lines;
    }
    
    private static List<CelestialObjectHoverInfoLine> BuildNebulaLines(
      CelestialObjectInteractionRegistry.HoverCelestialObject obj)
    {
      SavedNebula saved = NebulaDataUtil.GetById(obj.ID);
      string displayName = saved?.DisplayName ?? obj.Name;

      Color titleColor = saved != null
        ? Color.Lerp(saved.colorA, Color.white, 0.35f)
        : Color.white;

      List<CelestialObjectHoverInfoLine> lines =
      [
        HoverLine.Title(displayName.NullOrEmpty()
          ? "Astra_Hover_UnknownNebula".Translate().ToString()
          : displayName, titleColor),

        HoverLine.Subtitle("Astra_Hover_NebulaSubtitle".Translate())
      ];

      if (saved != null)
      {
        lines.AddRange(
        [
          HoverLine.Section("Astra_Hover_VisualCharacteristics".Translate()),

          HoverLine.Property("Astra_Hover_NebulaColorA".Translate(),
            LocalStarGenerationUtil.FormatChromaticity(saved.colorA), saved.colorA),
          HoverLine.Property("Astra_Hover_NebulaColorB".Translate(),
            LocalStarGenerationUtil.FormatChromaticity(saved.colorB), saved.colorB),
          HoverLine.Property("Astra_Hover_NebulaColorC".Translate(), 
            LocalStarGenerationUtil.FormatChromaticity(saved.colorC), saved.colorC),
          HoverLine.Property("Astra_Hover_NebulaColorD".Translate(), 
            LocalStarGenerationUtil.FormatChromaticity(saved.colorD), saved.colorD)
        ]);
      }

      AddCelestialCoordinates(lines, obj);

      return lines;
    }
    
    private static List<CelestialObjectHoverInfoLine> BuildCometLines(
      CelestialObjectInteractionRegistry.HoverCelestialObject obj)
    {
      SavedComet comet = CometDataUtil.GetById(obj.ID);
      string displayName = comet?.DisplayName ?? obj.Name;

      if (displayName.NullOrEmpty())
        displayName = "Astra_Comets_Unknown".Translate();

      List<HoverLine> lines =
      [
        HoverLine.Title(displayName, new Color(0.78f, 0.92f, 0.88f)),

        HoverLine.Subtitle("Astra_Comets_Type".Translate())
      ];

      if (comet?.orbitalElements == null)
        return lines;

      KeplerianOrbitalElements orbit = comet.orbitalElements.Restore();

      lines.AddRange(
      [
        HoverLine.Section("Astra_Comets_PhysicalCharacteristics".Translate()),

        HoverLine.Property("Astra_Comets_NucleusRadius".Translate(), $"{comet.nucleusRadiusKm:F2} km"),
        HoverLine.Property("Astra_Comets_ActivityCoefficient".Translate(), $"{comet.activityCoefficient:F2}"),

        HoverLine.Section("Astra_Comets_OrbitalCharacteristics".Translate()),

        HoverLine.Property("Astra_Info_SemiMajorAxis".Translate(), $"{orbit.SemiMajorAxisAU:G5} AU"),
        HoverLine.Property("Astra_Info_Eccentricity".Translate(), $"{orbit.Eccentricity:F4}"),
        HoverLine.Property("Astra_Info_PeriapsisDistance".Translate(), $"{orbit.PeriapsisDistanceAU:G5} AU"),
        HoverLine.Property("Astra_Info_ApoapsisDistance".Translate(), $"{orbit.ApoapsisDistanceAU:G5} AU"),
        HoverLine.Property("Astra_Comets_Inclination".Translate(), $"{AstronomicalUnits.RadiansToDegrees(orbit.InclinationRadians):F2}°")
      ]);

      return lines;
    }

    private static string CacheKeyFor(CelestialObjectInteractionRegistry.HoverCelestialObject obj)
    {
      return $"{obj.Type}:{obj.ID}";
    }
    
    private static void AddCelestialCoordinates(List<CelestialObjectHoverInfoLine> lines,
      CelestialObjectInteractionRegistry.HoverCelestialObject obj)
    {
      lines.AddRange(
      [
        HoverLine.Section("Astra_Hover_CelestialCoordinates".Translate()),

        HoverLine.Property("Astra_Hover_Region".Translate(), obj.Hemisphere),
        HoverLine.Property("Astra_Hover_RightAscension".Translate(), obj.RightAscension),
        HoverLine.Property("Astra_Hover_Declination".Translate(), obj.Declination)
      ]);
    }
  }
}