using System;
using System.Collections.Generic;
using Astralum.Astronomy.Physics.Observer;
using Astralum.Astronomy.Physics.Orbits;
using Astralum.Astronomy.Physics.Systems.Reference;
using Astralum.Astronomy.Physics.Time;
using Astralum.Debugging;

namespace Astralum.Astronomy.Physics.Systems
{
  public static class StellarHierarchySolverValidationUtil
  {
    public static void DebugValidateHierarchySolver()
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

      bool VectorNear(
        AstronomicalVector3 actual,
        AstronomicalVector3 expected,
        double limit = tolerance)
      {
        return (actual - expected).Magnitude <=
          limit * Math.Max(1d, expected.Magnitude);
      }

      bool StateNear(
        CartesianState actual,
        CartesianState expected,
        double limit = tolerance)
      {
        return VectorNear(
                 actual.PositionAU,
                 expected.PositionAU,
                 limit) &&
               VectorNear(
                 actual.VelocityAUPerYear,
                 expected.VelocityAUPerYear,
                 limit);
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

      PhysicalStellarSystem CreateTriple(
        bool oriented)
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
            ? Orbit(0.8d, 0.45d, 0.8d,
                    1.2d, 0.4d, 0.7d)
            : Orbit(0.8d));

        StellarBinaryNode outer = new(
          "node_abc",
          inner,
          c,
          oriented
            ? Orbit(10d, 0.3d, 2.4d,
                    0.5d, 1.7d, 2.1d)
            : Orbit(10d));

        PlanetaryOrbitalData planet =
          new(inner, Orbit(2.5d));

        return new PhysicalStellarSystem(
          oriented
            ? "oriented_triple"
            : "analytical_triple",
          outer,
          planet,
          epoch,
          new ObserverFrameData(0d, 0d, 0d));
      }

      // 1. Single-star behavior.

      PhysicalStellarSystem single =
        ReferenceStellarSystems.Create(
          StellarSystemConfiguration.SingleCircumstellar,
          epoch);

      StellarHierarchyState singleState =
        StellarHierarchySolver.SolveAtPhysicalTime(
          single, 123.45d);

      Check(
        singleState.NodeCount == 1 &&
        singleState.StarCount == 1,
        "Single-star snapshot counts");

      Check(
        StateNear(
          singleState.RootState,
          CartesianState.Zero) &&
        StateNear(
          singleState.GetStarState("star_a"),
          CartesianState.Zero),
        "Single star remains at system barycenter");

      // 2. Analytical hierarchical triple.

      PhysicalStellarSystem triple =
        CreateTriple(false);

      StellarHierarchyState analytical =
        StellarHierarchySolver.SolveAtPhysicalTime(
          triple, 0d);

      Check(
        analytical.NodeCount == 5 &&
        analytical.StarCount == 3,
        "Triple snapshot counts");

      Check(
        StateNear(
          analytical.RootState,
          CartesianState.Zero),
        "Triple root remains stationary");

      Check(
        VectorNear(
          analytical.GetNodeState("node_ab").PositionAU,
          AstronomicalVector3.Right * -2d),
        "Inner binary global barycenter");

      Check(
        VectorNear(
          analytical.GetStarState("star_a").PositionAU,
          AstronomicalVector3.Right * -2.3d),
        "Star A accumulated position");

      Check(
        VectorNear(
          analytical.GetStarState("star_b").PositionAU,
          AstronomicalVector3.Right * -1.5d),
        "Star B accumulated position");

      Check(
        VectorNear(
          analytical.GetStarState("star_c").PositionAU,
          AstronomicalVector3.Right * 8d),
        "Star C accumulated position");

      StellarBinaryNode inner =
        triple.FindBinary("node_ab");

      StellarBinaryNode outer =
        triple.FindBinary("node_abc");

      double innerMotion =
        inner.MeanMotionRadiansPerYear;

      double outerMotion =
        outer.MeanMotionRadiansPerYear;

      Check(
        VectorNear(
          analytical.GetStarState("star_a")
            .VelocityAUPerYear,
          AstronomicalVector3.Forward *
            (-2d * outerMotion - 0.3d * innerMotion)),
        "Star A accumulated velocity");

      Check(
        VectorNear(
          analytical.GetStarState("star_b")
            .VelocityAUPerYear,
          AstronomicalVector3.Forward *
            (-2d * outerMotion + 0.5d * innerMotion)),
        "Star B accumulated velocity");

      Check(
        VectorNear(
          analytical.GetStarState("star_c")
            .VelocityAUPerYear,
          AstronomicalVector3.Forward *
            (8d * outerMotion)),
        "Star C accumulated velocity");

      // 3. Snapshot identity and lookup behavior.

      Check(
        analytical.TryGetNodeState(
          "node_ab", out CartesianState ab) &&
        StateNear(
          ab,
          analytical.GetNodeState("node_ab")),
        "Binary node lookup");

      Check(
        analytical.TryGetStarState(
          "star_a", out CartesianState starA) &&
        StateNear(
          starA,
          analytical.GetNodeState("node_a")),
        "Star identity lookup");

      Check(
        !analytical.TryGetNodeState(
          "missing_node", out _) &&
        !analytical.TryGetStarState(
          "missing_star", out _) &&
        !analytical.TryGetNodeState(null, out _) &&
        !analytical.TryGetStarState(null, out _),
        "Missing identity lookup");

      bool missingNodeRejected = false;

      try
      {
        analytical.GetNodeState("missing_node");
      }
      catch (KeyNotFoundException)
      {
        missingNodeRejected = true;
      }

      Check(
        missingNodeRejected,
        "Required node lookup rejects missing identity");

      bool missingStarRejected = false;

      try
      {
        analytical.GetStarState("missing_star");
      }
      catch (KeyNotFoundException)
      {
        missingStarRejected = true;
      }

      Check(
        missingStarRejected,
        "Required star lookup rejects missing identity");

      // 4. Numerical hierarchy sweep.

      List<PhysicalStellarSystem> systems =
        new(ReferenceStellarSystems.CreateAll(epoch));

      systems.Add(CreateTriple(true));

      int snapshots = 0;
      int binarySamples = 0;

      bool allNodesPresent = true;
      bool allRootsStationary = true;
      bool allStatesFinite = true;

      double maxGlobalComError = 0d;
      double maxGlobalMomentumError = 0d;
      double maxLocalComError = 0d;
      double maxLocalMomentumError = 0d;
      double maxRelativePositionError = 0d;
      double maxRelativeVelocityError = 0d;

      foreach (PhysicalStellarSystem system in systems)
      {
        double timeSpan =
          system.Root is StellarBinaryNode rootBinary
            ? rootBinary.OrbitalPeriodYears
            : system.PlanetaryPeriodYears;

        for (int sample = -120; sample <= 120; sample++)
        {
          double time = sample / 120d * timeSpan;

          StellarHierarchyState state =
            StellarHierarchySolver.SolveAtPhysicalTime(
              system, time);

          snapshots++;

          allNodesPresent &=
            state.NodeCount == system.NodeCount &&
            state.StarCount == system.StarCount;

          allRootsStationary &=
            state.RootState.PositionAU.SqrMagnitude == 0d &&
            state.RootState.VelocityAUPerYear
              .SqrMagnitude == 0d;

          foreach (StellarNode node in system.Nodes)
          {
            bool found = state.TryGetNodeState(
              node.NodeId,
              out CartesianState nodeState);

            allNodesPresent &= found;

            allStatesFinite &=
              found &&
              nodeState.PositionAU.IsFinite &&
              nodeState.VelocityAUPerYear.IsFinite;
          }

          // Global center of mass and momentum.
          // Only physical stellar leaves are included.

          CartesianState weighted = CartesianState.Zero;

          double positionScale = 0d;
          double velocityScale = 0d;

          foreach (StellarBodyNode star in system.Stars)
          {
            CartesianState stellarState =
              state.GetStarState(star.StarId);

            weighted += stellarState * star.MassSolar;

            positionScale +=
              star.MassSolar * stellarState.DistanceAU;

            velocityScale +=
              star.MassSolar *
              stellarState.SpeedAUPerYear;
          }

          maxGlobalComError = Math.Max(
            maxGlobalComError,
            weighted.PositionAU.Magnitude /
            Math.Max(1d, positionScale));

          maxGlobalMomentumError = Math.Max(
            maxGlobalMomentumError,
            weighted.VelocityAUPerYear.Magnitude /
            Math.Max(1d, velocityScale));

          // Validate every binary's accumulated states.

          foreach (StellarBinaryNode binary
                   in system.Binaries)
          {
            binarySamples++;

            CartesianState parent =
              state.GetNodeState(binary.NodeId);

            CartesianState a =
              state.GetNodeState(binary.Primary.NodeId);

            CartesianState b =
              state.GetNodeState(binary.Secondary.NodeId);

            double massA =
              binary.Primary.TotalMassSolar;

            double massB =
              binary.Secondary.TotalMassSolar;

            CartesianState reconstructedParent =
              (a * massA + b * massB) *
              (1d / (massA + massB));

            maxLocalComError = Math.Max(
              maxLocalComError,
              (reconstructedParent.PositionAU -
               parent.PositionAU).Magnitude /
              Math.Max(1d,
                Math.Max(a.DistanceAU, b.DistanceAU)));

            maxLocalMomentumError = Math.Max(
              maxLocalMomentumError,
              (reconstructedParent.VelocityAUPerYear -
               parent.VelocityAUPerYear).Magnitude /
              Math.Max(1d,
                Math.Max(
                  a.SpeedAUPerYear,
                  b.SpeedAUPerYear)));

            BinaryOrbitalState local =
              BinaryOrbitSolver.SolveAtPhysicalTime(
                binary, time);

            CartesianState reconstructedRelative = b - a;

            AstronomicalVector3 expectedPosition =
              local.RelativeOrbitState.PositionAU;

            AstronomicalVector3 expectedVelocity =
              local.RelativeOrbitState.VelocityAUPerYear;

            maxRelativePositionError = Math.Max(
              maxRelativePositionError,
              (reconstructedRelative.PositionAU -
               expectedPosition).Magnitude /
              expectedPosition.Magnitude);

            maxRelativeVelocityError = Math.Max(
              maxRelativeVelocityError,
              (reconstructedRelative.VelocityAUPerYear -
               expectedVelocity).Magnitude /
              expectedVelocity.Magnitude);
          }
        }
      }

      Check(
        allNodesPresent,
        "Every hierarchy node has a state");

      Check(
        allRootsStationary,
        "Every system root remains stationary");

      Check(
        allStatesFinite,
        "Every evaluated state is finite");

      Check(
        maxGlobalComError <= tolerance,
        $"Global center of mass: " +
        $"{maxGlobalComError:E6}");

      Check(
        maxGlobalMomentumError <= tolerance,
        $"Global linear momentum: " +
        $"{maxGlobalMomentumError:E6}");

      Check(
        maxLocalComError <= tolerance,
        $"Local barycenter reconstruction: " +
        $"{maxLocalComError:E6}");

      Check(
        maxLocalMomentumError <= tolerance,
        $"Local barycenter velocity reconstruction: " +
        $"{maxLocalMomentumError:E6}");

      Check(
        maxRelativePositionError <= tolerance,
        $"Relative position reconstruction: " +
        $"{maxRelativePositionError:E6}");

      Check(
        maxRelativeVelocityError <= tolerance,
        $"Relative velocity reconstruction: " +
        $"{maxRelativeVelocityError:E6}");

      // 5. Shared clock and determinism.

      PhysicalStellarSystem orientedTriple =
        systems[systems.Count - 1];

      long ticks =
        epoch.AbsoluteTicks +
        AstronomicalCalendar.TicksPerYear / 3L;

      StellarHierarchyState tickState =
        StellarHierarchySolver.SolveAtAbsoluteTicks(
          orientedTriple, ticks);

      double physicalTime =
        orientedTriple.Clock.ElapsedPhysicalYearsAt(ticks);

      StellarHierarchyState timeState =
        StellarHierarchySolver.SolveAtPhysicalTime(
          orientedTriple, physicalTime);

      Check(
        tickState.ElapsedPhysicalYears == physicalTime &&
        ReferenceEquals(
          tickState.System, orientedTriple),
        "Snapshot time and system identity");

      bool clockMatches = true;

      foreach (StellarNode node in orientedTriple.Nodes)
      {
        clockMatches &= StateNear(
          tickState.GetNodeState(node.NodeId),
          timeState.GetNodeState(node.NodeId));
      }

      Check(
        clockMatches,
        "Absolute ticks and physical time agree");

      StellarHierarchySolver.SolveAtPhysicalTime(
        orientedTriple, physicalTime + 100d);

      StellarHierarchySolver.SolveAtPhysicalTime(
        orientedTriple, physicalTime - 100d);

      StellarHierarchyState repeated =
        StellarHierarchySolver.SolveAtPhysicalTime(
          orientedTriple, physicalTime);

      bool deterministic = true;

      foreach (StellarNode node in orientedTriple.Nodes)
      {
        CartesianState original =
          timeState.GetNodeState(node.NodeId);

        CartesianState again =
          repeated.GetNodeState(node.NodeId);

        deterministic &=
          (original.PositionAU -
           again.PositionAU).SqrMagnitude == 0d &&
          (original.VelocityAUPerYear -
           again.VelocityAUPerYear).SqrMagnitude == 0d;
      }

      Check(
        deterministic,
        "Deterministic hierarchy evaluation");

      // 6. Global velocity derivative.

      const double dt = 1e-6;

      StellarHierarchyState before =
        StellarHierarchySolver.SolveAtPhysicalTime(
          orientedTriple, physicalTime - dt);

      StellarHierarchyState after =
        StellarHierarchySolver.SolveAtPhysicalTime(
          orientedTriple, physicalTime + dt);

      double maxDerivativeError = 0d;

      foreach (StellarNode node in orientedTriple.Nodes)
      {
        AstronomicalVector3 numericalVelocity =
          (after.GetNodeState(node.NodeId).PositionAU -
           before.GetNodeState(node.NodeId).PositionAU) /
          (2d * dt);

        AstronomicalVector3 expectedVelocity =
          timeState.GetNodeState(node.NodeId)
            .VelocityAUPerYear;

        maxDerivativeError = Math.Max(
          maxDerivativeError,
          (numericalVelocity -
           expectedVelocity).Magnitude /
          Math.Max(1d, expectedVelocity.Magnitude));
      }

      Check(
        maxDerivativeError <= 1e-7,
        $"Global velocity derivative: " +
        $"{maxDerivativeError:E6}");

      // 7. Planetary host lookup.

      bool allHostsPresent = true;

      foreach (PhysicalStellarSystem system in systems)
      {
        StellarHierarchyState state =
          StellarHierarchySolver.SolveAtPhysicalTime(
            system, 0.37d);

        allHostsPresent &=
          state.TryGetNodeState(
            system.Planet.HostNodeId, out _);
      }

      Check(
        allHostsPresent,
        "All planetary hosts have physical states");

      // 8. Summary.

      string summary =
        "STELLAR HIERARCHY SOLVER VALIDATION\n" +
        $"Tests: {passed + failed}\n" +
        $"Passed: {passed}\n" +
        $"Failed: {failed}\n" +
        $"System fixtures: {systems.Count}\n" +
        $"System snapshots sampled: {snapshots}\n" +
        $"Binary states inspected: {binarySamples}\n" +
        $"Maximum normalized global COM error: " +
        $"{maxGlobalComError:E6}\n" +
        $"Maximum normalized global momentum error: " +
        $"{maxGlobalMomentumError:E6}\n" +
        $"Maximum normalized local COM error: " +
        $"{maxLocalComError:E6}\n" +
        $"Maximum normalized local velocity error: " +
        $"{maxLocalMomentumError:E6}\n" +
        $"Maximum relative position error: " +
        $"{maxRelativePositionError:E6}\n" +
        $"Maximum relative velocity error: " +
        $"{maxRelativeVelocityError:E6}\n" +
        $"Maximum normalized velocity derivative error: " +
        $"{maxDerivativeError:E6}";

      if (failed == 0)
        AstraLog.Message(summary);
      else
        AstraLog.Error(summary);
    }
  }
}