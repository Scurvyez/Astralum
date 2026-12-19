using System.Collections.Generic;
using Astralum.Astronomy.Physics.Observer;
using Astralum.Astronomy.Physics.Systems.Hierarchy;
using Astralum.Astronomy.Physics.Systems.Planetary;

namespace Astralum.Astronomy.Physics.Systems
{
  /// <summary>
  /// Complete instantaneous physical state of a stellar system and its planet in the root barycentric frame.
  /// </summary>
  public sealed class PhysicalStellarSystemState
  {
    public PlanetaryOrbitalState PlanetaryState { get; }

    public StellarHierarchyState StellarState => PlanetaryState.StellarState;

    public PhysicalStellarSystem System => StellarState.System;

    public double ElapsedPhysicalYears => StellarState.ElapsedPhysicalYears;

    public long? AbsoluteTicks { get; }

    public int StarCount => StellarState.StarCount;

    public int NodeCount => StellarState.NodeCount;

    public CartesianState RootState => StellarState.RootState;

    public CartesianState PlanetState =>PlanetaryState.BarycentricState;
    public ObserverFrameTransform ObserverTransform { get; }

    internal PhysicalStellarSystemState(PlanetaryOrbitalState planetaryState, long? absoluteTicks)
    {
      PlanetaryState = planetaryState;
      AbsoluteTicks = absoluteTicks;
      
      double rotationalPhase = AbsoluteTicks.HasValue
        ? ObserverRotationUtil.RotationalPhaseAtAbsoluteTicks(System.Observer, System.Epoch, AbsoluteTicks.Value)
        : ObserverRotationUtil.RotationalPhaseAtPhysicalTime(System.Observer, System.Clock, ElapsedPhysicalYears);

      ObserverTransform = new ObserverFrameTransform(System.ObserverOrientation, rotationalPhase);
    }

    public CartesianState GetNodeState(string nodeId)
    {
      return StellarState.GetNodeState(nodeId);
    }

    public bool TryGetNodeState(string nodeId, out CartesianState state)
    {
      return StellarState.TryGetNodeState(nodeId, out state);
    }

    public CartesianState GetStarState(string starId)
    {
      return StellarState.GetStarState(starId);
    }

    public bool TryGetStarState(string starId, out CartesianState state)
    {
      return StellarState.TryGetStarState(starId, out state);
    }
    
    /// <summary>
    /// Returns a star's physical position and velocity relative to the planetary observer, expressed along inertial axes.
    /// </summary>
    public CartesianState GetPlanetRelativeStarState(string starId)
    {
      StellarBodyNode star = System.FindStar(starId);

      if (star == null)
      {
        throw new KeyNotFoundException($"No stellar state exists for '{starId}'.");
      }

      CartesianState hostRelativeState = StellarState.GetRelativeNodeState(star.NodeId, PlanetaryState.HostNodeId);

      return hostRelativeState - PlanetaryState.RelativeState;
    }
  }
}