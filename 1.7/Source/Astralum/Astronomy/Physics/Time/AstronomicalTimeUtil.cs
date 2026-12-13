using System;
using Verse;

namespace Astralum.Astronomy.Physics.Time
{
  /// <summary>
  /// Provides the bridge between RimWorld's absolute tick counter and Astralum's astronomical clock.
  /// </summary>
  public static class AstronomicalTimeUtil
  {
    public static bool HasLiveGameTime => Current.ProgramState == ProgramState.Playing;

    public static long CurrentAbsoluteTicks =>
      !HasLiveGameTime 
        ? throw new InvalidOperationException("Live astronomical game time is unavailable.") 
        : GenTicks.TicksAbs;

    public static long CurrentAbsoluteTicksOrEpoch(AstronomicalEpoch epoch)
    {
      return HasLiveGameTime
        ? CurrentAbsoluteTicks
        : epoch.AbsoluteTicks;
    }

    public static double CurrentPhysicalYears(AstronomicalClock clock)
    {
      long absoluteTicks = CurrentAbsoluteTicksOrEpoch(clock.Epoch);

      return clock.ElapsedPhysicalYearsAt(absoluteTicks);
    }
  }
}