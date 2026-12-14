using System;
using System.Collections.Generic;
using Astralum.Astronomy.Physics.Systems;

namespace Astralum.Astronomy.Physics.Observation
{
  /// <summary>
  /// Instantaneous observational state of a complete physical stellar system.
  /// </summary>
  public sealed class ObservedStellarSystemState
  {
    private readonly Dictionary<string, ObservedStellarState> starsById;

    public PhysicalStellarSystemState PhysicalState { get; }

    public PhysicalStellarSystem System => PhysicalState.System;

    public IReadOnlyList<ObservedStellarState> Stars { get; }

    public int StarCount => Stars.Count;

    public long? AbsoluteTicks => PhysicalState.AbsoluteTicks;

    public double ElapsedPhysicalYears => PhysicalState.ElapsedPhysicalYears;

    internal ObservedStellarSystemState(PhysicalStellarSystemState physicalState, ObservedStellarState[] stars)
    {
      PhysicalState = physicalState;

      Stars = Array.AsReadOnly(stars);

      starsById = new(stars.Length, StringComparer.Ordinal);

      foreach (ObservedStellarState star in stars)
        starsById.Add(star.StarId, star);
    }

    public bool TryGetStarState(string starId, out ObservedStellarState state)
    {
      if (!string.IsNullOrEmpty(starId))
        return starsById.TryGetValue(starId, out state);

      state = null;
      return false;
    }

    public ObservedStellarState GetStarState(string starId)
    {
      if (TryGetStarState(starId, out ObservedStellarState state))
        return state;

      throw new KeyNotFoundException($"No observed stellar state exists for '{starId}'.");
    }
  }
}