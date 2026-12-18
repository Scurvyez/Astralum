using Astralum.Astronomy.Physics;
using Astralum.Astronomy.Physics.Orbits;
using Astralum.Astronomy.Physics.Systems;

namespace Astralum.Astronomy.Comets
{
  /// <summary>
  /// Instantaneous physical and observational state of a comet relative to the planetary observer.
  /// </summary>
  public sealed class ObservedCometState
  {
    public SavedComet Comet { get; }

    public string CometId => Comet.Id;

    public PhysicalStellarSystemState PhysicalState { get; }

    public KeplerianOrbitalState OrbitState { get; }

    public CartesianState BarycentricState { get; }

    public CartesianState RelativeState { get; }

    public double DistanceAU => RelativeState.DistanceAU;

    public double HostDistanceAU => OrbitState.RadiusAU;

    public AstronomicalVector3 InertialDirection { get; }

    public AstronomicalVector3 ObserverDirection { get; }

    public double IncidentFlux { get; }

    public double Activity { get; }

    public double ApparentBrightness { get; }

    public AstronomicalVector3 IonTailDirection { get; }

    public AstronomicalVector3 DustTailDirection { get; }

    public string DominantStarId { get; }

    public double OrbitalPeriodYears { get; }

    public double TimeUntilPeriapsisYears { get; }

    public bool IsInbound => AstronomicalVector3.Dot(OrbitState.PositionAU, OrbitState.VelocityAUPerYear) < 0d;

    internal ObservedCometState(SavedComet comet, PhysicalStellarSystemState physicalState,
      KeplerianOrbitalState orbitState, CartesianState barycentricState, CartesianState relativeState,
      double incidentFlux, double activity, double apparentBrightness, AstronomicalVector3 ionTailDirection,
      AstronomicalVector3 dustTailDirection, string dominantStarId, double orbitalPeriodYears,
      double timeUntilPeriapsisYears)
    {
      Comet = comet;
      PhysicalState = physicalState;

      OrbitState = orbitState;
      BarycentricState = barycentricState;
      RelativeState = relativeState;

      InertialDirection = relativeState.PositionAU / relativeState.DistanceAU;
      ObserverDirection = physicalState.ObserverTransform.ToObserver(InertialDirection);

      IncidentFlux = incidentFlux;
      Activity = activity;
      ApparentBrightness = apparentBrightness;

      IonTailDirection = ionTailDirection;
      DustTailDirection = dustTailDirection;
      DominantStarId = dominantStarId;

      OrbitalPeriodYears = orbitalPeriodYears;
      TimeUntilPeriapsisYears = timeUntilPeriapsisYears;
    }
  }
}