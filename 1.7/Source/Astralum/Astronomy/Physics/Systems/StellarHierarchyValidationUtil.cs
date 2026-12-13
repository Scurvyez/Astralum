using System;
using System.Linq;
using Astralum.Astronomy.Physics.Orbits;
using Astralum.Debugging;

namespace Astralum.Astronomy.Physics.Systems
{
  public static class StellarHierarchyValidationUtil
  {
    public static void DebugValidateHierarchy()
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

        Report(rejected, $"{name} | Invalid input rejected: {rejected}");
      }

      KeplerianOrbitalElements CreateOrbit(double a, double e = 0d)
      {
        return new KeplerianOrbitalElements(a, e, 0d, 
          0d, 0d, 0d);
      }

      // reference stellar bodies
      StellarBodyNode starA = new("node_a", "star_a", 1.2d);
      StellarBodyNode starB = new("node_b", "star_b", 0.8d);
      StellarBodyNode starC = new("node_c", "star_c", 0.5d);

      // single-star hierarchy
      Check("Single-star mass", starA.TotalMassSolar, 1.2d);
      Check("Single-star count", starA.StarCount, 1d);
      Check("Single-star binary count", starA.BinaryCount, 0d);
      Check("Single-star node count", starA.NodeCount, 1d);
      Check("Single-star depth", starA.Depth, 0d);

      Report(starA.IsStellarBody && !starA.IsBinary, "Stellar body classification");
      Report(starA.NodeId == "node_a" && starA.StarId == "star_a", "Distinct node and star identities");

      // binary hierarchy
      KeplerianOrbitalElements innerOrbit = CreateOrbit(0.5d, 0.1d);

      StellarBinaryNode innerBinary = new("node_ab", starA, starB, innerOrbit);

      Check("Binary total mass", innerBinary.TotalMassSolar, 2d);
      Check("Binary star count", innerBinary.StarCount, 2d);
      Check("Binary count", innerBinary.BinaryCount, 1d);
      Check("Binary node count", innerBinary.NodeCount, 3d);
      Check("Binary depth", innerBinary.Depth, 1d);

      Report(innerBinary.IsBinary && !innerBinary.IsStellarBody, "Stellar binary classification");
      Report(ReferenceEquals(innerBinary.Primary, starA) && ReferenceEquals(
        innerBinary.Secondary, starB), "Binary child ordering");
      Report(ReferenceEquals(innerBinary.RelativeOrbit, innerOrbit), "Relative orbital elements retained");

      // binary mass fractions and geometry
      Check("Primary mass fraction", innerBinary.PrimaryMassFraction, 0.6d);
      Check("Secondary mass fraction", innerBinary.SecondaryMassFraction, 0.4d);
      Check("Mass fraction sum", innerBinary.PrimaryMassFraction + innerBinary.SecondaryMassFraction, 1d);
      Check("Primary barycentric semimajor axis", innerBinary.PrimarySemiMajorAxisAU, 0.2d);
      Check("Secondary barycentric semimajor axis", innerBinary.SecondarySemiMajorAxisAU, 0.3d);
      Check("Barycentric semimajor axis sum", innerBinary.PrimarySemiMajorAxisAU + 
                                              innerBinary.SecondarySemiMajorAxisAU, 0.5d);
      Check("Binary center-of-mass balance", -starA.MassSolar * innerBinary.PrimarySemiMajorAxisAU + 
                                             starB.MassSolar * innerBinary.SecondarySemiMajorAxisAU, 0d);
      Check("Binary orbital period", innerBinary.OrbitalPeriodYears, KeplerianOrbitUtil
        .OrbitalPeriodYears(innerOrbit, 2d));
      Check("Binary mean motion consistency", innerBinary.MeanMotionRadiansPerYear * 
                                              innerBinary.OrbitalPeriodYears, AstronomicalConstants.TwoPi);

      // hierarchical triple
      KeplerianOrbitalElements outerOrbit = CreateOrbit(12d, 0.2d);

      StellarBinaryNode root = new("node_abc", innerBinary, starC, outerOrbit);

      Check("Triple total mass", root.TotalMassSolar, 2.5d);
      Check("Triple star count", root.StarCount, 3d);
      Check("Triple binary count", root.BinaryCount, 2d);
      Check("Triple node count", root.NodeCount, 5d);
      Check("Triple depth", root.Depth, 2d);
      Check("Inner subsystem mass fraction", root.PrimaryMassFraction, 0.8d);
      Check("Tertiary mass fraction", root.SecondaryMassFraction, 0.2d);
      Check("Inner subsystem barycentric axis", root.PrimarySemiMajorAxisAU, 2.4d);
      Check("Tertiary barycentric axis", root.SecondarySemiMajorAxisAU, 9.6d);
      Check("Outer center-of-mass balance", -innerBinary.TotalMassSolar * 
        root.PrimarySemiMajorAxisAU + starC.MassSolar * root.SecondarySemiMajorAxisAU, 0d);
      Check("Outer orbital period", root.OrbitalPeriodYears, KeplerianOrbitUtil
        .OrbitalPeriodYears(outerOrbit, 2.5d));

      // traversal
      Report(StellarHierarchyUtil.EnumerateNodes(root)
          .Select(node => node.NodeId)
          .SequenceEqual(["node_abc", "node_ab", "node_a", "node_b", "node_c"]),
        "Deterministic node traversal"
      );

      Report(StellarHierarchyUtil.EnumerateStars(root)
          .Select(star => star.StarId)
          .SequenceEqual(["star_a", "star_b", "star_c"]),
        "Deterministic stellar traversal"
      );

      Report(StellarHierarchyUtil.EnumerateBinaries(root)
          .Select(binary => binary.NodeId)
          .SequenceEqual(["node_abc", "node_ab"]),
        "Deterministic binary traversal"
      );

      Check("Enumerated node count", StellarHierarchyUtil.EnumerateNodes(root).Count(), root.NodeCount);
      Check("Enumerated star count", StellarHierarchyUtil.EnumerateStars(root).Count(), root.StarCount);
      Check("Enumerated binary count", StellarHierarchyUtil.EnumerateBinaries(root).Count(), root.BinaryCount);

      // lookup operations
      Report(ReferenceEquals(StellarHierarchyUtil
        .FindNode(root, "node_abc"), root), "Root node lookup");
      Report(ReferenceEquals(StellarHierarchyUtil
            .FindNode(root, "node_ab"), innerBinary), "Nested binary lookup");
      Report(ReferenceEquals(StellarHierarchyUtil
          .FindNode(root, "node_b"), starB), "Nested stellar node lookup");
      Report(ReferenceEquals(StellarHierarchyUtil
        .FindStar(root, "star_c"), starC), "Star identity lookup");
      Report(StellarHierarchyUtil
        .FindNode(root, "missing_node") == null, "Missing node lookup");
      Report(StellarHierarchyUtil
        .FindStar(root, "missing_star") == null, "Missing star lookup");
      Report(ReferenceEquals(StellarHierarchyUtil
          .FindParent(root, "node_a"), innerBinary), "Nested stellar parent lookup");
      Report(ReferenceEquals(StellarHierarchyUtil
        .FindParent(root, "node_ab"), root), "Nested binary parent lookup");
      Report(StellarHierarchyUtil
        .FindParent(root, "node_abc") == null, "Root has no parent");
      Report(StellarHierarchyUtil
        .FindParent(root, "missing_node") == null, "Missing parent lookup");
      Report(StellarHierarchyUtil.ContainsNode(root, "node_ab"), "Existing node containment");
      Report(!StellarHierarchyUtil.ContainsNode(root, "missing_node"), "Missing node containment");
      Report(StellarHierarchyUtil.ContainsStar(root, "star_b"), "Existing star containment");
      Report(!StellarHierarchyUtil.ContainsStar(root, "missing_star"), "Missing star containment");

      // invalid stellar bodies
      CheckRejected<ArgumentException>("Empty node identity", () => 
        new StellarBodyNode("", "star_x", 1d));
      CheckRejected<ArgumentException>("Empty star identity", () => 
        new StellarBodyNode("node_x", "", 1d));
      CheckRejected<ArgumentOutOfRangeException>("Zero stellar mass", () => 
        new StellarBodyNode("node_x", "star_x", 0d));
      CheckRejected<ArgumentOutOfRangeException>("Negative stellar mass", () =>
        new StellarBodyNode("node_x", "star_x", -1d));
      CheckRejected<ArgumentOutOfRangeException>("NaN stellar mass", () =>
        new StellarBodyNode("node_x", "star_x", double.NaN));
      CheckRejected<ArgumentOutOfRangeException>("Infinite stellar mass", () => 
        new StellarBodyNode("node_x", "star_x", double.PositiveInfinity));

      // invalid stellar binaries
      CheckRejected<ArgumentNullException>("Missing primary node", () => 
        new StellarBinaryNode("invalid", null, starB, innerOrbit));
      CheckRejected<ArgumentNullException>("Missing secondary node", () =>
        new StellarBinaryNode("invalid", starA, null, innerOrbit));
      CheckRejected<ArgumentNullException>("Missing relative orbit", () => 
        new StellarBinaryNode("invalid", starA, starB, null));
      CheckRejected<ArgumentException>("Repeated child instance", () =>
        new StellarBinaryNode("invalid", starA, starA, innerOrbit));
      CheckRejected<ArgumentException>("Repeated child node identity", () => 
        new StellarBinaryNode("invalid", starA, 
          new StellarBodyNode("node_a", "star_x", 1d), innerOrbit));
      CheckRejected<ArgumentException>("Parent-child identity conflict", () => 
        new StellarBinaryNode("node_a", starA, starB, innerOrbit));
      CheckRejected<ArithmeticException>("Combined stellar mass overflow", () => 
        new StellarBinaryNode("invalid", 
          new StellarBodyNode("node_x", "star_x", double.MaxValue), 
          new StellarBodyNode("node_y", "star_y", double.MaxValue), innerOrbit));

      // additional recursive structure:
      // a quadruple system composed of two binaries.
      // this tests extensibility, not generation support.

      StellarBodyNode starD = new("node_d", "star_d", 0.5d);
      StellarBinaryNode secondBinary = new("node_cd", starC, starD, CreateOrbit(0.4d));
      StellarBinaryNode quadruple = new("node_abcd", innerBinary, secondBinary, CreateOrbit(30d));

      Check("Quadruple total mass", quadruple.TotalMassSolar, 3d);
      Check("Quadruple star count", quadruple.StarCount, 4d);
      Check("Quadruple binary count", quadruple.BinaryCount, 3d);
      Check("Quadruple node count", quadruple.NodeCount, 7d);
      Check("Quadruple depth", quadruple.Depth, 2d);

      Report(ReferenceEquals(StellarHierarchyUtil
        .FindStar(quadruple, "star_d"), starD), "Secondary binary subtree lookup");

      AstraLog.Message(
        $"STELLAR HIERARCHY VALIDATION\n" +
        $"Tests: {passed + failed}\n" +
        $"Passed: {passed}\n" +
        $"Failed: {failed}"
      );
    }
  }
}