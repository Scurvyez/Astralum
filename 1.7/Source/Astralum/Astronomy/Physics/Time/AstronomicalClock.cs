using System;

namespace Astralum.Astronomy.Physics.Time
{
  /// <summary>
  /// Converts between RimWorld calendar time and the shared physical timeline of a stellar system.
  /// One RimWorld year represents one physical orbit of the generated planet.
  /// </summary>
  public sealed class AstronomicalClock
  {
    public AstronomicalEpoch Epoch { get; }

    public double PlanetaryOrbitalPeriodYears { get; }

    public double PhysicalYearsPerTick { get; }

    public double PhysicalSecondsPerTick => AstronomicalUnits.YearsToSeconds(PhysicalYearsPerTick);

    public AstronomicalClock(AstronomicalEpoch epoch, double planetaryOrbitalPeriodYears)
    {
      if (double.IsNaN(planetaryOrbitalPeriodYears) || double.IsInfinity(planetaryOrbitalPeriodYears) ||
          planetaryOrbitalPeriodYears <= 0d)
        throw new ArgumentOutOfRangeException(nameof(planetaryOrbitalPeriodYears), 
          "The planetary orbital period must be finite and positive.");

      Epoch = epoch;

      PlanetaryOrbitalPeriodYears = planetaryOrbitalPeriodYears;
      PhysicalYearsPerTick = planetaryOrbitalPeriodYears / AstronomicalCalendar.TicksPerYear;

      if (PhysicalYearsPerTick <= 0d)
        throw new ArgumentOutOfRangeException(nameof(planetaryOrbitalPeriodYears), 
          "The planetary orbital period is too small.");
    }

    // elapsed calendar time
    public long ElapsedTicksAt(long absoluteTicks)
    {
      return Epoch.ElapsedTicksAt(absoluteTicks);
    }

    public double ElapsedGameDaysAt(long absoluteTicks)
    {
      return ElapsedTicksAt(absoluteTicks) / (double)AstronomicalCalendar.TicksPerDay;
    }

    public double ElapsedGameYearsAt(long absoluteTicks)
    {
      return ElapsedTicksAt(absoluteTicks) / (double)AstronomicalCalendar.TicksPerYear;
    }

    // elapsed physical time
    public double ElapsedPhysicalYearsAt(long absoluteTicks)
    {
      return ElapsedTicksAt(absoluteTicks) * PhysicalYearsPerTick;
    }

    public double ElapsedPhysicalDaysAt(long absoluteTicks)
    {
      return AstronomicalUnits.YearsToDays(ElapsedPhysicalYearsAt(absoluteTicks));
    }

    public double ElapsedPhysicalSecondsAt(long absoluteTicks)
    {
      return AstronomicalUnits.YearsToSeconds(ElapsedPhysicalYearsAt(absoluteTicks));
    }

    // duration conversions
    public double PhysicalYearsToTicks(double physicalYears)
    {
      return physicalYears / PhysicalYearsPerTick;
    }

    public double PhysicalDaysToTicks(double physicalDays)
    {
      return PhysicalYearsToTicks(AstronomicalUnits.DaysToYears(physicalDays));
    }

    public double PhysicalSecondsToTicks(double physicalSeconds)
    {
      return PhysicalYearsToTicks(AstronomicalUnits.SecondsToYears(physicalSeconds));
    }

    public double PhysicalPeriodToGameDays(double physicalPeriodYears)
    {
      return PhysicalYearsToTicks(physicalPeriodYears) / AstronomicalCalendar.TicksPerDay;
    }

    // absolute time conversion
    public long AbsoluteTicksAtPhysicalYears(double elapsedPhysicalYears)
    {
      double elapsedTicks = PhysicalYearsToTicks(elapsedPhysicalYears);

      if (double.IsNaN(elapsedTicks) || double.IsInfinity(elapsedTicks))
        throw new ArgumentOutOfRangeException(nameof(elapsedPhysicalYears));

      long roundedTicks = checked((long)Math.Round(elapsedTicks, MidpointRounding.AwayFromZero));

      return checked(Epoch.AbsoluteTicks + roundedTicks);
    }
  }
}