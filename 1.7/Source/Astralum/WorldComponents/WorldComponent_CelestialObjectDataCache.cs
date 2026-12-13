using System;
using System.Collections.Generic;
using Astralum.Astronomy.BlackHoles;
using Astralum.Astronomy.LocalStars;
using Astralum.Astronomy.Nebulae;
using Astralum.Astronomy.Physics.Persistence;
using Astralum.Astronomy.Physics.Systems;
using Astralum.Astronomy.Pulsars;
using Astralum.Debugging;
using RimWorld.Planet;
using Verse;

namespace Astralum.WorldComponents
{
  public class WorldComponent_CelestialObjectDataCache : WorldComponent
  {
    public SavedLocalStarSystem LocalStarSystem;
    public List<SavedLocalStar> LocalStars = [];
    public List<SavedBlackHole> BlackHoles = [];
    public List<SavedNebula> Nebulae = [];
    public List<SavedPulsar> Pulsars = [];

    // reconstructed runtime astronomical system
    public PhysicalStellarSystem PhysicalSystem { get; private set; }

    public bool HasGeneratedLocalStars => !LocalStars.NullOrEmpty();

    public bool HasSavedPhysicalSystem => LocalStarSystem?.HasPhysicalSystem == true;

    public bool HasPhysicalSystem => PhysicalSystem != null;

    public bool HasGeneratedBlackHoles => !BlackHoles.NullOrEmpty();
    public bool HasGeneratedNebulae => !Nebulae.NullOrEmpty();
    public bool HasGeneratedPulsars => !Pulsars.NullOrEmpty();

    public WorldComponent_CelestialObjectDataCache(World world) : base(world)
    {
    }

    /// <summary>
    /// Captures and publishes a new physical stellar system. The existing local stars remain authoritative.
    /// </summary>
    public void SetPhysicalSystem(PhysicalStellarSystem system)
    {
      if (system == null)
        throw new ArgumentNullException(nameof(system));

      if (LocalStarSystem == null)
        throw new InvalidOperationException("Cannot assign a physical system without a local star system.");

      SavedPhysicalStellarSystem saved = SavedPhysicalStellarSystem.Capture(system);
      PhysicalStellarSystem restored = saved.Restore(LocalStars);

      // ensure the supplied runtime system agrees with the authoritative saved stellar masses
      foreach (StellarBodyNode star in system.Stars)
      {
        if (restored.FindStar(star.StarId).MassSolar != star.MassSolar)
        {
          throw new InvalidOperationException($"Physical stellar mass does not match saved star " + $"'{star.StarId}'.");
        }
      }

      // publish only after successful reconstruction
      LocalStarSystem.physicalSystem = saved;
      PhysicalSystem = restored;
    }

    /// <summary>
    /// Reconstructs the runtime physical system from saved data. Returns false when no valid physical system is available.
    /// </summary>
    public bool RebuildPhysicalSystem()
    {
      PhysicalSystem = null;

      if (!HasSavedPhysicalSystem)
        return false;

      try
      {
        PhysicalSystem = LocalStarSystem.physicalSystem.Restore(LocalStars);

        return true;
      }
      catch (Exception exception) when (
        exception is ArgumentException or InvalidOperationException or NotSupportedException or ArithmeticException)
      {
        AstraLog.Error("Failed to reconstruct the physical stellar system:\n" + exception);

        return false;
      }
    }

    public void ClearLocalStars()
    {
      PhysicalSystem = null;

      LocalStars.Clear();
      LocalStarSystem = null;
    }

    public void ClearBlackHoles() => BlackHoles.Clear();
    public void ClearNebulae() => Nebulae.Clear();
    public void ClearPulsars() => Pulsars.Clear();

    public override void ExposeData()
    {
      base.ExposeData();

      if (Scribe.mode == LoadSaveMode.LoadingVars)
        PhysicalSystem = null;

      Scribe_Deep.Look(ref LocalStarSystem, "LocalStarSystem");
      Scribe_Collections.Look(ref LocalStars, "LocalStars", LookMode.Deep);
      Scribe_Collections.Look(ref BlackHoles, "BlackHoles", LookMode.Deep);
      Scribe_Collections.Look(ref Nebulae, "Nebulae", LookMode.Deep);
      Scribe_Collections.Look(ref Pulsars, "Pulsars", LookMode.Deep);

      if (Scribe.mode != LoadSaveMode.PostLoadInit)
        return;

      LocalStars ??= [];
      BlackHoles ??= [];
      Nebulae ??= [];
      Pulsars ??= [];

      RebuildPhysicalSystem();
    }
  }
}