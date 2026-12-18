using System.Collections.Generic;
using Astralum.Astronomy.LocalStars;
using Astralum.Astronomy.Physics;
using Astralum.Astronomy.Physics.Orbits;
using Astralum.Astronomy.Physics.Systems;
using Verse;

using HoverLine = Astralum.UI.Hover.CelestialObjectHoverInfoLine;

namespace Astralum.UI.Information
{
  internal static class CelestialOrbitalInfoUtil
  {
    public static void AddSystemLines(PhysicalStellarSystem system, string selectedStarId, List<HoverLine> lines)
    {
      lines.AddRange(
      [
        HoverLine.Section("Astra_Info_StellarSystem".Translate()),

        HoverLine.Property("Astra_Info_SystemConfiguration".Translate(), ConfigurationFor(system)),
        HoverLine.Property("Astra_Info_StellarCount".Translate(), system.StarCount.ToString()),
        HoverLine.Property("Astra_Info_TotalStellarMass".Translate(), FormatMass(system.TotalMassSolar)),

        HoverLine.Section("Astra_Info_StellarMembers".Translate())
      ]);

      foreach (StellarBodyNode body in system.Stars)
      {
        SavedLocalStar star = LocalStarDataUtil.GetById(body.StarId);
        string name = star?.DisplayName ?? body.StarId;

        if (body.StarId == selectedStarId)
          name += " " + "Astra_Info_SelectedStar".Translate();

        lines.Add(HoverLine.Property(name, FormatMass(body.MassSolar), star?.chromaticity));
      }

      lines.AddRange(
      [
        HoverLine.Section("Astra_Info_PlanetaryArrangement".Translate()),

        HoverLine.Property("Astra_Info_PlanetaryOrbitType".Translate(), OrbitTypeFor(system.Planet.OrbitType)),
        HoverLine.Property("Astra_Info_PlanetaryHost".Translate(), NodeNameFor(system.Planet.Host)),
        HoverLine.Property("Astra_Info_HostMass".Translate(), FormatMass(system.Planet.HostMassSolar))
      ]);
    }

    public static void AddOrbitLines(PhysicalStellarSystem system, List<HoverLine> lines)
    {
      if (system.BinaryCount > 0)
      {
        AddBinaryLines(system.Root, system.StarCount, lines);
      }
      else
      {
        lines.Add(new HoverLine("Astra_Info_NoBinaryOrbits".Translate()));
      }

      AddPlanetaryLines(system.Planet, lines);
    }

    private static void AddBinaryLines(StellarNode node, int systemStarCount, List<HoverLine> lines)
    {
      if (node is not StellarBinaryNode binary)
        return;

      // display inner orbits before their enclosing orbit
      AddBinaryLines(binary.Primary, systemStarCount, lines);
      AddBinaryLines(binary.Secondary, systemStarCount, lines);

      string sectionKey = systemStarCount == 3
        ? binary.StarCount == 2
          ? "Astra_Info_InnerBinaryOrbit"
          : "Astra_Info_OuterBinaryOrbit"
        : "Astra_Info_BinaryOrbit";

      lines.AddRange(
      [
        HoverLine.Section(sectionKey.Translate()),

        HoverLine.Property("Astra_Info_OrbitalComponents".Translate(), NodeNameFor(binary)),
        HoverLine.Property("Astra_Info_OrbitalPeriod".Translate(), FormatPeriod(binary.OrbitalPeriodYears)),
        HoverLine.Property("Astra_Info_RelativeSemiMajorAxis".Translate(), FormatDistance(binary.RelativeOrbit.SemiMajorAxisAU)),
        HoverLine.Property("Astra_Info_ComponentSemiMajorAxis".Translate(NodeNameFor(binary.Primary)), FormatDistance(binary.PrimarySemiMajorAxisAU)),
        HoverLine.Property("Astra_Info_ComponentSemiMajorAxis".Translate(NodeNameFor(binary.Secondary)), FormatDistance(binary.SecondarySemiMajorAxisAU))
      ]);

      AddOrbitalElements(binary.RelativeOrbit, lines);

      lines.AddRange(
      [
        HoverLine.Property("Astra_Info_PeriapsisSeparation".Translate(), FormatDistance(binary.RelativeOrbit.PeriapsisDistanceAU)),
        HoverLine.Property("Astra_Info_ApoapsisSeparation".Translate(), FormatDistance(binary.RelativeOrbit.ApoapsisDistanceAU))
      ]);
    }

    private static void AddPlanetaryLines(PlanetaryOrbitalData planet, List<HoverLine> lines)
    {
      lines.AddRange(
      [
        HoverLine.Section("Astra_Info_PlanetaryOrbit".Translate()),

        HoverLine.Property("Astra_Info_PlanetaryHost".Translate(), NodeNameFor(planet.Host)),
        HoverLine.Property("Astra_Info_OrbitalPeriod".Translate(), FormatPeriod(planet.OrbitalPeriodYears)),
        HoverLine.Property("Astra_Info_SemiMajorAxis".Translate(), FormatDistance(planet.SemiMajorAxisAU))
      ]);

      AddOrbitalElements(planet.Orbit, lines);

      lines.AddRange(
      [
        HoverLine.Property("Astra_Info_PeriapsisDistance".Translate(), FormatDistance(planet.PeriapsisDistanceAU)),
        HoverLine.Property("Astra_Info_ApoapsisDistance".Translate(), FormatDistance(planet.ApoapsisDistanceAU))
      ]);
    }

    private static void AddOrbitalElements(KeplerianOrbitalElements orbit, List<HoverLine> lines)
    {
      lines.AddRange(
      [
        HoverLine.Property("Astra_Info_Eccentricity".Translate(), $"{orbit.Eccentricity:F4}"),
        HoverLine.Property("Astra_Info_OrbitalInclination".Translate(), FormatAngle(orbit.InclinationRadians)),
        HoverLine.Property("Astra_Info_AscendingNode".Translate(), FormatAngle(orbit.LongitudeOfAscendingNodeRadians)),
        HoverLine.Property("Astra_Info_ArgumentOfPeriapsis".Translate(), FormatAngle(orbit.ArgumentOfPeriapsisRadians)),
        HoverLine.Property("Astra_Info_MeanAnomalyAtEpoch".Translate(), FormatAngle(orbit.MeanAnomalyAtEpochRadians))
      ]);
    }

    internal static string NodeNameFor(StellarNode node)
    {
      if (node is StellarBodyNode body)
      {
        return LocalStarDataUtil.GetById(body.StarId)?.DisplayName ?? body.StarId;
      }

      if (node is StellarBinaryNode binary)
      {
        string primary = NodeNameFor(binary.Primary);
        string secondary = NodeNameFor(binary.Secondary);

        if (binary.Primary is StellarBinaryNode)
          primary = $"({primary})";

        if (binary.Secondary is StellarBinaryNode)
          secondary = $"({secondary})";

        return $"{primary} + {secondary}";
      }

      return node.NodeId;
    }

    internal static string ConfigurationFor(PhysicalStellarSystem system)
    {
      string key = system.StarCount switch
      {
        1 => "Astra_Info_SystemSingle",
        2 => "Astra_Info_SystemBinary",
        3 => "Astra_Info_SystemTriple",
        _ => "Astra_Info_SystemMultiple"
      };

      return key.Translate().ToString();
    }

    internal static string OrbitTypeFor(PlanetaryOrbitType type)
    {
      string key = type switch
      {
        PlanetaryOrbitType.Circumstellar => "Astra_Info_OrbitCircumstellar",
        PlanetaryOrbitType.Circumbinary => "Astra_Info_OrbitCircumbinary",
        PlanetaryOrbitType.Circummultiple => "Astra_Info_OrbitCircummultiple",
        _ => "Astra_Hover_UnknownValue"
      };

      return key.Translate().ToString();
    }

    private static string FormatMass(double massSolar)
    {
      return $"{massSolar:G5} M☉";
    }

    private static string FormatDistance(double distanceAU)
    {
      return $"{distanceAU:G5} AU";
    }

    private static string FormatAngle(double radians)
    {
      return $"{AstronomicalUnits.RadiansToDegrees(radians):F2}°";
    }

    private static string FormatPeriod(double years)
    {
      double days = AstronomicalUnits.YearsToDays(years);

      if (days < 1d)
        return $"{days * 24d:G4} h";

      if (years < 1d)
        return $"{days:G5} d";

      return $"{years:G5} yr";
    }
  }
}