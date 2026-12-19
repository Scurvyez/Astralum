using Astralum.Astronomy.Physics.Orbits;

namespace Astralum.Astronomy.Physics.Systems.Hierarchy
{
  /// <summary>
  /// Instantaneous physical state of a binary system.
  /// Both component states are relative to the binary's shared barycenter and use the common inertial axes.
  /// </summary>
  public readonly struct BinaryOrbitalState
  {
    public KeplerianOrbitalState RelativeOrbitState { get; }

    public CartesianState PrimaryState { get; }

    public CartesianState SecondaryState { get; }

    public double SeparationAU => RelativeOrbitState.RadiusAU;

    public double RelativeSpeedAUPerYear => RelativeOrbitState.SpeedAUPerYear;

    internal BinaryOrbitalState(KeplerianOrbitalState relativeOrbitState, CartesianState primaryState,
      CartesianState secondaryState)
    {
      RelativeOrbitState = relativeOrbitState;
      PrimaryState = primaryState;
      SecondaryState = secondaryState;
    }
  }
}