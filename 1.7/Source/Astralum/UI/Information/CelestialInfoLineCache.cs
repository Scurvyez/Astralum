using System.Collections.Generic;
using Astralum.API.Illumination;
using Astralum.API.Objects;
using Astralum.Astronomy.BlackHoles;
using Astralum.Astronomy.Comets;
using Astralum.Astronomy.Constellations.Data;
using Astralum.Astronomy.LocalStars.Data;
using Astralum.Astronomy.LocalStars.Generation;
using Astralum.Astronomy.Nebulae;
using Astralum.Astronomy.Physics;
using Astralum.Astronomy.Physics.Orbits;
using Astralum.Astronomy.Pulsars;
using Astralum.UI.Hover;
using UnityEngine;
using Verse;

namespace Astralum.UI.Information
{
  public static class CelestialInfoLineCache
  {
    private static readonly Dictionary<string, List<CelestialInfoLine>> LinesByObject = [];

    public static List<CelestialInfoLine> GetLines(CelestialObjectInteractionRegistry.HoverCelestialObject obj)
    {
      if (obj.Type == CelestialObjectType.LocalStar)
        return GetLocalStarLines(obj.ID, obj.Name);
      
      string key = CacheKeyFor(obj);

      if (LinesByObject.TryGetValue(key, out List<CelestialInfoLine> lines))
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

    private static List<CelestialInfoLine> BuildLines(CelestialObjectInteractionRegistry.HoverCelestialObject obj)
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

    private static List<CelestialInfoLine> BuildLocalStarLines(string starId, string fallbackName)
    {
      SavedLocalStar star = LocalStarDataUtil.GetById(starId);
      string displayName = star?.DisplayName ?? fallbackName;

      if (displayName.NullOrEmpty())
        displayName = "Astra_Stars_Unknown".Translate();

      if (star == null)
        return [CelestialInfoLine.Title(displayName)];

      Color titleColor = Color.Lerp(star.chromaticity, Color.white, 0.35f);

      List<CelestialInfoLine> lines =
      [
        CelestialInfoLine.Title(displayName, titleColor),

        CelestialInfoLine.Subtitle("Astra_Hover_LocalStarSubtitle".Translate(star.spectralClass.ToString()))
      ];

      if (!star.systemName.NullOrEmpty())
      {
        lines.Add(CelestialInfoLine.Subtitle("Astra_Hover_StellarSystemName".Translate(star.systemName)));
      }

      lines.AddRange(
      [
        CelestialInfoLine.Section("Astra_Hover_StellarCharacteristics".Translate()),

        CelestialInfoLine.Property("Astra_Stars_Temperature".Translate(), LocalStarGenerationUtil.FormatTemperature(star.temperatureKelvin)),
        CelestialInfoLine.Property("Astra_Stars_Mass".Translate(), LocalStarGenerationUtil.FormatMass(star.mass)),
        CelestialInfoLine.Property("Astra_Stars_Radius".Translate(), LocalStarGenerationUtil.FormatRadius(star.radius)),
        CelestialInfoLine.Property("Astra_Stars_Luminosity".Translate(), LocalStarGenerationUtil.FormatLuminosity(star.luminosity)),
        CelestialInfoLine.Property("Astra_Stars_Age".Translate(), LocalStarGenerationUtil.FormatAge(star.age)),
        CelestialInfoLine.Property("Astra_Stars_Rotation".Translate(), star.rotationsPerDay > 0f 
          ? LocalStarGenerationUtil.FormatRotation(star.rotationsPerDay) 
          : "Astra_Hover_UnknownValue".Translate().ToString()),

        CelestialInfoLine.Section("Astra_Hover_StellarActivity".Translate()),

        CelestialInfoLine.Property("Astra_Stars_Variability".Translate(), LocalStarGenerationUtil.FormatVariability(star.variabilityType, star.variabilityAmount)),
        CelestialInfoLine.Property("Astra_Stars_Magnetic_Field".Translate(), LocalStarGenerationUtil.FormatMagneticField(star.magneticField)),

        CelestialInfoLine.Section("Astra_Hover_ChemicalComposition".Translate()),

        CelestialInfoLine.Property("Astra_Stars_Metallicity".Translate(), LocalStarGenerationUtil.FormatMetallicity(star.metallicity)),
        CelestialInfoLine.Property("Astra_Stars_Composition".Translate(), LocalStarGenerationUtil.FormatComposition(star.composition, 5)),

        CelestialInfoLine.Section("Astra_Hover_VisualCharacteristics".Translate()),

        CelestialInfoLine.Property("Astra_Hover_PhotosphereColor".Translate(), LocalStarGenerationUtil.FormatChromaticity(star.chromaticity), star.chromaticity),
        CelestialInfoLine.Property("Astra_Hover_CoronaColor".Translate(), LocalStarGenerationUtil.FormatChromaticity(star.corona), star.corona),
        CelestialInfoLine.Property("Astra_Stars_Corona_Intensity".Translate(), LocalStarGenerationUtil.FormatCoronaIntensity(star.coronaIntensity))
      ]);

      return lines;
    }
    
    public static List<CelestialInfoLine> GetLocalStarLines(string starId, string fallbackName = null)
    {
      string key = $"{CelestialObjectType.LocalStar}:{starId}";

      if (LinesByObject.TryGetValue(key, out var lines))
        return lines;

      lines = BuildLocalStarLines(starId, fallbackName);
      LinesByObject[key] = lines;

      return lines;
    }

    private static List<CelestialInfoLine> BuildBlackHoleLines(CelestialObjectInteractionRegistry.HoverCelestialObject obj)
    {
      SavedBlackHole saved = BlackHoleDataUtil.GetById(obj.ID);
      string displayName = saved?.DisplayName ?? obj.Name;

      List<CelestialInfoLine> lines =
      [
        CelestialInfoLine.Title(displayName.NullOrEmpty()
          ? "Astra_Blackholes_Unknown".Translate().ToString()
          : displayName),

        CelestialInfoLine.Subtitle("Astra_Hover_BlackHoleSubtitle".Translate())
      ];

      AddCelestialCoordinates(lines, obj);

      return lines;
    }

    private static List<CelestialInfoLine> BuildPulsarLines(CelestialObjectInteractionRegistry.HoverCelestialObject obj)
    {
      SavedPulsar saved = PulsarDataUtil.GetById(obj.ID);
      string displayName = saved?.DisplayName ?? obj.Name;

      List<CelestialInfoLine> lines =
      [
        CelestialInfoLine.Title(displayName.NullOrEmpty()
          ? "Astra_Pulsar_Unknown".Translate().ToString()
          : displayName),

        CelestialInfoLine.Subtitle("Astra_Hover_PulsarSubtitle".Translate())
      ];

      AddCelestialCoordinates(lines, obj);

      return lines;
    }
    
    private static List<CelestialInfoLine> BuildConstellationLines(CelestialObjectInteractionRegistry.HoverCelestialObject obj)
    {
      SavedConstellation saved = ConstellationDataUtil.GetById(obj.ID);
      string displayName = saved?.DisplayName ?? obj.Name;

      List<CelestialInfoLine> lines =
      [
        CelestialInfoLine.Title(displayName.NullOrEmpty()
          ? "Astra_Hover_UnknownConstellation".Translate().ToString()
          : displayName),

        CelestialInfoLine.Subtitle("Astra_Hover_ConstellationSubtitle".Translate())
      ];

      if (saved != null)
      {
        lines.AddRange(
        [
          CelestialInfoLine.Section("Astra_Hover_ConstellationCharacteristics".Translate()),

          CelestialInfoLine.Property("Astra_Hover_ConstituentStars".Translate(), saved.stars.Count.ToString())
        ]);
      }

      AddCelestialCoordinates(lines, obj);

      return lines;
    }

    private static List<CelestialInfoLine> BuildConstellationStarLines(CelestialObjectInteractionRegistry.HoverCelestialObject obj)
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

      List<CelestialInfoLine> lines =
      [
        CelestialInfoLine.Title(displayName.NullOrEmpty()
          ? "Astra_Stars_Unknown".Translate().ToString()
          : displayName, titleColor),

        CelestialInfoLine.Subtitle("Astra_Hover_ConstellationStarSubtitle".Translate(spectralClassName))
      ];

      lines.AddRange(
      [
        CelestialInfoLine.Section("Astra_Hover_StellarCharacteristics".Translate()),

        CelestialInfoLine.Property("Astra_Stars_Class".Translate(), spectralClassName),
        CelestialInfoLine.Property("Astra_Stars_Constellation".Translate(), constellationDisplayName.NullOrEmpty() 
          ? "Astra_Hover_UnknownValue".Translate().ToString()
          : constellationDisplayName)
      ]);

      if (spectralClass.HasValue)
      {
        lines.AddRange(
        [
          CelestialInfoLine.Section("Astra_Hover_VisualCharacteristics".Translate()),

          CelestialInfoLine.Property("Astra_Hover_StellarColor".Translate(), 
            LocalStarGenerationUtil.FormatChromaticity(starColor), starColor)
        ]);
      }

      AddCelestialCoordinates(lines, obj);

      return lines;
    }
    
    private static List<CelestialInfoLine> BuildNebulaLines(CelestialObjectInteractionRegistry.HoverCelestialObject obj)
    {
      SavedNebula saved = NebulaDataUtil.GetById(obj.ID);
      string displayName = saved?.DisplayName ?? obj.Name;

      Color titleColor = saved != null
        ? Color.Lerp(saved.colorA, Color.white, 0.35f)
        : Color.white;

      List<CelestialInfoLine> lines =
      [
        CelestialInfoLine.Title(displayName.NullOrEmpty()
          ? "Astra_Hover_UnknownNebula".Translate().ToString()
          : displayName, titleColor),

        CelestialInfoLine.Subtitle("Astra_Hover_NebulaSubtitle".Translate())
      ];

      if (saved != null)
      {
        lines.AddRange(
        [
          CelestialInfoLine.Section("Astra_Hover_VisualCharacteristics".Translate()),

          CelestialInfoLine.Property("Astra_Hover_NebulaColorA".Translate(),
            LocalStarGenerationUtil.FormatChromaticity(saved.colorA), saved.colorA),
          CelestialInfoLine.Property("Astra_Hover_NebulaColorB".Translate(),
            LocalStarGenerationUtil.FormatChromaticity(saved.colorB), saved.colorB),
          CelestialInfoLine.Property("Astra_Hover_NebulaColorC".Translate(), 
            LocalStarGenerationUtil.FormatChromaticity(saved.colorC), saved.colorC),
          CelestialInfoLine.Property("Astra_Hover_NebulaColorD".Translate(), 
            LocalStarGenerationUtil.FormatChromaticity(saved.colorD), saved.colorD)
        ]);
      }

      AddCelestialCoordinates(lines, obj);

      return lines;
    }
    
    private static List<CelestialInfoLine> BuildCometLines(CelestialObjectInteractionRegistry.HoverCelestialObject obj)
    {
      SavedComet comet = CometDataUtil.GetById(obj.ID);
      string displayName = comet?.DisplayName ?? obj.Name;

      if (displayName.NullOrEmpty())
        displayName = "Astra_Comets_Unknown".Translate();

      List<CelestialInfoLine> lines =
      [
        CelestialInfoLine.Title(displayName, new Color(0.78f, 0.92f, 0.88f)),

        CelestialInfoLine.Subtitle("Astra_Comets_Type".Translate())
      ];

      if (comet?.orbitalElements == null)
        return lines;

      KeplerianOrbitalElements orbit = comet.orbitalElements.Restore();

      lines.AddRange(
      [
        CelestialInfoLine.Section("Astra_Comets_PhysicalCharacteristics".Translate()),

        CelestialInfoLine.Property("Astra_Comets_NucleusRadius".Translate(), $"{comet.nucleusRadiusKm:F2} km"),
        CelestialInfoLine.Property("Astra_Comets_ActivityCoefficient".Translate(), $"{comet.activityCoefficient:F2}"),

        CelestialInfoLine.Section("Astra_Comets_OrbitalCharacteristics".Translate()),

        CelestialInfoLine.Property("Astra_Info_SemiMajorAxis".Translate(), $"{orbit.SemiMajorAxisAU:G5} AU"),
        CelestialInfoLine.Property("Astra_Info_Eccentricity".Translate(), $"{orbit.Eccentricity:F4}"),
        CelestialInfoLine.Property("Astra_Info_PeriapsisDistance".Translate(), $"{orbit.PeriapsisDistanceAU:G5} AU"),
        CelestialInfoLine.Property("Astra_Info_ApoapsisDistance".Translate(), $"{orbit.ApoapsisDistanceAU:G5} AU"),
        CelestialInfoLine.Property("Astra_Comets_Inclination".Translate(), $"{AstronomicalUnits.RadiansToDegrees(orbit.InclinationRadians):F2}°")
      ]);

      return lines;
    }

    private static string CacheKeyFor(CelestialObjectInteractionRegistry.HoverCelestialObject obj)
    {
      return $"{obj.Type}:{obj.ID}";
    }
    
    private static void AddCelestialCoordinates(List<CelestialInfoLine> lines,
      CelestialObjectInteractionRegistry.HoverCelestialObject obj)
    {
      lines.AddRange(
      [
        CelestialInfoLine.Section("Astra_Hover_CelestialCoordinates".Translate()),

        CelestialInfoLine.Property("Astra_Hover_Region".Translate(), obj.Hemisphere),
        CelestialInfoLine.Property("Astra_Hover_RightAscension".Translate(), obj.RightAscension),
        CelestialInfoLine.Property("Astra_Hover_Declination".Translate(), obj.Declination)
      ]);
    }
  }
}