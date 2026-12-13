using System;
using System.Collections.Generic;
using System.Linq;
using Astralum.Astronomy.Physics.Orbits;
using Astralum.Astronomy.Physics.Time;
using Astralum.Debugging;

namespace Astralum.Astronomy.Physics.Systems.Reference
{
  public static class ReferenceStellarSystemValidationUtil
  {
    public static void DebugValidateReferenceSystems()
    {
      int passed = 0;
      int failed = 0;

      void Report(bool success, string message)
      {
        if (success)
          passed++;
        else
          failed++;

        AstraLog.Message($"{(success ? "PASS" : "FAIL")} | " + message);
      }

      void Check(string name, double actual, double expected, double tolerance = 1e-12d)
      {
        double error = Math.Abs(actual - expected) / Math.Max(Math.Abs(expected), 1d);

        Report(
          !double.IsNaN(actual) &&
          !double.IsInfinity(actual) &&
          error <= tolerance,
          $"{name} | " +
          $"Actual: {actual:G17} | " +
          $"Expected: {expected:G17} | " +
          $"Scaled error: {error:E3}"
        );
      }

      void CheckRejected<TException>(string name, Action action) where TException : Exception
      {
        try
        {
          action();

          Report(false, $"{name} | Input accepted.");
        }
        catch (TException)
        {
          Report(true, $"{name} | Input rejected.");
        }
        catch (Exception exception)
        {
          Report(false, $"{name} | Unexpected exception: " + exception.GetType().Name);
        }
      }

      // 1. reference collection
      IReadOnlyList<PhysicalStellarSystem> systems = ReferenceStellarSystems.CreateAll();

      Check("Reference configuration count", ReferenceStellarSystems.SupportedConfigurations.Count, 5d);
      Check("Reference system count", systems.Count, 5d);
      Check("Unique reference system identities", systems
        .Select(s => s.SystemId)
        .Distinct(StringComparer.Ordinal)
        .Count(), 5d);

      Report(systems.Select(s => s.Configuration)
        .SequenceEqual(ReferenceStellarSystems.SupportedConfigurations), "Deterministic configuration ordering");

      // expected values, independent of factory constants
      int[] expectedStars = [1, 2, 2, 3, 3];
      double[] expectedMasses = [1d, 1.6d, 1.6d, 2d, 2d];
      string[] expectedHosts = ["node_a", "node_a", "node_ab", "node_a", "node_ab"];
      double[] expectedPlanetAxes = [1d, 1d, 1.2d, 1d, 1.2d];
      double[] expectedInnerAxes = [0d, 20d, 0.2d, 20d, 0.2d];
      double[] expectedOuterAxes = [0d, 0d, 0d, 200d, 30d];
      string[] expectedSystemIds =
      [
        "reference_single_circumstellar",
        "reference_binary_circumstellar",
        "reference_binary_circumbinary",
        "reference_triple_circumstellar",
        "reference_triple_circumbinary"
      ];

      // 2. validate every reference configuration
      for (int i = 0; i < systems.Count; i++)
      {
        PhysicalStellarSystem system = systems[i];

        string name = system.Configuration.ToString();

        StellarSystemValidationResult validation = StellarSystemValidator.ValidateSystem(system.Root, system.Planet);

        Report(validation.IsValid, $"{name}: structural validity | {validation}");
        Report(StellarSystemValidator.ValidateGenerationConfiguration(system.Root, system.Planet).IsValid, 
          $"{name}: supported generation configuration");
        Report(system.SystemId == expectedSystemIds[i], $"{name}: expected system identity");

        Check($"{name}: physical star count", system.StarCount, expectedStars[i]);
        Check($"{name}: binary count", system.BinaryCount, expectedStars[i] - 1);
        Check($"{name}: hierarchy node count", system.NodeCount, 2 * expectedStars[i] - 1);
        Check($"{name}: total stellar mass", system.TotalMassSolar, expectedMasses[i]);

        Report(system.Planet.HostNodeId == expectedHosts[i], $"{name}: planetary host identity");
        Report(ReferenceEquals(system.Planet.Host, system.FindNode(expectedHosts[i])),
          $"{name}: planetary host reference");

        Check($"{name}: planetary semimajor axis", system.Planet.Orbit.SemiMajorAxisAU, expectedPlanetAxes[i]);
        Check($"{name}: planetary eccentricity", system.Planet.Orbit.Eccentricity, 0.05d);
        Check($"{name}: planetary epoch mean anomaly", system.Planet.Orbit.MeanAnomalyAtEpochRadians, 0d);

        Report(system.Epoch.AbsoluteTicks == 100_000L, $"{name}: default astronomical epoch");

        Check($"{name}: shared clock period", system.Clock.PlanetaryOrbitalPeriodYears, system.Planet.OrbitalPeriodYears);
        Check($"{name}: one complete game year", system.Clock
          .ElapsedPhysicalYearsAt(system.Epoch.AbsoluteTicks + AstronomicalCalendar.TicksPerYear), 
          system.Planet.OrbitalPeriodYears);

        // verify every orbit uses the intended canonical reference plane

        bool coplanar = IsReferencePlane(system.Planet.Orbit) && system.Binaries.All(binary => IsReferencePlane(binary.RelativeOrbit));

        Report(coplanar, $"{name}: canonical orbital reference plane");

        // verify individual stellar masses
        bool correctMasses = system.FindStar("star_a")?.MassSolar == 1d && 
                             (expectedStars[i] < 2 || system.FindStar("star_b")?.MassSolar == 0.6d) && 
                             (expectedStars[i] < 3 || system.FindStar("star_c")?.MassSolar == 0.4d);

        Report(correctMasses, $"{name}: individual stellar masses");

        // 3. inner binary parameters
        StellarBinaryNode inner = system.FindBinary("node_ab");

        if (expectedInnerAxes[i] > 0d)
        {
          Report(inner != null, $"{name}: inner binary exists");

          if (inner != null)
          {
            Check($"{name}: inner semimajor axis", inner.RelativeOrbit.SemiMajorAxisAU, expectedInnerAxes[i]);
            Check($"{name}: inner eccentricity", inner.RelativeOrbit.Eccentricity, 0.1d);
            Check($"{name}: inner epoch mean anomaly", inner.RelativeOrbit.MeanAnomalyAtEpochRadians, Math.PI / 2d);
            Check($"{name}: inner gravitational mass", inner.TotalMassSolar, 1.6d);
          }
          else
          {
            for (int j = 0; j < 4; j++)
              Report(false, $"{name}: missing inner data");
          }
        }
        else
        {
          Report(inner == null, $"{name}: no inner binary");
        }

        // 4. outer binary parameters
        StellarBinaryNode outer = system.FindBinary("node_abc");

        if (expectedOuterAxes[i] > 0d)
        {
          Report(outer != null, $"{name}: outer binary exists");

          if (outer != null)
          {
            Check($"{name}: outer semimajor axis", outer.RelativeOrbit.SemiMajorAxisAU, expectedOuterAxes[i]);
            Check($"{name}: outer eccentricity", outer.RelativeOrbit.Eccentricity, 0.15d);
            Check($"{name}: outer epoch mean anomaly", outer.RelativeOrbit.MeanAnomalyAtEpochRadians, Math.PI);
            Check($"{name}: outer gravitational mass", outer.TotalMassSolar, 2d);
          }
          else
          {
            for (int j = 0; j < 4; j++)
              Report(false, $"{name}: missing outer data");
          }
        }
        else
        {
          Report(outer == null, $"{name}: no outer binary");
        }

        // 5. Deterministic reconstruction

        PhysicalStellarSystem reconstructed = ReferenceStellarSystems.Create(system.Configuration);

        Report(!ReferenceEquals(system, reconstructed), $"{name}: independent system instance");
        Report(!ReferenceEquals(system.Root, reconstructed.Root), $"{name}: independent hierarchy instance");
        Report(!ReferenceEquals(system.Planet, reconstructed.Planet), $"{name}: independent planetary data");
        Report(HaveEquivalentData(system, reconstructed), $"{name}: deterministic astronomical data");

        Check($"{name}: deterministic clock", 
          reconstructed.Clock.ElapsedPhysicalYearsAt(1_234_567L), 
          system.Clock.ElapsedPhysicalYearsAt(1_234_567L)); }

      // 6. independent approximate period benchmarks
      // These use the familiar astronomical approximation P = sqrt(a^3 / M), with a tolerance allowing for our more precise converted gravitational constant

      Check("Solar-like planetary period", systems[0].PlanetaryPeriodYears, 1d, 1e-4d);
      Check("Wide inner binary period", systems[1].FindBinary("node_ab").OrbitalPeriodYears, 
        70.7106781187d, 1e-4d);
      Check("Close inner binary period", systems[2].FindBinary("node_ab").OrbitalPeriodYears,
        0.0707106781187d, 1e-4d);
      Check("Circumbinary planetary period", systems[2].PlanetaryPeriodYears, 1.03923048454d, 
        1e-4d);
      Check("Wide tertiary orbital period", systems[3].FindBinary("node_abc").OrbitalPeriodYears, 
        2000d, 1e-4d);
      Check("Close tertiary orbital period", systems[4].FindBinary("node_abc").OrbitalPeriodYears,
        116.189500386d, 1e-4d);

      // 7. custom astronomical epoch
      AstronomicalEpoch customEpoch = new(987_654L);
      IReadOnlyList<PhysicalStellarSystem> customSystems = ReferenceStellarSystems.CreateAll(customEpoch);

      Report(customSystems.All(s => s.Epoch.AbsoluteTicks == 987_654L), 
        "Custom epoch propagated to every system");
      Report(customSystems.All(s => s.Clock.Epoch.AbsoluteTicks == 987_654L), 
        "Custom epoch propagated to every clock");

      Report(customSystems.All(s => s.Clock.ElapsedPhysicalYearsAt(customEpoch.AbsoluteTicks) == 0d), 
        "All custom clocks begin at their epoch");

      Report(systems.Zip(customSystems, (original, custom) => 
        original.PlanetaryPeriodYears == custom.PlanetaryPeriodYears).All(equal => equal), 
        "Changing epoch does not alter physical periods");

      // 8. unsupported reference configurations
      CheckRejected<ArgumentOutOfRangeException>("Circumtriple reference not supported", () =>
        ReferenceStellarSystems.Create(StellarSystemConfiguration.TripleCircumtriple));
      CheckRejected<ArgumentOutOfRangeException>("Other reference configuration not supported", () =>
        ReferenceStellarSystems.Create(StellarSystemConfiguration.Other));
      CheckRejected<ArgumentOutOfRangeException>("Unknown reference configuration rejected", () =>
        ReferenceStellarSystems.Create((StellarSystemConfiguration)999));

      // 9. collection immutability
      CheckRejected<NotSupportedException>("Reference system collection rejects mutation", () =>
        ((IList<PhysicalStellarSystem>)systems).Clear());
      CheckRejected<NotSupportedException>("Configuration collection rejects mutation", () => 
        ((IList<StellarSystemConfiguration>)ReferenceStellarSystems.SupportedConfigurations).Clear());

      AstraLog.Message(
        $"REFERENCE STELLAR SYSTEM VALIDATION\n" +
        $"Tests: {passed + failed}\n" +
        $"Passed: {passed}\n" +
        $"Failed: {failed}"
      );
    }

    private static bool IsReferencePlane(KeplerianOrbitalElements orbit)
    {
      return
        orbit.InclinationRadians == 0d &&
        orbit.LongitudeOfAscendingNodeRadians == 0d &&
        orbit.ArgumentOfPeriapsisRadians == 0d;
    }

    private static bool HaveEquivalentOrbits(KeplerianOrbitalElements a, KeplerianOrbitalElements b)
    {
      return
        a.SemiMajorAxisAU == b.SemiMajorAxisAU &&
        a.Eccentricity == b.Eccentricity &&
        a.InclinationRadians == b.InclinationRadians &&
        a.LongitudeOfAscendingNodeRadians == b.LongitudeOfAscendingNodeRadians &&
        a.ArgumentOfPeriapsisRadians == b.ArgumentOfPeriapsisRadians &&
        a.MeanAnomalyAtEpochRadians == b.MeanAnomalyAtEpochRadians;
    }

    private static bool HaveEquivalentData(PhysicalStellarSystem a, PhysicalStellarSystem b)
    {
      if (a.SystemId != b.SystemId ||
          a.Configuration != b.Configuration ||
          a.Epoch.AbsoluteTicks != b.Epoch.AbsoluteTicks ||
          a.NodeCount != b.NodeCount ||
          a.Planet.HostNodeId != b.Planet.HostNodeId ||
          !HaveEquivalentOrbits(a.Planet.Orbit, b.Planet.Orbit))
        return false;

      for (int i = 0; i < a.Nodes.Count; i++)
      {
        StellarNode first = a.Nodes[i];
        StellarNode second = b.Nodes[i];

        if (first.NodeId != second.NodeId || first.GetType() != second.GetType() || 
            first.TotalMassSolar != second.TotalMassSolar)
          return false;

        if (first is StellarBodyNode firstStar && second is StellarBodyNode secondStar)
        {
          if (firstStar.StarId != secondStar.StarId)
            return false;
        }

        if (first is StellarBinaryNode firstBinary && second is StellarBinaryNode secondBinary)
        {
          if (firstBinary.Primary.NodeId != secondBinary.Primary.NodeId ||
              firstBinary.Secondary.NodeId != secondBinary.Secondary.NodeId ||
              !HaveEquivalentOrbits(firstBinary.RelativeOrbit, secondBinary.RelativeOrbit))
            return false;
        }
      }

      return true;
    }
    
    public static void DebugInspectReferenceSystems()
    {
      foreach (PhysicalStellarSystem system in ReferenceStellarSystems.CreateAll())
      {
        System.Text.StringBuilder report = new();
        report.AppendLine("REFERENCE STELLAR SYSTEM");
        report.AppendLine($"Identity: {system.SystemId}");
        report.AppendLine($"Configuration: {system.Configuration}");
        report.AppendLine($"Epoch: {system.Epoch.AbsoluteTicks} ticks");
        report.AppendLine($"Total stellar mass: {system.TotalMassSolar:F4} M☉");
        report.AppendLine($"Physical stars: {system.StarCount}");
        report.AppendLine($"Stellar binaries: {system.BinaryCount}");
        report.AppendLine();
        
        report.AppendLine("STELLAR BODIES");

        foreach (StellarBodyNode star in system.Stars)
        {
          report.AppendLine($"  {star.StarId}: {star.MassSolar:F4} M☉");
        }
        report.AppendLine();

        report.AppendLine("STELLAR ORBITS");

        foreach (StellarBinaryNode binary in system.Binaries)
        {
          report.AppendLine($"  {binary.NodeId}");
          report.AppendLine($"    Semimajor axis: " + $"{binary.RelativeOrbit.SemiMajorAxisAU:F4} AU");
          report.AppendLine($"    Eccentricity: " + $"{binary.RelativeOrbit.Eccentricity:F4}");
          report.AppendLine($"    Physical period: " + $"{binary.OrbitalPeriodYears:F6} yr");
          report.AppendLine($"    Game period: " + 
                            $"{system.Clock.PhysicalPeriodToGameDays(binary.OrbitalPeriodYears):F6} days"); }
        report.AppendLine();

        report.AppendLine("PLANETARY ORBIT");
        report.AppendLine($"  Host: {system.Planet.HostNodeId}");
        report.AppendLine($"  Semimajor axis: " + $"{system.Planet.Orbit.SemiMajorAxisAU:F4} AU");
        report.AppendLine($"  Eccentricity: " + $"{system.Planet.Orbit.Eccentricity:F4}");
        report.AppendLine($"  Physical period: " + $"{system.PlanetaryPeriodYears:F6} yr");
        report.AppendLine($"  Game period: " + 
                          $"{system.Clock.PhysicalPeriodToGameDays(system.PlanetaryPeriodYears):F6} days");

        AstraLog.Message(report.ToString());
      }
    }
  }
}