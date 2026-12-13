using System;
using Astralum.Debugging;

namespace Astralum.Astronomy.Physics.Time
{
  public static class AstronomicalClockValidationUtil
  {
    public static void DebugValidateClock()
    {
      int passed = 0;
      int failed = 0;

      void Report(bool success, string message)
      {
        if (success)
          passed++;
        else
          failed++;

        AstraLog.Message($"{(success ? "PASS" : "FAIL")} | " + message);
      }

      void Check(string name, double actual, double expected, double tolerance = 1e-12d)
      {
        double error = Math.Abs(actual - expected);
        double scale = Math.Max(Math.Abs(expected), 1d);
        double scaledError = error / scale;

        bool success = !double.IsNaN(actual) && !double.IsInfinity(actual) && scaledError <= tolerance;

        Report(
          success,
          $"{name} | " +
          $"Actual: {actual:G17} | " +
          $"Expected: {expected:G17} | " +
          $"Scaled error: {scaledError:E3}"
        );
      }

      void CheckTicks(string name, long actual, long expected)
      {
        Report(actual == expected, $"{name} | Actual: {actual} | Expected: {expected}");
      }

      void CheckInvalidPeriod(string name, double period)
      {
        bool rejected = false;

        try
        {
          _ = new AstronomicalClock(new AstronomicalEpoch(0L), period);
        }
        catch (ArgumentOutOfRangeException)
        {
          rejected = true;
        }

        Report(rejected, $"{name} | Invalid period rejected: {rejected}");
      }

      // calendar constants
      CheckTicks("Ticks per day", AstronomicalCalendar.TicksPerDay, 60_000L);
      CheckTicks("Ticks per quadrum", AstronomicalCalendar.TicksPerQuadrum, 900_000L);
      CheckTicks("Ticks per year", AstronomicalCalendar.TicksPerYear, 3_600_000L);
      CheckTicks("Days per year", AstronomicalCalendar.DaysPerYear, 60L);

      // reference clock with a nonzero epoch
      AstronomicalEpoch epoch = new(100_000L);
      AstronomicalClock clock = new(epoch, 1d);

      CheckTicks("Elapsed ticks at epoch", clock.ElapsedTicksAt(100_000L), 0L);
      Check("Physical time at epoch", clock.ElapsedPhysicalYearsAt(100_000L), 0d);
      CheckTicks("Positive elapsed ticks", clock.ElapsedTicksAt(160_000L), 60_000L);
      CheckTicks("Negative elapsed ticks", clock.ElapsedTicksAt(40_000L), -60_000L);
      Check("One elapsed game day", clock.ElapsedGameDaysAt(160_000L), 1d);
      Check("One elapsed game year", clock.ElapsedGameYearsAt(3_700_000L), 1d);
      Check("One physical year", clock.ElapsedPhysicalYearsAt(3_700_000L), 1d);
      Check("Negative physical time", clock.ElapsedPhysicalYearsAt(40_000L), -1d / 60d);
      Check("Physical days per game day", clock.ElapsedPhysicalDaysAt(160_000L), 6.0875d);
      Check("Physical seconds per tick", clock.PhysicalSecondsPerTick, 8.766d);
      Check("Physical years to ticks", clock.PhysicalYearsToTicks(0.5d), 1_800_000d);
      Check("Physical days to ticks", clock.PhysicalDaysToTicks(365.25d), 3_600_000d);
      Check("Physical seconds to ticks", clock.PhysicalSecondsToTicks(31_557_600d), 3_600_000d);
      CheckTicks("Physical time to absolute ticks", clock.AbsoluteTicksAtPhysicalYears(1d), 3_700_000L);
      CheckTicks("Negative physical time to absolute ticks", clock.AbsoluteTicksAtPhysicalYears(-0.5d), -1_700_000L);

      // alternate planetary orbital period
      AstronomicalClock alternateClock = new(epoch, 2.5d);

      Check("Alternate planetary year", alternateClock.ElapsedPhysicalYearsAt(3_700_000L), 2.5d);
      Check("Alternate physical days per game day", alternateClock.ElapsedPhysicalDaysAt(160_000L), 15.21875d);
      Check("Alternate physical seconds per tick", alternateClock.PhysicalSecondsPerTick, 21.915d);
      Check("Planetary period to game days", alternateClock.PhysicalPeriodToGameDays(2.5d), 60d);
      Check("Binary period to game days", alternateClock.PhysicalPeriodToGameDays(0.25d), 6d);
      Check("Outer period to game days", alternateClock.PhysicalPeriodToGameDays(125d), 3_000d);

      // fractional duration preservation
      Check("Fractional tick duration", clock.PhysicalSecondsToTicks(clock.PhysicalSecondsPerTick * 10.25d), 10.25d);

      // absolute tick round trips
      long sampleTicks = 12_345_678L;

      CheckTicks("Absolute tick round trip", alternateClock.AbsoluteTicksAtPhysicalYears(
        alternateClock.ElapsedPhysicalYearsAt(sampleTicks)), sampleTicks);

      long negativeSampleTicks = -12_345_678L;

      CheckTicks("Negative absolute tick round trip", alternateClock.AbsoluteTicksAtPhysicalYears(
        alternateClock.ElapsedPhysicalYearsAt(negativeSampleTicks)), negativeSampleTicks);

      // distant future evaluation
      long futureTicks = epoch.AbsoluteTicks + 10_000L * AstronomicalCalendar.TicksPerYear;

      Check("Ten thousand game years", alternateClock.ElapsedPhysicalYearsAt(futureTicks), 25_000d);

      CheckTicks(
        "Distant future tick round trip", alternateClock.AbsoluteTicksAtPhysicalYears(
          alternateClock.ElapsedPhysicalYearsAt(futureTicks)), futureTicks);

      // deterministic evaluation
      double initialResult = clock.ElapsedPhysicalYearsAt(sampleTicks);

      _ = clock.ElapsedPhysicalYearsAt(futureTicks);
      _ = clock.ElapsedPhysicalYearsAt(negativeSampleTicks);

      Report(initialResult == clock.ElapsedPhysicalYearsAt(sampleTicks), "Deterministic evaluation order");

      // invalid orbital periods
      CheckInvalidPeriod("Zero orbital period", 0d);
      CheckInvalidPeriod("Negative orbital period", -1d);
      CheckInvalidPeriod("NaN orbital period", double.NaN);
      CheckInvalidPeriod("Infinite orbital period", double.PositiveInfinity);

      AstraLog.Message(
        $"ASTRONOMICAL CLOCK VALIDATION\n" +
        $"Tests: {passed + failed}\n" +
        $"Passed: {passed}\n" +
        $"Failed: {failed}"
      );
    }
  }
}