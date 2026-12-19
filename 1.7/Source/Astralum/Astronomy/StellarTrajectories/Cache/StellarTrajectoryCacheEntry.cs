using System;
using Astralum.Astronomy.Physics.Systems;
using Astralum.Astronomy.StellarTrajectories.Geometry;
using Astralum.Astronomy.StellarTrajectories.Sampling;

namespace Astralum.Astronomy.StellarTrajectories.Cache
{
  public sealed class StellarTrajectoryCacheEntry
  {
    public PhysicalStellarSystem System { get; }

    public string SystemId => System.SystemId;

    public StellarTrajectoryWindow Window { get; }

    public StellarTrajectorySamplingOptions SamplingOptions { get; }

    public StellarTrajectoryGeometryOptions GeometryOptions { get; }

    public StellarTrajectorySet Trajectories { get; }

    public StellarTrajectoryGeometrySet Geometry { get; }

    public long SamplingRevision { get; }

    public long GeometryRevision { get; }

    public int StarCount => Trajectories.StarCount;

    public double CenterPhysicalYears => Window.CenterPhysicalYears;

    public double StartPhysicalYears => Window.StartPhysicalYears;

    public double EndPhysicalYears => Window.EndPhysicalYears;

    public double DurationPhysicalYears => Window.DurationPhysicalYears;

    internal StellarTrajectoryCacheEntry(PhysicalStellarSystem system, StellarTrajectoryWindow window,
      StellarTrajectorySamplingOptions samplingOptions, StellarTrajectoryGeometryOptions geometryOptions,
      StellarTrajectorySet trajectories, StellarTrajectoryGeometrySet geometry, long samplingRevision,
      long geometryRevision)
    {
      System = system ?? throw new ArgumentNullException(nameof(system));
      Window = window ?? throw new ArgumentNullException(nameof(window));
      SamplingOptions = samplingOptions ?? throw new ArgumentNullException(nameof(samplingOptions));
      GeometryOptions = geometryOptions ?? throw new ArgumentNullException(nameof(geometryOptions));
      Trajectories = trajectories ?? throw new ArgumentNullException(nameof(trajectories));
      Geometry = geometry ?? throw new ArgumentNullException(nameof(geometry));

      if (!ReferenceEquals(geometry.SourceTrajectories, trajectories))
      {
        throw new ArgumentException("Geometry must belong to the supplied trajectory set.", nameof(geometry));
      }

      if (samplingRevision <= 0L)
      {
        throw new ArgumentOutOfRangeException(nameof(samplingRevision));
      }

      if (geometryRevision <= 0L)
      {
        throw new ArgumentOutOfRangeException(nameof(geometryRevision));
      }

      SamplingRevision = samplingRevision;
      GeometryRevision = geometryRevision;
    }

    public bool BelongsTo(PhysicalStellarSystem system)
    {
      return ReferenceEquals(System, system);
    }

    public bool ContainsPhysicalTime(double elapsedPhysicalYears)
    {
      return Window.ContainsPhysicalTime(elapsedPhysicalYears);
    }

    public override string ToString()
    {
      return
        $"Stellar trajectory cache entry: {SystemId} | " +
        $"Stars: {StarCount} | " +
        $"Center: {CenterPhysicalYears:G10} yr | " +
        $"Samples: {Trajectories.TotalSampleCount} | " +
        $"Vertices: {Geometry.TotalVertexCount} | " +
        $"Triangles: {Geometry.TotalTriangleCount} | " +
        $"Sampling revision: {SamplingRevision} | " +
        $"Geometry revision: {GeometryRevision}";
    }
  }
}