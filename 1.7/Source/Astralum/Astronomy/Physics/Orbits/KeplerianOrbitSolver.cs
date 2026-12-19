using System;
using Astralum.Astronomy.Physics.Time;

namespace Astralum.Astronomy.Physics.Orbits
{
  /// <summary>
  /// Deterministic numerical solver for bound Keplerian orbits.
  /// </summary>
  public static class KeplerianOrbitSolver
  {
    private const double AngularToleranceRadians = 1e-13;
    private const int MaxIterations = 128;

    /// <summary>
    /// Solves Kepler's equation (I hope)... M = E - e*sin(E).
    /// Returns eccentric anomaly in the interval [0, 2*pi).
    /// </summary>
    public static double SolveEccentricAnomaly(double meanAnomalyRadians, double eccentricity)
    {
      if (double.IsNaN(eccentricity) || double.IsInfinity(eccentricity) || eccentricity < 0d || eccentricity >= 1d)
        throw new ArgumentOutOfRangeException(nameof(eccentricity), "Eccentricity must be in the interval [0, 1).");

      double meanAnomaly = KeplerianOrbitUtil.NormalizeAngleRadians(meanAnomalyRadians);

      // circular orbits require no numerical iteration
      if (eccentricity == 0d || meanAnomaly == 0d || meanAnomaly == Math.PI)
        return meanAnomaly;

      // reflect the problem into the lower half of the orbit
      bool reflected = meanAnomaly > Math.PI;

      double m = reflected
        ? AstronomicalConstants.TwoPi - meanAnomaly
        : meanAnomaly;

      double lower = m;
      double upper = Math.Min(m + eccentricity, Math.PI);

      // some simple initial estimate
      double eccentricAnomaly = eccentricity < 0.8d
        ? m
        : lower + (upper - lower) * 0.5d;

      for (int iteration = 0; iteration < MaxIterations; iteration++)
      {
        double residual = EvaluateResidual(eccentricAnomaly, eccentricity, m);
        double derivative = EvaluateDerivative(eccentricAnomaly, eccentricity);

        double correction = residual / derivative;

        // test the estimated angular error rather than relying exclusively on the equation residual
        if (Math.Abs(correction) <= AngularToleranceRadians)
          return RestoreAnomaly(eccentricAnomaly, reflected);

        // maintain a bracket containing the root
        if (residual > 0d)
          upper = eccentricAnomaly;
        else
          lower = eccentricAnomaly;

        double width = upper - lower;
        double midpoint = lower + width * 0.5d;

        if (width <= AngularToleranceRadians || midpoint == lower || midpoint == upper)
          return RestoreAnomaly(midpoint, reflected);

        double next = eccentricAnomaly - correction;

        // reject Newton steps that leave the root bracket annnnnnnd all back to a guaranteed bracket-reducing step
        if (double.IsNaN(next) ||
            double.IsInfinity(next) ||
            next <= lower ||
            next >= upper ||
            next == eccentricAnomaly)
          next = midpoint;

        eccentricAnomaly = next;
      }

      throw new ArithmeticException(
        "Kepler's equation failed to converge. " +
        $"Mean anomaly: {meanAnomaly:G17}, " +
        $"eccentricity: {eccentricity:G17}.");
    }

    private static double RestoreAnomaly(double eccentricAnomaly, bool reflected)
    {
      return KeplerianOrbitUtil.NormalizeAngleRadians(reflected
        ? AstronomicalConstants.TwoPi - eccentricAnomaly
        : eccentricAnomaly);
    }

    private static double EvaluateResidual(double eccentricAnomaly, double eccentricity, double meanAnomaly)
    {
      // equivalent to E - e*sin(E) - M, but avoids subtracting two nearly equal large terms
      return (1d - eccentricity) * eccentricAnomaly + eccentricity * EMinusSinE(eccentricAnomaly) - meanAnomaly;
    }

    private static double EvaluateDerivative(double eccentricAnomaly, double eccentricity)
    {
      // equivalent to 1 - e*cos(E)
      double sinHalf = Math.Sin(eccentricAnomaly * 0.5d);

      return (1d - eccentricity) + 2d * eccentricity * sinHalf * sinHalf;
    }

    private static double EMinusSinE(double x)
    {
      if (Math.Abs(x) >= 0.1d)
        return x - Math.Sin(x);

      // Taylor expansion:
      // x - sin(x) = x^3/3! - x^5/5! + x^7/7! ...
      // fucking hell I hope I got this right...
      double x2 = x * x;

      return x * x2 *
             (1d / 6d + x2 *
               (-1d / 120d + x2 *
                 (1d / 5040d + x2 *
                   (-1d / 362880d + x2 *
                     (1d / 39916800d)))));
    }
    
    /// <summary>
    /// Calculates the instantaneous focus-relative orbital state
    /// in the unrotated XZ plane at the supplied mean anomaly.
    /// </summary>
    public static OrbitalPlaneState SolveOrbitalPlane(KeplerianOrbitalElements elements, double meanMotionRadiansPerYear,
      double meanAnomalyRadians)
    {
      if (elements == null)
        throw new ArgumentNullException(nameof(elements));

      if (double.IsNaN(meanMotionRadiansPerYear) || double.IsInfinity(meanMotionRadiansPerYear) ||
          meanMotionRadiansPerYear <= 0d)
        throw new ArgumentOutOfRangeException(nameof(meanMotionRadiansPerYear));

      double a = elements.SemiMajorAxisAU;
      double e = elements.Eccentricity;

      double meanAnomaly = KeplerianOrbitUtil.NormalizeAngleRadians(meanAnomalyRadians);
      double eccentricAnomaly = SolveEccentricAnomaly(meanAnomaly, e);

      double sinE = Math.Sin(eccentricAnomaly);
      double cosE = Math.Cos(eccentricAnomaly);

      double sinHalfE = Math.Sin(eccentricAnomaly * 0.5d);

      double twiceSinHalfSquared = 2d * sinHalfE * sinHalfE;

      double minorAxisFactor = Math.Sqrt((1d - e) * (1d + e));

      // equivalent to 1 - e*cos(E), but more stable for highly eccentric orbits near periapsis
      double radiusFactor = (1d - e) + e * twiceSinHalfSquared;
      double radius = a * radiusFactor;

      // equivalent to a * (cos(E) - e)
      double x = a * ((1d - e) - twiceSinHalfSquared);
      double z = a * minorAxisFactor * sinE;

      AstronomicalVector3 position = new(x, 0d, z);

      double velocityFactor = a * meanMotionRadiansPerYear / radiusFactor;

      AstronomicalVector3 velocity = new(-velocityFactor * sinE, 0d, velocityFactor * minorAxisFactor * cosE);

      double trueAnomaly = KeplerianOrbitUtil.NormalizeAngleRadians(Math.Atan2(z, x));

      if (double.IsNaN(radius) || double.IsInfinity(radius) || radius <= 0d || !position.IsFinite || !velocity.IsFinite)
        throw new ArithmeticException("The calculated orbital-plane state is invalid.");

      return new OrbitalPlaneState(meanAnomaly, eccentricAnomaly, trueAnomaly, radius, position, velocity);
    }
    
    /// <summary>
    /// Calculates the orbital-plane state at an elapsed physical
    /// time relative to the astronomical epoch.
    /// </summary>
    public static OrbitalPlaneState SolveOrbitalPlaneAtPhysicalTime(KeplerianOrbitalElements elements,
      double meanMotionRadiansPerYear, double elapsedPhysicalYears)
    {
      double meanAnomaly = KeplerianOrbitUtil
        .MeanAnomalyAtPhysicalTime(elements, meanMotionRadiansPerYear, elapsedPhysicalYears);

      return SolveOrbitalPlane(elements, meanMotionRadiansPerYear, meanAnomaly);
    }
    
    /// <summary>
    /// Calculates the orbital-plane state at an absolute game
    /// tick using the system's shared astronomical clock.
    /// </summary>
    public static OrbitalPlaneState SolveOrbitalPlaneAtAbsoluteTicks(KeplerianOrbitalElements elements,
      double meanMotionRadiansPerYear, AstronomicalClock clock, long absoluteTicks)
    {
      if (clock == null)
        throw new ArgumentNullException(nameof(clock));

      return SolveOrbitalPlaneAtPhysicalTime(elements, meanMotionRadiansPerYear, clock
        .ElapsedPhysicalYearsAt(absoluteTicks));
    }
    
    /// <summary>
    /// Transforms a calculated orbital-plane state into the common inertial reference frame.
    /// </summary>
    private static KeplerianOrbitalState OrientState(KeplerianOrbitalElements elements, OrbitalPlaneState planeState)
    {
      OrbitalOrientation orientation = new(elements);

      AstronomicalVector3 position =
        orientation.ToInertial(
          planeState.PositionAU.X,
          planeState.PositionAU.Z);

      AstronomicalVector3 velocity =
        orientation.ToInertial(
          planeState.VelocityAUPerYear.X,
          planeState.VelocityAUPerYear.Z);

      if (!position.IsFinite || !velocity.IsFinite)
        throw new ArithmeticException("The oriented Keplerian orbital state is invalid.");

      return new KeplerianOrbitalState(planeState, position, velocity);
    }
    
    /// <summary>
    /// Calculates an oriented, focus-relative orbital state at the supplied mean anomaly.
    /// </summary>
    public static KeplerianOrbitalState Solve(KeplerianOrbitalElements elements, double meanMotionRadiansPerYear,
      double meanAnomalyRadians)
    {
      OrbitalPlaneState planeState = SolveOrbitalPlane(
        elements, meanMotionRadiansPerYear, meanAnomalyRadians);

      return OrientState(elements, planeState);
    }
    
    /// <summary>
    /// Calculates an oriented orbital state at an elapsed physical time relative to the astronomical epoch.
    /// </summary>
    public static KeplerianOrbitalState SolveAtPhysicalTime(KeplerianOrbitalElements elements,
      double meanMotionRadiansPerYear, double elapsedPhysicalYears)
    {
      OrbitalPlaneState planeState = SolveOrbitalPlaneAtPhysicalTime(
        elements, meanMotionRadiansPerYear, elapsedPhysicalYears);

      return OrientState(elements, planeState);
    }

    /// <summary>
    /// Calculates an oriented orbital state at an absolute game tick using the shared astronomical clock.
    /// </summary>
    public static KeplerianOrbitalState SolveAtAbsoluteTicks(KeplerianOrbitalElements elements,
      double meanMotionRadiansPerYear, AstronomicalClock clock, long absoluteTicks)
    {
      OrbitalPlaneState planeState = SolveOrbitalPlaneAtAbsoluteTicks(
          elements, meanMotionRadiansPerYear, clock, absoluteTicks);

      return OrientState(elements, planeState);
    }
  }
}