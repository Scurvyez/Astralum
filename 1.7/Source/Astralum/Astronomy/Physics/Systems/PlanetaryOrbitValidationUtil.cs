using System;
using Astralum.Astronomy.Physics.Orbits;
using Astralum.Debugging;

namespace Astralum.Astronomy.Physics.Systems
{
  public class PlanetaryOrbitValidationUtil
  {
    public static void DebugValidatePlanetaryOrbits()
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
        bool rejected = false;

        try
        {
          action();
        }
        catch (TException)
        {
          rejected = true;
        }
        catch (Exception exception)
        {
          Report(false, $"{name} | Unexpected exception: " + exception.GetType().Name);

          return;
        }

        Report(rejected, $"{name} | Invalid input rejected: {rejected}");
      }

      KeplerianOrbitalElements CreateOrbit(double a, double e = 0d, double i = 0d, double node = 0d, 
        double periapsis = 0d, double anomaly = 0d)
      {
        return new KeplerianOrbitalElements(a, e, i, node, periapsis, anomaly);
      }

      // reference stellar hierarchy
      StellarBodyNode starA = new("node_a", "star_a", 1.2d);
      StellarBodyNode starB = new("node_b", "star_b", 0.8d);
      StellarBodyNode starC = new("node_c", "star_c", 0.5d);
      StellarBinaryNode innerBinary = new("node_ab", starA, starB, CreateOrbit(0.5d, 0.1d));
      StellarBinaryNode root = new("node_abc", innerBinary, starC, CreateOrbit(12d, 0.2d));

      // 1. single-star circumstellar configuration
      KeplerianOrbitalElements singleOrbit = CreateOrbit(1d);
      PlanetaryOrbitalData single = new(starA, singleOrbit);

      Report(ReferenceEquals(single.Host, starA), "Single-star host reference");
      Report(single.HostNodeId == "node_a", "Single-star host identity");
      Report(single.OrbitType == PlanetaryOrbitType.Circumstellar, "Single-star orbital classification");
      
      Check("Single-star host mass", single.HostMassSolar, 1.2d);
      Check("Single-star orbital period", single.OrbitalPeriodYears, KeplerianOrbitUtil
        .OrbitalPeriodYears(singleOrbit, 1.2d));

      // 2. binary circumstellar configuration
      KeplerianOrbitalElements sTypeOrbit = CreateOrbit(0.08d, 0.05d);
      PlanetaryOrbitalData binaryS = PlanetaryOrbitalData.FromHierarchy(innerBinary, "node_a", sTypeOrbit);

      Report(ReferenceEquals(binaryS.Host, starA), "Binary S-type host resolution");
      Report(binaryS.IsCircumstellar, "Binary S-type orbital classification");
      Check("Binary S-type host mass", binaryS.HostMassSolar, 1.2d);
      Check("Binary S-type orbital period", binaryS.OrbitalPeriodYears, KeplerianOrbitUtil
        .OrbitalPeriodYears(sTypeOrbit, 1.2d));

      // 3. binary circumbinary configuration
      KeplerianOrbitalElements pTypeOrbit = CreateOrbit(1.8d, 0.1d);
      PlanetaryOrbitalData binaryP = PlanetaryOrbitalData.FromHierarchy(innerBinary, "node_ab", pTypeOrbit);

      Report(ReferenceEquals(binaryP.Host, innerBinary), "Binary P-type host resolution");
      Report(binaryP.IsCircumbinary, "Binary P-type orbital classification");
      
      Check("Binary P-type host mass", binaryP.HostMassSolar, 2d);
      Check("Binary P-type orbital period", binaryP.OrbitalPeriodYears, KeplerianOrbitUtil
        .OrbitalPeriodYears(pTypeOrbit, 2d));

      // 4. triple circumstellar configuration
      PlanetaryOrbitalData tripleA = PlanetaryOrbitalData.FromHierarchy(root, "node_a", sTypeOrbit);
      PlanetaryOrbitalData tripleB = PlanetaryOrbitalData.FromHierarchy(root, "node_b", sTypeOrbit);
      PlanetaryOrbitalData tripleC = PlanetaryOrbitalData.FromHierarchy(root, "node_c", 
        CreateOrbit(0.6d, 0.05d));

      Report(ReferenceEquals(tripleA.Host, starA), "Triple primary host resolution");
      Report(ReferenceEquals(tripleB.Host, starB), "Triple secondary host resolution");
      Report(ReferenceEquals(tripleC.Host, starC), "Triple tertiary host resolution");
      Report(tripleA.IsCircumstellar && tripleB.IsCircumstellar && tripleC.IsCircumstellar, 
        "Triple circumstellar classifications");

      Check("Triple primary host mass", tripleA.HostMassSolar, 1.2d);
      Check("Triple secondary host mass", tripleB.HostMassSolar, 0.8d);
      Check("Triple tertiary host mass", tripleC.HostMassSolar, 0.5d);
      Check("Tertiary planetary orbital period", tripleC.OrbitalPeriodYears, KeplerianOrbitUtil
        .OrbitalPeriodYears(tripleC.Orbit, 0.5d));

      // 5. triple circumbinary configuration
      PlanetaryOrbitalData tripleP = PlanetaryOrbitalData.FromHierarchy(root, "node_ab", pTypeOrbit);

      Report(ReferenceEquals(tripleP.Host, innerBinary), "Triple inner barycenter host resolution");
      Report(tripleP.IsCircumbinary, "Triple circumbinary classification");

      Check("Triple inner barycenter mass", tripleP.HostMassSolar, 2d);
      Check("Tertiary mass excluded from planetary period", tripleP.OrbitalPeriodYears, 
        binaryP.OrbitalPeriodYears);

      // 6. derived planetary orbital geometry
      KeplerianOrbitalElements geometryOrbit = CreateOrbit(a: 2d, e: 0.25d, i: Math.PI / 6d, node: Math.PI / 4d, 
        periapsis: Math.PI / 3d, anomaly: Math.PI / 2d);
      PlanetaryOrbitalData geometry = new(starA, geometryOrbit);

      Report(ReferenceEquals(geometry.Orbit, geometryOrbit), "Planetary orbital elements retained");

      Check("Planetary semimajor axis", geometry.SemiMajorAxisAU, 2d);
      Check("Planetary periapsis", geometry.PeriapsisDistanceAU, 1.5d);
      Check("Planetary apoapsis", geometry.ApoapsisDistanceAU, 2.5d);
      Check("Planetary mean motion consistency",
        geometry.MeanMotionRadiansPerYear * geometry.OrbitalPeriodYears, AstronomicalConstants.TwoPi);

      // 7. physical period relationships
      StellarBodyNode solarMassStar = new("node_solar", "star_solar", 1d);
      PlanetaryOrbitalData reference = new(solarMassStar, CreateOrbit(1d));

      Check("One AU solar planetary period", reference.OrbitalPeriodYears, 1d, 1e-4d);

      PlanetaryOrbitalData distant = new(solarMassStar, CreateOrbit(4d));

      Check("Planetary semimajor axis period scaling",
        distant.OrbitalPeriodYears, reference.OrbitalPeriodYears * 8d);

      StellarBodyNode massiveStar = new("node_massive", "star_massive", 4d);

      PlanetaryOrbitalData massiveHost = new(massiveStar, CreateOrbit(1d));

      Check("Planetary host mass period scaling", 
        massiveHost.OrbitalPeriodYears, reference.OrbitalPeriodYears / 2d);

      PlanetaryOrbitalData eccentric = new(solarMassStar, CreateOrbit(1d, 0.9d));

      Check("Eccentricity-independent planetary period", eccentric.OrbitalPeriodYears, 
        reference.OrbitalPeriodYears);

      // 8. host identity and classification consistency
      Report(tripleP.HostNodeId == tripleP.Host.NodeId, "Planetary host identity consistency");
      Report(tripleA.IsCircumstellar && !tripleA.IsCircumbinary && !tripleA.IsCircummultiple, 
        "Circumstellar classification exclusivity");
      Report(tripleP.IsCircumbinary && !tripleP.IsCircumstellar && !tripleP.IsCircummultiple,
        "Circumbinary classification exclusivity");

      Check("Outer companion excluded from circumstellar period", 
        tripleA.OrbitalPeriodYears, binaryS.OrbitalPeriodYears);

      // 9. additional recursive configuration
      // circumtriple support at the data-model level.
      PlanetaryOrbitalData circumtriple = PlanetaryOrbitalData
        .FromHierarchy(root, "node_abc", CreateOrbit(50d, 0.1d));

      Report(ReferenceEquals(circumtriple.Host, root), "Circumtriple host resolution");
      Report(circumtriple.IsCircummultiple, "Circumtriple orbital classification");

      Report(!circumtriple.IsCircumstellar && !circumtriple.IsCircumbinary,
        "Circummultiple classification exclusivity");

      Check("Circumtriple host mass", circumtriple.HostMassSolar, 2.5d);
      Check("Circumtriple orbital period", circumtriple.OrbitalPeriodYears, KeplerianOrbitUtil
        .OrbitalPeriodYears(circumtriple.Orbit, 2.5d));

      // 10. invalid planetary orbital data
      CheckRejected<ArgumentNullException>("Missing planetary host", () => 
        new PlanetaryOrbitalData(null, singleOrbit));
      CheckRejected<ArgumentNullException>("Missing planetary orbital elements", () => 
        new PlanetaryOrbitalData(starA, null));
      CheckRejected<ArgumentNullException>("Missing stellar hierarchy", () => 
        PlanetaryOrbitalData.FromHierarchy(null, "node_a", singleOrbit));
      CheckRejected<ArgumentException>("Empty planetary host identity", () => 
        PlanetaryOrbitalData.FromHierarchy(root, "", singleOrbit));
      CheckRejected<ArgumentException>("Whitespace planetary host identity", () => 
        PlanetaryOrbitalData.FromHierarchy(root, "   ", singleOrbit));
      CheckRejected<ArgumentException>("Unknown planetary host identity", () => 
        PlanetaryOrbitalData.FromHierarchy(root, "missing_node", singleOrbit));
      CheckRejected<ArgumentException>("Star identity cannot replace node identity", () =>
        PlanetaryOrbitalData.FromHierarchy(root, "star_a", singleOrbit));
      CheckRejected<ArgumentException>("Planetary host identity is case-sensitive", () => 
        PlanetaryOrbitalData.FromHierarchy(root, "NODE_A", singleOrbit));
      CheckRejected<ArgumentException>("Host outside supplied stellar subtree", () => 
        PlanetaryOrbitalData.FromHierarchy(innerBinary, "node_c", singleOrbit));
      CheckRejected<ArgumentNullException>("Missing orbital elements during host resolution", () => 
        PlanetaryOrbitalData.FromHierarchy(root, "node_a", null));

      AstraLog.Message(
        $"[Astralum] PLANETARY ORBIT VALIDATION\n" +
        $"Tests: {passed + failed}\n" +
        $"Passed: {passed}\n" +
        $"Failed: {failed}"
      );
    }
  }
}