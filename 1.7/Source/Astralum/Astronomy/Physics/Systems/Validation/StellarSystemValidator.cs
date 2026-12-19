using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Astralum.Astronomy.Physics.Orbits;
using Astralum.Astronomy.Physics.Systems.Hierarchy;
using Astralum.Astronomy.Physics.Systems.Planetary;

namespace Astralum.Astronomy.Physics.Systems.Validation
{
  public static class StellarSystemValidator
  {
    private const double RelativeTolerance = 1e-12d;

    public static StellarSystemValidationResult ValidateHierarchy(StellarNode root)
    {
      ValidationContext context = new();
      context.ValidateRoot(root);

      return context.CreateResult();
    }

    public static StellarSystemValidationResult ValidateSystem(StellarNode root, PlanetaryOrbitalData planet)
    {
      ValidationContext context = new();
      context.ValidateRoot(root);
      context.ValidatePlanet(planet);

      return context.CreateResult();
    }

    public static StellarSystemValidationResult ValidateGenerationConfiguration(StellarNode root, 
      PlanetaryOrbitalData planet)
    {
      ValidationContext context = new();
      context.ValidateRoot(root);
      context.ValidatePlanet(planet);

      if (context.IsValid)
        context.ValidateGenerationSupport(root, planet);

      return context.CreateResult();
    }

    private static bool IsFinite(double value)
    {
      return !double.IsNaN(value) && !double.IsInfinity(value);
    }

    private static bool IsPositiveFinite(double value)
    {
      return IsFinite(value) && value > 0d;
    }

    private static bool ApproximatelyEqual(double actual, double expected)
    {
      if (!IsFinite(actual) || !IsFinite(expected))
        return false;

      if (actual == expected)
        return true;

      double scale = Math.Max(Math.Abs(actual), Math.Abs(expected));

      return scale > 0d && Math.Abs(actual - expected) / scale <= RelativeTolerance;
    }

    // Reference identity must remain independent of any future node equality implementation.
    private sealed class NodeReferenceComparer : IEqualityComparer<StellarNode>
    {
      public bool Equals(StellarNode x, StellarNode y)
      {
        return ReferenceEquals(x, y);
      }

      public int GetHashCode(StellarNode node)
      {
        return RuntimeHelpers.GetHashCode(node);
      }
    }

    // Independently calculated subtree properties.
    private readonly struct NodeMetrics
    {
      public readonly double MassSolar;
      public readonly int Stars;
      public readonly int Binaries;
      public readonly int Nodes;
      public readonly int Depth;

      public NodeMetrics(double massSolar, int stars, int binaries, int nodes, int depth)
      {
        MassSolar = massSolar;
        Stars = stars;
        Binaries = binaries;
        Nodes = nodes;
        Depth = depth;
      }
    }

    private sealed class ValidationContext
    {
      private readonly List<StellarSystemValidationIssue> issues = [];
      private readonly Dictionary<string, StellarNode> nodesById = new(StringComparer.Ordinal);
      private readonly HashSet<string> starIds = new(StringComparer.Ordinal);
      private readonly HashSet<StellarNode> visitedNodes = new(new NodeReferenceComparer());

      public bool IsValid => issues.Count == 0;

      public StellarSystemValidationResult CreateResult()
      {
        return new StellarSystemValidationResult(issues);
      }

      private void AddIssue(StellarSystemValidationCode code, string nodeId, string message)
      {
        issues.Add(new StellarSystemValidationIssue(code, nodeId, message));
      }

      public void ValidateRoot(StellarNode root)
      {
        if (root == null)
        {
          AddIssue(StellarSystemValidationCode.MissingRoot, null,
            "The stellar hierarchy has no root.");
          
          return;
        }

        NodeMetrics? metrics = Visit(root);

        if (!metrics.HasValue)
          return;

        NodeMetrics actual = metrics.Value;

        if (actual.Binaries != actual.Stars - 1 || actual.Nodes != 2L * actual.Stars - 1L)
        {
          AddIssue(StellarSystemValidationCode.InvalidBinaryTopology, root.NodeId,
            "The hierarchy violates full binary tree invariants.");
        }
      }

      private NodeMetrics? Visit(StellarNode node)
      {
        if (node == null)
        {
          AddIssue(StellarSystemValidationCode.MissingNode, null,
            "A required stellar node is missing.");

          return null;
        }

        if (!visitedNodes.Add(node))
        {
          AddIssue(StellarSystemValidationCode.ReusedNode, node.NodeId, 
            "A stellar node instance occurs more than once.");

          return null;
        }

        ValidateNodeIdentity(node);

        if (!IsPositiveFinite(node.TotalMassSolar))
        {
          AddIssue(StellarSystemValidationCode.InvalidMass, node.NodeId,
            "Node mass must be finite and positive.");
        }

        NodeMetrics? metrics;

        switch (node)
        {
          case StellarBodyNode star:
            metrics = VisitStar(star);
            break;

          case StellarBinaryNode binary:
            metrics = VisitBinary(binary);
            break;

          default:
            AddIssue(StellarSystemValidationCode.UnsupportedNodeType, node.NodeId,
              $"Unsupported node type: {node.GetType().Name}.");

            return null;
        }

        if (metrics.HasValue)
          ValidateMetrics(node, metrics.Value);

        return metrics;
      }

      private void ValidateNodeIdentity(StellarNode node)
      {
        if (string.IsNullOrWhiteSpace(node.NodeId))
        {
          AddIssue(StellarSystemValidationCode.InvalidNodeIdentity, node.NodeId, 
            "Node identity must not be empty.");

          return;
        }

        if (nodesById.ContainsKey(node.NodeId))
        {
          AddIssue(StellarSystemValidationCode.DuplicateNodeIdentity, node.NodeId, 
            $"Node identity '{node.NodeId}' occurs more than once.");

          return;
        }

        nodesById.Add(node.NodeId, node);
      }

      private NodeMetrics VisitStar(StellarBodyNode star)
      {
        if (string.IsNullOrWhiteSpace(star.StarId))
        {
          AddIssue(StellarSystemValidationCode.InvalidStarIdentity, star.NodeId,
            "Stellar identity must not be empty.");
        }
        else if (!starIds.Add(star.StarId))
        {
          AddIssue(StellarSystemValidationCode.DuplicateStarIdentity, star.NodeId,
            $"Stellar identity '{star.StarId}' occurs more than once.");
        }

        return new NodeMetrics(star.TotalMassSolar, 1, 0, 1, 0);
      }

      private NodeMetrics? VisitBinary(StellarBinaryNode binary)
      {
        ValidateOrbit(binary.RelativeOrbit, binary.TotalMassSolar, binary.OrbitalPeriodYears, binary.NodeId);

        if (binary.Primary == null || binary.Secondary == null || ReferenceEquals(binary.Primary, binary.Secondary))
        {
          AddIssue(StellarSystemValidationCode.InvalidBinaryTopology, binary.NodeId,
            "A binary requires two distinct child nodes.");
        }

        NodeMetrics? primary = Visit(binary.Primary);
        NodeMetrics? secondary = Visit(binary.Secondary);

        if (!primary.HasValue || !secondary.HasValue)
          return null;

        NodeMetrics a = primary.Value;
        NodeMetrics b = secondary.Value;

        return new NodeMetrics(
          a.MassSolar + b.MassSolar,
          a.Stars + b.Stars,
          1 + a.Binaries + b.Binaries,
          1 + a.Nodes + b.Nodes,
          1 + Math.Max(a.Depth, b.Depth)
        );
      }

      private void ValidateMetrics(StellarNode node, NodeMetrics expected)
      {
        if (!ApproximatelyEqual(node.TotalMassSolar, expected.MassSolar))
        {
          AddIssue(StellarSystemValidationCode.MassMismatch, node.NodeId, 
            $"Expected mass: {expected.MassSolar:G17}; " + $"actual: {node.TotalMassSolar:G17}.");
        }

        if (node.StarCount != expected.Stars)
        {
          AddIssue(StellarSystemValidationCode.InvalidStarCount, node.NodeId, 
            $"Expected {expected.Stars} physical stars.");
        }

        if (node.BinaryCount != expected.Binaries)
        {
          AddIssue(StellarSystemValidationCode.InvalidBinaryCount, node.NodeId, 
            $"Expected {expected.Binaries} binary nodes.");
        }

        if (node.NodeCount != expected.Nodes)
        {
          AddIssue(StellarSystemValidationCode.InvalidNodeCount, node.NodeId,
            $"Expected {expected.Nodes} total nodes.");
        }

        if (node.Depth != expected.Depth)
        {
          AddIssue(
            StellarSystemValidationCode.InvalidDepth,
            node.NodeId,
            $"Expected hierarchy depth {expected.Depth}."
          );
        }
      }

      private void ValidateOrbit(KeplerianOrbitalElements orbit, double massSolar, double periodYears, string nodeId)
      {
        if (orbit == null)
        {
          AddIssue(StellarSystemValidationCode.MissingOrbit, nodeId, 
            "Required orbital elements are missing.");

          return;
        }

        bool validGeometry =
          IsPositiveFinite(orbit.SemiMajorAxisAU) &&
          IsFinite(orbit.Eccentricity) && orbit.Eccentricity >= 0d && orbit.Eccentricity < 1d &&
          IsFinite(orbit.InclinationRadians) && orbit.InclinationRadians >= 0d && orbit.InclinationRadians <= Math.PI &&
          IsNormalizedAngle(orbit.LongitudeOfAscendingNodeRadians) &&
          IsNormalizedAngle(orbit.ArgumentOfPeriapsisRadians) &&
          IsNormalizedAngle(orbit.MeanAnomalyAtEpochRadians) &&
          IsPositiveFinite(orbit.PeriapsisDistanceAU) &&
          IsPositiveFinite(orbit.ApoapsisDistanceAU) &&
          IsPositiveFinite(orbit.SemiMinorAxisAU) &&
          IsPositiveFinite(orbit.SemiLatusRectumAU);

        if (!validGeometry)
        {
          AddIssue(StellarSystemValidationCode.InvalidOrbit, nodeId, 
            "The orbital geometry is invalid.");
        }

        if (!IsPositiveFinite(periodYears))
        {
          AddIssue(StellarSystemValidationCode.InvalidOrbitalPeriod, nodeId,
            "Orbital period must be finite and positive.");

          return;
        }

        if (!validGeometry || !IsPositiveFinite(massSolar))
          return;

        try
        {
          double expectedPeriod = KeplerianOrbitUtil.OrbitalPeriodYears(orbit, massSolar);

          if (!ApproximatelyEqual(periodYears, expectedPeriod))
          {
            AddIssue(
              StellarSystemValidationCode.InvalidOrbitalPeriod, nodeId, 
              "Orbital period is inconsistent with " + "the orbital elements and gravitational mass.");
          }
        }
        catch (ArithmeticException)
        {
          AddIssue(StellarSystemValidationCode.InvalidOrbitalPeriod, nodeId, 
            "Orbital period calculation failed.");
        }
      }

      private static bool IsNormalizedAngle(double angle)
      {
        return IsFinite(angle) && angle >= 0d && angle < AstronomicalConstants.TwoPi;
      }

      public void ValidatePlanet(PlanetaryOrbitalData planet)
      {
        if (planet == null)
        {
          AddIssue(StellarSystemValidationCode.MissingPlanet, null, 
            "Planetary orbital data is missing.");

          return;
        }

        string hostId = planet.HostNodeId;

        if (string.IsNullOrWhiteSpace(hostId) || !nodesById.TryGetValue(hostId, out StellarNode host))
        {
          AddIssue(StellarSystemValidationCode.PlanetaryHostNotFound, hostId,
            "The planetary host does not belong to the hierarchy.");
        }
        else
        {
          if (!ReferenceEquals(host, planet.Host))
          {
            AddIssue(StellarSystemValidationCode.PlanetaryHostReferenceMismatch, hostId, 
              "The planet references a different host instance.");
          }

          if (!ApproximatelyEqual(planet.HostMassSolar, host.TotalMassSolar)) 
          {
            AddIssue(StellarSystemValidationCode.PlanetaryHostMassMismatch, hostId,
              "The planetary host mass is inconsistent.");
          }
        }

        ValidateOrbit(planet.Orbit, planet.HostMassSolar, planet.OrbitalPeriodYears, hostId);
      }

      public void ValidateGenerationSupport(StellarNode root, PlanetaryOrbitalData planet)
      {
        bool supported = root.StarCount switch
        {
          1 => planet.OrbitType == PlanetaryOrbitType.Circumstellar,
          2 => planet.OrbitType == PlanetaryOrbitType.Circumstellar || planet.OrbitType == PlanetaryOrbitType.Circumbinary,
          3 => planet.OrbitType == PlanetaryOrbitType.Circumstellar || planet.OrbitType == PlanetaryOrbitType.Circumbinary,
          _ => false
        };

        if (!supported)
        {
          AddIssue(StellarSystemValidationCode.UnsupportedConfiguration, root.NodeId,
            "The system is structurally valid but is not " + "supported by the initial procedural generator.");
        }
      }
    }
  }
}