using System;
using Astralum.Astronomy.Physics.Systems;
using Astralum.Astronomy.Physics.Systems.Reference;
using Astralum.Debugging;

namespace Astralum.Astronomy.Physics.Persistence
{
  public static class PlanetaryOrbitPersistenceValidationUtil
  {
    public static void DebugValidatePlanetaryOrbitPersistence()
    {
      int passed = 0;
      int failed = 0;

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

      // 1. round trips across all five reference configurations
      foreach (PhysicalStellarSystem system in ReferenceStellarSystems.CreateAll())
      {
        SavedPlanetaryOrbitalData saved = SavedPlanetaryOrbitalData.Capture(system.Planet);
        StellarNode restoredRoot = SavedStellarNode.Capture(system.Root)
          .Restore(starId => system.FindStar(starId).MassSolar);
        PlanetaryOrbitalData restored = saved.Restore(restoredRoot);
        StellarNode expectedHost = StellarHierarchyUtil.FindNode(restoredRoot, system.Planet.HostNodeId);

        Check(
          restored.HostNodeId == system.Planet.HostNodeId &&
          ReferenceEquals(restored.Host, expectedHost) &&
          !ReferenceEquals(restored.Host, system.Planet.Host) &&
          restored.OrbitType == system.Planet.OrbitType &&
          restored.OrbitalPeriodYears ==
            system.Planet.OrbitalPeriodYears &&
          restored.Orbit.SemiMajorAxisAU ==
            system.Planet.Orbit.SemiMajorAxisAU &&
          restored.Orbit.Eccentricity ==
            system.Planet.Orbit.Eccentricity,
          $"{system.Configuration}: planetary orbit round trip");
      }

      // 2. independent runtime ownership
      PhysicalStellarSystem reference = ReferenceStellarSystems.Create(StellarSystemConfiguration.TripleCircumbinary);
      SavedPlanetaryOrbitalData candidate = SavedPlanetaryOrbitalData.Capture(reference.Planet);
      PlanetaryOrbitalData restoredPlanet = candidate.Restore(reference.Root);

      candidate.orbit.semiMajorAxisAU = 5d;

      Check(restoredPlanet.SemiMajorAxisAU == reference.Planet.SemiMajorAxisAU &&
            !ReferenceEquals(restoredPlanet, reference.Planet),
        "Saved data mutation does not modify runtime planets");

      // 3. invalid persistence data
      candidate = SavedPlanetaryOrbitalData.Capture(reference.Planet);
      candidate.hostNodeId = "node_missing";

      CheckRejected<ArgumentException>("Unresolved planetary host rejected", () => 
        candidate.Restore(reference.Root));

      candidate = SavedPlanetaryOrbitalData.Capture(reference.Planet);
      candidate.hostNodeId = null;

      CheckRejected<ArgumentException>("Missing planetary host rejected", () => candidate.Restore(reference.Root));

      candidate = SavedPlanetaryOrbitalData.Capture(reference.Planet);
      candidate.orbit = null;

      CheckRejected<InvalidOperationException>("Missing planetary orbit rejected", () => 
        candidate.Restore(reference.Root));

      candidate = SavedPlanetaryOrbitalData.Capture(reference.Planet);
      candidate.orbit.eccentricity = 1d;

      CheckRejected<ArgumentOutOfRangeException>("Invalid saved planetary orbit rejected", () =>
        candidate.Restore(reference.Root));
      
      string summary =
        "PLANETARY ORBIT PERSISTENCE VALIDATION\n" +
        $"Tests: {passed + failed}\n" +
        $"Passed: {passed}\n" +
        $"Failed: {failed}";

      if (failed == 0)
        AstraLog.Message(summary);
      else
        AstraLog.Error(summary);
    }
  }
}