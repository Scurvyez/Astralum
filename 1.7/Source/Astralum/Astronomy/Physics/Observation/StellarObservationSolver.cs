using System;
using System.Collections.Generic;
using Astralum.Astronomy.LocalStars.Data;
using Astralum.Astronomy.Physics.Systems;

namespace Astralum.Astronomy.Physics.Observation
{
  /// <summary>
  /// Constructs observational stellar states from an evaluated physical system and its stellar records.
  /// </summary>
  public static class StellarObservationSolver
  {
    public static ObservedStellarSystemState Solve(PhysicalStellarSystemState physicalState,
      IReadOnlyList<SavedLocalStar> stars)
    {
      if (physicalState == null)
        throw new ArgumentNullException(nameof(physicalState));

      if (stars == null)
        throw new ArgumentNullException(nameof(stars));

      if (stars.Count != physicalState.StarCount)
      {
        throw new ArgumentException("Stellar records do not match the physical system.", nameof(stars));
      }

      ObservedStellarState[] observedStars = new ObservedStellarState[stars.Count];

      for (int i = 0; i < stars.Count; i++)
      {
        observedStars[i] = new ObservedStellarState(physicalState, stars[i]);
      }

      return new ObservedStellarSystemState(physicalState, observedStars);
    }
  }
}