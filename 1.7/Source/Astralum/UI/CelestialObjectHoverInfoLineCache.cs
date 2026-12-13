using System.Collections.Generic;
using Astralum.API;
using Astralum.Astronomy;
using Astralum.Astronomy.BlackHoles;
using Astralum.Astronomy.Constellations;
using Astralum.Astronomy.LocalStars;
using Astralum.Astronomy.Pulsars;
using Verse;

namespace Astralum.UI
{
  public static class CelestialObjectHoverInfoLineCache
  {
    private static readonly Dictionary<string, List<CelestialObjectHoverInfoLine>> LinesByObject = [];
    
    public static List<CelestialObjectHoverInfoLine> GetLines(
      CelestialObjectInteractionRegistry.HoverCelestialObject obj)
    {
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
        CelestialObjectType.LocalStar => BuildLocalStarLines(obj),
        CelestialObjectType.BlackHole => BuildBlackHoleLines(obj),
        CelestialObjectType.Pulsar => BuildPulsarLines(obj),
        CelestialObjectType.ConstellationStar => BuildConstellationStarLines(obj),
        _ => []
      };
    }

    private static List<CelestialObjectHoverInfoLine> BuildLocalStarLines(
      CelestialObjectInteractionRegistry.HoverCelestialObject obj)
    {
      SavedLocalStar star =  LocalStarDataUtil.GetById(obj.ID);
      string displayName = star?.DisplayName ?? obj.Name;
      
      if (star == null)
      {
        return
        [
          new CelestialObjectHoverInfoLine(displayName.NullOrEmpty() ? "Astra_Stars_Unknown".Translate() : displayName),
          new CelestialObjectHoverInfoLine("Astra_Objects_Region".Translate() + $" {obj.Hemisphere}"),
          new CelestialObjectHoverInfoLine("Astra_Objects_RightAscension".Translate() + $" {obj.RightAscension}"),
          new CelestialObjectHoverInfoLine("Astra_Objects_Declination".Translate() + $" {obj.Declination}")
        ];
      }
      
      return
      [
        new CelestialObjectHoverInfoLine(displayName.NullOrEmpty() ? "Astra_Stars_Unknown".Translate() : displayName),
        new CelestialObjectHoverInfoLine("Astra_Stars_Class".Translate() + $": {star.spectralClass}"),
        new CelestialObjectHoverInfoLine("Astra_Stars_Temperature".Translate() + $": {LocalStarGenerationUtil.FormatTemperature(star.temperatureKelvin)}"),
        new CelestialObjectHoverInfoLine("Astra_Stars_Mass".Translate() + $": {LocalStarGenerationUtil.FormatMass(star.mass)}"),
        new CelestialObjectHoverInfoLine("Astra_Stars_Radius".Translate() + $": {LocalStarGenerationUtil.FormatRadius(star.radius)}"),
        new CelestialObjectHoverInfoLine("Astra_Stars_Luminosity".Translate() + $": {LocalStarGenerationUtil.FormatLuminosity(star.luminosity)}"),
        new CelestialObjectHoverInfoLine("Astra_Stars_Age".Translate() + $": {LocalStarGenerationUtil.FormatAge(star.age)}"),
        new CelestialObjectHoverInfoLine("Astra_Stars_Variability".Translate() + $": {LocalStarGenerationUtil.FormatVariability(star.variabilityType, star.variabilityAmount)}"),
        new CelestialObjectHoverInfoLine("Astra_Stars_Magnetic_Field".Translate() + $": {LocalStarGenerationUtil.FormatMagneticField(star.magneticField)}"),
        new CelestialObjectHoverInfoLine("Astra_Stars_Metallicity".Translate() + $": {LocalStarGenerationUtil.FormatMetallicity(star.metallicity)}"),
        new CelestialObjectHoverInfoLine("Astra_Stars_Corona_Intensity".Translate() + $": {LocalStarGenerationUtil.FormatCoronaIntensity(star.coronaIntensity)}"),
        new CelestialObjectHoverInfoLine("Astra_Stars_Chromaticity".Translate() + $": {LocalStarGenerationUtil.FormatChromaticity(star.chromaticity)}"),
        new CelestialObjectHoverInfoLine("Astra_Stars_Rotation".Translate() + $": {LocalStarGenerationUtil.FormatRotation(star.rotation)}"),
        new CelestialObjectHoverInfoLine("Astra_Stars_Composition".Translate() + $": {LocalStarGenerationUtil.FormatComposition(star.composition, 5)}"),
        new CelestialObjectHoverInfoLine("Astra_Objects_Region".Translate() + $" {obj.Hemisphere}"),
        new CelestialObjectHoverInfoLine("Astra_Objects_RightAscension".Translate() + $" {obj.RightAscension}"),
        new CelestialObjectHoverInfoLine("Astra_Objects_Declination".Translate() + $" {obj.Declination}")
      ];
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