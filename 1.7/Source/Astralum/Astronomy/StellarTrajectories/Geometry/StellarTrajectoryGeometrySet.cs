using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Astralum.Astronomy.StellarTrajectories.Sampling;

namespace Astralum.Astronomy.StellarTrajectories.Geometry
{
  public sealed class StellarTrajectoryGeometrySet
  {
    private readonly ReadOnlyCollection<StellarTrajectoryGeometry> geometries;

    private readonly Dictionary<string, StellarTrajectoryGeometry> geometriesByStarId;

    public StellarTrajectorySet SourceTrajectories { get; }

    public StellarTrajectoryGeometryOptions Options { get; }

    public IReadOnlyList<StellarTrajectoryGeometry> Geometries => geometries;

    public int StarCount => geometries.Count;

    public int RenderableStarCount { get; }

    public int TotalChunkCount { get; }

    public int TotalVertexCount { get; }

    public int TotalTriangleCount { get; }

    public int TotalIndexCount { get; }

    public bool HasGeometry => TotalChunkCount > 0;

    public double StartPhysicalYears => SourceTrajectories.StartPhysicalYears;

    public double EndPhysicalYears => SourceTrajectories.EndPhysicalYears;

    public double DurationPhysicalYears => SourceTrajectories.DurationPhysicalYears;

    public StellarTrajectoryGeometrySet(StellarTrajectorySet sourceTrajectories, StellarTrajectoryGeometryOptions options,
      IEnumerable<StellarTrajectoryGeometry> geometries)
    {
      if (sourceTrajectories == null)
      {
        throw new ArgumentNullException(nameof(sourceTrajectories));
      }

      if (options == null)
        throw new ArgumentNullException(nameof(options));

      if (geometries == null)
        throw new ArgumentNullException(nameof(geometries));

      StellarTrajectoryGeometry[] geometryArray = [.. geometries];

      if (geometryArray.Length != sourceTrajectories.StarCount)
      {
        throw new ArgumentException("The geometry count must match the source stellar count.", nameof(geometries));
      }

      geometriesByStarId = new Dictionary<string, StellarTrajectoryGeometry>(geometryArray.Length, StringComparer.Ordinal);

      int renderableStarCount = 0;
      int totalChunkCount = 0;
      int totalVertexCount = 0;
      int totalTriangleCount = 0;
      int totalIndexCount = 0;

      for (int i = 0; i < geometryArray.Length; i++)
      {
        StellarTrajectoryGeometry geometry = geometryArray[i];

        if (geometry == null)
        {
          throw new ArgumentException($"Geometry entry {i} must not be null.", nameof(geometries));
        }

        StellarTrajectory expectedTrajectory = sourceTrajectories.Trajectories[i];

        if (!ReferenceEquals(geometry.SourceTrajectory, expectedTrajectory))
        {
          throw new ArgumentException($"Geometry entry {i} does not reference the corresponding source trajectory.", 
            nameof(geometries));
        }

        foreach (StellarTrajectoryMeshData chunk in geometry.Chunks)
        {
          if (chunk.VertexCount > options.MaxVerticesPerChunk)
          {
            throw new ArgumentException($"Geometry for '{geometry.StarId}' exceeds the configured chunk vertex limit.",
              nameof(geometries));
          }
        }

        if (!geometriesByStarId.TryAdd(geometry.StarId, geometry))
        {
          throw new ArgumentException($"Duplicate stellar geometry ID: '{geometry.StarId}'.", nameof(geometries));
        }

        if (geometry.HasGeometry)
          renderableStarCount++;

        checked
        {
          totalChunkCount += geometry.ChunkCount;
          totalVertexCount += geometry.TotalVertexCount;
          totalTriangleCount += geometry.TotalTriangleCount;
          totalIndexCount += geometry.TotalIndexCount;
        }
      }

      SourceTrajectories = sourceTrajectories;
      Options = options;

      this.geometries = Array.AsReadOnly(geometryArray);

      RenderableStarCount = renderableStarCount;
      TotalChunkCount = totalChunkCount;
      TotalVertexCount = totalVertexCount;
      TotalTriangleCount = totalTriangleCount;
      TotalIndexCount = totalIndexCount;
    }

    public bool ContainsStar(string starId)
    {
      return !string.IsNullOrWhiteSpace(starId) && geometriesByStarId.ContainsKey(starId);
    }

    public StellarTrajectoryGeometry GetGeometry(string starId)
    {
      if (string.IsNullOrWhiteSpace(starId))
      {
        throw new ArgumentException("The stellar ID must not be empty.", nameof(starId));
      }

      if (!geometriesByStarId.TryGetValue(starId, out StellarTrajectoryGeometry geometry))
      {
        throw new KeyNotFoundException($"No trajectory geometry exists for '{starId}'.");
      }

      return geometry;
    }

    public bool TryGetGeometry(string starId, out StellarTrajectoryGeometry geometry)
    {
      if (string.IsNullOrWhiteSpace(starId))
      {
        geometry = null;
        return false;
      }

      return geometriesByStarId.TryGetValue(starId, out geometry);
    }

    public override string ToString()
    {
      return
        $"Stars: {StarCount} | " +
        $"Renderable stars: {RenderableStarCount} | " +
        $"Chunks: {TotalChunkCount:N0} | " +
        $"Vertices: {TotalVertexCount:N0} | " +
        $"Triangles: {TotalTriangleCount:N0}";
    }
  }
}