using Astralum.API;
using Astralum.Astronomy.Physics.Time;
using LudeonTK;
using Verse;

namespace Astralum.Debugging
{
  public static class DebugActions
  {
    [DebugAction("Astralum", "Validate celestial reference frames", allowedGameStates = AllowedGameStates.Playing)]
    public static void DebugValidateCelestialReferenceFrames()
    {
      CelestialTransformUtil.DebugValidateReferenceFrames();
    }
    
    
    [DebugAction("Astralum", "Inspect astronomical clock", allowedGameStates = AllowedGameStates.Playing)]
    public static void DebugInspectAstronomicalClock()
    {
      // temporary reference epoch and planetary period
      AstronomicalEpoch epoch = new(0L);
      AstronomicalClock clock = new(epoch, planetaryOrbitalPeriodYears: 1d);

      long absoluteTicks = AstronomicalTimeUtil.CurrentAbsoluteTicks;

      AstraLog.Message(
        $"LIVE ASTRONOMICAL CLOCK\n" +
        $"Program state: {Current.ProgramState}\n" +
        $"Absolute ticks: {absoluteTicks}\n" +
        $"Epoch ticks: {epoch.AbsoluteTicks}\n" +
        $"Elapsed ticks: {clock.ElapsedTicksAt(absoluteTicks)}\n" +
        $"Elapsed game days: " + $"{clock.ElapsedGameDaysAt(absoluteTicks):F8}\n" +
        $"Elapsed game years: " + $"{clock.ElapsedGameYearsAt(absoluteTicks):F8}\n" +
        $"Elapsed physical years: " + $"{clock.ElapsedPhysicalYearsAt(absoluteTicks):F8}\n" +
        $"Elapsed physical days: " + $"{clock.ElapsedPhysicalDaysAt(absoluteTicks):F8}\n" +
        $"Physical seconds per tick: " + $"{clock.PhysicalSecondsPerTick:F8}"
      );
    }
  }
}