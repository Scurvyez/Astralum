namespace Astralum.Astronomy.Physics.Time
{
  /// <summary>
  /// Defines the RimWorld calendar conventions used by Astralum's astronomical simulation.
  /// </summary>
  public static class AstronomicalCalendar
  {
    public const long TicksPerHour = 2_500L;
    public const long HoursPerDay = 24L;
    public const long DaysPerQuadrum = 15L;
    public const long QuadrumsPerYear = 4L;
    public const long TicksPerDay = TicksPerHour * HoursPerDay;
    public const long DaysPerYear = DaysPerQuadrum * QuadrumsPerYear;
    public const long TicksPerQuadrum = TicksPerDay * DaysPerQuadrum;
    public const long TicksPerYear = TicksPerDay * DaysPerYear;
  }
}