using System;
using Astralum.Astronomy.Physics.Systems;
using Astralum.Astronomy.StellarTrajectories.Geometry;
using Astralum.Astronomy.StellarTrajectories.Sampling;

namespace Astralum.Astronomy.StellarTrajectories.Cache
{
  public sealed class StellarTrajectoryCache
  {
    private StellarTrajectoryCacheEntry current;

    private long samplingRevision;

    private long geometryRevision;

    public StellarTrajectoryCacheEntry Current => current;

    public bool HasEntry => current != null;

    public long SamplingRevision => samplingRevision;

    public long GeometryRevision => geometryRevision;

    public bool BelongsTo(PhysicalStellarSystem system)
    {
      return current != null && current.BelongsTo(system);
    }

    public void Clear()
    {
      current = null;
    }
    
    private static bool WindowsMatch(StellarTrajectoryWindow first, StellarTrajectoryWindow second)
    {
      return
        ReferenceEquals(first, second) ||
        (
          first.StartPhysicalYears == second.StartPhysicalYears &&
          first.CenterPhysicalYears == second.CenterPhysicalYears &&
          first.EndPhysicalYears == second.EndPhysicalYears
        );
    }

    private static bool SamplingOptionsMatch(StellarTrajectorySamplingOptions first, StellarTrajectorySamplingOptions second)
    {
      return
        ReferenceEquals(first, second) ||
        (
          first.InitialSampleCount == second.InitialSampleCount &&
          first.MaxSolverEvaluations == second.MaxSolverEvaluations
        );
    }

    public bool MatchesSampling(PhysicalStellarSystem system, StellarTrajectoryWindow window,
      StellarTrajectorySamplingOptions options)
    {
      return
        current != null &&
        system != null &&
        window != null &&
        options != null &&
        current.BelongsTo(system) &&
        WindowsMatch(current.Window, window) &&
        SamplingOptionsMatch(current.SamplingOptions, options);
    }

    public bool MatchesGeometry(StellarTrajectoryGeometryOptions options)
    {
      return current != null && options != null && current.GeometryOptions.Equals(options);
    }
    
    public StellarTrajectoryCacheEntry GetOrBuild(PhysicalStellarSystem system, double centerPhysicalYears,
      StellarTrajectoryGeometryOptions geometryOptions, StellarTrajectorySamplingOptions samplingOptions = null)
    {
      if (system == null)
        throw new ArgumentNullException(nameof(system));

      StellarTrajectoryWindow window = StellarTrajectoryWindow
        .ForPlanetaryPeriod(centerPhysicalYears, system.PlanetaryPeriodYears);

      return GetOrBuild(system, window, geometryOptions, samplingOptions);
    }

    public StellarTrajectoryCacheEntry GetOrBuild(PhysicalStellarSystem system, StellarTrajectoryWindow window,
      StellarTrajectoryGeometryOptions geometryOptions, StellarTrajectorySamplingOptions samplingOptions = null)
    {
      if (system == null)
        throw new ArgumentNullException(nameof(system));

      if (window == null)
        throw new ArgumentNullException(nameof(window));

      if (geometryOptions == null)
        throw new ArgumentNullException(nameof(geometryOptions));

      samplingOptions ??= StellarTrajectorySamplingOptions.Default;

      bool reuseSampling = MatchesSampling(system, window, samplingOptions);

      if (reuseSampling && MatchesGeometry(geometryOptions))
      {
        return current;
      }

      StellarTrajectorySet trajectories = reuseSampling
          ? current.Trajectories
          : StellarTrajectorySampler.Sample(system, window, samplingOptions);

      StellarTrajectoryGeometrySet geometry = StellarTrajectoryGeometryBuilder.Build(trajectories, geometryOptions);

      long nextSamplingRevision = reuseSampling 
        ? samplingRevision 
        : checked(samplingRevision + 1L);

      long nextGeometryRevision = checked(geometryRevision + 1L);

      StellarTrajectoryCacheEntry next = 
        new StellarTrajectoryCacheEntry(
          system, reuseSampling 
            ? current.Window 
            : window,
          reuseSampling
            ? current.SamplingOptions
            : samplingOptions,
          geometryOptions, trajectories, geometry, nextSamplingRevision, nextGeometryRevision);

      current = next;

      samplingRevision = nextSamplingRevision;
      geometryRevision = nextGeometryRevision;

      return current;
    }

    public override string ToString()
    {
      return current?.ToString() ?? "Stellar trajectory cache: Empty";
    }
    
    public StellarTrajectoryCacheEntry EnsureCurrent(PhysicalStellarSystem system, double currentPhysicalYears,
      StellarTrajectoryGeometryOptions geometryOptions, out StellarTrajectoryRefreshReason refreshReason,
      StellarTrajectorySamplingOptions samplingOptions = null, StellarTrajectoryRefreshPolicy refreshPolicy = null)
    {
      samplingOptions ??= StellarTrajectorySamplingOptions.Default;
      refreshPolicy ??= StellarTrajectoryRefreshPolicy.Default;

      refreshReason = refreshPolicy.Evaluate(this, system, currentPhysicalYears, geometryOptions, samplingOptions);

      if (refreshReason == StellarTrajectoryRefreshReason.None)
      {
        return current;
      }

      return StellarTrajectoryRefreshPolicy.RequiresResampling(refreshReason) 
        ? GetOrBuild(system, currentPhysicalYears, geometryOptions, samplingOptions)
        : GetOrBuild(system, current.Window, geometryOptions, samplingOptions);
    }
    
    public StellarTrajectoryCacheEntry EnsureCurrent(PhysicalStellarSystem system, double currentPhysicalYears,
      StellarTrajectoryGeometryOptions geometryOptions, StellarTrajectorySamplingOptions samplingOptions = null,
      StellarTrajectoryRefreshPolicy refreshPolicy = null)
    {
      return EnsureCurrent(system, currentPhysicalYears, geometryOptions, out _, samplingOptions, refreshPolicy);
    }
  }
}