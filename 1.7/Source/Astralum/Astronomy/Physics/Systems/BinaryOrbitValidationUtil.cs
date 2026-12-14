using System;
using Astralum.Astronomy.Physics.Orbits;
using Astralum.Astronomy.Physics.Time;
using Astralum.Debugging;

namespace Astralum.Astronomy.Physics.Systems
{
  public static class BinaryOrbitValidationUtil
  {
    public static void DebugValidateBinaryOrbits()
    {
      int passed = 0;
      int failed = 0;

      const double tolerance = 1e-12;

      double twoPi = AstronomicalConstants.TwoPi;

      void Check(bool success, string name)
      {
        if (success)
          passed++;
        else
        {
          failed++;
          AstraLog.Error($"FAIL: {name}");
        }
      }

      bool VectorNear(
        AstronomicalVector3 actual,
        AstronomicalVector3 expected,
        double limit = tolerance)
      {
        return (actual - expected).Magnitude <=
          limit * Math.Max(1d, expected.Magnitude);
      }

      StellarBinaryNode CreateBinary(
        double primaryMass,
        double secondaryMass,
        double semiMajorAxis = 4d,
        double eccentricity = 0d,
        double inclination = 0d,
        double ascendingNode = 0d,
        double periapsis = 0d,
        double initialPhase = 0d)
      {
        return new StellarBinaryNode(
          "node_ab",
          new StellarBodyNode(
            "node_a", "star_a", primaryMass),
          new StellarBodyNode(
            "node_b", "star_b", secondaryMass),
          new KeplerianOrbitalElements(
            semiMajorAxis,
            eccentricity,
            inclination,
            ascendingNode,
            periapsis,
            initialPhase));
      }

      // 1. Cartesian state arithmetic.

      CartesianState first = new(
        new AstronomicalVector3(1d, 2d, 3d),
        new AstronomicalVector3(4d, 5d, 6d));

      CartesianState second = new(
        new AstronomicalVector3(2d, 3d, 4d),
        new AstronomicalVector3(5d, 6d, 7d));

      CartesianState sum = first + second;

      Check(
        VectorNear(
          sum.PositionAU,
          new AstronomicalVector3(3d, 5d, 7d)) &&
        VectorNear(
          sum.VelocityAUPerYear,
          new AstronomicalVector3(9d, 11d, 13d)),
        "Cartesian state addition");

      CartesianState difference = second - first;

      Check(
        VectorNear(
          difference.PositionAU,
          new AstronomicalVector3(1d, 1d, 1d)) &&
        VectorNear(
          difference.VelocityAUPerYear,
          new AstronomicalVector3(1d, 1d, 1d)),
        "Cartesian state subtraction");

      CartesianState scaled = first * -2d;

      Check(
        VectorNear(
          scaled.PositionAU,
          new AstronomicalVector3(-2d, -4d, -6d)) &&
        VectorNear(
          scaled.VelocityAUPerYear,
          new AstronomicalVector3(-8d, -10d, -12d)),
        "Cartesian state scaling");

      Check(
        CartesianState.Zero.DistanceAU == 0d &&
        CartesianState.Zero.SpeedAUPerYear == 0d,
        "Stationary Cartesian origin");

      // 2. Analytical binary configurations.

      StellarBinaryNode equalBinary =
        CreateBinary(1d, 1d);

      BinaryOrbitalState equal =
        BinaryOrbitSolver.Solve(equalBinary, 0d);

      Check(
        VectorNear(
          equal.PrimaryState.PositionAU,
          AstronomicalVector3.Right * -2d) &&
        VectorNear(
          equal.SecondaryState.PositionAU,
          AstronomicalVector3.Right * 2d),
        "Equal-mass barycentric positions");

      double equalSpeed =
        2d * equalBinary.MeanMotionRadiansPerYear;

      Check(
        VectorNear(
          equal.PrimaryState.VelocityAUPerYear,
          AstronomicalVector3.Forward * -equalSpeed) &&
        VectorNear(
          equal.SecondaryState.VelocityAUPerYear,
          AstronomicalVector3.Forward * equalSpeed),
        "Equal-mass barycentric velocities");

      BinaryOrbitalState unequal =
        BinaryOrbitSolver.Solve(
          CreateBinary(3d, 1d), 0d);

      Check(
        VectorNear(
          unequal.PrimaryState.PositionAU,
          AstronomicalVector3.Right * -1d) &&
        VectorNear(
          unequal.SecondaryState.PositionAU,
          AstronomicalVector3.Right * 3d),
        "Unequal-mass barycentric positions");

      Check(
        Math.Abs(
          unequal.SecondaryState.SpeedAUPerYear /
          unequal.PrimaryState.SpeedAUPerYear -
          3d) <= tolerance,
        "Unequal-mass barycentric velocities");

      BinaryOrbitalState reversed =
        BinaryOrbitSolver.Solve(
          CreateBinary(1d, 3d), 0d);

      Check(
        VectorNear(
          reversed.PrimaryState.PositionAU,
          AstronomicalVector3.Right * -3d) &&
        VectorNear(
          reversed.SecondaryState.PositionAU,
          AstronomicalVector3.Right * 1d),
        "Secondary more massive than primary");

      BinaryOrbitalState quarter =
        BinaryOrbitSolver.Solve(
          equalBinary, Math.PI / 2d);

      Check(
        VectorNear(
          quarter.PrimaryState.PositionAU,
          AstronomicalVector3.Forward * -2d) &&
        VectorNear(
          quarter.SecondaryState.PositionAU,
          AstronomicalVector3.Forward * 2d),
        "Circular binary quarter-period positions");

      StellarBinaryNode eccentricBinary =
        CreateBinary(3d, 1d, 4d, 0.5d);

      BinaryOrbitalState peri =
        BinaryOrbitSolver.Solve(
          eccentricBinary, 0d);

      BinaryOrbitalState apo =
        BinaryOrbitSolver.Solve(
          eccentricBinary, Math.PI);

      Check(
        VectorNear(
          peri.PrimaryState.PositionAU,
          AstronomicalVector3.Right * -0.5d) &&
        VectorNear(
          peri.SecondaryState.PositionAU,
          AstronomicalVector3.Right * 1.5d),
        "Eccentric binary periapsis");

      Check(
        VectorNear(
          apo.PrimaryState.PositionAU,
          AstronomicalVector3.Right * 1.5d) &&
        VectorNear(
          apo.SecondaryState.PositionAU,
          AstronomicalVector3.Right * -4.5d),
        "Eccentric binary apoapsis");

      // 3. Numerical binary invariant sweep.

      (double A, double B)[] masses =
      [
        (1d, 1d),
        (1d, 0.6d),
        (3d, 1d),
        (10d, 0.1d),
        (0.1d, 10d)
      ];

      double[] eccentricities =
      [
        0d, 0.2d, 0.6d, 0.9d, 0.99d
      ];

      double[] inclinations =
      [
        0d,
        Math.PI / 4d,
        Math.PI / 2d,
        Math.PI
      ];

      int samples = 0;

      double maxPositionError = 0d;
      double maxVelocityError = 0d;
      double maxCenterOfMassError = 0d;
      double maxLinearMomentumError = 0d;
      double maxDistanceRatioError = 0d;
      double maxSpeedRatioError = 0d;
      double maxAngularMomentumError = 0d;
      double maxEnergyError = 0d;

      foreach (var mass in masses)
      {
        double totalMass = mass.A + mass.B;

        double reducedMass =
          mass.A * mass.B / totalMass;

        double mu =
          KeplerianOrbitUtil.GravitationalParameterAU(
            totalMass);

        double expectedRatio = mass.B / mass.A;

        foreach (double e in eccentricities)
        {
          foreach (double i in inclinations)
          {
            StellarBinaryNode binary = CreateBinary(
              mass.A,
              mass.B,
              2.5d,
              e,
              i,
              0.73d,
              1.17d);

            for (int phase = 0; phase < 24; phase++)
            {
              double m = phase / 24d * twoPi;

              BinaryOrbitalState state =
                BinaryOrbitSolver.Solve(binary, m);

              CartesianState a = state.PrimaryState;
              CartesianState b = state.SecondaryState;

              KeplerianOrbitalState relative =
                state.RelativeOrbitState;

              double radius =
                relative.PositionAU.Magnitude;

              double speed =
                relative.VelocityAUPerYear.Magnitude;

              CartesianState reconstructed = b - a;

              samples++;

              // Relative position reconstruction.

              maxPositionError = Math.Max(
                maxPositionError,
                (reconstructed.PositionAU -
                 relative.PositionAU).Magnitude /
                radius);

              // Relative velocity reconstruction.

              maxVelocityError = Math.Max(
                maxVelocityError,
                (reconstructed.VelocityAUPerYear -
                 relative.VelocityAUPerYear).Magnitude /
                speed);

              // Center of mass and linear momentum.

              CartesianState weighted =
                a * mass.A + b * mass.B;

              maxCenterOfMassError = Math.Max(
                maxCenterOfMassError,
                weighted.PositionAU.Magnitude /
                (totalMass * radius));

              maxLinearMomentumError = Math.Max(
                maxLinearMomentumError,
                weighted.VelocityAUPerYear.Magnitude /
                (totalMass * speed));

              // Individual component mass ratios.

              double distanceRatio =
                a.DistanceAU / b.DistanceAU;

              double speedRatio =
                a.SpeedAUPerYear / b.SpeedAUPerYear;

              maxDistanceRatioError = Math.Max(
                maxDistanceRatioError,
                Math.Abs(distanceRatio -
                         expectedRatio) /
                expectedRatio);

              maxSpeedRatioError = Math.Max(
                maxSpeedRatioError,
                Math.Abs(speedRatio -
                         expectedRatio) /
                expectedRatio);

              // Total physical angular momentum.

              AstronomicalVector3 momentumA =
                AstronomicalVector3.Cross(
                  a.PositionAU,
                  a.VelocityAUPerYear) * mass.A;

              AstronomicalVector3 momentumB =
                AstronomicalVector3.Cross(
                  b.PositionAU,
                  b.VelocityAUPerYear) * mass.B;

              AstronomicalVector3 expectedMomentum =
                AstronomicalVector3.Cross(
                  relative.PositionAU,
                  relative.VelocityAUPerYear) *
                reducedMass;

              maxAngularMomentumError = Math.Max(
                maxAngularMomentumError,
                (momentumA + momentumB -
                 expectedMomentum).Magnitude /
                expectedMomentum.Magnitude);

              // Total physical orbital energy.

              double kineticEnergy =
                0.5d * mass.A *
                a.VelocityAUPerYear.SqrMagnitude +
                0.5d * mass.B *
                b.VelocityAUPerYear.SqrMagnitude;

              double separation =
                reconstructed.PositionAU.Magnitude;

              double potentialEnergy =
                -mu * reducedMass / separation;

              double totalEnergy =
                kineticEnergy + potentialEnergy;

              double expectedEnergy =
                reducedMass *
                (0.5d *
                 relative.VelocityAUPerYear.SqrMagnitude -
                 mu / radius);

              maxEnergyError = Math.Max(
                maxEnergyError,
                Math.Abs(totalEnergy -
                         expectedEnergy) /
                Math.Abs(expectedEnergy));
            }
          }
        }
      }

      Check(
        maxPositionError <= tolerance,
        $"Relative position reconstruction: " +
        $"{maxPositionError:E6}");

      Check(
        maxVelocityError <= tolerance,
        $"Relative velocity reconstruction: " +
        $"{maxVelocityError:E6}");

      Check(
        maxCenterOfMassError <= tolerance,
        $"Center of mass: " +
        $"{maxCenterOfMassError:E6}");

      Check(
        maxLinearMomentumError <= tolerance,
        $"Linear momentum: " +
        $"{maxLinearMomentumError:E6}");

      Check(
        maxDistanceRatioError <= tolerance,
        $"Component distance ratio: " +
        $"{maxDistanceRatioError:E6}");

      Check(
        maxSpeedRatioError <= tolerance,
        $"Component speed ratio: " +
        $"{maxSpeedRatioError:E6}");

      Check(
        maxAngularMomentumError <= tolerance,
        $"Angular momentum: " +
        $"{maxAngularMomentumError:E6}");

      Check(
        maxEnergyError <= tolerance,
        $"Orbital energy: {maxEnergyError:E6}");

      // 4. A binary containing another binary.

      StellarBinaryNode inner =
        CreateBinary(1d, 0.6d, 0.2d);

      StellarBodyNode outerStar =
        new("node_c", "star_c", 0.4d);

      StellarBinaryNode outer = new(
        "node_abc",
        inner,
        outerStar,
        new KeplerianOrbitalElements(
          10d, 0d, 0d, 0d, 0d, 0d));

      BinaryOrbitalState outerState =
        BinaryOrbitSolver.Solve(outer, 0d);

      Check(
        VectorNear(
          outerState.PrimaryState.PositionAU,
          AstronomicalVector3.Right * -2d) &&
        VectorNear(
          outerState.SecondaryState.PositionAU,
          AstronomicalVector3.Right * 8d),
        "Nested binary uses combined child mass");

      CartesianState outerWeighted =
        outerState.PrimaryState * inner.TotalMassSolar +
        outerState.SecondaryState * outerStar.TotalMassSolar;

      Check(
        VectorNear(
          outerWeighted.PositionAU,
          AstronomicalVector3.Zero) &&
        VectorNear(
          outerWeighted.VelocityAUPerYear,
          AstronomicalVector3.Zero),
        "Nested binary barycentric consistency");

      // 5. Physical time and clock integration.

      StellarBinaryNode timedBinary = CreateBinary(
        1.4d,
        0.7d,
        1.8d,
        0.65d,
        1.2d,
        0.9d,
        2.1d,
        0.4d);

      const double time = 0.37d;
      const double dt = 1e-6;

      BinaryOrbitalState StateAt(double years)
      {
        return BinaryOrbitSolver.SolveAtPhysicalTime(
          timedBinary, years);
      }

      BinaryOrbitalState initial = StateAt(time);
      BinaryOrbitalState before = StateAt(time - dt);
      BinaryOrbitalState after = StateAt(time + dt);

      AstronomicalVector3 numericalVelocityA =
        (after.PrimaryState.PositionAU -
         before.PrimaryState.PositionAU) /
        (2d * dt);

      AstronomicalVector3 numericalVelocityB =
        (after.SecondaryState.PositionAU -
         before.SecondaryState.PositionAU) /
        (2d * dt);

      Check(
        VectorNear(
          initial.PrimaryState.VelocityAUPerYear,
          numericalVelocityA,
          1e-7),
        "Primary physical velocity derivative");

      Check(
        VectorNear(
          initial.SecondaryState.VelocityAUPerYear,
          numericalVelocityB,
          1e-7),
        "Secondary physical velocity derivative");

      AstronomicalEpoch epoch = new(100_000L);

      // Deliberately different from the binary period.
      AstronomicalClock clock = new(epoch, 2.3d);

      long ticks =
        epoch.AbsoluteTicks +
        AstronomicalCalendar.TicksPerYear / 4L;

      BinaryOrbitalState tickState =
        BinaryOrbitSolver.SolveAtAbsoluteTicks(
          timedBinary, clock, ticks);

      BinaryOrbitalState physicalState =
        StateAt(clock.ElapsedPhysicalYearsAt(ticks));

      Check(
        VectorNear(
          tickState.PrimaryState.PositionAU,
          physicalState.PrimaryState.PositionAU) &&
        VectorNear(
          tickState.PrimaryState.VelocityAUPerYear,
          physicalState.PrimaryState.VelocityAUPerYear) &&
        VectorNear(
          tickState.SecondaryState.PositionAU,
          physicalState.SecondaryState.PositionAU) &&
        VectorNear(
          tickState.SecondaryState.VelocityAUPerYear,
          physicalState.SecondaryState.VelocityAUPerYear),
        "Binary absolute-tick integration");

      StateAt(time + 100d);
      StateAt(time - 100d);

      BinaryOrbitalState repeated = StateAt(time);

      Check(
        (initial.PrimaryState.PositionAU -
         repeated.PrimaryState.PositionAU)
        .SqrMagnitude == 0d &&
        (initial.PrimaryState.VelocityAUPerYear -
         repeated.PrimaryState.VelocityAUPerYear)
        .SqrMagnitude == 0d &&
        (initial.SecondaryState.PositionAU -
         repeated.SecondaryState.PositionAU)
        .SqrMagnitude == 0d &&
        (initial.SecondaryState.VelocityAUPerYear -
         repeated.SecondaryState.VelocityAUPerYear)
        .SqrMagnitude == 0d,
        "Deterministic binary state evaluation");

      // 6. Summary.

      string summary =
        "BINARY ORBIT VALIDATION\n" +
        $"Tests: {passed + failed}\n" +
        $"Passed: {passed}\n" +
        $"Failed: {failed}\n" +
        $"Binary states sampled: {samples}\n" +
        $"Maximum relative position error: " +
        $"{maxPositionError:E6}\n" +
        $"Maximum relative velocity error: " +
        $"{maxVelocityError:E6}\n" +
        $"Maximum normalized center-of-mass error: " +
        $"{maxCenterOfMassError:E6}\n" +
        $"Maximum normalized linear momentum error: " +
        $"{maxLinearMomentumError:E6}\n" +
        $"Maximum relative distance ratio error: " +
        $"{maxDistanceRatioError:E6}\n" +
        $"Maximum relative speed ratio error: " +
        $"{maxSpeedRatioError:E6}\n" +
        $"Maximum relative angular momentum error: " +
        $"{maxAngularMomentumError:E6}\n" +
        $"Maximum relative energy error: " +
        $"{maxEnergyError:E6}";

      if (failed == 0)
        AstraLog.Message(summary);
      else
        AstraLog.Error(summary);
    }
  }
}