using Astralum.Astronomy.Physics.Orbits;
using Astralum.Astronomy.Physics.Systems.Hierarchy;

namespace Astralum.Astronomy.Physics.Systems.Planetary
{
  /// <summary>
  /// Instantaneous planetary state relative to its orbital host and the stellar system's root barycenter.
  /// </summary>
  public sealed class PlanetaryOrbitalState
  {
    public StellarHierarchyState StellarState { get; }

    public PhysicalStellarSystem System => StellarState.System;

    public PlanetaryOrbitalData Planet => System.Planet;

    public StellarNode Host => Planet.Host;

    public string HostNodeId => Planet.HostNodeId;

    public double ElapsedPhysicalYears => StellarState.ElapsedPhysicalYears;

    public CartesianState HostState { get; }

    public KeplerianOrbitalState RelativeOrbitState { get; }

    public CartesianState RelativeState { get; }

    public CartesianState BarycentricState { get; }

    public double DistanceFromHostAU => RelativeState.DistanceAU;

    public double SpeedRelativeToHostAUPerYear => RelativeState.SpeedAUPerYear;

    internal PlanetaryOrbitalState(StellarHierarchyState stellarState, CartesianState hostState,
      KeplerianOrbitalState relativeOrbitState)
    {
      StellarState = stellarState;
      HostState = hostState;
      RelativeOrbitState = relativeOrbitState;

      RelativeState = new CartesianState(relativeOrbitState.PositionAU, relativeOrbitState.VelocityAUPerYear);

      BarycentricState = HostState + RelativeState;
    }
  }
}