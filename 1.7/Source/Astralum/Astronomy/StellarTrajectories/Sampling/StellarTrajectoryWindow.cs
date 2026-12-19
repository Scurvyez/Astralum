using System;

namespace Astralum.Astronomy.StellarTrajectories.Sampling
{
  /// <summary>
  /// Represents an immutable physical time interval centered on a specified astronomical observation time.
  /// All temporal values are expressed in elapsed physical years relative to the astronomical epoch.
  /// </summary>
  public sealed class StellarTrajectoryWindow
  {
    public double StartPhysicalYears { get; }

    public double CenterPhysicalYears { get; }

    public double EndPhysicalYears { get; }

    public double DurationPhysicalYears => EndPhysicalYears - StartPhysicalYears;

    public double PastDurationPhysicalYears => CenterPhysicalYears - StartPhysicalYears;

    public double FutureDurationPhysicalYears => EndPhysicalYears - CenterPhysicalYears;

    public StellarTrajectoryWindow(double centerPhysicalYears, double durationPhysicalYears)
    {
      if (!double.IsFinite(centerPhysicalYears))
        throw new ArgumentOutOfRangeException(nameof(centerPhysicalYears), "The window center must be finite.");

      if (!double.IsFinite(durationPhysicalYears) || durationPhysicalYears <= 0d)
      {
        throw new ArgumentOutOfRangeException(nameof(durationPhysicalYears), "The window duration must be finite and positive.");
      }

      double halfDuration = durationPhysicalYears * 0.5d;
      double startPhysicalYears = centerPhysicalYears - halfDuration;
      double endPhysicalYears = centerPhysicalYears + halfDuration;

      if (!double.IsFinite(startPhysicalYears) || !double.IsFinite(endPhysicalYears))
      {
        throw new ArgumentException("The sampling window boundaries must be finite.");
      }

      if (startPhysicalYears >= centerPhysicalYears || endPhysicalYears <= centerPhysicalYears)
      {
        throw new ArgumentException("The sampling window cannot be represented at the specified physical time.");
      }

      double actualDuration = endPhysicalYears - startPhysicalYears;

      if (!double.IsFinite(actualDuration) || actualDuration <= 0d)
      {
        throw new ArgumentException("The resulting sampling window duration must be finite and positive.");
      }

      StartPhysicalYears = startPhysicalYears;
      CenterPhysicalYears = centerPhysicalYears;
      EndPhysicalYears = endPhysicalYears;
    }

    /// <summary>
    /// Creates a sampling window spanning one complete physical planetary orbital period.
    /// </summary>
    public static StellarTrajectoryWindow ForPlanetaryPeriod(double centerPhysicalYears, double planetaryPeriodYears)
    {
      return new StellarTrajectoryWindow(centerPhysicalYears, planetaryPeriodYears);
    }

    /// <summary>
    /// Determines whether the specified physical time lies within the inclusive sampling window boundaries.
    /// </summary>
    public bool ContainsPhysicalTime(double elapsedPhysicalYears)
    {
      return double.IsFinite(elapsedPhysicalYears) &&
             elapsedPhysicalYears >= StartPhysicalYears &&
             elapsedPhysicalYears <= EndPhysicalYears;
    }

    /// <summary>
    /// Calculates a uniformly distributed sample time.
    /// The sample count must be odd so that the start, center and end times are explicitly represented.
    /// </summary>
    public double GetUniformSamplePhysicalYears(int sampleIndex, int sampleCount)
    {
      if (sampleCount < 3 || sampleCount % 2 == 0)
      {
        throw new ArgumentOutOfRangeException(nameof(sampleCount), "The uniform sample count must be odd and at least three.");
      }

      if (sampleIndex < 0 || sampleIndex >= sampleCount)
      {
        throw new ArgumentOutOfRangeException(nameof(sampleIndex));
      }

      int lastIndex = sampleCount - 1;
      int centerIndex = lastIndex / 2;

      // explicitly preserve all three anchor times
      if (sampleIndex == 0)
        return StartPhysicalYears;

      if (sampleIndex == centerIndex)
        return CenterPhysicalYears;

      if (sampleIndex == lastIndex)
        return EndPhysicalYears;

      // interpolate relative to the center independently on either side of the sampling window
      if (sampleIndex < centerIndex)
      {
        double fraction = (double)(centerIndex - sampleIndex) / centerIndex;

        return CenterPhysicalYears - PastDurationPhysicalYears * fraction;
      }

      double futureFraction = (double)(sampleIndex - centerIndex) / centerIndex;

      return CenterPhysicalYears + FutureDurationPhysicalYears * futureFraction;
    }

    public override string ToString()
    {
      return
        $"Start: {StartPhysicalYears:G10} yr | " +
        $"Center: {CenterPhysicalYears:G10} yr | " +
        $"End: {EndPhysicalYears:G10} yr | " +
        $"Duration: {DurationPhysicalYears:G10} yr";
    }
  }
}