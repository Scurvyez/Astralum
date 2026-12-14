using System;
using System.Collections.Generic;
using Astralum.Astronomy.Physics.Systems.Reference;
using Astralum.Astronomy.Physics.Time;
using Astralum.Debugging;

namespace Astralum.Astronomy.Physics.Systems
{
  public static class PhysicalStellarSystemSolverValidationUtil
  {
    public static void DebugValidatePhysicalSystemSolver()
    {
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

      bool HierarchyEqual(
        StellarHierarchyState a,
        StellarHierarchyState b)
      {
        if (!ReferenceEquals(a.System, b.System) ||
            a.ElapsedPhysicalYears !=
              b.ElapsedPhysicalYears ||
            a.NodeCount != b.NodeCount)
        {
          return false;
        }

        foreach (StellarNode node in a.System.Nodes)
        {
          if (!StateEqual(
                a.GetNodeState(node.NodeId),
                b.GetNodeState(node.NodeId)))
          {
            return false;
          }
        }

        return true;
      }

      bool PlanetEqual(
        PlanetaryOrbitalState a,
        PlanetaryOrbitalState b)
      {
        return ReferenceEquals(a.Planet, b.Planet) &&
               a.ElapsedPhysicalYears ==
                 b.ElapsedPhysicalYears &&
               StateEqual(a.HostState, b.HostState) &&
               StateEqual(
                 a.RelativeState, b.RelativeState) &&
               StateEqual(
                 a.BarycentricState, b.BarycentricState);
      }

      AstronomicalEpoch epoch = new(100_000L);

      IReadOnlyList<PhysicalStellarSystem> systems =
        ReferenceStellarSystems.CreateAll(epoch);

      PhysicalStellarSystem triple =
        ReferenceStellarSystems.Create(
          StellarSystemConfiguration.TripleCircumbinary,
          epoch);

      long ticks =
        epoch.AbsoluteTicks + 1_234_567L;

      PhysicalStellarSystemState snapshot =
        PhysicalStellarSystemSolver.SolveAtAbsoluteTicks(
          triple, ticks);

      // 1. Snapshot identity and accessors.

      Check(
        ReferenceEquals(snapshot.System, triple),
        "Original physical system retained");

      Check(
        ReferenceEquals(
          snapshot.StellarState,
          snapshot.PlanetaryState.StellarState),
        "Shared stellar snapshot identity");

      Check(
        snapshot.AbsoluteTicks == ticks,
        "Exact absolute ticks retained");

      Check(
        snapshot.ElapsedPhysicalYears ==
          triple.Clock.ElapsedPhysicalYearsAt(ticks) &&
        snapshot.ElapsedPhysicalYears ==
          snapshot.PlanetaryState.ElapsedPhysicalYears,
        "Shared elapsed physical time");

      Check(
        snapshot.StarCount == triple.StarCount &&
        snapshot.NodeCount == triple.NodeCount,
        "Snapshot hierarchy counts");

      Check(
        StateEqual(
          snapshot.RootState,
          CartesianState.Zero),
        "Root state accessor");

      Check(
        StateEqual(
          snapshot.PlanetState,
          snapshot.PlanetaryState.BarycentricState),
        "Planetary Cartesian state accessor");

      // 2. Forwarded lookup behavior.

      Check(
        snapshot.TryGetNodeState(
          "node_ab", out CartesianState nodeState) &&
        StateEqual(
          nodeState,
          snapshot.StellarState.GetNodeState("node_ab")) &&
        StateEqual(
          nodeState,
          snapshot.GetNodeState("node_ab")),
        "Forwarded node lookup");

      Check(
        snapshot.TryGetStarState(
          "star_a", out CartesianState starState) &&
        StateEqual(
          starState,
          snapshot.StellarState.GetStarState("star_a")) &&
        StateEqual(
          starState,
          snapshot.GetStarState("star_a")),
        "Forwarded star lookup");

      Check(
        !snapshot.TryGetNodeState(
          "missing_node", out _) &&
        !snapshot.TryGetStarState(
          "missing_star", out _),
        "Forwarded missing identity lookup");

      // 3. Physical-time snapshot metadata.

      PhysicalStellarSystemState physicalSnapshot =
        PhysicalStellarSystemSolver.SolveAtPhysicalTime(
          triple, snapshot.ElapsedPhysicalYears);

      Check(
        !physicalSnapshot.AbsoluteTicks.HasValue &&
        physicalSnapshot.ElapsedPhysicalYears ==
          snapshot.ElapsedPhysicalYears,
        "Physical-time snapshot does not invent ticks");

      // 4. Unified solver equivalence.

      long[] tickOffsets =
      {
        -AstronomicalCalendar.TicksPerYear,
        -1L,
        0L,
        1L,
        AstronomicalCalendar.TicksPerQuadrum,
        AstronomicalCalendar.TicksPerYear,
        12_345_678L
      };

      int samples = 0;

      bool allMetadataMatch = true;
      bool allStellarStatesMatch = true;
      bool allPlanetaryStatesMatch = true;
      bool allTimeEntryPointsMatch = true;
      bool allSnapshotsSynchronized = true;

      foreach (PhysicalStellarSystem system in systems)
      {
        foreach (long offset in tickOffsets)
        {
          long sampleTicks =
            system.Epoch.AbsoluteTicks + offset;

          PhysicalStellarSystemState unified =
            PhysicalStellarSystemSolver
              .SolveAtAbsoluteTicks(system, sampleTicks);

          StellarHierarchyState directStellar =
            StellarHierarchySolver.SolveAtAbsoluteTicks(
              system, sampleTicks);

          PlanetaryOrbitalState directPlanet =
            PlanetaryOrbitSolver.Solve(directStellar);

          double physicalTime =
            system.Clock.ElapsedPhysicalYearsAt(
              sampleTicks);

          PhysicalStellarSystemState unifiedPhysical =
            PhysicalStellarSystemSolver
              .SolveAtPhysicalTime(system, physicalTime);

          samples++;

          allMetadataMatch &=
            ReferenceEquals(unified.System, system) &&
            unified.AbsoluteTicks == sampleTicks &&
            unified.ElapsedPhysicalYears == physicalTime;

          allStellarStatesMatch &=
            HierarchyEqual(
              unified.StellarState,
              directStellar);

          allPlanetaryStatesMatch &=
            PlanetEqual(
              unified.PlanetaryState,
              directPlanet);

          allTimeEntryPointsMatch &=
            !unifiedPhysical.AbsoluteTicks.HasValue &&
            HierarchyEqual(
              unified.StellarState,
              unifiedPhysical.StellarState) &&
            PlanetEqual(
              unified.PlanetaryState,
              unifiedPhysical.PlanetaryState);

          allSnapshotsSynchronized &=
            ReferenceEquals(
              unified.StellarState,
              unified.PlanetaryState.StellarState) &&
            unified.ElapsedPhysicalYears ==
              unified.PlanetaryState.ElapsedPhysicalYears;
        }
      }

      Check(
        allMetadataMatch,
        "All snapshot metadata matches");

      Check(
        allStellarStatesMatch,
        "Unified and direct stellar states agree");

      Check(
        allPlanetaryStatesMatch,
        "Unified and direct planetary states agree");

      Check(
        allTimeEntryPointsMatch,
        "Absolute ticks and physical time agree");

      Check(
        allSnapshotsSynchronized,
        "All stellar and planetary states synchronized");

      // 5. Snapshot independence and determinism.

      CartesianState originalPlanet =
        snapshot.PlanetState;

      CartesianState originalStar =
        snapshot.GetStarState("star_a");

      PhysicalStellarSystemState later =
        PhysicalStellarSystemSolver.SolveAtAbsoluteTicks(
          triple,
          ticks + AstronomicalCalendar.TicksPerQuadrum);

      Check(
        !ReferenceEquals(snapshot, later) &&
        !ReferenceEquals(
          snapshot.StellarState,
          later.StellarState) &&
        !ReferenceEquals(
          snapshot.PlanetaryState,
          later.PlanetaryState) &&
        snapshot.AbsoluteTicks == ticks &&
        StateEqual(snapshot.PlanetState, originalPlanet) &&
        StateEqual(
          snapshot.GetStarState("star_a"),
          originalStar) &&
        !StateEqual(later.PlanetState, originalPlanet),
        "Successive evaluations preserve earlier snapshots");

      PhysicalStellarSystemState repeated =
        PhysicalStellarSystemSolver.SolveAtAbsoluteTicks(
          triple, ticks);

      Check(
        HierarchyEqual(
          snapshot.StellarState,
          repeated.StellarState) &&
        PlanetEqual(
          snapshot.PlanetaryState,
          repeated.PlanetaryState),
        "Deterministic complete system evaluation");

      // 6. Existing input validation propagation.

      bool nullRejected = false;

      try
      {
        PhysicalStellarSystemSolver.SolveAtAbsoluteTicks(
          null, ticks);
      }
      catch (ArgumentNullException)
      {
        nullRejected = true;
      }

      Check(
        nullRejected,
        "Missing physical system rejected");

      bool nonfiniteRejected = true;

      foreach (double invalidTime in new[]
               {
                 double.NaN,
                 double.PositiveInfinity,
                 double.NegativeInfinity
               })
      {
        bool rejected = false;

        try
        {
          PhysicalStellarSystemSolver.SolveAtPhysicalTime(
            triple, invalidTime);
        }
        catch (ArgumentOutOfRangeException)
        {
          rejected = true;
        }

        nonfiniteRejected &= rejected;
      }

      Check(
        nonfiniteRejected,
        "Nonfinite physical times rejected");

      // 7. Summary.

      string summary =
        "PHYSICAL STELLAR SYSTEM SOLVER VALIDATION\n" +
        $"Tests: {passed + failed}\n" +
        $"Passed: {passed}\n" +
        $"Failed: {failed}\n" +
        $"System fixtures: {systems.Count}\n" +
        $"System instants sampled: {samples}\n" +
        $"Exact stellar state equivalence: " +
        $"{allStellarStatesMatch}\n" +
        $"Exact planetary state equivalence: " +
        $"{allPlanetaryStatesMatch}\n" +
        $"Exact time entry point equivalence: " +
        $"{allTimeEntryPointsMatch}\n" +
        $"Snapshot synchronization: " +
        $"{allSnapshotsSynchronized}";

      if (failed == 0)
        AstraLog.Message(summary);
      else
        AstraLog.Error(summary);
    }
  }
}