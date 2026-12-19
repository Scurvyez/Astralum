using System;
using Astralum.Astronomy.LocalStars.Data;
using Astralum.Astronomy.Physics.Systems;

namespace Astralum.Astronomy.Physics.Observation
{
  /// <summary>
  /// Instantaneous physical and directional state of a star relative to the planetary observer.
  /// </summary>
  public sealed class ObservedStellarState
  {
    public string StarId { get; }

    public CartesianState RelativeState { get; }

    public double RadiusAU { get; }

    public double DistanceAU { get; }

    public AstronomicalVector3 InertialDirection { get; }

    public AstronomicalVector3 ObserverDirection { get; }

    public double AngularRadiusRadians { get; }

    public double AngularDiameterRadians => AngularRadiusRadians * 2d;

    internal ObservedStellarState(PhysicalStellarSystemState physicalState, SavedLocalStar star)
    {
      StarId = star.Id;
      RelativeState = physicalState.GetPlanetRelativeStarState(StarId);
      RadiusAU = AstronomicalUnits.SolarRadiiToAU(star.radius);
      DistanceAU = RelativeState.DistanceAU;

      if (!(RadiusAU > 0d && RadiusAU < DistanceAU) || double.IsInfinity(DistanceAU))
      {
        throw new InvalidOperationException(
          $"Invalid observation geometry for '{StarId}': " + $"radius {RadiusAU} AU, distance {DistanceAU} AU.");
      }

      InertialDirection = RelativeState.PositionAU / DistanceAU;
      ObserverDirection = physicalState.ObserverTransform.ToObserver(InertialDirection);
      AngularRadiusRadians = Math.Asin(RadiusAU / DistanceAU);
    }
  }
}