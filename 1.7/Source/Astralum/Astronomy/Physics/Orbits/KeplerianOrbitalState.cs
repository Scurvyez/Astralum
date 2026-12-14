namespace Astralum.Astronomy.Physics.Orbits
{
  /// <summary>
  /// Instantaneous focus-relative Keplerian orbital state expressed in the common inertial reference frame.
  /// </summary>
  public readonly struct KeplerianOrbitalState
  {
    public OrbitalPlaneState PlaneState { get; }

    public AstronomicalVector3 PositionAU { get; }

    public AstronomicalVector3 VelocityAUPerYear { get; }

    public double MeanAnomalyRadians => PlaneState.MeanAnomalyRadians;

    public double EccentricAnomalyRadians => PlaneState.EccentricAnomalyRadians;

    public double TrueAnomalyRadians => PlaneState.TrueAnomalyRadians;

    public double RadiusAU => PlaneState.RadiusAU;

    public double SpeedAUPerYear => VelocityAUPerYear.Magnitude;

    internal KeplerianOrbitalState(OrbitalPlaneState planeState, AstronomicalVector3 positionAU, 
      AstronomicalVector3 velocityAUPerYear)
    {
      PlaneState = planeState;
      PositionAU = positionAU;
      VelocityAUPerYear = velocityAUPerYear;
    }
  }
}