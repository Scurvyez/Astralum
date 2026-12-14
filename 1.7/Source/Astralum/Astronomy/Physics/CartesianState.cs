namespace Astralum.Astronomy.Physics
{
  /// <summary>
  /// Instantaneous physical position and velocity expressed in a common Cartesian reference frame.
  /// </summary>
  public readonly struct CartesianState
  {
    public AstronomicalVector3 PositionAU { get; }

    public AstronomicalVector3 VelocityAUPerYear { get; }

    public double DistanceAU => PositionAU.Magnitude;

    public double SpeedAUPerYear => VelocityAUPerYear.Magnitude;

    public static CartesianState Zero => default;

    public CartesianState(AstronomicalVector3 positionAU, AstronomicalVector3 velocityAUPerYear)
    {
      PositionAU = positionAU;
      VelocityAUPerYear = velocityAUPerYear;
    }

    public static CartesianState operator +(CartesianState a, CartesianState b)
    {
      return new CartesianState(a.PositionAU + b.PositionAU, 
        a.VelocityAUPerYear + b.VelocityAUPerYear);
    }

    public static CartesianState operator -(CartesianState a, CartesianState b)
    {
      return new CartesianState(a.PositionAU - b.PositionAU,
        a.VelocityAUPerYear - b.VelocityAUPerYear);
    }

    public static CartesianState operator *(CartesianState state, double scalar)
    {
      return new CartesianState(state.PositionAU * scalar, 
        state.VelocityAUPerYear * scalar);
    }
  }
}