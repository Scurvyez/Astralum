using System;
using System.Collections.Generic;
using Astralum.Astronomy.Physics.Systems.Reference;
using Astralum.Astronomy.Physics.Time;
using Astralum.Debugging;

namespace Astralum.Astronomy.Physics.Systems
{
  public static class PhysicalSystemNumericalValidationUtil
  {
    public static void DebugValidateNumericalBehavior()
    {
      const double conservationTolerance = 1e-12;
      const double recurrenceTolerance = 1e-9;

      int passed = 0;
      int failed = 0;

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

      bool VectorEqual(
        AstronomicalVector3 a,
        AstronomicalVector3 b)
      {
        return a.X == b.X &&
               a.Y == b.Y &&
               a.Z == b.Z;
      }

      bool StateEqual(
        CartesianState a,
        CartesianState b)
      {
        return VectorEqual(
                 a.PositionAU,
                 b.PositionAU) &&
               VectorEqual(
                 a.VelocityAUPerYear,
                 b.VelocityAUPerYear);
      }

      bool StateFinite(CartesianState state)
      {
        return state.PositionAU.IsFinite &&
               state.VelocityAUPerYear.IsFinite;
      }

      bool SnapshotEqual(
        PhysicalStellarSystemState a,
        PhysicalStellarSystemState b)
      {
        if (a.System.SystemId != b.System.SystemId ||
            a.AbsoluteTicks != b.AbsoluteTicks ||
            a.ElapsedPhysicalYears !=
              b.ElapsedPhysicalYears ||
            a.NodeCount != b.NodeCount ||
            a.StarCount != b.StarCount)
        {
          return false;
        }

        foreach (StellarNode node in a.System.Nodes)
        {
          if (!b.TryGetNodeState(
                node.NodeId,
                out CartesianState otherState) ||
              !StateEqual(
                a.GetNodeState(node.NodeId),
                otherState))
          {
            return false;
          }
        }

        return a.PlanetaryState.HostNodeId ==
                 b.PlanetaryState.HostNodeId &&
               StateEqual(
                 a.PlanetaryState.HostState,
                 b.PlanetaryState.HostState) &&
               StateEqual(
                 a.PlanetaryState.RelativeState,
                 b.PlanetaryState.RelativeState) &&
               StateEqual(
                 a.PlanetState,
                 b.PlanetState);
      }

      double RelativeError(
        AstronomicalVector3 actual,
        AstronomicalVector3 expected)
      {
        return (actual - expected).Magnitude /
               expected.Magnitude;
      }

      AstronomicalEpoch epoch = new(100_000L);

      IReadOnlyList<PhysicalStellarSystem> systems =
        ReferenceStellarSystems.CreateAll(epoch);

      long ticksPerYear =
        AstronomicalCalendar.TicksPerYear;

      long[] years =
      {
        -10_000L,
        -1_000L,
        -100L,
        -10L,
        -1L,
        0L,
        1L,
        10L,
        100L,
        1_000L,
        10_000L
      };

      // 1. Long-duration numerical evaluation.

      int samples = 0;
      int recurrenceSamples = 0;

      bool allStatesFinite = true;
      bool allMetadataCorrect = true;
      bool allRootsStationary = true;

      double maxComError = 0d;
      double maxMomentumError = 0d;
      double maxRecurrencePositionError = 0d;
      double maxRecurrenceVelocityError = 0d;

      foreach (PhysicalStellarSystem system in systems)
      {
        PhysicalStellarSystemState initial =
          PhysicalStellarSystemSolver.SolveAtAbsoluteTicks(
            system, epoch.AbsoluteTicks);

        foreach (long year in years)
        {
          // Whole years test orbital recurrence.
          // Additional offsets test intermediate phases.

          long[] offsets =
          {
            0L,
            1L,
            123_457L,
            AstronomicalCalendar.TicksPerQuadrum
          };

          foreach (long offset in offsets)
          {
            long ticks = checked(
              epoch.AbsoluteTicks +
              year * ticksPerYear +
              offset);

            PhysicalStellarSystemState state =
              PhysicalStellarSystemSolver
                .SolveAtAbsoluteTicks(system, ticks);

            samples++;

            allMetadataCorrect &=
              state.AbsoluteTicks == ticks &&
              state.ElapsedPhysicalYears ==
                system.Clock.ElapsedPhysicalYearsAt(ticks);

            allRootsStationary &=
              StateEqual(
                state.RootState,
                CartesianState.Zero);

            allStatesFinite &=
              StateFinite(state.PlanetState) &&
              StateFinite(
                state.PlanetaryState.RelativeState) &&
              StateFinite(
                state.PlanetaryState.HostState);

            foreach (StellarNode node in system.Nodes)
            {
              allStatesFinite &=
                StateFinite(
                  state.GetNodeState(node.NodeId));
            }

            // 2. Stellar barycentric conservation.

            AstronomicalVector3 weightedPosition =
              AstronomicalVector3.Zero;

            AstronomicalVector3 momentum =
              AstronomicalVector3.Zero;

            double positionScale = 0d;
            double momentumScale = 0d;

            foreach (StellarBodyNode star in system.Stars)
            {
              CartesianState starState =
                state.GetStarState(star.StarId);

              double mass = star.MassSolar;

              weightedPosition +=
                starState.PositionAU * mass;

              momentum +=
                starState.VelocityAUPerYear * mass;

              positionScale +=
                starState.PositionAU.Magnitude * mass;

              momentumScale +=
                starState.VelocityAUPerYear.Magnitude *
                mass;
            }

            double comError =
              positionScale > 0d
                ? weightedPosition.Magnitude /
                  positionScale
                : weightedPosition.Magnitude;

            double momentumError =
              momentumScale > 0d
                ? momentum.Magnitude / momentumScale
                : momentum.Magnitude;

            maxComError = Math.Max(
              maxComError, comError);

            maxMomentumError = Math.Max(
              maxMomentumError, momentumError);

            // 3. Whole-year planetary recurrence.

            if (offset == 0L && year != 0L)
            {
              recurrenceSamples++;

              CartesianState initialRelative =
                initial.PlanetaryState.RelativeState;

              CartesianState currentRelative =
                state.PlanetaryState.RelativeState;

              maxRecurrencePositionError = Math.Max(
                maxRecurrencePositionError,
                RelativeError(
                  currentRelative.PositionAU,
                  initialRelative.PositionAU));

              maxRecurrenceVelocityError = Math.Max(
                maxRecurrenceVelocityError,
                RelativeError(
                  currentRelative.VelocityAUPerYear,
                  initialRelative.VelocityAUPerYear));
            }
          }
        }
      }

      Check(
        allStatesFinite,
        "Long-duration physical states remain finite");

      Check(
        allMetadataCorrect,
        "Long-duration snapshot metadata");

      Check(
        allRootsStationary,
        "Root barycenters remain stationary");

      Check(
        maxComError <= conservationTolerance,
        $"Long-duration center of mass: " +
        $"{maxComError:E6}");

      Check(
        maxMomentumError <= conservationTolerance,
        $"Long-duration linear momentum: " +
        $"{maxMomentumError:E6}");

      Check(
        maxRecurrencePositionError <= recurrenceTolerance,
        $"Long-duration planetary position recurrence: " +
        $"{maxRecurrencePositionError:E6}");

      Check(
        maxRecurrenceVelocityError <= recurrenceTolerance,
        $"Long-duration planetary velocity recurrence: " +
        $"{maxRecurrenceVelocityError:E6}");

      // 4. Out-of-order evaluation and reconstruction.

      long[] queryOffsets =
      {
        0L,
        1L,
        -1L,
        123_457L,
        ticksPerYear,
        -ticksPerYear,
        10_000L * ticksPerYear,
        -10_000L * ticksPerYear
      };

      bool allQueriesDeterministic = true;
      bool allReconstructedStatesMatch = true;
      bool allIndependentDefinitions = true;

      int deterministicComparisons = 0;
      int reconstructionComparisons = 0;

      foreach (PhysicalStellarSystem system in systems)
      {
        PhysicalStellarSystemState[] baseline =
          new PhysicalStellarSystemState[
            queryOffsets.Length];

        for (int i = 0; i < queryOffsets.Length; i++)
        {
          long ticks =
            epoch.AbsoluteTicks + queryOffsets[i];

          baseline[i] =
            PhysicalStellarSystemSolver
              .SolveAtAbsoluteTicks(system, ticks);
        }

        // Deliberately query times out of order.

        int[] queryOrder =
        {
          6, 2, 0, 7, 4, 1, 5, 3,
          7, 0, 6, 1, 4, 2, 3, 5
        };

        foreach (int index in queryOrder)
        {
          long ticks =
            epoch.AbsoluteTicks + queryOffsets[index];

          PhysicalStellarSystemState repeated =
            PhysicalStellarSystemSolver
              .SolveAtAbsoluteTicks(system, ticks);

          deterministicComparisons++;

          allQueriesDeterministic &=
            SnapshotEqual(
              baseline[index], repeated);
        }

        // Construct an equivalent but independent
        // physical system definition.

        PhysicalStellarSystem reconstructed =
          ReferenceStellarSystems.Create(
            system.Configuration,
            epoch);

        allIndependentDefinitions &=
          !ReferenceEquals(system, reconstructed) &&
          !ReferenceEquals(
            system.Root, reconstructed.Root) &&
          !ReferenceEquals(
            system.Planet, reconstructed.Planet);

        for (int i = 0; i < queryOffsets.Length; i++)
        {
          long ticks =
            epoch.AbsoluteTicks + queryOffsets[i];

          PhysicalStellarSystemState rebuiltState =
            PhysicalStellarSystemSolver
              .SolveAtAbsoluteTicks(
                reconstructed, ticks);

          reconstructionComparisons++;

          allReconstructedStatesMatch &=
            SnapshotEqual(
              baseline[i], rebuiltState);
        }
      }

      Check(
        allQueriesDeterministic,
        "Out-of-order evaluation is deterministic");

      Check(
        allIndependentDefinitions,
        "Reconstructed definitions are independent");

      Check(
        allReconstructedStatesMatch,
        "Independent system definitions produce " +
        "identical physical states");

      // 5. Summary.

      string summary =
        "PHYSICAL SYSTEM NUMERICAL VALIDATION\n" +
        $"Tests: {passed + failed}\n" +
        $"Passed: {passed}\n" +
        $"Failed: {failed}\n" +
        $"System fixtures: {systems.Count}\n" +
        $"Long-duration snapshots sampled: {samples}\n" +
        $"Planetary recurrence samples: " +
        $"{recurrenceSamples}\n" +
        $"Deterministic comparisons: " +
        $"{deterministicComparisons}\n" +
        $"Reconstruction comparisons: " +
        $"{reconstructionComparisons}\n" +
        $"Maximum elapsed game years: 10000\n" +
        $"Maximum normalized COM error: " +
        $"{maxComError:E6}\n" +
        $"Maximum normalized momentum error: " +
        $"{maxMomentumError:E6}\n" +
        $"Maximum long-duration position error: " +
        $"{maxRecurrencePositionError:E6}\n" +
        $"Maximum long-duration velocity error: " +
        $"{maxRecurrenceVelocityError:E6}\n" +
        $"Out-of-order determinism: " +
        $"{allQueriesDeterministic}\n" +
        $"Independent reconstruction equivalence: " +
        $"{allReconstructedStatesMatch}";

      if (failed == 0)
        AstraLog.Message(summary);
      else
        AstraLog.Error(summary);
    }
  }
}