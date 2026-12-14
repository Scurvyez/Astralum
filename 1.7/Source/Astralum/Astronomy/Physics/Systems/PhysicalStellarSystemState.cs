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

    internal PhysicalStellarSystemState(PlanetaryOrbitalState planetaryState, long? absoluteTicks)
    {
      PlanetaryState = planetaryState;
      AbsoluteTicks = absoluteTicks;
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
  }
}