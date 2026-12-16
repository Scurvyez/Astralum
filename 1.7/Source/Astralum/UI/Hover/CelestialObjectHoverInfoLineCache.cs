using System.Collections.Generic;
using Astralum.API;
using Astralum.Astronomy;
using Astralum.Astronomy.BlackHoles;
using Astralum.Astronomy.Constellations;
using Astralum.Astronomy.LocalStars;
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

      return
      [
        new CelestialObjectHoverInfoLine(displayName.NullOrEmpty()
          ? "Astra_Blackholes_Unknown".Translate()
          : displayName),

        new CelestialObjectHoverInfoLine("Astra_Blackholes_Type".Translate()),
        new CelestialObjectHoverInfoLine("Astra_Objects_Region".Translate() + $" {obj.Hemisphere}"),
        new CelestialObjectHoverInfoLine("Astra_Objects_RightAscension".Translate() + $" {obj.RightAscension}"),
        new CelestialObjectHoverInfoLine("Astra_Objects_Declination".Translate() + $" {obj.Declination}")
      ];
    }

    private static List<CelestialObjectHoverInfoLine> BuildPulsarLines(
      CelestialObjectInteractionRegistry.HoverCelestialObject obj)
    {
      SavedPulsar saved = PulsarDataUtil.GetById(obj.ID);
      string displayName = saved?.DisplayName ?? obj.Name;

      return
      [
        new CelestialObjectHoverInfoLine(displayName.NullOrEmpty()
          ? "Astra_Pulsar_Unknown".Translate()
          : displayName),

        new CelestialObjectHoverInfoLine("Astra_Pulsars_Type".Translate()),
        new CelestialObjectHoverInfoLine("Astra_Objects_Region".Translate() + $" {obj.Hemisphere}"),
        new CelestialObjectHoverInfoLine("Astra_Objects_RightAscension".Translate() + $" {obj.RightAscension}"),
        new CelestialObjectHoverInfoLine("Astra_Objects_Declination".Translate() + $" {obj.Declination}")
      ];
    }

    private static List<CelestialObjectHoverInfoLine> BuildConstellationStarLines(
      CelestialObjectInteractionRegistry.HoverCelestialObject obj)
    {
      SavedConstellationStar saved = ConstellationDataUtil.GetStarById(obj.ID);
      SavedConstellation constellation = ConstellationDataUtil.GetConstellationForStar(obj.ID);
      string displayName = saved?.DisplayName ?? obj.Name;
      string constellationDisplayName = constellation?.DisplayName ?? obj.ConstellationName;

      return
      [
        new CelestialObjectHoverInfoLine(displayName.NullOrEmpty()
          ? "Astra_Stars_Unknown".Translate()
          : displayName),

        new CelestialObjectHoverInfoLine("Astra_Stars_Class".Translate() + $": {obj.SpectralClass}"),
        new CelestialObjectHoverInfoLine("Astra_Stars_Constellation".Translate() + $": {constellationDisplayName}"),
        new CelestialObjectHoverInfoLine("Astra_Stars_Region".Translate() + $": {obj.Hemisphere}"),
        new CelestialObjectHoverInfoLine("Astra_Objects_RightAscension".Translate() + $" {obj.RightAscension}"),
        new CelestialObjectHoverInfoLine("Astra_Objects_Declination".Translate() + $" {obj.Declination}")
      ];
    }

    private static string CacheKeyFor(CelestialObjectInteractionRegistry.HoverCelestialObject obj)
    {
      return $"{obj.Type}:{obj.ID}";
    }
  }
}