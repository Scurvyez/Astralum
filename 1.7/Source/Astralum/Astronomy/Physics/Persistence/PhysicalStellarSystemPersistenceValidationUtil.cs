using System;
using System.Collections.Generic;
using System.Linq;
using Astralum.Astronomy.LocalStars;
using Astralum.Astronomy.Physics.Observer;
using Astralum.Astronomy.Physics.Systems;
using Astralum.Astronomy.Physics.Systems.Reference;
using Astralum.Astronomy.Physics.Time;
using Astralum.Debugging;
using Astralum.WorldComponents;
using RimWorld.Planet;

namespace Astralum.Astronomy.Physics.Persistence
{
  public static class PhysicalStellarSystemPersistenceValidationUtil
  {
    public static void DebugValidatePhysicalSystemPersistence()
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

      List<SavedLocalStar> CreateLocalStars(PhysicalStellarSystem system)
      {
        return system.Stars.Select(star => new SavedLocalStar
        {
          id = star.StarId,
          mass = (float)star.MassSolar
        }).ToList();
      }

      PhysicalStellarSystem CreateAuthoritativeSystem(PhysicalStellarSystem reference, List<SavedLocalStar> localStars)
      {
        StellarNode root =
          SavedStellarNode.Capture(reference.Root).Restore(
            starId => localStars.Single(
              star => star.Id == starId).mass);

        PlanetaryOrbitalData planet = SavedPlanetaryOrbitalData
            .Capture(reference.Planet)
            .Restore(root);

        return new PhysicalStellarSystem(reference.SystemId, root, planet, reference.Epoch, 
          new ObserverFrameData(0d, 0d, 0d));
      }

      // 1. complete round trips across all five configurations
      foreach (PhysicalStellarSystem reference in ReferenceStellarSystems.CreateAll())
      {
        List<SavedLocalStar> localStars = CreateLocalStars(reference);
        PhysicalStellarSystem original = CreateAuthoritativeSystem(reference, localStars);
        SavedPhysicalStellarSystem saved = SavedPhysicalStellarSystem.Capture(original);
        PhysicalStellarSystem restored = saved.Restore(localStars);

        Check(saved.schemaVersion ==
              SavedPhysicalStellarSystem.CurrentSchemaVersion &&
              restored.SystemId == original.SystemId &&
              restored.Configuration == original.Configuration &&
              restored.StarCount == original.StarCount &&
              restored.BinaryCount == original.BinaryCount &&
              restored.TotalMassSolar == original.TotalMassSolar &&
              restored.Epoch.AbsoluteTicks ==
              original.Epoch.AbsoluteTicks &&
              restored.PlanetaryPeriodYears ==
              original.PlanetaryPeriodYears &&
              ReferenceEquals(
                restored.Planet.Host,
                restored.FindNode(original.Planet.HostNodeId)) &&
              !ReferenceEquals(restored.Root, original.Root),
          $"{original.Configuration}: complete system round trip");
      }

      // 2. astronomical epoch and clock continuity
      PhysicalStellarSystem referenceSystem = ReferenceStellarSystems
        .Create(StellarSystemConfiguration.TripleCircumbinary, new AstronomicalEpoch(987654L));
      List<SavedLocalStar> stars = CreateLocalStars(referenceSystem);
      PhysicalStellarSystem originalSystem = CreateAuthoritativeSystem(referenceSystem, stars);

      SavedPhysicalStellarSystem Capture()
      {
        return SavedPhysicalStellarSystem.Capture(originalSystem);
      }

      PhysicalStellarSystem restoredSystem = Capture().Restore(stars);

      const long observationTicks = 12345678L;

      Check(
        restoredSystem.Epoch.AbsoluteTicks == 987654L &&
        restoredSystem.Clock.ElapsedPhysicalYearsAt(observationTicks) == 
        originalSystem.Clock.ElapsedPhysicalYearsAt(observationTicks),
        "Astronomical epoch and clock continuity");

      // 3. authoritative stellar properties
      stars[0].mass = 1.5f;

      PhysicalStellarSystem updatedSystem = Capture().Restore(stars);

      Check(updatedSystem.FindStar(stars[0].Id).MassSolar == 1.5d &&
            updatedSystem.TotalMassSolar >
            originalSystem.TotalMassSolar &&
            updatedSystem.PlanetaryPeriodYears <
            originalSystem.PlanetaryPeriodYears,
        "Physical system uses authoritative stellar masses");

      stars[0].mass = 1f;

      // 4. unsupported or incomplete persistence data
      SavedPhysicalStellarSystem candidate = Capture();
      candidate.schemaVersion = 0;

      CheckRejected<NotSupportedException>("Missing schema version rejected", () => 
        candidate.Restore(stars));

      candidate = Capture();
      candidate.schemaVersion = SavedPhysicalStellarSystem.CurrentSchemaVersion + 1;

      CheckRejected<NotSupportedException>("Unsupported schema version rejected", () =>
        candidate.Restore(stars));

      candidate = Capture();
      candidate.epochAbsoluteTicks = long.MinValue;

      CheckRejected<InvalidOperationException>("Missing astronomical epoch rejected", () => 
        candidate.Restore(stars));

      candidate = Capture();
      candidate.root = null;

      CheckRejected<InvalidOperationException>("Missing stellar hierarchy rejected", () => 
        candidate.Restore(stars));

      candidate = Capture();
      candidate.planet = null;

      CheckRejected<InvalidOperationException>("Missing planetary data rejected", () => 
        candidate.Restore(stars));

      // 5. stellar collection correspondence
      List<SavedLocalStar> missingStar = new(stars);
      missingStar.RemoveAt(0);

      CheckRejected<InvalidOperationException>("Missing referenced local star rejected", () => 
        Capture().Restore(missingStar));

      List<SavedLocalStar> duplicateStar = new(stars)
      {
        stars[0]
      };

      CheckRejected<InvalidOperationException>("Duplicate local star identity rejected", () => 
        Capture().Restore(duplicateStar));

      List<SavedLocalStar> extraStar = new(stars)
      {
        new SavedLocalStar
        {
          id = "star_unreferenced",
          mass = 1f
        }
      };

      CheckRejected<InvalidOperationException>("Unreferenced local star rejected", () => 
        Capture().Restore(extraStar));

      string summary =
        "PHYSICAL SYSTEM PERSISTENCE VALIDATION\n" +
        $"Tests: {passed + failed}\n" +
        $"Passed: {passed}\n" +
        $"Failed: {failed}";

      if (failed == 0)
        AstraLog.Message(summary);
      else
        AstraLog.Error(summary);
    }
    
    
    public static void DebugValidateLocalStarSystemIntegration()
    {
      PhysicalStellarSystem reference = ReferenceStellarSystems.Create(StellarSystemConfiguration.TripleCircumbinary);

      SavedLocalStarSystem savedSystem = new()
      {
        systemName = "Persistence Integration Test",
        innerSeparation = 1.25f,
        outerSeparation = 2.25f
      };

      bool initiallyAbsent = !savedSystem.HasPhysicalSystem;

      savedSystem.physicalSystem = SavedPhysicalStellarSystem.Capture(reference);

      bool attached = savedSystem.HasPhysicalSystem && savedSystem.physicalSystem.systemId == reference.SystemId;

      bool existingDataPreserved =
        savedSystem.systemName == "Persistence Integration Test" &&
        savedSystem.innerSeparation == 1.25f && savedSystem.outerSeparation == 2.25f;

      savedSystem.physicalSystem = null;

      bool detached = !savedSystem.HasPhysicalSystem;

      if (initiallyAbsent && attached && existingDataPreserved && detached)
      {
        AstraLog.Message(
          "LOCAL STAR SYSTEM INTEGRATION\n" +
          "Tests: 4\n" +
          "Passed: 4\n" +
          "Failed: 0");
      }
      else
      {
        AstraLog.Error(
          "LOCAL STAR SYSTEM INTEGRATION FAILED\n" +
          $"Initially absent: {initiallyAbsent}\n" +
          $"Attached: {attached}\n" +
          $"Existing data preserved: {existingDataPreserved}\n" +
          $"Detached: {detached}");
      }
    }
    
    public static void DebugValidatePhysicalSystemLifecycle(World world)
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

      // isolated cache; never registered with the actual world
      WorldComponent_CelestialObjectDataCache cache = new(world);

      Check(!cache.HasGeneratedLocalStars && !cache.HasSavedPhysicalSystem && !cache.HasPhysicalSystem,
        "Initial empty cache");

      PhysicalStellarSystem reference = ReferenceStellarSystems.Create(StellarSystemConfiguration.TripleCircumbinary);

      cache.LocalStarSystem = new SavedLocalStarSystem
      {
        systemName = "Lifecycle Validation"
      };

      cache.LocalStars = reference.Stars.Select(star => new SavedLocalStar
      {
        id = star.StarId,
        mass = (float)star.MassSolar
      }).ToList();

      Check(cache.HasGeneratedLocalStars &&
            !cache.HasSavedPhysicalSystem &&
            !cache.HasPhysicalSystem &&
            !cache.RebuildPhysicalSystem(),
        "Generated stars without physical data");

      // construct the system from authoritative saved stellar masses
      PhysicalStellarSystem system = SavedPhysicalStellarSystem.Capture(reference).Restore(cache.LocalStars);

      cache.SetPhysicalSystem(system);

      Check(
        cache.HasSavedPhysicalSystem &&
        cache.HasPhysicalSystem &&
        cache.PhysicalSystem.SystemId == system.SystemId,
        "Physical system publication");

      PhysicalStellarSystem cached = cache.PhysicalSystem;

      Check(ReferenceEquals(cached, cache.PhysicalSystem), "Runtime system instance remains cached");

      Check(cache.RebuildPhysicalSystem() &&
            cache.HasPhysicalSystem &&
            !ReferenceEquals(cached, cache.PhysicalSystem) &&
            cache.PhysicalSystem.PlanetaryPeriodYears == cached.PlanetaryPeriodYears &&
            cache.PhysicalSystem.Epoch.AbsoluteTicks == cached.Epoch.AbsoluteTicks,
        "Runtime reconstruction");

      // verify unsuccessful publication preserves existing data
      SavedPhysicalStellarSystem previousSaved = cache.LocalStarSystem.physicalSystem;
      PhysicalStellarSystem previousRuntime = cache.PhysicalSystem;

      bool rejected = false;

      try
      {
        // reference masses differ from float-promoted saved masses
        cache.SetPhysicalSystem(reference);
      }
      catch (InvalidOperationException)
      {
        rejected = true;
      }

      Check(rejected &&
            ReferenceEquals(previousSaved, cache.LocalStarSystem.physicalSystem) &&
            ReferenceEquals(previousRuntime, cache.PhysicalSystem),
        "Failed publication preserves previous system");

      // removing persisted physical data invalidates the runtime instance on reconstruction
      cache.LocalStarSystem.physicalSystem = null;

      Check(!cache.RebuildPhysicalSystem() &&
            !cache.HasSavedPhysicalSystem &&
            !cache.HasPhysicalSystem &&
            cache.HasGeneratedLocalStars,
        "Missing physical data invalidates runtime cache");

      cache.SetPhysicalSystem(system);
      cache.ClearLocalStars();

      Check(!cache.HasGeneratedLocalStars &&
            !cache.HasSavedPhysicalSystem &&
            !cache.HasPhysicalSystem &&
            cache.LocalStarSystem == null,
        "Clearing local stars invalidates all system data");

      string summary =
        "PHYSICAL SYSTEM LIFECYCLE VALIDATION\n" +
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