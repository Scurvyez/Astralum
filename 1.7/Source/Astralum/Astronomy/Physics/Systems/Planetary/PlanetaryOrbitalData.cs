using System;
using Astralum.Astronomy.Physics.Orbits;
using Astralum.Astronomy.Physics.Systems.Hierarchy;

namespace Astralum.Astronomy.Physics.Systems.Planetary
{
  /// <summary>
  /// Describes the immutable physical orbit of a planet around a stellar hierarchy node.
  ///
  /// The planet is treated as a gravitational test particle. Its mass does not contribute to the stellar or planetary orbital period.
  /// Orbital elements are expressed relative to the canonical inertial reference frame and the stellar system's astronomical epoch.
  /// </summary>
  public sealed class PlanetaryOrbitalData
  {
    /// <summary>
    /// The resolved stellar node that the planet orbits.
    /// </summary>
    public StellarNode Host { get; }
    
    public string HostNodeId => Host.NodeId;
    public double HostMassSolar => Host.TotalMassSolar;
    public PlanetaryOrbitType OrbitType { get; }

    /// <summary>
    /// Describes the planet's relative orbit around its host's center of mass.
    /// </summary>
    public KeplerianOrbitalElements Orbit { get; }

    public double OrbitalPeriodYears { get; }
    public double MeanMotionRadiansPerYear { get; }

    // derived orbital geometry
    public double SemiMajorAxisAU => Orbit.SemiMajorAxisAU;
    public double PeriapsisDistanceAU => Orbit.PeriapsisDistanceAU;
    public double ApoapsisDistanceAU => Orbit.ApoapsisDistanceAU;
    
    public bool IsCircumstellar => OrbitType == PlanetaryOrbitType.Circumstellar;
    public bool IsCircumbinary => OrbitType == PlanetaryOrbitType.Circumbinary;
    public bool IsCircummultiple => OrbitType == PlanetaryOrbitType.Circummultiple;

    public PlanetaryOrbitalData(StellarNode host, KeplerianOrbitalElements orbit)
    {
      Host = host ?? throw new ArgumentNullException(nameof(host));
      Orbit = orbit ?? throw new ArgumentNullException(nameof(orbit));

      OrbitType = DetermineOrbitType(Host);
      MeanMotionRadiansPerYear = KeplerianOrbitUtil.MeanMotionRadiansPerYear(Orbit, HostMassSolar);
      OrbitalPeriodYears = AstronomicalConstants.TwoPi / MeanMotionRadiansPerYear;

      if (double.IsNaN(OrbitalPeriodYears) || double.IsInfinity(OrbitalPeriodYears) || OrbitalPeriodYears <= 0d)
        throw new ArithmeticException("The calculated planetary orbital period is invalid.");
    }

    private static PlanetaryOrbitType DetermineOrbitType(StellarNode host)
    {
      if (host is StellarBodyNode)
        return PlanetaryOrbitType.Circumstellar;

      if (host is StellarBinaryNode)
      {
        if (host.StarCount == 2)
          return PlanetaryOrbitType.Circumbinary;

        if (host.StarCount > 2)
          return PlanetaryOrbitType.Circummultiple;
      }

      throw new ArgumentException("The planetary host is not a supported stellar node.", nameof(host));
    }

    /// <summary>
    /// Constructs planetary orbital data by resolving a host node within a stellar hierarchy.
    /// </summary>
    public static PlanetaryOrbitalData FromHierarchy(StellarNode root, string hostNodeId, KeplerianOrbitalElements orbit)
    {
      if (root == null)
        throw new ArgumentNullException(nameof(root));

      if (string.IsNullOrWhiteSpace(hostNodeId))
        throw new ArgumentException("A valid planetary host identity is required.", nameof(hostNodeId));

      if (orbit == null)
        throw new ArgumentNullException(nameof(orbit));

      StellarNode host = StellarHierarchyUtil.FindNode(root, hostNodeId);

      if (host == null)
        throw new ArgumentException($"Planetary host '{hostNodeId}' was not found " + "within the stellar hierarchy.", 
          nameof(hostNodeId));

      return new PlanetaryOrbitalData(host, orbit);
    }

    public override string ToString()
    {
      return
        $"{OrbitType} | " +
        $"Host: {HostNodeId} | " +
        $"Host mass: {HostMassSolar:G8} M☉ | " +
        $"Period: {OrbitalPeriodYears:G8} yr | " +
        Orbit;
    }
  }
}