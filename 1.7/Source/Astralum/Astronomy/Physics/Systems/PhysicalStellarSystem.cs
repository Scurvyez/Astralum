using System;
using System.Collections.Generic;
using Astralum.Astronomy.Physics.Observer;
using Astralum.Astronomy.Physics.Systems.Hierarchy;
using Astralum.Astronomy.Physics.Systems.Planetary;
using Astralum.Astronomy.Physics.Systems.Validation;
using Astralum.Astronomy.Physics.Time;

namespace Astralum.Astronomy.Physics.Systems
{
  /// <summary>
  /// Represents an immutable physical stellar system, including its stellar hierarchy, planetary orbit and shared astronomical time reference.
  /// All physical positions are mathematical quantities. This model must never modify planetary geometry, Unity scene transforms or RimWorld's world camera.
  /// </summary>
  public sealed class PhysicalStellarSystem
  {
    public string SystemId { get; }
    public StellarNode Root { get; }
    public PlanetaryOrbitalData Planet { get; }
    public AstronomicalEpoch Epoch { get; }
    public AstronomicalClock Clock { get; }
    public ObserverFrameData Observer { get; }

    public ObserverFrameOrientation ObserverOrientation { get; }
    public StellarSystemConfiguration Configuration { get; }

    // derived system properties
    public double TotalMassSolar => Root.TotalMassSolar;
    public int StarCount => Root.StarCount;
    public int BinaryCount => Root.BinaryCount;
    public int NodeCount => Root.NodeCount;
    public int Depth => Root.Depth;
    public double PlanetaryPeriodYears => Planet.OrbitalPeriodYears;

    // immutable collection views
    public IReadOnlyList<StellarNode> Nodes { get; }
    public IReadOnlyList<StellarBodyNode> Stars { get; }
    public IReadOnlyList<StellarBinaryNode> Binaries { get; }

    // internal identity indexes
    private readonly Dictionary<string, StellarNode> nodesById = new(StringComparer.Ordinal);
    private readonly Dictionary<string, StellarBodyNode> starsById = new(StringComparer.Ordinal);

    public PhysicalStellarSystem(string systemId, StellarNode root, PlanetaryOrbitalData planet,
      AstronomicalEpoch epoch, ObserverFrameData observer)
    {
      if (string.IsNullOrWhiteSpace(systemId))
        throw new ArgumentException("A physical stellar system must have a valid identity.", nameof(systemId));

      SystemId = systemId;
      Root = root ?? throw new ArgumentNullException(nameof(root));
      Planet = planet ?? throw new ArgumentNullException(nameof(planet));
      Epoch = epoch;
      Observer = observer ?? throw new ArgumentNullException(nameof(observer));

      if (Observer.ObliquityRadians >= Math.PI / 2d)
      {
        throw new NotSupportedException("Only prograde observer rotation is supported.");
      }
      
      StellarSystemValidationResult validation = StellarSystemValidator.ValidateSystem(Root, Planet);

      if (!validation.IsValid)
      {
        throw new ArgumentException(validation.ToString());
      }
      
      // build our deterministic hierarchy indexes...

      List<StellarNode> nodes = [];
      List<StellarBodyNode> stars = [];
      List<StellarBinaryNode> binaries = [];

      foreach (StellarNode node in StellarHierarchyUtil.EnumerateNodes(Root))
      {
        if (nodesById.ContainsKey(node.NodeId))
          throw new ArgumentException($"Duplicate stellar node identity: '{node.NodeId}'.", nameof(root));

        nodesById.Add(node.NodeId, node);
        nodes.Add(node);

        switch (node)
        {
          case StellarBodyNode star:
          {
            if (starsById.ContainsKey(star.StarId))
              throw new ArgumentException($"Duplicate stellar identity: '{star.StarId}'.", nameof(root));

            starsById.Add(star.StarId, star);
            stars.Add(star);

            break;
          }

          case StellarBinaryNode binary:
          {
            binaries.Add(binary);

            break;
          }

          default:
            throw new ArgumentException($"Unsupported stellar node type: " + node.GetType().Name, nameof(root));
        }
      }

      // ensure the planet references the actual// host instance contained within this hierarchy

      if (!nodesById.TryGetValue(Planet.HostNodeId, out StellarNode resolvedHost) || 
          !ReferenceEquals(resolvedHost, Planet.Host))
        throw new ArgumentException("The planetary host must belong to " + "the supplied stellar hierarchy.", 
          nameof(planet));

      Nodes = nodes.AsReadOnly();
      Stars = stars.AsReadOnly();
      Binaries = binaries.AsReadOnly();

      Configuration = DetermineConfiguration(Root, Planet);

      // the planetary orbit determines the shared// physical timescale of the entire system
      Clock = new AstronomicalClock(Epoch, PlanetaryPeriodYears);
      ObserverOrientation = new ObserverFrameOrientation(Observer, Planet.Orbit);
    }

    private static StellarSystemConfiguration DetermineConfiguration(StellarNode root, PlanetaryOrbitalData planet)
    {
      return (root.StarCount, planet.OrbitType) switch
      {
        (1, PlanetaryOrbitType.Circumstellar) => StellarSystemConfiguration.SingleCircumstellar,
        (2, PlanetaryOrbitType.Circumstellar) => StellarSystemConfiguration.BinaryCircumstellar,
        (2, PlanetaryOrbitType.Circumbinary) => StellarSystemConfiguration.BinaryCircumbinary,
        (3, PlanetaryOrbitType.Circumstellar) => StellarSystemConfiguration.TripleCircumstellar,
        (3, PlanetaryOrbitType.Circumbinary) => StellarSystemConfiguration.TripleCircumbinary,
        (3, PlanetaryOrbitType.Circummultiple) => StellarSystemConfiguration.TripleCircumtriple,
        _ => StellarSystemConfiguration.Other
      };
    }

    public StellarNode FindNode(string nodeId)
    {
      if (string.IsNullOrWhiteSpace(nodeId))
        return null;

      return nodesById.TryGetValue(nodeId, out StellarNode node)
        ? node
        : null;
    }

    public StellarBodyNode FindStar(string starId)
    {
      if (string.IsNullOrWhiteSpace(starId))
        return null;

      return starsById.TryGetValue(starId, out StellarBodyNode star)
        ? star
        : null;
    }

    public StellarBinaryNode FindBinary(string nodeId)
    {
      return FindNode(nodeId) as StellarBinaryNode;
    }

    public bool ContainsNode(string nodeId)
    {
      return FindNode(nodeId) != null;
    }

    public bool ContainsStar(string starId)
    {
      return FindStar(starId) != null;
    }

    public override string ToString()
    {
      return
        $"{SystemId} | " +
        $"{Configuration} | " +
        $"Stars: {StarCount} | " +
        $"Mass: {TotalMassSolar:G8} M☉ | " +
        $"Planetary host: {Planet.HostNodeId} | " +
        $"Planetary period: {PlanetaryPeriodYears:G8} yr";
    }
  }
}