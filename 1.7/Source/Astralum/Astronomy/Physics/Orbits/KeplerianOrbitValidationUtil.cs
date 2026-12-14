using System;
using Astralum.Astronomy.Physics.Systems;
using Astralum.Astronomy.Physics.Systems.Reference;
using Astralum.Astronomy.Physics.Time;
using Astralum.Debugging;

namespace Astralum.Astronomy.Physics.Orbits;

public static class KeplerianOrbitValidationUtil
{
  public static void DebugValidateOrbitalElements()
  {
    int passed = 0;
    int failed = 0;

    void Report(bool success, string message)
    {
      if (success)
        passed++;
      else
        failed++;

      AstraLog.Message($"{(success ? "PASS" : "FAIL")} | " + message);
    }

    void Check(string name, double actual, double expected, double tolerance = 1e-12d)
    {
      double error = Math.Abs(actual - expected);
      double scale = Math.Max(Math.Abs(expected), 1d);

      double scaledError = error / scale;

      Report(
        !double.IsNaN(actual) &&
        !double.IsInfinity(actual) &&
        scaledError <= tolerance,
        $"{name} | " +
        $"Actual: {actual:G17} | " +
        $"Expected: {expected:G17} | " +
        $"Scaled error: {scaledError:E3}"
      );
    }

    void CheckRejected(string name, Action action)
    {
      bool rejected = false;

      try
      {
        action();
      }
      catch (ArgumentOutOfRangeException)
      {
        rejected = true;
      }

      Report(rejected, $"{name} | Invalid input rejected: {rejected}");
    }

    KeplerianOrbitalElements CreateOrbit(double a = 1d, double e = 0d, double i = 0d, double node = 0d,
      double periapsis = 0d, double anomaly = 0d)
    {
      return new KeplerianOrbitalElements(a, e, i, node, periapsis, anomaly);
    }

    // circular orbit geometry
    KeplerianOrbitalElements circular = CreateOrbit(a: 2d);

    Check("Circular semimajor axis", circular.SemiMajorAxisAU, 2d);
    Check("Circular semiminor axis", circular.SemiMinorAxisAU, 2d);
    Check("Circular periapsis", circular.PeriapsisDistanceAU, 2d);
    Check("Circular apoapsis", circular.ApoapsisDistanceAU, 2d);

    Report(circular.IsCircular, "Circular orbit classification");

    // elliptical orbit geometry
    KeplerianOrbitalElements elliptical = CreateOrbit(a: 4d, e: 0.5d);

    Check("Elliptical periapsis", elliptical.PeriapsisDistanceAU, 2d);
    Check("Elliptical apoapsis", elliptical.ApoapsisDistanceAU, 6d);
    Check("Elliptical semiminor axis", elliptical.SemiMinorAxisAU, Math.Sqrt(12d));
    Check("Elliptical semi-latus rectum", elliptical.SemiLatusRectumAU, 3d);

    Report(!elliptical.IsCircular, "Elliptical orbit classification");

    // angular normalization
    KeplerianOrbitalElements wrapped = CreateOrbit(node: -Math.PI / 2d, periapsis: 5d * Math.PI, anomaly: 4d * Math.PI);

    Check("Negative ascending node normalization", wrapped.LongitudeOfAscendingNodeRadians, 1.5d * Math.PI);
    Check("Argument of periapsis normalization", wrapped.ArgumentOfPeriapsisRadians, Math.PI);
    Check("Mean anomaly normalization", wrapped.MeanAnomalyAtEpochRadians, 0d);
    Check("Retrograde inclination", CreateOrbit(i: Math.PI).InclinationRadians, Math.PI);

    // derived orbital periods
    KeplerianOrbitalElements reference = CreateOrbit();
    double referencePeriod = KeplerianOrbitUtil.OrbitalPeriodYears(reference, 1d);

    Check("One AU solar orbital period", referencePeriod, 1d, 1e-4d);
    Check("Eight AU period scaling", KeplerianOrbitUtil.OrbitalPeriodYears(
      CreateOrbit(a: 8d), 1d), referencePeriod * Math.Sqrt(512d));
    Check("Four solar mass period scaling", KeplerianOrbitUtil.OrbitalPeriodYears
      (reference, 4d), referencePeriod / 2d);
    Check("Eccentricity-independent period", KeplerianOrbitUtil.OrbitalPeriodYears(
      CreateOrbit(e: 0.9d), 1d), referencePeriod);
    Check("Mean motion and period consistency", KeplerianOrbitUtil.MeanMotionRadiansPerYear(
      reference, 1d) * referencePeriod, AstronomicalConstants.TwoPi);
    Check("Gravitational parameter mass scaling", KeplerianOrbitUtil.GravitationalParameterAU(
      3d), AstronomicalConstants.SolarGravitationalParameterAU * 3d);

    // invalid orbital geometry
    CheckRejected("Zero semimajor axis", () => CreateOrbit(a: 0d));
    CheckRejected("Negative semimajor axis", () => CreateOrbit(a: -1d));
    CheckRejected("Infinite semimajor axis", () => CreateOrbit(a: double.PositiveInfinity));
    CheckRejected("Negative eccentricity", () => CreateOrbit(e: -0.1d));
    CheckRejected("Parabolic eccentricity", () => CreateOrbit(e: 1d));
    CheckRejected("Hyperbolic eccentricity", () => CreateOrbit(e: 1.5d));
    CheckRejected("NaN eccentricity", () => CreateOrbit(e: double.NaN));
    CheckRejected("Negative inclination", () => CreateOrbit(i: -0.1d));
    CheckRejected("Inclination greater than pi", () => CreateOrbit(i: Math.PI + 0.1d));
    CheckRejected("NaN ascending node", () => CreateOrbit(node: double.NaN));
    CheckRejected("Infinite argument of periapsis", () => CreateOrbit(periapsis: double.PositiveInfinity));
    CheckRejected("NaN mean anomaly", () => CreateOrbit(anomaly: double.NaN));

    // invalid orbital masses
    CheckRejected("Zero orbital mass", () => KeplerianOrbitUtil.OrbitalPeriodYears(
      reference, 0d));
    CheckRejected("Negative orbital mass", () => KeplerianOrbitUtil.OrbitalPeriodYears(
      reference, -1d));
    CheckRejected("NaN orbital mass", () => KeplerianOrbitUtil.OrbitalPeriodYears(
      reference, double.NaN));
    CheckRejected("Infinite orbital mass", () => KeplerianOrbitUtil.OrbitalPeriodYears(
      reference, double.PositiveInfinity));

    AstraLog.Message(
      $"KEPLERIAN ORBIT VALIDATION\n" +
      $"Tests: {passed + failed}\n" +
      $"Passed: {passed}\n" +
      $"Failed: {failed}"
    );
  }

  public static void DebugValidateOrbitalPhase()
  {
    int passed = 0;
    int failed = 0;

    const double tolerance = 1e-10;

    void Check(bool success, string name)
    {
      if (success)
      {
        passed++;
      }
      else
      {
        failed++;
        AstraLog.Error($"FAIL: {name}");
      }
    }

    // compare angular values across the zero / 2*pi boundary
    void CheckAngle(double actual, double expected, string name)
    {
      double difference = Math.Abs(Math.IEEERemainder(actual - expected, AstronomicalConstants.TwoPi));

      Check(actual >= 0d && actual < AstronomicalConstants.TwoPi && difference <= tolerance, name);
    }

    void CheckRejected<TException>(string name, Action action) where TException : Exception
    {
      try
      {
        action();
        Check(false, $"{name}: no exception thrown");
      }
      catch (TException)
      {
        Check(true, name);
      }
      catch (Exception exception)
      {
        Check(false, $"{name}: {exception.GetType().Name}");
      }
    }

    double twoPi = AstronomicalConstants.TwoPi;

    KeplerianOrbitalElements orbit = new(1d, 0.3d, 0d,
      0d, 0d, Math.PI / 4d);

    // use an exact one-year period for these phase tests
    double meanMotion = twoPi;

    double Anomaly(double elapsedYears)
    {
      return KeplerianOrbitUtil.MeanAnomalyAtPhysicalTime(orbit, meanMotion, elapsedYears);
    }

    // 1. shared angular normalization
    CheckAngle(KeplerianOrbitUtil.NormalizeAngleRadians(-Math.PI / 2d), 3d * Math.PI / 2d,
      "Negative angle normalization");
    Check(KeplerianOrbitUtil.NormalizeAngleRadians(twoPi) == 0d,
      "Complete revolution normalization");
    Check(BitConverter.DoubleToInt64Bits(KeplerianOrbitUtil.NormalizeAngleRadians(-0d)) == 0L,
      "Canonical positive zero");

    // 2. mean anomaly progression
    CheckAngle(Anomaly(0d), Math.PI / 4d, "Mean anomaly at epoch");
    CheckAngle(Anomaly(0.25d), 3d * Math.PI / 4d, "Quarter-period progression");
    CheckAngle(Anomaly(0.5d), 5d * Math.PI / 4d, "Half-period progression");
    CheckAngle(Anomaly(1d), Math.PI / 4d, "Full-period recurrence");
    CheckAngle(Anomaly(-0.25d), 7d * Math.PI / 4d, "Negative elapsed time");
    CheckAngle(Anomaly(1_000_000.25d), Anomaly(0.25d), "Large positive elapsed time");
    CheckAngle(Anomaly(-1_000_000.25d), Anomaly(-0.25d), "Large negative elapsed time");

    // 3. normalized orbital phase
    Check(Math.Abs(KeplerianOrbitUtil.OrbitalPhase01(Math.PI / 2d) - 0.25d) <= tolerance,
      "Quarter orbital phase");
    Check(Math.Abs(KeplerianOrbitUtil.OrbitalPhase01(-Math.PI / 2d) - 0.75d) <= tolerance,
      "Negative orbital phase normalization");

    // 4. integration with the astronomical clock
    foreach (PhysicalStellarSystem system in ReferenceStellarSystems.CreateAll())
    {
      long epoch = system.Epoch.AbsoluteTicks;
      long nextYear = epoch + AstronomicalCalendar.TicksPerYear;
      long quarterYear = epoch + AstronomicalCalendar.TicksPerYear / 4L;

      double PlanetAnomaly(long ticks)
      {
        return KeplerianOrbitUtil.MeanAnomalyAtAbsoluteTicks(
          system.Planet.Orbit,
          system.Planet.MeanMotionRadiansPerYear,
          system.Clock,
          ticks);
      }

      double initial = system.Planet.Orbit.MeanAnomalyAtEpochRadians;

      CheckAngle(PlanetAnomaly(nextYear),
        initial, $"{system.Configuration}: planetary annual recurrence");
      CheckAngle(PlanetAnomaly(quarterYear),
        initial + Math.PI / 2d, $"{system.Configuration}: planetary quarter-year phase");
    }

    // 5. independent binary phase and deterministic evaluation
    PhysicalStellarSystem triple = ReferenceStellarSystems.Create(StellarSystemConfiguration.TripleCircumbinary);
    StellarBinaryNode inner = triple.FindBinary("node_ab");

    long observationTicks = triple.Epoch.AbsoluteTicks + 900_000L;
    double elapsed = triple.Clock.ElapsedPhysicalYearsAt(observationTicks);

    double BinaryAnomaly(long ticks)
    {
      return KeplerianOrbitUtil.MeanAnomalyAtAbsoluteTicks(
        inner.RelativeOrbit,
        inner.MeanMotionRadiansPerYear,
        triple.Clock,
        ticks);
    }

    double first = BinaryAnomaly(observationTicks);

    CheckAngle(first, inner.RelativeOrbit.MeanAnomalyAtEpochRadians + inner.MeanMotionRadiansPerYear * elapsed,
      "Binary phase uses shared physical time");

    BinaryAnomaly(observationTicks + 100_000L);
    BinaryAnomaly(observationTicks - 200_000L);

    Check(first == BinaryAnomaly(observationTicks), "Orbital phase is independent of query order");

    // 6. invalid inputs at the new calculation boundary
    CheckRejected<ArgumentOutOfRangeException>("Non-finite angle rejected", () =>
      KeplerianOrbitUtil.NormalizeAngleRadians(double.NaN));

    CheckRejected<ArgumentOutOfRangeException>("Zero mean motion rejected", () =>
      KeplerianOrbitUtil.MeanAnomalyAtPhysicalTime(orbit, 0d, 1d));

    CheckRejected<ArgumentOutOfRangeException>("Non-finite elapsed time rejected", () =>
      Anomaly(double.PositiveInfinity));

    string summary =
      "ORBITAL PHASE VALIDATION\n" +
      $"Tests: {passed + failed}\n" +
      $"Passed: {passed}\n" +
      $"Failed: {failed}";

    if (failed == 0)
      AstraLog.Message(summary);
    else
      AstraLog.Error(summary);
  }

  public static void DebugValidateKeplerSolver()
  {
    int passed = 0;
    int failed = 0;

    const double angularTolerance = 1e-11;
    const double residualTolerance = 1e-12;

    double twoPi = AstronomicalConstants.TwoPi;

    void Check(bool success, string name)
    {
      if (success)
      {
        passed++;
      }
      else
      {
        failed++;
        AstraLog.Error($"FAIL: {name}");
      }
    }

    void CheckAngle(double actual, double expected, string name)
    {
      double difference = Math.Abs(Math.IEEERemainder(actual - expected, twoPi));

      Check(actual >= 0d && actual < twoPi && difference <= angularTolerance, name);
    }

    void CheckRejected<TException>(string name, Action action) where TException : Exception
    {
      try
      {
        action();
        Check(false, $"{name}: no exception thrown");
      }
      catch (TException)
      {
        Check(true, name);
      }
      catch (Exception exception)
      {
        Check(false, $"{name}: {exception.GetType().Name}");
      }
    }

    double Solve(double m, double e)
    {
      return KeplerianOrbitSolver.SolveEccentricAnomaly(m, e);
    }

    // 1. exact analytical solutions
    Check(Solve(1.23456789d, 0d) == 1.23456789d, "Circular orbit");
    Check(Solve(0d, 0.999999d) == 0d, "Exact periapsis");
    Check(Solve(Math.PI, 0.999999d) == Math.PI, "Exact apoapsis");
    Check(Solve(twoPi, 0.8d) == 0d, "Full revolution normalization");
    CheckAngle(Solve(-Math.PI / 2d, 0d), 3d * Math.PI / 2d, "Negative mean anomaly");

    // 2. construct known solutions using Kepler's equation
    void CheckKnownSolution(double expectedE, double eccentricity, string name)
    {
      double m = expectedE - eccentricity * Math.Sin(expectedE);
      CheckAngle(Solve(m, eccentricity), expectedE, name);
    }

    CheckKnownSolution(1d, 0.1d, "Low eccentricity solution");
    CheckKnownSolution(2d, 0.5d, "Moderate eccentricity solution");
    CheckKnownSolution(0.5d, 0.95d, "High eccentricity solution");
    CheckKnownSolution(5d, 0.8d, "Reflected upper-half solution");
    CheckKnownSolution(0.01d, 0.999999d, "High eccentricity near periapsis");

    // 3. symmetry and deterministic evaluation
    double first = Solve(0.75d, 0.9d);

    CheckAngle(Solve(twoPi - 0.75d, 0.9d), twoPi - first, "Orbital reflection symmetry");
    CheckAngle(Solve(0.75d + 10d * twoPi, 0.9d), first, "Periodic mean anomaly");

    Solve(2.5d, 0.1d);
    Solve(0.0001d, 0.999999d);

    Check(Solve(0.75d, 0.9d) == first, "Deterministic evaluation");

    // 4. Near-parabolic numerical conditioning.
    // construct M using a cancellation-resistant expansion so the test input itself retains sufficient precision
    double extremeEccentricity = 1d - 1e-15;
    double expectedExtremeE = 1e-5;
    double x2 = expectedExtremeE * expectedExtremeE;

    double extremeM =
      (1d - extremeEccentricity) * expectedExtremeE +
      extremeEccentricity * expectedExtremeE * x2 *
      (1d / 6d - x2 / 120d + x2 * x2 / 5040d);

    double actualExtremeE = Solve(extremeM, extremeEccentricity);

    Check(Math.Abs(actualExtremeE - expectedExtremeE) <= 1e-12, "Near-parabolic orbit with tiny mean anomaly");

    // 5. a compact numerical sweep
    double[] eccentricities =
    [
      0d,
      0.01d,
      0.1d,
      0.3d,
      0.5d,
      0.8d,
      0.95d,
      0.99d,
      0.999d,
      0.999999d,
      1d - 1e-15
    ];

    double[] boundaryAnomalies =
    [
      1e-15,
      1e-12,
      1e-9,
      1e-6,
      1e-3,
      Math.PI - 1e-9,
      Math.PI + 1e-9,
      twoPi - 1e-6,
      twoPi - 1e-9,
      twoPi - 1e-12
    ];

    int samples = 0;
    int invalidSamples = 0;
    double maxResidual = 0d;
    string firstFailure = null;

    void EvaluateSample(double m, double e)
    {
      samples++;

      try
      {
        double result = Solve(m, e);
        double residual = Math.Abs(result - e * Math.Sin(result) - m);

        maxResidual = Math.Max(maxResidual, residual);

        if (result >= 0d && result < twoPi && residual <= residualTolerance)
          return;

        invalidSamples++;

        firstFailure ??= $"M={m:G17}, e={e:G17}, " + $"E={result:G17}, residual={residual:G17}";
      }
      catch (ArithmeticException exception)
      {
        invalidSamples++;

        firstFailure ??= $"M={m:G17}, e={e:G17}: {exception.Message}";
      }
    }

    foreach (double e in eccentricities)
    {
      for (int i = 0; i < 360; i++)
      {
        double m = i / 360d * twoPi;
        EvaluateSample(m, e);
      }

      foreach (double m in boundaryAnomalies)
        EvaluateSample(m, e);
    }

    Check(invalidSamples == 0, $"Numerical sweep: {invalidSamples} invalid samples. " + firstFailure);

    // 6. invalid solver inputs
    CheckRejected<ArgumentOutOfRangeException>("Negative eccentricity rejected", () => Solve(1d, -0.1d));
    CheckRejected<ArgumentOutOfRangeException>("Parabolic eccentricity rejected", () => Solve(1d, 1d));
    CheckRejected<ArgumentOutOfRangeException>("Hyperbolic eccentricity rejected", () => Solve(1d, 1.5d));
    CheckRejected<ArgumentOutOfRangeException>("Non-finite eccentricity rejected", () => Solve(1d, double.NaN));
    CheckRejected<ArgumentOutOfRangeException>("Non-finite mean anomaly rejected",
      () => Solve(double.PositiveInfinity, 0.5d));

    string summary =
      "KEPLER EQUATION SOLVER VALIDATION\n" +
      $"Tests: {passed + failed}\n" +
      $"Passed: {passed}\n" +
      $"Failed: {failed}\n" +
      $"Numerical samples: {samples}\n" +
      $"Invalid samples: {invalidSamples}\n" +
      $"Maximum equation residual: {maxResidual:E6} rad";

    if (failed == 0)
      AstraLog.Message(summary);
    else
      AstraLog.Error(summary);
  }

  public static void DebugValidateOrbitalPlane()
  {
    int passed = 0;
    int failed = 0;

    const double tolerance = 1e-10;

    double twoPi = AstronomicalConstants.TwoPi;

    void Check(bool success, string name)
    {
      if (success)
      {
        passed++;
      }
      else
      {
        failed++;
        AstraLog.Error($"FAIL: {name}");
      }
    }

    bool Near(
      double actual,
      double expected,
      double relativeTolerance = tolerance)
    {
      return Math.Abs(actual - expected) <=
             relativeTolerance *
             Math.Max(1d, Math.Abs(expected));
    }

    bool VectorNear(
      AstronomicalVector3 actual,
      AstronomicalVector3 expected,
      double relativeTolerance = tolerance)
    {
      return (actual - expected).Magnitude <=
             relativeTolerance *
             Math.Max(1d, expected.Magnitude);
    }

    bool AngleNear(double actual, double expected)
    {
      return Math.Abs(
               Math.IEEERemainder(actual - expected, twoPi))
             <= tolerance;
    }

    // 1. Circular orbit with an exact one-year period.

    KeplerianOrbitalElements circular = new(
      1d, 0d, 0d, 0d, 0d, 0d);

    OrbitalPlaneState Circular(double m)
    {
      return KeplerianOrbitSolver.SolveOrbitalPlane(
        circular, twoPi, m);
    }

    OrbitalPlaneState c0 = Circular(0d);

    Check(
      VectorNear(
        c0.PositionAU,
        new AstronomicalVector3(1d, 0d, 0d)),
      "Circular orbit: initial position");

    Check(
      VectorNear(
        c0.VelocityAUPerYear,
        new AstronomicalVector3(0d, 0d, twoPi)),
      "Circular orbit: initial velocity");

    OrbitalPlaneState c90 = Circular(Math.PI / 2d);

    Check(
      VectorNear(
        c90.PositionAU,
        new AstronomicalVector3(0d, 0d, 1d)),
      "Circular orbit: quarter-period position");

    Check(
      VectorNear(
        c90.VelocityAUPerYear,
        new AstronomicalVector3(-twoPi, 0d, 0d)),
      "Circular orbit: quarter-period velocity");

    Check(
      Near(c90.RadiusAU, 1d) &&
      Near(c90.SpeedAUPerYear, twoPi),
      "Circular orbit: constant radius and speed");

    Check(
      AngleNear(
        c90.MeanAnomalyRadians,
        c90.EccentricAnomalyRadians) &&
      AngleNear(
        c90.MeanAnomalyRadians,
        c90.TrueAnomalyRadians),
      "Circular orbit: anomaly equivalence");

    // 2. Elliptical orbit.

    KeplerianOrbitalElements elliptical = new(
      2d, 0.6d, 0d, 0d, 0d, 0d);

    const double massSolar = 1.5d;

    double n =
      KeplerianOrbitUtil.MeanMotionRadiansPerYear(
        elliptical, massSolar);

    double mu =
      KeplerianOrbitUtil.GravitationalParameterAU(
        massSolar);

    OrbitalPlaneState Elliptical(double m)
    {
      return KeplerianOrbitSolver.SolveOrbitalPlane(
        elliptical, n, m);
    }

    OrbitalPlaneState periapsis = Elliptical(0d);
    OrbitalPlaneState apoapsis = Elliptical(Math.PI);

    Check(
      Near(
        periapsis.RadiusAU,
        elliptical.PeriapsisDistanceAU) &&
      VectorNear(
        periapsis.PositionAU,
        new AstronomicalVector3(0.8d, 0d, 0d)),
      "Elliptical orbit: periapsis");

    Check(
      Near(
        apoapsis.RadiusAU,
        elliptical.ApoapsisDistanceAU) &&
      VectorNear(
        apoapsis.PositionAU,
        new AstronomicalVector3(-3.2d, 0d, 0d)),
      "Elliptical orbit: apoapsis");

    Check(
      Near(
        periapsis.SpeedAUPerYear /
        apoapsis.SpeedAUPerYear,
        4d),
      "Elliptical orbit: apsidal speed ratio");

    Check(
      Near(
        AstronomicalVector3.Dot(
          periapsis.PositionAU,
          periapsis.VelocityAUPerYear),
        0d) &&
      Near(
        AstronomicalVector3.Dot(
          apoapsis.PositionAU,
          apoapsis.VelocityAUPerYear),
        0d),
      "Elliptical orbit: tangential apsidal velocities");

    // Construct a known eccentric anomaly of pi/2.
    double expectedE = Math.PI / 2d;

    OrbitalPlaneState intermediate =
      Elliptical(expectedE - elliptical.Eccentricity);

    Check(
      VectorNear(
        intermediate.PositionAU,
        new AstronomicalVector3(-1.2d, 0d, 1.6d)),
      "Elliptical orbit: known intermediate position");

    Check(
      VectorNear(
        intermediate.VelocityAUPerYear,
        new AstronomicalVector3(-2d * n, 0d, 0d)),
      "Elliptical orbit: known intermediate velocity");

    Check(
      AngleNear(
        intermediate.TrueAnomalyRadians,
        Math.Atan2(1.6d, -1.2d)),
      "Elliptical orbit: true anomaly quadrant");

    // 3. Physical invariants across complete orbits.

    double[] eccentricities =
    [
      0d,
      0.3d,
      0.6d,
      0.9d,
      0.99d,
      0.999999d
    ];

    int samples = 0;

    double maxRadiusError = 0d;
    double maxSpeedError = 0d;
    double maxEnergyError = 0d;
    double maxMomentumError = 0d;

    bool planeValid = true;
    bool boundsValid = true;
    bool anomaliesValid = true;

    foreach (double e in eccentricities)
    {
      KeplerianOrbitalElements orbit = new(
        2d, e, 0d, 0d, 0d, 0d);

      double expectedEnergy =
        -mu / (2d * orbit.SemiMajorAxisAU);

      double expectedMomentum =
        Math.Sqrt(
          mu * orbit.SemiMajorAxisAU *
          (1d - e) * (1d + e));

      for (int i = 0; i < 360; i++)
      {
        double m = i / 360d * twoPi;

        OrbitalPlaneState state =
          KeplerianOrbitSolver.SolveOrbitalPlane(
            orbit, n, m);

        samples++;

        double radius = state.RadiusAU;
        double speed = state.SpeedAUPerYear;

        double expectedSpeed = Math.Sqrt(
          mu * (2d / radius -
                1d / orbit.SemiMajorAxisAU));

        double energy =
          state.VelocityAUPerYear.SqrMagnitude * 0.5d -
          mu / radius;

        AstronomicalVector3 momentum =
          AstronomicalVector3.Cross(
            state.PositionAU,
            state.VelocityAUPerYear);

        maxRadiusError = Math.Max(
          maxRadiusError,
          Math.Abs(
            state.PositionAU.Magnitude - radius) /
          radius);

        maxSpeedError = Math.Max(
          maxSpeedError,
          Math.Abs(speed - expectedSpeed) /
          expectedSpeed);

        maxEnergyError = Math.Max(
          maxEnergyError,
          Math.Abs(energy - expectedEnergy) /
          Math.Abs(expectedEnergy));

        maxMomentumError = Math.Max(
          maxMomentumError,
          Math.Abs(
            momentum.Magnitude - expectedMomentum) /
          expectedMomentum);

        planeValid &=
          state.PositionAU.Y == 0d &&
          state.VelocityAUPerYear.Y == 0d &&
          momentum.Y < 0d;

        boundsValid &=
          radius >= orbit.PeriapsisDistanceAU *
          (1d - tolerance) &&
          radius <= orbit.ApoapsisDistanceAU *
          (1d + tolerance);

        anomaliesValid &=
          state.MeanAnomalyRadians >= 0d &&
          state.MeanAnomalyRadians < twoPi &&
          state.EccentricAnomalyRadians >= 0d &&
          state.EccentricAnomalyRadians < twoPi &&
          state.TrueAnomalyRadians >= 0d &&
          state.TrueAnomalyRadians < twoPi;
      }
    }

    Check(
      maxRadiusError <= 1e-10,
      $"Position/radius consistency: {maxRadiusError:E6}");

    Check(
      maxSpeedError <= 1e-9,
      $"Vis-viva consistency: {maxSpeedError:E6}");

    // Energy is especially cancellation-sensitive near
    // periapsis for extremely eccentric orbits.
    Check(
      maxEnergyError <= 1e-8,
      $"Specific energy conservation: {maxEnergyError:E6}");

    Check(
      maxMomentumError <= 1e-9,
      $"Angular momentum conservation: {maxMomentumError:E6}");

    Check(
      planeValid,
      "Orbital-plane and motion direction consistency");

    Check(
      boundsValid,
      "Periapsis and apoapsis distance bounds");

    Check(
      anomaliesValid,
      "Canonical anomaly ranges");

    // 4. Velocity as the time derivative of position.

    const double time = 0.37d;
    const double dt = 1e-6;

    OrbitalPlaneState StateAt(double years)
    {
      return KeplerianOrbitSolver
        .SolveOrbitalPlaneAtPhysicalTime(
          elliptical, n, years);
    }

    AstronomicalVector3 numericalVelocity =
      (StateAt(time + dt).PositionAU -
       StateAt(time - dt).PositionAU) /
      (2d * dt);

    Check(
      VectorNear(
        StateAt(time).VelocityAUPerYear,
        numericalVelocity,
        1e-7),
      "Velocity agrees with position derivative");

    // 5. Time recurrence and deterministic evaluation.

    double period = twoPi / n;

    OrbitalPlaneState first = StateAt(time);
    OrbitalPlaneState repeated = StateAt(time + period);

    Check(
      VectorNear(first.PositionAU, repeated.PositionAU) &&
      VectorNear(
        first.VelocityAUPerYear,
        repeated.VelocityAUPerYear),
      "Physical orbital-period recurrence");

    OrbitalPlaneState previous = StateAt(time - period);

    Check(
      VectorNear(first.PositionAU, previous.PositionAU) &&
      VectorNear(
        first.VelocityAUPerYear,
        previous.VelocityAUPerYear),
      "Negative elapsed-time recurrence");

    StateAt(time + 100d);
    StateAt(time - 100d);

    OrbitalPlaneState deterministic = StateAt(time);

    Check(
      (first.PositionAU -
       deterministic.PositionAU).SqrMagnitude == 0d &&
      (first.VelocityAUPerYear -
       deterministic.VelocityAUPerYear).SqrMagnitude == 0d,
      "Deterministic orbital-state evaluation");

    // 6. Astronomical clock integration.

    PhysicalStellarSystem system =
      ReferenceStellarSystems.Create(
        StellarSystemConfiguration.TripleCircumbinary);

    long ticks =
      system.Epoch.AbsoluteTicks +
      AstronomicalCalendar.TicksPerYear / 4L;

    OrbitalPlaneState tickState =
      KeplerianOrbitSolver.SolveOrbitalPlaneAtAbsoluteTicks(
        system.Planet.Orbit,
        system.Planet.MeanMotionRadiansPerYear,
        system.Clock,
        ticks);

    OrbitalPlaneState physicalState =
      KeplerianOrbitSolver.SolveOrbitalPlaneAtPhysicalTime(
        system.Planet.Orbit,
        system.Planet.MeanMotionRadiansPerYear,
        system.Clock.ElapsedPhysicalYearsAt(ticks));

    Check(
      VectorNear(
        tickState.PositionAU,
        physicalState.PositionAU) &&
      VectorNear(
        tickState.VelocityAUPerYear,
        physicalState.VelocityAUPerYear),
      "Absolute-tick and physical-time equivalence");

    string summary =
      "ORBITAL PLANE STATE VALIDATION\n" +
      $"Tests: {passed + failed}\n" +
      $"Passed: {passed}\n" +
      $"Failed: {failed}\n" +
      $"Physical samples: {samples}\n" +
      $"Maximum relative radius error: {maxRadiusError:E6}\n" +
      $"Maximum relative speed error: {maxSpeedError:E6}\n" +
      $"Maximum relative energy error: {maxEnergyError:E6}\n" +
      $"Maximum relative momentum error: {maxMomentumError:E6}";

    if (failed == 0)
      AstraLog.Message(summary);
    else
      AstraLog.Error(summary);
  }


  public static void DebugValidateOrbitalOrientation()
  {
    int passed = 0;
    int failed = 0;

    const double tolerance = 1e-12;

    double twoPi = AstronomicalConstants.TwoPi;

    void Check(bool success, string name)
    {
      if (success)
      {
        passed++;
      }
      else
      {
        failed++;
        AstraLog.Error($"FAIL: {name}");
      }
    }

    bool VectorNear(
      AstronomicalVector3 actual,
      AstronomicalVector3 expected,
      double relativeTolerance = tolerance)
    {
      return (actual - expected).Magnitude <=
             relativeTolerance *
             Math.Max(1d, expected.Magnitude);
    }

    KeplerianOrbitalElements CreateOrbit(
      double inclination,
      double ascendingNode,
      double periapsis,
      double eccentricity = 0d)
    {
      return new KeplerianOrbitalElements(
        1d,
        eccentricity,
        inclination,
        ascendingNode,
        periapsis,
        0d);
    }

    KeplerianOrbitalState Solve(
      double inclination,
      double ascendingNode,
      double periapsis,
      double meanAnomaly)
    {
      return KeplerianOrbitSolver.Solve(
        CreateOrbit(
          inclination,
          ascendingNode,
          periapsis),
        twoPi,
        meanAnomaly);
    }

    double halfPi = Math.PI / 2d;

    // 1. Known analytical orientations.

    KeplerianOrbitalState identity =
      Solve(0d, 0d, 0d, 0d);

    Check(
      VectorNear(
        identity.PositionAU,
        AstronomicalVector3.Right) &&
      VectorNear(
        identity.VelocityAUPerYear,
        AstronomicalVector3.Forward * twoPi),
      "Identity orientation");

    Check(
      VectorNear(
        Solve(0d, halfPi, 0d, 0d).PositionAU,
        AstronomicalVector3.Forward),
      "Ascending node rotated 90 degrees");

    Check(
      VectorNear(
        Solve(0d, 0d, halfPi, 0d).PositionAU,
        AstronomicalVector3.Forward),
      "Periapsis rotated 90 degrees");

    KeplerianOrbitalState polar =
      Solve(halfPi, 0d, 0d, halfPi);

    Check(
      VectorNear(
        polar.PositionAU,
        AstronomicalVector3.Up),
      "Polar orbit quarter-period position");

    Check(
      VectorNear(
        polar.VelocityAUPerYear,
        AstronomicalVector3.Right * -twoPi),
      "Polar orbit quarter-period velocity");

    KeplerianOrbitalState retrograde =
      Solve(Math.PI, 0d, 0d, halfPi);

    Check(
      VectorNear(
        retrograde.PositionAU,
        -AstronomicalVector3.Forward),
      "Retrograde quarter-period position");

    Check(
      VectorNear(
        Solve(Math.PI, 0d, 0d, 0d)
          .VelocityAUPerYear,
        AstronomicalVector3.Forward * -twoPi),
      "Retrograde initial velocity");

    KeplerianOrbitalState rotatedPolar =
      Solve(halfPi, halfPi, 0d, 0d);

    Check(
      VectorNear(
        rotatedPolar.PositionAU,
        AstronomicalVector3.Forward) &&
      VectorNear(
        rotatedPolar.VelocityAUPerYear,
        AstronomicalVector3.Up * twoPi),
      "Combined polar and ascending-node orientation");

    // 2. Ascending and descending node crossings.

    double inclination = Math.PI / 3d;
    double ascendingNode = Math.PI / 4d;
    double periapsis = Math.PI / 6d;

    KeplerianOrbitalElements inclined =
      CreateOrbit(
        inclination,
        ascendingNode,
        periapsis);

    // For a circular orbit, true anomaly equals
    // mean anomaly. Argument of latitude is zero
    // at the ascending node.

    KeplerianOrbitalState ascending =
      KeplerianOrbitSolver.Solve(
        inclined,
        twoPi,
        -periapsis);

    KeplerianOrbitalState descending =
      KeplerianOrbitSolver.Solve(
        inclined,
        twoPi,
        Math.PI - periapsis);

    AstronomicalVector3 nodeDirection = new(
      Math.Cos(ascendingNode),
      0d,
      Math.Sin(ascendingNode));

    Check(
      VectorNear(
        ascending.PositionAU,
        nodeDirection) &&
      ascending.VelocityAUPerYear.Y > 0d,
      "Ascending node crosses toward positive Y");

    Check(
      VectorNear(
        descending.PositionAU,
        -nodeDirection) &&
      descending.VelocityAUPerYear.Y < 0d,
      "Descending node crosses toward negative Y");

    // 3. Numerical orientation sweep.

    double[] inclinations =
    [
      0d,
      Math.PI / 12d,
      Math.PI / 4d,
      Math.PI / 2d,
      3d * Math.PI / 4d,
      11d * Math.PI / 12d,
      Math.PI
    ];

    const double eccentricity = 0.7d;
    const double massSolar = 1.5d;

    double mu =
      KeplerianOrbitUtil.GravitationalParameterAU(
        massSolar);

    int orientations = 0;
    int samples = 0;

    double maxBasisLengthError = 0d;
    double maxOrthogonalityError = 0d;
    double maxPositionError = 0d;
    double maxSpeedError = 0d;
    double maxDotProductError = 0d;
    double maxMomentumError = 0d;
    double maxEnergyError = 0d;
    double maxNormalError = 0d;

    foreach (double i in inclinations)
    {
      for (int nodeIndex = 0; nodeIndex < 8; nodeIndex++)
      {
        double o = nodeIndex / 8d * twoPi;

        for (int periIndex = 0; periIndex < 8; periIndex++)
        {
          double w = periIndex / 8d * twoPi;

          KeplerianOrbitalElements elements =
            CreateOrbit(i, o, w, eccentricity);

          OrbitalOrientation orientation =
            new(elements);

          orientations++;

          AstronomicalVector3 u =
            orientation.PeriapsisDirection;

          AstronomicalVector3 v =
            orientation.TransverseDirection;

          AstronomicalVector3 expectedNormal = new(
            -Math.Sin(o) * Math.Sin(i),
            -Math.Cos(i),
            Math.Cos(o) * Math.Sin(i));

          maxBasisLengthError = Math.Max(
            maxBasisLengthError,
            Math.Max(
              Math.Abs(u.Magnitude - 1d),
              Math.Abs(v.Magnitude - 1d)));

          maxOrthogonalityError = Math.Max(
            maxOrthogonalityError,
            Math.Abs(AstronomicalVector3.Dot(u, v)));

          maxNormalError = Math.Max(
            maxNormalError,
            (orientation.AngularMomentumDirection -
             expectedNormal).Magnitude);

          double n =
            KeplerianOrbitUtil.MeanMotionRadiansPerYear(
              elements, massSolar);

          for (int phaseIndex = 0;
               phaseIndex < 12;
               phaseIndex++)
          {
            double m = phaseIndex / 12d * twoPi;

            KeplerianOrbitalState state =
              KeplerianOrbitSolver.Solve(
                elements, n, m);

            OrbitalPlaneState plane =
              state.PlaneState;

            samples++;

            double planeRadius =
              plane.PositionAU.Magnitude;

            double orientedRadius =
              state.PositionAU.Magnitude;

            double planeSpeed =
              plane.SpeedAUPerYear;

            double orientedSpeed =
              state.SpeedAUPerYear;

            maxPositionError = Math.Max(
              maxPositionError,
              Math.Abs(orientedRadius - planeRadius) /
              planeRadius);

            maxSpeedError = Math.Max(
              maxSpeedError,
              Math.Abs(orientedSpeed - planeSpeed) /
              planeSpeed);

            double planeDot =
              AstronomicalVector3.Dot(
                plane.PositionAU,
                plane.VelocityAUPerYear);

            double orientedDot =
              AstronomicalVector3.Dot(
                state.PositionAU,
                state.VelocityAUPerYear);

            maxDotProductError = Math.Max(
              maxDotProductError,
              Math.Abs(orientedDot - planeDot) /
              (planeRadius * planeSpeed));

            double planeMomentum =
              AstronomicalVector3.Cross(
                plane.PositionAU,
                plane.VelocityAUPerYear).Magnitude;

            AstronomicalVector3 orientedMomentum =
              AstronomicalVector3.Cross(
                state.PositionAU,
                state.VelocityAUPerYear);

            AstronomicalVector3 expectedMomentum =
              expectedNormal * planeMomentum;

            maxMomentumError = Math.Max(
              maxMomentumError,
              (orientedMomentum -
               expectedMomentum).Magnitude /
              planeMomentum);

            double planeEnergy =
              plane.VelocityAUPerYear.SqrMagnitude *
              0.5d - mu / planeRadius;

            double orientedEnergy =
              state.VelocityAUPerYear.SqrMagnitude *
              0.5d - mu / orientedRadius;

            maxEnergyError = Math.Max(
              maxEnergyError,
              Math.Abs(orientedEnergy - planeEnergy) /
              Math.Abs(planeEnergy));
          }
        }
      }
    }

    Check(
      maxBasisLengthError <= tolerance,
      $"Unit basis vectors: {maxBasisLengthError:E6}");

    Check(
      maxOrthogonalityError <= tolerance,
      $"Basis orthogonality: {maxOrthogonalityError:E6}");

    Check(
      maxNormalError <= tolerance,
      $"Orbital normal direction: {maxNormalError:E6}");

    Check(
      maxPositionError <= tolerance,
      $"Position magnitude preservation: " +
      $"{maxPositionError:E6}");

    Check(
      maxSpeedError <= tolerance,
      $"Velocity magnitude preservation: " +
      $"{maxSpeedError:E6}");

    Check(
      maxDotProductError <= tolerance,
      $"Position/velocity dot product preservation: " +
      $"{maxDotProductError:E6}");

    Check(
      maxMomentumError <= tolerance,
      $"Angular momentum transformation: " +
      $"{maxMomentumError:E6}");

    Check(
      maxEnergyError <= tolerance,
      $"Orbital energy preservation: {maxEnergyError:E6}");

    // 4. Physical velocity in the oriented frame.

    KeplerianOrbitalElements timedOrbit = new(
      1.7d,
      0.65d,
      1.2d,
      2.1d,
      0.7d,
      0.3d);

    double timedMotion =
      KeplerianOrbitUtil.MeanMotionRadiansPerYear(
        timedOrbit, massSolar);

    const double time = 0.37d;
    const double dt = 1e-6;

    KeplerianOrbitalState StateAt(double years)
    {
      return KeplerianOrbitSolver.SolveAtPhysicalTime(
        timedOrbit,
        timedMotion,
        years);
    }

    KeplerianOrbitalState first = StateAt(time);

    AstronomicalVector3 numericalVelocity =
      (StateAt(time + dt).PositionAU -
       StateAt(time - dt).PositionAU) /
      (2d * dt);

    Check(
      VectorNear(
        first.VelocityAUPerYear,
        numericalVelocity,
        1e-7),
      "Oriented velocity agrees with position derivative");

    // 5. Absolute-tick integration and determinism.

    AstronomicalEpoch epoch = new(100_000L);

    AstronomicalClock clock = new(
      epoch,
      twoPi / timedMotion);

    long ticks =
      epoch.AbsoluteTicks +
      AstronomicalCalendar.TicksPerYear / 4L;

    KeplerianOrbitalState tickState =
      KeplerianOrbitSolver.SolveAtAbsoluteTicks(
        timedOrbit,
        timedMotion,
        clock,
        ticks);

    KeplerianOrbitalState physicalState =
      StateAt(clock.ElapsedPhysicalYearsAt(ticks));

    Check(
      VectorNear(
        tickState.PositionAU,
        physicalState.PositionAU) &&
      VectorNear(
        tickState.VelocityAUPerYear,
        physicalState.VelocityAUPerYear),
      "Oriented absolute-tick integration");

    StateAt(time + 100d);
    StateAt(time - 100d);

    KeplerianOrbitalState repeated = StateAt(time);

    Check(
      (first.PositionAU -
       repeated.PositionAU).SqrMagnitude == 0d &&
      (first.VelocityAUPerYear -
       repeated.VelocityAUPerYear).SqrMagnitude == 0d,
      "Deterministic oriented state evaluation");

    string summary =
      "ORBITAL ORIENTATION VALIDATION\n" +
      $"Tests: {passed + failed}\n" +
      $"Passed: {passed}\n" +
      $"Failed: {failed}\n" +
      $"Orbital orientations: {orientations}\n" +
      $"Physical samples: {samples}\n" +
      $"Maximum basis length error: " +
      $"{maxBasisLengthError:E6}\n" +
      $"Maximum orthogonality error: " +
      $"{maxOrthogonalityError:E6}\n" +
      $"Maximum orbital normal error: " +
      $"{maxNormalError:E6}\n" +
      $"Maximum relative position error: " +
      $"{maxPositionError:E6}\n" +
      $"Maximum relative speed error: " +
      $"{maxSpeedError:E6}\n" +
      $"Maximum normalized dot product error: " +
      $"{maxDotProductError:E6}\n" +
      $"Maximum relative momentum error: " +
      $"{maxMomentumError:E6}\n" +
      $"Maximum relative energy error: " +
      $"{maxEnergyError:E6}";

    if (failed == 0)
      AstraLog.Message(summary);
    else
      AstraLog.Error(summary);
  }
}