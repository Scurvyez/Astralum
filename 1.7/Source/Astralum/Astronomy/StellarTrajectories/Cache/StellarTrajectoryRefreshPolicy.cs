using System;
using Astralum.Astronomy.Physics.Systems;
using Astralum.Astronomy.StellarTrajectories.Geometry;
using Astralum.Astronomy.StellarTrajectories.Sampling;

namespace Astralum.Astronomy.StellarTrajectories.Cache
{
  public sealed class StellarTrajectoryRefreshPolicy
  {
    public const double DefaultRefreshFraction = 0.05d;

    public static StellarTrajectoryRefreshPolicy Default { get; } = new StellarTrajectoryRefreshPolicy();

    public double RefreshFraction { get; }

    public StellarTrajectoryRefreshPolicy(double refreshFraction = DefaultRefreshFraction)
    {
      if (!double.IsFinite(refreshFraction) || refreshFraction <= 0d || refreshFraction > 0.5d)
      {
        throw new ArgumentOutOfRangeException(nameof(refreshFraction), 
          "Refresh fraction must be greater than zero and no greater than half a planetary period.");
      }

      RefreshFraction = refreshFraction;
    }

    public double GetRefreshIntervalPhysicalYears(PhysicalStellarSystem system)
    {
      if (system == null)
        throw new ArgumentNullException(nameof(system));

      double interval = system.PlanetaryPeriodYears * RefreshFraction;

      if (!double.IsFinite(interval) || interval <= 0d)
      {
        throw new InvalidOperationException("Unable to calculate a valid trajectory refresh interval.");
      }

      return interval;
    }

    public StellarTrajectoryRefreshReason Evaluate(StellarTrajectoryCache cache, PhysicalStellarSystem system,
      double currentPhysicalYears, StellarTrajectoryGeometryOptions geometryOptions,
      StellarTrajectorySamplingOptions samplingOptions = null)
    {
      if (cache == null)
        throw new ArgumentNullException(nameof(cache));

      if (system == null)
        throw new ArgumentNullException(nameof(system));

      if (geometryOptions == null)
        throw new ArgumentNullException(nameof(geometryOptions));

      if (!double.IsFinite(currentPhysicalYears))
      {
        throw new ArgumentOutOfRangeException(nameof(currentPhysicalYears));
      }

      samplingOptions ??= StellarTrajectorySamplingOptions.Default;

      StellarTrajectoryCacheEntry entry = cache.Current;

      if (entry == null)
      {
        return StellarTrajectoryRefreshReason.CacheEmpty;
      }

      if (!entry.BelongsTo(system))
      {
        return StellarTrajectoryRefreshReason.PhysicalSystemChanged;
      }

      if (!cache.MatchesSampling(system, entry.Window, samplingOptions))
      {
        return StellarTrajectoryRefreshReason.SamplingOptionsChanged;
      }

      if (!entry.ContainsPhysicalTime(currentPhysicalYears))
      {
        return StellarTrajectoryRefreshReason.OutsideCachedWindow;
      }

      double displacement = Math.Abs(currentPhysicalYears - entry.CenterPhysicalYears);
      double refreshInterval = GetRefreshIntervalPhysicalYears(system);

      if (displacement >= refreshInterval)
      {
        return StellarTrajectoryRefreshReason.RefreshThresholdReached;
      }

      if (!cache.MatchesGeometry(geometryOptions))
      {
        return StellarTrajectoryRefreshReason.GeometryOptionsChanged;
      }

      return StellarTrajectoryRefreshReason.None;
    }

    public static bool RequiresResampling(StellarTrajectoryRefreshReason reason)
    {
      return reason switch
      {
        StellarTrajectoryRefreshReason.None => false,
        StellarTrajectoryRefreshReason.GeometryOptionsChanged => false,
        StellarTrajectoryRefreshReason.CacheEmpty => true,
        StellarTrajectoryRefreshReason.PhysicalSystemChanged => true,
        StellarTrajectoryRefreshReason.SamplingOptionsChanged => true,
        StellarTrajectoryRefreshReason.OutsideCachedWindow => true,
        StellarTrajectoryRefreshReason.RefreshThresholdReached => true,
        _ => throw new ArgumentOutOfRangeException(nameof(reason))
      };
    }

    public override string ToString()
    {
      return $"Stellar trajectory refresh policy: {RefreshFraction:P2} of planetary period";
    }
  }
}