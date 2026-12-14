namespace Astralum.Astronomy.Physics.Orbits
{
  /// <summary>
  /// Instantaneous physical state of a bound Keplerian orbit in its unrotated, focus-relative XZ orbital plane.
  /// </summary>
  public readonly struct OrbitalPlaneState
  {
    public double MeanAnomalyRadians { get; }

    public double EccentricAnomalyRadians { get; }

    public double TrueAnomalyRadians { get; }

    public double RadiusAU { get; }

    public AstronomicalVector3 PositionAU { get; }

    public AstronomicalVector3 VelocityAUPerYear { get; }

    public double SpeedAUPerYear => VelocityAUPerYear.Magnitude;

    internal OrbitalPlaneState(double meanAnomalyRadians, double eccentricAnomalyRadians, double trueAnomalyRadians,
      double radiusAU, AstronomicalVector3 positionAU, AstronomicalVector3 velocityAUPerYear)
    {
      MeanAnomalyRadians = meanAnomalyRadians;
      EccentricAnomalyRadians = eccentricAnomalyRadians;
      TrueAnomalyRadians = trueAnomalyRadians;
      RadiusAU = radiusAU;
      PositionAU = positionAU;
      VelocityAUPerYear = velocityAUPerYear;
    }
  }
}