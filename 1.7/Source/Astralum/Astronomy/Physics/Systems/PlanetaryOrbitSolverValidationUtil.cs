using System;
using System.Collections.Generic;
using Astralum.Astronomy.Physics.Observer;
using Astralum.Astronomy.Physics.Orbits;
using Astralum.Astronomy.Physics.Systems.Reference;
using Astralum.Astronomy.Physics.Time;
using Astralum.Debugging;

namespace Astralum.Astronomy.Physics.Systems
{
  public static class PlanetaryOrbitSolverValidationUtil
  {
    public static void DebugValidatePlanetaryOrbitSolver()
    {
      int passed = 0;
      int failed = 0;

      const double tolerance = 1e-12;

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

      double VectorError(
        AstronomicalVector3 actual,
        AstronomicalVector3 expected)
      {
        return (actual - expected).Magnitude /
          Math.Max(1d, expected.Magnitude);
      }

      bool StateNear(
        CartesianState actual,
        CartesianState expected)
      {
        return VectorError(
                 actual.PositionAU,
                 expected.PositionAU) <= tolerance &&
               VectorError(
                 actual.VelocityAUPerYear,
                 expected.VelocityAUPerYear) <= tolerance;
      }

      PlanetaryOrbitalState Solve(
        PhysicalStellarSystem system,
        double time)
      {
        return PlanetaryOrbitSolver.Solve(
          StellarHierarchySolver.SolveAtPhysicalTime(
            system, time));
      }

      KeplerianOrbitalElements Orbit(
        double a,
        double e = 0d,
        double i = 0d,
        double o = 0d,
        double w = 0d,
        double m = 0d)
      {
        return new KeplerianOrbitalElements(
          a, e, i, o, w, m);
      }

      AstronomicalEpoch epoch = new(100_000L);

      PhysicalStellarSystem CreateTriple(bool oriented)
      {
        StellarBodyNode a =
          new("node_a", "star_a", 1d);

        StellarBodyNode b =
          new("node_b", "star_b", 0.6d);

        StellarBodyNode c =
          new("node_c", "star_c", 0.4d);

        StellarBinaryNode inner = new(
          "node_ab",
          a,
          b,
          oriented
            ? Orbit(0.8d, 0.3d, 0.7d,
                    0.4d, 1.2d, 0.5d)
            : Orbit(0.8d));

        StellarBinaryNode outer = new(
          "node_abc",
          inner,
          c,
          oriented
            ? Orbit(10d, 0.2d, 1.1d,
                    0.8d, 0.3d, 1.7d)
            : Orbit(10d));

        PlanetaryOrbitalData planet = new(
          inner,
          oriented
            ? Orbit(2.5d, 0.4d, 2.2d,
                    1.3d, 0.6d, 0.9d)
            : Orbit(2.5d));

        return new PhysicalStellarSystem(
          oriented
            ? "oriented_planetary_triple"
            : "analytical_planetary_triple",
          outer,
          planet,
          epoch,
          new ObserverFrameData(0d, 0d, 0d));
      }

      // 1. Stationary host.

      PhysicalStellarSystem single =
        ReferenceStellarSystems.Create(
          StellarSystemConfiguration.SingleCircumstellar,
          epoch);

      PlanetaryOrbitalState singleState =
        Solve(single, 0.37d);

      Check(
        StateNear(
          singleState.HostState,
          CartesianState.Zero),
        "Single-star host remains stationary");

      Check(
        StateNear(
          singleState.RelativeState,
          singleState.BarycentricState),
        "Stationary host preserves relative state");

      // 2. Analytical moving barycenter.

      PhysicalStellarSystem triple =
        CreateTriple(false);

      PlanetaryOrbitalState analytical =
        Solve(triple, 0d);

      Check(
        analytical.HostNodeId == "node_ab" &&
        ReferenceEquals(
          analytical.Host,
          triple.Planet.Host),
        "Analytical planetary host identity");

      Check(
        VectorError(
          analytical.HostState.PositionAU,
          AstronomicalVector3.Right * -2d) <= tolerance,
        "Analytical host position");

      Check(
        VectorError(
          analytical.RelativeState.PositionAU,
          AstronomicalVector3.Right * 2.5d) <= tolerance,
        "Analytical relative planetary position");

      Check(
        VectorError(
          analytical.BarycentricState.PositionAU,
          AstronomicalVector3.Right * 0.5d) <= tolerance,
        "Analytical barycentric planetary position");

      double outerMotion =
        triple.FindBinary("node_abc")
          .MeanMotionRadiansPerYear;

      double planetMotion =
        triple.Planet.MeanMotionRadiansPerYear;

      Check(
        VectorError(
          analytical.HostState.VelocityAUPerYear,
          AstronomicalVector3.Forward *
            (-2d * outerMotion)) <= tolerance,
        "Analytical host velocity");

      Check(
        VectorError(
          analytical.RelativeState.VelocityAUPerYear,
          AstronomicalVector3.Forward *
            (2.5d * planetMotion)) <= tolerance,
        "Analytical relative planetary velocity");

      Check(
        VectorError(
          analytical.BarycentricState.VelocityAUPerYear,
          AstronomicalVector3.Forward *
            (-2d * outerMotion + 2.5d * planetMotion))
          <= tolerance,
        "Analytical barycentric planetary velocity");

      Check(
        Math.Abs(
          analytical.DistanceFromHostAU - 2.5d)
          <= tolerance,
        "Planetary distance accessor");

      Check(
        Math.Abs(
          analytical.SpeedRelativeToHostAUPerYear -
          2.5d * planetMotion) <= tolerance,
        "Planetary speed accessor");

      // 3. Snapshot identity and synchronization.

      PhysicalStellarSystem orientedTriple =
        CreateTriple(true);

      StellarHierarchyState stellarState =
        StellarHierarchySolver.SolveAtPhysicalTime(
          orientedTriple, 0.73d);

      PlanetaryOrbitalState planetaryState =
        PlanetaryOrbitSolver.Solve(stellarState);

      Check(
        ReferenceEquals(
          planetaryState.StellarState,
          stellarState),
        "Original stellar snapshot retained");

      Check(
        ReferenceEquals(
          planetaryState.System,
          orientedTriple) &&
        ReferenceEquals(
          planetaryState.Planet,
          orientedTriple.Planet),
        "Physical system and planet identity");

      Check(
        planetaryState.ElapsedPhysicalYears ==
        stellarState.ElapsedPhysicalYears,
        "Shared physical time");

      Check(
        StateNear(
          planetaryState.HostState,
          stellarState.GetNodeState(
            orientedTriple.Planet.HostNodeId)),
        "Host state comes from supplied snapshot");

      // 4. Numerical planetary state sweep.

      List<PhysicalStellarSystem> systems =
        new(ReferenceStellarSystems.CreateAll(epoch));

      systems.Add(orientedTriple);

      int snapshots = 0;

      bool allStatesFinite = true;
      bool allHostsMatch = true;

      double maxPositionError = 0d;
      double maxVelocityError = 0d;
      double maxRadiusError = 0d;
      double maxSpeedError = 0d;

      foreach (PhysicalStellarSystem system in systems)
      {
        double period = system.PlanetaryPeriodYears;

        for (int sample = -120; sample <= 120; sample++)
        {
          double time = sample / 120d * period;

          PlanetaryOrbitalState state =
            Solve(system, time);

          snapshots++;

          allHostsMatch &=
            ReferenceEquals(
              state.Host,
              system.Planet.Host) &&
            state.HostNodeId ==
              system.Planet.HostNodeId &&
            StateNear(
              state.HostState,
              state.StellarState.GetNodeState(
                state.HostNodeId));

          allStatesFinite &=
            state.RelativeState.PositionAU.IsFinite &&
            state.RelativeState.VelocityAUPerYear
              .IsFinite &&
            state.BarycentricState.PositionAU.IsFinite &&
            state.BarycentricState.VelocityAUPerYear
              .IsFinite;

          CartesianState reconstructedRelative =
            state.BarycentricState - state.HostState;

          maxPositionError = Math.Max(
            maxPositionError,
            (reconstructedRelative.PositionAU -
             state.RelativeState.PositionAU).Magnitude /
            state.DistanceFromHostAU);

          maxVelocityError = Math.Max(
            maxVelocityError,
            (reconstructedRelative.VelocityAUPerYear -
             state.RelativeState.VelocityAUPerYear)
              .Magnitude /
            state.SpeedRelativeToHostAUPerYear);

          // Independent host-relative radius and
          // vis-viva expectations.

          double a = system.Planet.SemiMajorAxisAU;
          double e = system.Planet.Orbit.Eccentricity;

          double meanAnomaly =
            KeplerianOrbitUtil.MeanAnomalyAtPhysicalTime(
              system.Planet.Orbit,
              system.Planet.MeanMotionRadiansPerYear,
              time);

          double eccentricAnomaly =
            KeplerianOrbitSolver.SolveEccentricAnomaly(
              meanAnomaly, e);

          double expectedRadius =
            a * (1d - e * Math.Cos(eccentricAnomaly));

          double mu =
            KeplerianOrbitUtil.GravitationalParameterAU(
              system.Planet.HostMassSolar);

          double expectedSpeed = Math.Sqrt(
            mu * (2d / expectedRadius - 1d / a));

          maxRadiusError = Math.Max(
            maxRadiusError,
            Math.Abs(
              state.DistanceFromHostAU - expectedRadius) /
            expectedRadius);

          maxSpeedError = Math.Max(
            maxSpeedError,
            Math.Abs(
              state.SpeedRelativeToHostAUPerYear -
              expectedSpeed) /
            expectedSpeed);
        }
      }

      Check(
        allStatesFinite,
        "All planetary states are finite");

      Check(
        allHostsMatch,
        "All planetary hosts match their stellar states");

      Check(
        maxPositionError <= tolerance,
        $"Relative position reconstruction: " +
        $"{maxPositionError:E6}");

      Check(
        maxVelocityError <= tolerance,
        $"Relative velocity reconstruction: " +
        $"{maxVelocityError:E6}");

      Check(
        maxRadiusError <= tolerance,
        $"Planetary radius: {maxRadiusError:E6}");

      Check(
        maxSpeedError <= tolerance,
        $"Planetary speed: {maxSpeedError:E6}");

      // 5. Shared calendar and planetary periodicity.

      double maxPeriodPositionError = 0d;
      double maxPeriodVelocityError = 0d;

      bool allClocksMatch = true;

      foreach (PhysicalStellarSystem system in systems)
      {
        PlanetaryOrbitalState initial =
          PlanetaryOrbitSolver.Solve(
            StellarHierarchySolver.SolveAtAbsoluteTicks(
              system,
              epoch.AbsoluteTicks));

        PlanetaryOrbitalState oneYear =
          PlanetaryOrbitSolver.Solve(
            StellarHierarchySolver.SolveAtAbsoluteTicks(
              system,
              epoch.AbsoluteTicks +
              AstronomicalCalendar.TicksPerYear));

        maxPeriodPositionError = Math.Max(
          maxPeriodPositionError,
          (oneYear.RelativeState.PositionAU -
           initial.RelativeState.PositionAU).Magnitude /
          initial.DistanceFromHostAU);

        maxPeriodVelocityError = Math.Max(
          maxPeriodVelocityError,
          (oneYear.RelativeState.VelocityAUPerYear -
           initial.RelativeState.VelocityAUPerYear)
            .Magnitude /
          initial.SpeedRelativeToHostAUPerYear);

        long ticks =
          epoch.AbsoluteTicks + 1_234_567L;

        PlanetaryOrbitalState tickState =
          PlanetaryOrbitSolver.Solve(
            StellarHierarchySolver.SolveAtAbsoluteTicks(
              system, ticks));

        PlanetaryOrbitalState timeState =
          Solve(
            system,
            system.Clock.ElapsedPhysicalYearsAt(ticks));

        allClocksMatch &=
          StateNear(
            tickState.RelativeState,
            timeState.RelativeState) &&
          StateNear(
            tickState.BarycentricState,
            timeState.BarycentricState);
      }

      Check(
        maxPeriodPositionError <= tolerance,
        $"One-year relative position periodicity: " +
        $"{maxPeriodPositionError:E6}");

      Check(
        maxPeriodVelocityError <= tolerance,
        $"One-year relative velocity periodicity: " +
        $"{maxPeriodVelocityError:E6}");

      Check(
        allClocksMatch,
        "Absolute ticks and physical time agree");

      PlanetaryOrbitalState start =
        Solve(orientedTriple, 0d);

      PlanetaryOrbitalState end =
        Solve(
          orientedTriple,
          orientedTriple.PlanetaryPeriodYears);

      Check(
        (end.HostState.PositionAU -
         start.HostState.PositionAU).Magnitude > 1e-6 &&
        !StateNear(
          start.BarycentricState,
          end.BarycentricState),
        "Moving host prevents global periodicity");

      // 6. Barycentric velocity derivative.

      const double dt = 1e-6;
      const double testTime = 0.73d;

      double maxDerivativeError = 0d;

      foreach (PhysicalStellarSystem system in systems)
      {
        PlanetaryOrbitalState before =
          Solve(system, testTime - dt);

        PlanetaryOrbitalState current =
          Solve(system, testTime);

        PlanetaryOrbitalState after =
          Solve(system, testTime + dt);

        AstronomicalVector3 numericalVelocity =
          (after.BarycentricState.PositionAU -
           before.BarycentricState.PositionAU) /
          (2d * dt);

        maxDerivativeError = Math.Max(
          maxDerivativeError,
          VectorError(
            numericalVelocity,
            current.BarycentricState.VelocityAUPerYear));
      }

      Check(
        maxDerivativeError <= 1e-7,
        $"Barycentric velocity derivative: " +
        $"{maxDerivativeError:E6}");

      // 7. Determinism.

      Solve(orientedTriple, 100d);
      Solve(orientedTriple, -100d);

      PlanetaryOrbitalState repeated =
        Solve(orientedTriple, 0.73d);

      Check(
        (repeated.BarycentricState.PositionAU -
         planetaryState.BarycentricState.PositionAU)
          .SqrMagnitude == 0d &&
        (repeated.BarycentricState.VelocityAUPerYear -
         planetaryState.BarycentricState.VelocityAUPerYear)
          .SqrMagnitude == 0d,
        "Deterministic planetary evaluation");

      // 8. Invalid input.

      bool nullRejected = false;

      try
      {
        PlanetaryOrbitSolver.Solve(null);
      }
      catch (ArgumentNullException)
      {
        nullRejected = true;
      }

      Check(
        nullRejected,
        "Missing stellar snapshot rejected");

      // 9. Summary.

      string summary =
        "PLANETARY ORBIT SOLVER VALIDATION\n" +
        $"Tests: {passed + failed}\n" +
        $"Passed: {passed}\n" +
        $"Failed: {failed}\n" +
        $"System fixtures: {systems.Count}\n" +
        $"Planetary states sampled: {snapshots}\n" +
        $"Maximum relative position error: " +
        $"{maxPositionError:E6}\n" +
        $"Maximum relative velocity error: " +
        $"{maxVelocityError:E6}\n" +
        $"Maximum relative radius error: " +
        $"{maxRadiusError:E6}\n" +
        $"Maximum relative speed error: " +
        $"{maxSpeedError:E6}\n" +
        $"Maximum yearly position error: " +
        $"{maxPeriodPositionError:E6}\n" +
        $"Maximum yearly velocity error: " +
        $"{maxPeriodVelocityError:E6}\n" +
        $"Maximum normalized velocity derivative error: " +
        $"{maxDerivativeError:E6}";

      if (failed == 0)
        AstraLog.Message(summary);
      else
        AstraLog.Error(summary);
    }
  }
}