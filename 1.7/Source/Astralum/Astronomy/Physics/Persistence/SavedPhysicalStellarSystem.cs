using System;
using System.Collections.Generic;
using Astralum.Astronomy.LocalStars.Data;
using Astralum.Astronomy.Physics.Observer;
using Astralum.Astronomy.Physics.Systems;
using Astralum.Astronomy.Physics.Systems.Hierarchy;
using Astralum.Astronomy.Physics.Systems.Planetary;
using Astralum.Astronomy.Physics.Time;
using Verse;

namespace Astralum.Astronomy.Physics.Persistence
{
  /// <summary>
  /// Serializable representation of a complete physical stellar system.
  /// Stellar properties remain owned by the existing saved local stars.
  /// Derived physical properties are reconstructed rather than serialized.
  /// </summary>
  public sealed class SavedPhysicalStellarSystem : IExposable
  {
    public const int CurrentSchemaVersion = 1;

    public int schemaVersion;
    public string systemId;
    public long epochAbsoluteTicks = long.MinValue;
    
    public SavedObserverFrameData observer;
    public SavedStellarNode root;
    public SavedPlanetaryOrbitalData planet;

    public SavedPhysicalStellarSystem()
    {
    }

    public static SavedPhysicalStellarSystem Capture(PhysicalStellarSystem system)
    {
      if (system == null)
        throw new ArgumentNullException(nameof(system));

      return new SavedPhysicalStellarSystem
      {
        schemaVersion = CurrentSchemaVersion,
        systemId = system.SystemId,
        epochAbsoluteTicks = system.Epoch.AbsoluteTicks,
        root = SavedStellarNode.Capture(system.Root),
        planet = SavedPlanetaryOrbitalData.Capture(system.Planet),
        observer = SavedObserverFrameData.Capture(system.Observer)
      };
    }

    public PhysicalStellarSystem Restore(IEnumerable<SavedLocalStar> localStars)
    {
      if (localStars == null)
        throw new ArgumentNullException(nameof(localStars));

      if (schemaVersion != CurrentSchemaVersion)
      {
        throw new NotSupportedException(
          $"Unsupported astronomical schema version: {schemaVersion}. " + $"Expected version {CurrentSchemaVersion}.");
      }

      if (string.IsNullOrWhiteSpace(systemId))
        throw new InvalidOperationException("Saved physical stellar system has no identity.");

      if (epochAbsoluteTicks == long.MinValue)
        throw new InvalidOperationException("Saved astronomical epoch is missing.");

      if (root == null || planet == null)
        throw new InvalidOperationException("Saved physical stellar system is incomplete.");

      if (observer == null)
      {
        throw new InvalidOperationException("The saved physical stellar system has no observer definition.");
      }
      
      ObserverFrameData restoredObserver = observer.Restore();
      
      Dictionary<string, SavedLocalStar> starsById = new(StringComparer.Ordinal);

      foreach (SavedLocalStar star in localStars)
      {
        if (star == null || string.IsNullOrWhiteSpace(star.Id))
          throw new InvalidOperationException("Saved local star has no valid identity.");

        if (starsById.ContainsKey(star.Id))
          throw new InvalidOperationException($"Duplicate saved local star identity: '{star.Id}'.");

        starsById.Add(star.Id, star);
      }

      double ResolveStellarMass(string starId)
      {
        if (!starsById.TryGetValue(starId, out SavedLocalStar star))
          throw new InvalidOperationException($"Unable to resolve saved local star '{starId}'.");

        return star.mass;
      }

      StellarNode restoredRoot = root.Restore(ResolveStellarMass);
      PlanetaryOrbitalData restoredPlanet = planet.Restore(restoredRoot);

      PhysicalStellarSystem restored = new(systemId, restoredRoot, restoredPlanet,
        new AstronomicalEpoch(epochAbsoluteTicks), restoredObserver);

      if (restored.StarCount != starsById.Count)
        throw new InvalidOperationException(
          "The physical stellar hierarchy does not match " + "the saved local star collection.");

      return restored;
    }

    public void ExposeData()
    {
      Scribe_Values.Look(ref schemaVersion, "schemaVersion", 0, true);
      Scribe_Values.Look(ref systemId, "systemId");
      Scribe_Values.Look(ref epochAbsoluteTicks, "epochAbsoluteTicks", long.MinValue, true);

      Scribe_Deep.Look(ref observer, "observer");
      Scribe_Deep.Look(ref root, "root");
      Scribe_Deep.Look(ref planet, "planet");
    }
  }
}