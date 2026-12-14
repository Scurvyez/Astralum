using System;
using System.Collections.Generic;
using System.Linq;
using Astralum.Astronomy.Physics.Observer;
using Astralum.Astronomy.Physics.Orbits;
using Astralum.Astronomy.Physics.Time;
using Astralum.Debugging;

namespace Astralum.Astronomy.Physics.Systems
{
  public static class PhysicalStellarSystemValidationUtil
  {
    public static void DebugValidatePhysicalSystems(AstronomicalEpoch epoch)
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
        double error = Math.Abs(actual - expected);
        double scaledError = error / Math.Max(Math.Abs(expected), 1d);

        Report(
          !double.IsNaN(actual) &&
          !double.IsInfinity(actual) &&
          scaledError <= tolerance,
          $"{name} | " +
          $"Actual: {actual:G17} | " +
          $"Expected: {expected:G17} | " +
          $"Scaled error: {scaledError:E3}"
        );
      }

      void CheckRejected<TException>(string name, Action action) where TException : Exception
      {
        try
        {
          action();

          Report(false, $"{name} | Invalid input was accepted.");
        }
        catch (TException)
        {
          Report(true, $"{name} | Invalid input rejected.");
        }
        catch (Exception exception)
        {
          Report(false, $"{name} | Unexpected exception: " + exception.GetType().Name);
        }
      }

      KeplerianOrbitalElements CreateOrbit(double a, double e = 0d)
      {
        return new KeplerianOrbitalElements(a, e, 0d,
          0d, 0d, 0d);
      }

      // reference stellar hierarchy
      StellarBodyNode starA = new("node_a", "star_a", 1.2d);
      StellarBodyNode starB = new("node_b", "star_b", 0.8d);
      StellarBodyNode starC = new("node_c", "star_c", 0.5d);

      StellarBinaryNode innerBinary = new("node_ab", starA, starB, CreateOrbit(0.5d, 0.1d));
      StellarBinaryNode root = new("node_abc", innerBinary, starC, CreateOrbit(12d, 0.2d));

      PlanetaryOrbitalData planet = PlanetaryOrbitalData
        .FromHierarchy(root, "node_ab", CreateOrbit(1.8d, 0.1d));
      PhysicalStellarSystem system = new("system_reference", root, planet, epoch,
        new ObserverFrameData(0d, 0d, 0d));

      // 1. container identity and references
      Report(system.SystemId == "system_reference", "System identity retained");
      Report(ReferenceEquals(system.Root, root), "Root hierarchy retained");
      Report(ReferenceEquals(system.Planet, planet), "Planetary orbital data retained");
      Report(ReferenceEquals(system.Planet.Host, innerBinary), "Planetary host reference retained");
      Report(Equals(system.Epoch, epoch), "Astronomical epoch retained");

      // 2. derived system properties
      Check("Total stellar mass", system.TotalMassSolar, 2.5d);
      Check("Physical star count", system.StarCount, 3d);
      Check("Stellar binary count", system.BinaryCount, 2d);
      Check("Hierarchy node count", system.NodeCount, 5d);
      Check("Hierarchy depth", system.Depth, 2d);
      Check("Planetary period", system.PlanetaryPeriodYears, planet.OrbitalPeriodYears);

      // 3. cached hierarchy collections
      Check("Cached node count", system.Nodes.Count, system.NodeCount);
      Check("Cached star count", system.Stars.Count, system.StarCount);
      Check("Cached binary count", system.Binaries.Count, system.BinaryCount);

      Report(system.Nodes
          .Select(node => node.NodeId)
          .SequenceEqual(["node_abc", "node_ab", "node_a", "node_b", "node_c"]),
        "Cached node traversal order");

      Report(system.Stars
          .Select(star => star.StarId)
          .SequenceEqual(["star_a", "star_b", "star_c"]),
        "Cached star traversal order");

      Report(
        system.Binaries
          .Select(binary => binary.NodeId)
          .SequenceEqual(["node_abc", "node_ab"]),
        "Cached binary traversal order");

      // 4. indexed lookup operations
      Report(ReferenceEquals(system.FindNode("node_abc"), root), "Indexed root lookup");
      Report(ReferenceEquals(system.FindNode("node_ab"), innerBinary), "Indexed nested binary lookup");
      Report(ReferenceEquals(system.FindNode("node_a"), starA), "Indexed stellar node lookup");
      Report(ReferenceEquals(system.FindStar("star_b"), starB), "Indexed star lookup");
      Report(ReferenceEquals(system.FindBinary("node_ab"), innerBinary), "Indexed binary lookup");
      Report(system.FindBinary("node_a") == null, "Stellar body is not a binary");
      Report(system.FindNode("missing_node") == null, "Unknown node lookup");
      Report(system.FindStar("missing_star") == null, "Unknown star lookup");
      Report(system.FindNode(null) == null, "Null node lookup");
      Report(system.FindStar(" ") == null, "Whitespace star lookup");
      Report(system.FindNode("NODE_A") == null, "Case-sensitive node lookup");
      Report(system.FindStar("STAR_A") == null, "Case-sensitive star lookup");
      Report(system.ContainsNode("node_ab"), "Existing node containment");
      Report(!system.ContainsNode("missing_node"), "Missing node containment");
      Report(system.ContainsStar("star_c"), "Existing star containment");
      Report(!system.ContainsStar("missing_star"), "Missing star containment");

      // 5. collection immutability
      CheckRejected<NotSupportedException>("Node collection rejects mutation", () => 
        ((IList<StellarNode>)system.Nodes).Add(starA));
      CheckRejected<NotSupportedException>("Star collection rejects mutation", () => 
        ((IList<StellarBodyNode>)system.Stars).Clear());
      CheckRejected<NotSupportedException>("Binary collection rejects mutation", () => 
        ((IList<StellarBinaryNode>)system.Binaries).RemoveAt(0));

      // 6. complete system classifications
      PhysicalStellarSystem CreateSystem(StellarNode systemRoot, string hostNodeId, double planetaryAxis)
      {
        return new PhysicalStellarSystem("system_test", systemRoot, PlanetaryOrbitalData
          .FromHierarchy(systemRoot, hostNodeId, CreateOrbit(planetaryAxis)), epoch,
          new ObserverFrameData(0d, 0d, 0d));
      }

      void CheckConfiguration(string name, PhysicalStellarSystem actual, StellarSystemConfiguration expected)
      {
        Report(actual.Configuration == expected,
          $"{name} | " + $"Actual: {actual.Configuration} | " + $"Expected: {expected}");
      }

      CheckConfiguration("Single circumstellar classification",
        CreateSystem(starA, "node_a", 1d),
        StellarSystemConfiguration.SingleCircumstellar);

      CheckConfiguration("Binary primary circumstellar classification",
        CreateSystem(innerBinary, "node_a", 0.08d),
        StellarSystemConfiguration.BinaryCircumstellar);

      CheckConfiguration("Binary secondary circumstellar classification",
        CreateSystem(innerBinary, "node_b", 0.08d),
        StellarSystemConfiguration.BinaryCircumstellar);

      CheckConfiguration("Binary circumbinary classification",
        CreateSystem(innerBinary, "node_ab", 1.8d),
        StellarSystemConfiguration.BinaryCircumbinary);

      CheckConfiguration("Triple primary circumstellar classification",
        CreateSystem(root, "node_a", 0.08d),
        StellarSystemConfiguration.TripleCircumstellar);

      CheckConfiguration("Triple secondary circumstellar classification",
        CreateSystem(root, "node_b", 0.08d),
        StellarSystemConfiguration.TripleCircumstellar);

      CheckConfiguration("Triple tertiary circumstellar classification",
        CreateSystem(root, "node_c", 0.6d),
        StellarSystemConfiguration.TripleCircumstellar);

      CheckConfiguration("Triple circumbinary classification", system,
        StellarSystemConfiguration.TripleCircumbinary);

      CheckConfiguration("Triple circumtriple classification",
        CreateSystem(root, "node_abc", 50d),
        StellarSystemConfiguration.TripleCircumtriple);

      // 7. invalid system construction
      CheckRejected<ArgumentException>("Empty system identity", () => 
        new PhysicalStellarSystem("", root, planet, epoch,
          new ObserverFrameData(0d, 0d, 0d)));
      CheckRejected<ArgumentException>("Whitespace system identity", () => 
        new PhysicalStellarSystem(" ", root, planet, epoch,
          new ObserverFrameData(0d, 0d, 0d)));
      CheckRejected<ArgumentNullException>("Missing stellar hierarchy", () => 
        new PhysicalStellarSystem("invalid", null, planet, epoch,
          new ObserverFrameData(0d, 0d, 0d)));
      CheckRejected<ArgumentNullException>("Missing planetary orbital data", () => 
        new PhysicalStellarSystem("invalid", root, null, epoch,
          new ObserverFrameData(0d, 0d, 0d)));

      StellarBodyNode externalStar = new("node_external", "star_external", 1d);
      PlanetaryOrbitalData externalPlanet = new(externalStar, CreateOrbit(1d));

      CheckRejected<ArgumentException>("Planetary host outside hierarchy", () =>
        new PhysicalStellarSystem("invalid", root, externalPlanet, epoch,
          new ObserverFrameData(0d, 0d, 0d)));

      StellarBodyNode impostor = new("node_a", "star_a", 5d);
      PlanetaryOrbitalData impostorPlanet = new(impostor, CreateOrbit(1d));

      CheckRejected<ArgumentException>("Matching host identity but different instance", () => 
        new PhysicalStellarSystem("invalid", root, impostorPlanet, epoch,
          new ObserverFrameData(0d, 0d, 0d)));

      // 8. duplicate hierarchy identities
      StellarBodyNode duplicateNode = new("node_a", "star_duplicate", 0.5d);
      StellarBinaryNode duplicateNodeRoot = new("duplicate_root", innerBinary, duplicateNode, 
        CreateOrbit(12d));

      CheckRejected<ArgumentException>("Duplicate nested node identity", () => 
        new PhysicalStellarSystem("invalid", duplicateNodeRoot, planet, epoch,
          new ObserverFrameData(0d, 0d, 0d)));

      StellarBodyNode duplicateStar = new("node_duplicate", "star_a", 0.5d);
      StellarBinaryNode duplicateStarRoot = new("duplicate_root", innerBinary, duplicateStar, 
        CreateOrbit(12d));

      CheckRejected<ArgumentException>("Duplicate nested star identity", () => 
        new PhysicalStellarSystem("invalid", duplicateStarRoot, planet, epoch,
          new ObserverFrameData(0d, 0d, 0d)));

      StellarBinaryNode reusedNodeRoot = new("reused_root", innerBinary, starA, CreateOrbit(12d));

      CheckRejected<ArgumentException>("Reused nested stellar node", () => 
        new PhysicalStellarSystem("invalid", reusedNodeRoot, planet, epoch,
          new ObserverFrameData(0d, 0d, 0d)));

      // 9. physical period relationships
      double innerGameDays = 60d * innerBinary.OrbitalPeriodYears / system.PlanetaryPeriodYears;
      double outerGameDays = 60d * root.OrbitalPeriodYears / system.PlanetaryPeriodYears;

      Check("Shared orbital period ratio", 
        outerGameDays / innerGameDays, root.OrbitalPeriodYears / innerBinary.OrbitalPeriodYears);
      Check("Planetary game year duration",
        60d * planet.OrbitalPeriodYears / system.PlanetaryPeriodYears, 60d);

      PhysicalStellarSystem alternateSystem = CreateSystem(root, "node_c", 0.6d);

      Check("Inner stellar period independent of planetary host", 
        alternateSystem.FindBinary("node_ab").OrbitalPeriodYears, innerBinary.OrbitalPeriodYears);
      Check("Outer stellar period independent of planetary host", 
        alternateSystem.FindBinary("node_abc").OrbitalPeriodYears, root.OrbitalPeriodYears);

      Report(
        alternateSystem.PlanetaryPeriodYears != system.PlanetaryPeriodYears, 
        "Planetary orbit determines system year");

      // 10. recursive extensibility
      StellarBodyNode starD = new("node_d", "star_d", 0.5d);
      StellarBinaryNode secondBinary = new("node_cd", starC, starD, CreateOrbit(0.4d));
      StellarBinaryNode quadrupleRoot = new("node_abcd", innerBinary, secondBinary, CreateOrbit(30d));
      PhysicalStellarSystem quadruple = CreateSystem(quadrupleRoot, "node_cd", 1.5d);

      CheckConfiguration("Higher-order system classification", quadruple, StellarSystemConfiguration.Other);

      Check("Quadruple cached node count", quadruple.Nodes.Count, 7d);
      Check("Quadruple cached star count", quadruple.Stars.Count, 4d);
      Check("Quadruple cached binary count", quadruple.Binaries.Count, 3d);
      Check("Quadruple total mass", quadruple.TotalMassSolar, 3d);

      Report(ReferenceEquals(quadruple.FindBinary("node_cd"), secondBinary), 
        "Secondary subtree indexed lookup");

      // 11. Astronomical clock integration

      long epochTicks = epoch.AbsoluteTicks;
      long yearTicks = AstronomicalCalendar.TicksPerYear;

      Report(Equals(system.Clock.Epoch, system.Epoch), "Clock epoch matches system epoch");

      Check("Clock planetary orbital period", 
        system.Clock.PlanetaryOrbitalPeriodYears, system.PlanetaryPeriodYears);
      Check("Clock physical time at epoch", system.Clock.ElapsedPhysicalYearsAt(epochTicks), 0d);
      Check("Clock physical time after one game year", 
        system.Clock.ElapsedPhysicalYearsAt(epochTicks + yearTicks), 
        system.PlanetaryPeriodYears);
      Check("Clock physical time after half a game year", 
        system.Clock.ElapsedPhysicalYearsAt(epochTicks + yearTicks / 2L), 
        system.PlanetaryPeriodYears * 0.5d);
      Check("Alternate system clock planetary period",
        alternateSystem.Clock.PlanetaryOrbitalPeriodYears, alternateSystem.PlanetaryPeriodYears);

      PhysicalStellarSystem reconstructedSystem = new(system.SystemId, system.Root, system.Planet, system.Epoch,
        new ObserverFrameData(0d, 0d, 0d));

      Check("Reconstructed system clock determinism",
        reconstructedSystem.Clock.ElapsedPhysicalYearsAt(epochTicks + 1_234_567L),
        system.Clock.ElapsedPhysicalYearsAt(epochTicks + 1_234_567L));
      
      AstraLog.Message(
        $"PHYSICAL STELLAR SYSTEM VALIDATION\n" +
        $"Tests: {passed + failed}\n" +
        $"Passed: {passed}\n" +
        $"Failed: {failed}"
      );
    }
  }
}