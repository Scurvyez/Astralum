using System;
using System.Collections.Generic;
using Astralum.Astronomy.LocalStars.Data;
using Astralum.Astronomy.Physics;
using Astralum.Astronomy.Physics.Orbits;
using Astralum.Astronomy.Physics.Systems;
using Astralum.Astronomy.Physics.Systems.Hierarchy;

namespace Astralum.Astronomy.Comets
{
  public static class CometObservationUtil
  {
    private const double MinimumActivityFlux = 0.04d;
    private const double MaximumActivityFlux = 0.8d;

    private const double MinimumObserverDistanceAU = 0.001d;

    private const double ReferenceNucleusRadiusKm = 2d;
    private const double BrightnessExposure = 1d;

    private const double DustTrailingWeight = 0.35d;

    public static bool TryObserve(SavedComet comet, PhysicalStellarSystemState physical,
      IReadOnlyList<SavedLocalStar> stars, out ObservedCometState observed)
    {
      observed = null;

      if (comet?.orbitalElements == null || physical == null)
        return false;

      StellarNode host = physical.System.FindNode(comet.hostNodeId);

      if (host == null)
        return false;

      KeplerianOrbitalElements elements = comet.orbitalElements.Restore();

      double meanMotion = KeplerianOrbitUtil.MeanMotionRadiansPerYear(elements, host.TotalMassSolar);

      KeplerianOrbitalState orbit =
        KeplerianOrbitSolver.SolveAtPhysicalTime(elements, meanMotion, physical.ElapsedPhysicalYears);

      CartesianState hostRelativeState = new(orbit.PositionAU, orbit.VelocityAUPerYear);
      CartesianState barycentricState = physical.GetNodeState(host.NodeId) + hostRelativeState;

      CartesianState planetRelativeState =
        physical.StellarState.GetRelativeNodeState(host.NodeId, physical.PlanetaryState.HostNodeId) +
        hostRelativeState - physical.PlanetaryState.RelativeState;

      double distanceAU = planetRelativeState.DistanceAU;

      if (distanceAU <= 0d || !double.IsFinite(distanceAU))
        return false;

      ResolveStellarEnvironment(physical, host, hostRelativeState, stars, out double incidentFlux,
        out AstronomicalVector3 antiStellarDirection, out string dominantStarId);

      double activity = CalculateActivity(incidentFlux, comet.activityCoefficient);
      double apparentBrightness = CalculateBrightness(comet, activity, incidentFlux, distanceAU);

      AstronomicalVector3 dustTailDirection = CalculateDustTailDirection(antiStellarDirection, orbit.VelocityAUPerYear);

      double orbitalPeriodYears = AstronomicalConstants.TwoPi / meanMotion;
      double timeUntilPeriapsisYears = KeplerianOrbitUtil.NormalizeAngleRadians(-orbit.MeanAnomalyRadians) / meanMotion;

      observed = new ObservedCometState(comet, physical, orbit, barycentricState, planetRelativeState, incidentFlux,
        activity, apparentBrightness, antiStellarDirection, dustTailDirection, dominantStarId, orbitalPeriodYears,
        timeUntilPeriapsisYears);

      return true;
    }
    
    /// <summary>
    /// Comets need to respond to all local stars, not just their gravitational host.
    /// Particularly important in binary and trinary systems, where a companion star might contribute significant radiation to a comet.
    /// </summary>
    private static void ResolveStellarEnvironment(PhysicalStellarSystemState physical, StellarNode host,
      CartesianState cometRelativeState, IReadOnlyList<SavedLocalStar> stars, out double incidentFlux,
      out AstronomicalVector3 antiStellarDirection, out string dominantStarId)
    {
      incidentFlux = 0d;
      dominantStarId = null;

      double dominantFlux = 0d;

      AstronomicalVector3 weightedDirection = AstronomicalVector3.Zero;
      AstronomicalVector3 dominantDirection = AstronomicalVector3.Zero;

      foreach (SavedLocalStar star in stars)
      {
        StellarBodyNode stellarNode = physical.System.FindStar(star.Id);

        if (stellarNode == null || star.luminosity <= 0f)
          continue;

        CartesianState starRelativeState = physical.StellarState.GetRelativeNodeState(stellarNode.NodeId, host.NodeId);

        AstronomicalVector3 awayFromStar = cometRelativeState.PositionAU - starRelativeState.PositionAU;

        double distanceAU = awayFromStar.Magnitude;

        if (distanceAU <= 0d)
          continue;

        double stellarRadiusAU = AstronomicalUnits.SolarRadiiToAU(star.radius);
        double fluxDistanceAU = Math.Max(distanceAU, stellarRadiusAU);
        double flux = star.luminosity / (fluxDistanceAU * fluxDistanceAU);

        AstronomicalVector3 direction = awayFromStar / distanceAU;

        incidentFlux += flux;

        weightedDirection += direction * flux;

        if (flux > dominantFlux)
        {
          dominantFlux = flux;
          dominantDirection = direction;
          dominantStarId = star.Id;
        }
      }

      antiStellarDirection = incidentFlux > 0d
        ? weightedDirection / incidentFlux
        : AstronomicalVector3.Zero;

      if (antiStellarDirection.SqrMagnitude < 1e-12d)
      {
        antiStellarDirection = dominantFlux > 0d
          ? dominantDirection
          : cometRelativeState.PositionAU.Normalized;
      }
    }
    
    private static double CalculateActivity(double incidentFlux, double activityCoefficient)
    {
      double effectiveFlux = incidentFlux * activityCoefficient;
      double t = Math.Clamp((effectiveFlux - MinimumActivityFlux) / (MaximumActivityFlux - MinimumActivityFlux), 0d, 1d);

      return t * t * (3d - 2d * t);
    }
    
    /// <summary>
    /// A ***very*** simple model of comet brightness. lol
    /// </summary>
    private static double CalculateBrightness(SavedComet comet, double activity, double incidentFlux,
      double observerDistanceAU)
    {
      double distance = Math.Max(observerDistanceAU, MinimumObserverDistanceAU);
      double relativeRadius = comet.nucleusRadiusKm / ReferenceNucleusRadiusKm;
      double relativeArea = relativeRadius * relativeRadius;
      double brightness = relativeArea * activity * incidentFlux / (distance * distance);

      return 1d - Math.Exp(-brightness * BrightnessExposure);
    }
    
    private static AstronomicalVector3 CalculateDustTailDirection(AstronomicalVector3 antiStellarDirection,
      AstronomicalVector3 orbitalVelocity)
    {
      AstronomicalVector3 radialDirection = antiStellarDirection.Normalized;

      AstronomicalVector3 tangentialVelocity = orbitalVelocity - radialDirection * AstronomicalVector3
        .Dot(orbitalVelocity, radialDirection);

      if (tangentialVelocity.SqrMagnitude < 1e-12d)
        return antiStellarDirection;

      AstronomicalVector3 trailingDirection = -tangentialVelocity.Normalized;

      return antiStellarDirection + trailingDirection * DustTrailingWeight * antiStellarDirection.Magnitude;
    }
  }
}