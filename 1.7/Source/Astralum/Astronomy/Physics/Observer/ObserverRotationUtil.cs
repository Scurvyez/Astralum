using System;
using Astralum.Astronomy.Physics.Orbits;
using Astralum.Astronomy.Physics.Time;

namespace Astralum.Astronomy.Physics.Observer
{
  /// <summary>
  /// Defines the relationship between mean solar time and prograde sidereal observer rotation.
  /// </summary>
  public static class ObserverRotationUtil
  {
    public const double MeanSolarDayTicks = AstronomicalCalendar.TicksPerDay;
    public const double MeanSolarRotationsPerYear = AstronomicalCalendar.DaysPerYear;
    public const double SiderealRotationsPerYear = MeanSolarRotationsPerYear + 1d;
    public const double SiderealDayTicks = AstronomicalCalendar.TicksPerYear / SiderealRotationsPerYear;
    public const double MeanSolarAngularVelocityRadiansPerTick = AstronomicalConstants.TwoPi / MeanSolarDayTicks;
    public const double SiderealAngularVelocityRadiansPerTick = AstronomicalConstants.TwoPi / SiderealDayTicks;
    
    public static double RotationalPhaseAtElapsedTicks(ObserverFrameData observer, long elapsedTicks)
    {
      if (observer == null)
        throw new ArgumentNullException(nameof(observer));

      if (observer.ObliquityRadians >= Math.PI / 2d)
      {
        throw new NotSupportedException("Only prograde observer rotation is supported.");
      }

      const long ticksPerYear = AstronomicalCalendar.TicksPerYear;
      const long rotationsPerYear = (long)SiderealRotationsPerYear;

      long reducedTicks = elapsedTicks % ticksPerYear;

      if (reducedTicks < 0L)
        reducedTicks += ticksPerYear;

      long rotationalNumerator = (reducedTicks * rotationsPerYear) % ticksPerYear;

      double phaseAdvance = AstronomicalConstants.TwoPi * (rotationalNumerator / (double)ticksPerYear);

      return KeplerianOrbitUtil.NormalizeAngleRadians(observer.RotationalPhaseAtEpochRadians + phaseAdvance);
    }

    public static double RotationalPhaseAtAbsoluteTicks(ObserverFrameData observer, AstronomicalEpoch epoch,
      long absoluteTicks)
    {
      return RotationalPhaseAtElapsedTicks(observer, epoch.ElapsedTicksAt(absoluteTicks));
    }
    
    public static double RotationalPhaseAtPhysicalTime(ObserverFrameData observer, AstronomicalClock clock,
      double elapsedPhysicalYears)
    {
      if (observer == null)
        throw new ArgumentNullException(nameof(observer));

      if (clock == null)
        throw new ArgumentNullException(nameof(clock));

      if (double.IsNaN(elapsedPhysicalYears) || double.IsInfinity(elapsedPhysicalYears))
      {
        throw new ArgumentOutOfRangeException(nameof(elapsedPhysicalYears));
      }

      if (observer.ObliquityRadians >= Math.PI / 2d)
      {
        throw new NotSupportedException("Only prograde observer rotation is supported.");
      }

      double orbitalPeriod = clock.PlanetaryOrbitalPeriodYears;
      double reducedPhysicalYears = elapsedPhysicalYears % orbitalPeriod;
      double elapsedGameYears = reducedPhysicalYears / orbitalPeriod;

      double phaseAdvance = AstronomicalConstants.TwoPi * SiderealRotationsPerYear * elapsedGameYears;

      return KeplerianOrbitUtil.NormalizeAngleRadians(observer.RotationalPhaseAtEpochRadians + phaseAdvance);
    }
  }
}