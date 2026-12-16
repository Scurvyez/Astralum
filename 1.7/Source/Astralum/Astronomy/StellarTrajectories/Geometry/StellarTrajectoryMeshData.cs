using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

namespace Astralum.Astronomy.StellarTrajectories.Geometry
{
  public sealed class StellarTrajectoryMeshData
  {
    private readonly ReadOnlyCollection<Vector3> vertices;
    private readonly ReadOnlyCollection<Vector2> uvs;
    private readonly ReadOnlyCollection<int> triangles;

    public IReadOnlyList<Vector3> Vertices => vertices;

    public IReadOnlyList<Vector2> UVs => uvs;

    public IReadOnlyList<int> Triangles => triangles;

    public int VertexCount => vertices.Count;

    public int UVCount => uvs.Count;

    public int IndexCount => triangles.Count;

    public int TriangleCount => IndexCount / 3;

    public StellarTrajectoryMeshData(IEnumerable<Vector3> vertices, IEnumerable<Vector2> uvs, IEnumerable<int> triangles)
    {
      if (vertices == null)
        throw new ArgumentNullException(nameof(vertices));

      if (uvs == null)
        throw new ArgumentNullException(nameof(uvs));

      if (triangles == null)
        throw new ArgumentNullException(nameof(triangles));

      Vector3[] vertexArray = [.. vertices];
      Vector2[] uvArray = [.. uvs];
      int[] triangleArray = [.. triangles];

      ValidateVertices(vertexArray);
      ValidateUVs(uvArray, vertexArray.Length);
      ValidateTriangles(triangleArray, vertexArray.Length);

      this.vertices = Array.AsReadOnly(vertexArray);
      this.uvs = Array.AsReadOnly(uvArray);
      this.triangles = Array.AsReadOnly(triangleArray);
    }

    private static void ValidateVertices(IReadOnlyList<Vector3> vertices)
    {
      if (vertices.Count < 3)
      {
        throw new ArgumentException("Mesh geometry requires at least three vertices.", nameof(vertices));
      }

      if (vertices.Count > StellarTrajectoryGeometryOptions.AbsoluteMaxVerticesPerChunk)
      {
        throw new ArgumentException("Mesh geometry exceeds the absolute vertex limit.", nameof(vertices));
      }

      for (int i = 0; i < vertices.Count; i++)
      {
        Vector3 vertex = vertices[i];

        if (!float.IsFinite(vertex.x) || !float.IsFinite(vertex.y) || !float.IsFinite(vertex.z))
        {
          throw new ArgumentException($"Vertex {i} contains a non-finite component.", nameof(vertices));
        }
      }
    }

    private static void ValidateUVs(IReadOnlyList<Vector2> uvs, int vertexCount)
    {
      if (uvs.Count != vertexCount)
      {
        throw new ArgumentException("The UV count must match the vertex count.", nameof(uvs));
      }

      for (int i = 0; i < uvs.Count; i++)
      {
        Vector2 uv = uvs[i];

        if (!float.IsFinite(uv.x) || !float.IsFinite(uv.y))
        {
          throw new ArgumentException($"UV {i} contains a non-finite component.", nameof(uvs));
        }

        if (uv.x < 0f || uv.x > 1f || uv.y < 0f || uv.y > 1f)
        {
          throw new ArgumentException($"UV {i} lies outside the normalized range.", nameof(uvs));
        }
      }
    }

    private static void ValidateTriangles(IReadOnlyList<int> triangles, int vertexCount)
    {
      if (triangles.Count < 3 || triangles.Count % 3 != 0)
      {
        throw new ArgumentException("Triangle indices must contain at least one complete triangle.", nameof(triangles));
      }

      for (int i = 0; i < triangles.Count; i += 3)
      {
        int a = triangles[i];
        int b = triangles[i + 1];
        int c = triangles[i + 2];

        if (a < 0 || a >= vertexCount || b < 0 || b >= vertexCount || c < 0 || c >= vertexCount)
        {
          throw new ArgumentException($"Triangle {i / 3} contains an invalid vertex index.", nameof(triangles));
        }

        if (a == b || b == c || c == a)
        {
          throw new ArgumentException($"Triangle {i / 3} contains duplicate vertex indices.", nameof(triangles));
        }
      }
    }

    public override string ToString()
    {
      return
        $"Vertices: {VertexCount:N0} | " +
        $"UVs: {UVCount:N0} | " +
        $"Triangles: {TriangleCount:N0} | " +
        $"Indices: {IndexCount:N0}";
    }
  }
}