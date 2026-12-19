using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Astralum.Astronomy.StellarTrajectories.Sampling;

namespace Astralum.Astronomy.StellarTrajectories.Geometry
{
  public sealed class StellarTrajectoryGeometry
  {
    private readonly ReadOnlyCollection<StellarTrajectoryMeshData> chunks;

    public StellarTrajectory SourceTrajectory { get; }

    public string StarId => SourceTrajectory.StarId;

    public IReadOnlyList<StellarTrajectoryMeshData> Chunks => chunks;

    public int ChunkCount => chunks.Count;

    public int SourceSampleCount => SourceTrajectory.SampleCount;

    public int TotalVertexCount { get; }

    public int TotalTriangleCount { get; }

    public int TotalIndexCount { get; }

    public bool HasGeometry => ChunkCount > 0;

    public StellarTrajectoryGeometry(StellarTrajectory sourceTrajectory, IEnumerable<StellarTrajectoryMeshData> chunks)
    {
      if (sourceTrajectory == null)
      {
        throw new ArgumentNullException(nameof(sourceTrajectory));
      }

      if (chunks == null)
        throw new ArgumentNullException(nameof(chunks));

      StellarTrajectoryMeshData[] chunkArray = [.. chunks];

      int totalVertexCount = 0;
      int totalTriangleCount = 0;
      int totalIndexCount = 0;

      for (int i = 0; i < chunkArray.Length; i++)
      {
        StellarTrajectoryMeshData chunk = chunkArray[i];

        if (chunk == null)
        {
          throw new ArgumentException($"Geometry chunk {i} must not be null.", nameof(chunks));
        }

        checked
        {
          totalVertexCount += chunk.VertexCount;
          totalTriangleCount += chunk.TriangleCount;
          totalIndexCount += chunk.IndexCount;
        }
      }

      SourceTrajectory = sourceTrajectory;

      this.chunks = Array.AsReadOnly(chunkArray);

      TotalVertexCount = totalVertexCount;
      TotalTriangleCount = totalTriangleCount;
      TotalIndexCount = totalIndexCount;
    }

    public override string ToString()
    {
      return
        $"Star: {StarId} | " +
        $"Source samples: {SourceSampleCount:N0} | " +
        $"Chunks: {ChunkCount:N0} | " +
        $"Vertices: {TotalVertexCount:N0} | " +
        $"Triangles: {TotalTriangleCount:N0}";
    }
  }
}