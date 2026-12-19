using System;
using System.Collections.Generic;
using Astralum.Astronomy.BlackHoles;
using Astralum.Astronomy.Comets;
using Astralum.Astronomy.LocalStars.Data;
using Astralum.Astronomy.LocalStars.Generation;
using Astralum.Astronomy.Nebulae;
using Astralum.Astronomy.Physics.Observation;
using Astralum.Astronomy.Physics.Persistence;
using Astralum.Astronomy.Physics.Systems;
using Astralum.Astronomy.Physics.Time;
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
    public List<SavedComet> Comets = [];

    // reconstructed runtime astronomical system
    public PhysicalStellarSystem PhysicalSystem { get; private set; }
    private ObservedStellarSystemState cachedObservedState;
    private PhysicalStellarSystemState cachedCometPhysicalState;
    
    private readonly List<ObservedCometState> cachedCometStates = [];

    public bool HasGeneratedLocalStars => !LocalStars.NullOrEmpty();

    public bool HasGeneratedBlackHoles => !BlackHoles.NullOrEmpty();
    public bool HasGeneratedNebulae => !Nebulae.NullOrEmpty();
    public bool HasGeneratedPulsars => !Pulsars.NullOrEmpty();
    public bool CometsGenerated;

    public WorldComponent_CelestialObjectDataCache(World world) : base(world)
    {
    }
    
    public override void FinalizeInit(bool fromLoad)
    {
      base.FinalizeInit(fromLoad);

      LocalStarGenerationUtil.EnsureGenerated();
      
      // comet generation requires the physical stellar system to be available first
      CometGenerationUtil.EnsureGenerated();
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

      LocalStarSystem.physicalSystem = SavedPhysicalStellarSystem.Capture(system);

      PhysicalSystem = system;
      
      Comets.Clear();
      CometsGenerated = false;

      InvalidateObservedState();
    }

    /// <summary>
    /// Reconstructs the runtime physical system from saved data. Returns false when no valid physical system is available.
    /// </summary>
    private void RebuildPhysicalSystem()
    {
      PhysicalSystem = null;
      InvalidateObservedState();

      if (LocalStarSystem?.physicalSystem == null)
      {
        if (HasGeneratedLocalStars)
          AstraLog.Error("Saved local stars have no physical stellar system.");

        return;
      }

      try
      {
        PhysicalSystem = LocalStarSystem.physicalSystem.Restore(LocalStars);
      }
      catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or
          NotSupportedException or ArithmeticException)
      {
        AstraLog.Error("Failed to reconstruct the physical stellar system:\n" + exception);
      }
    }
    
    /// <summary>
    /// Returns the observational snapshot at the specified absolute tick, reusing the most recent evaluation when possible.
    /// </summary>
    public ObservedStellarSystemState GetObservedStateAtAbsoluteTicks(long absoluteTicks)
    {
      PhysicalStellarSystem system = PhysicalSystem;

      if (system == null)
        return null;

      if (cachedObservedState != null && ReferenceEquals(cachedObservedState.System, system) &&
          cachedObservedState.AbsoluteTicks == absoluteTicks)
      {
        return cachedObservedState;
      }

      PhysicalStellarSystemState physicalState = PhysicalStellarSystemSolver.SolveAtAbsoluteTicks(system, absoluteTicks);

      cachedObservedState = StellarObservationSolver.Solve(physicalState, LocalStars);

      return cachedObservedState;
    }
    
    /// <summary>
    /// Returns the current observational snapshot, using the astronomical epoch when live game time is unavailable.
    /// </summary>
    public ObservedStellarSystemState GetCurrentObservedState()
    {
      if (PhysicalSystem == null)
        return null;

      long absoluteTicks = AstronomicalTimeUtil.CurrentAbsoluteTicksOrEpoch(PhysicalSystem.Epoch);

      return GetObservedStateAtAbsoluteTicks(absoluteTicks);
    }
    
    public IReadOnlyList<ObservedCometState> GetCurrentCometStates()
    {
      if (Comets.NullOrEmpty() || PhysicalSystem == null)
      {
        cachedCometPhysicalState = null;
        cachedCometStates.Clear();

        return cachedCometStates;
      }

      ObservedStellarSystemState observed = GetCurrentObservedState();

      if (observed == null)
      {
        cachedCometPhysicalState = null;
        cachedCometStates.Clear();

        return cachedCometStates;
      }

      PhysicalStellarSystemState physical = observed.PhysicalState;

      if (ReferenceEquals(cachedCometPhysicalState, physical))
        return cachedCometStates;

      cachedCometStates.Clear();

      foreach (SavedComet comet in Comets)
      {
        if (CometObservationUtil.TryObserve(comet, physical, LocalStars, out ObservedCometState cometState))
        {
          cachedCometStates.Add(cometState);
        }
      }

      cachedCometPhysicalState = physical;

      return cachedCometStates;
    }
    
    public bool TryGetObservedCometState(string cometId, out ObservedCometState state)
    {
      IReadOnlyList<ObservedCometState> states = GetCurrentCometStates();

      for (int i = 0; i < states.Count; i++)
      {
        if (states[i].CometId == cometId)
        {
          state = states[i];
          return true;
        }
      }

      state = null;
      return false;
    }
    
    private void InvalidateObservedState()
    {
      cachedObservedState = null;

      cachedCometPhysicalState = null;
      cachedCometStates.Clear();
    }

    public void ClearLocalStars()
    {
      PhysicalSystem = null;
      InvalidateObservedState();

      LocalStars.Clear();
      LocalStarSystem = null;
      
      Comets.Clear();
      CometsGenerated = false;
    }

    public void ClearBlackHoles() => BlackHoles.Clear();
    public void ClearNebulae() => Nebulae.Clear();
    public void ClearPulsars() => Pulsars.Clear();

    public override void ExposeData()
    {
      base.ExposeData();

      if (Scribe.mode == LoadSaveMode.LoadingVars)
      {
        PhysicalSystem = null;
        InvalidateObservedState();
      }

      Scribe_Deep.Look(ref LocalStarSystem, "LocalStarSystem");
      Scribe_Collections.Look(ref LocalStars, "LocalStars", LookMode.Deep);
      Scribe_Collections.Look(ref BlackHoles, "BlackHoles", LookMode.Deep);
      Scribe_Collections.Look(ref Nebulae, "Nebulae", LookMode.Deep);
      Scribe_Collections.Look(ref Pulsars, "Pulsars", LookMode.Deep);
      Scribe_Collections.Look(ref Comets, "Comets", LookMode.Deep);
      Scribe_Values.Look(ref CometsGenerated, "CometsGenerated", false);

      if (Scribe.mode != LoadSaveMode.PostLoadInit)
        return;

      LocalStars ??= [];
      BlackHoles ??= [];
      Nebulae ??= [];
      Pulsars ??= [];
      Comets ??= [];

      RebuildPhysicalSystem();
    }
  }
}