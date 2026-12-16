using System.Collections;
using Astralum.API;
using Astralum.Astronomy.LocalStars;
using Astralum.Astronomy.Physics.Observation;
using Astralum.Astronomy.StellarTrajectories.Geometry;
using Astralum.Materials;
using Astralum.Settings;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Astralum.Astronomy.StellarTrajectories
{
  public class GlobalDrawLayer_StellarTrajectories : WorldDrawLayerBase
  {
    private readonly StellarTrajectoryCache trajectoryCache = new();

    private readonly StellarTrajectoryGeometryOptions geometryOptions =
      new(CelestialObjectDataUtil.SkyDistance);

    private Quaternion observerRotation = Quaternion.identity;

    private long uploadedGeometryRevision;

    protected override int RenderLayer => WorldCameraManager.WorldSkyboxLayer;

    protected override Quaternion Rotation => observerRotation;

    public override void Render()
    {
      if (!AstraSettings.OverrideVanillaSun)
      {
        if (trajectoryCache.HasEntry || subMeshes.Count > 0)
          ClearTrajectoryResources();

        return;
      }

      if (!Visible)
        return;

      ObservedStellarSystemState observed = LocalStarDataUtil.Data?.GetCurrentObservedState();

      if (observed == null)
      {
        if (trajectoryCache.HasEntry || subMeshes.Count > 0)
          ClearTrajectoryResources();

        return;
      }

      observerRotation = CelestialTransformUtil.ObserverRotationFor(observed.PhysicalState.ObserverTransform);

      StellarTrajectoryCacheEntry entry =
        trajectoryCache.EnsureCurrent(observed.System, observed.ElapsedPhysicalYears, geometryOptions);

      if (ShouldRegenerate || uploadedGeometryRevision != entry.GeometryRevision)
      {
        RegenerateNow();
      }

      if (uploadedGeometryRevision != entry.GeometryRevision)
        return;

      base.Render();
    }

    public override IEnumerable Regenerate()
    {
      uploadedGeometryRevision = 0L;

      foreach (object item in base.Regenerate())
        yield return item;

      StellarTrajectoryCacheEntry entry = trajectoryCache.Current;

      if (!AstraSettings.OverrideVanillaSun || entry == null || !entry.Geometry.HasGeometry)
      {
        if (entry != null)
          uploadedGeometryRevision = entry.GeometryRevision;

        yield break;
      }

      StellarTrajectoryGeometrySet geometry = entry.Geometry;

      for (int i = 0; i < geometry.StarCount; i++)
      {
        StellarTrajectoryGeometry stellarGeometry = geometry.Geometries[i];

        if (!stellarGeometry.HasGeometry)
          continue;

        SavedLocalStar star = LocalStarDataUtil.GetById(stellarGeometry.StarId);
        Material material = LocalStarsMatsUtil.TrajectoryFor(star);

        if (material == null)
          continue;

        for (int j = 0; j < stellarGeometry.ChunkCount; j++)
        {
          StellarTrajectoryMeshData chunk = stellarGeometry.Chunks[j];
          LayerSubMesh subMesh = GetSubMesh(material, chunk.VertexCount);

          AppendChunk(subMesh, chunk);
        }
      }

      FinalizeMesh(MeshParts.All);

      uploadedGeometryRevision = entry.GeometryRevision;
    }

    private LayerSubMesh GetSubMesh(Material material, int requiredVertices)
    {
      int maxVertices = geometryOptions.MaxVerticesPerChunk;

      for (int i = 0; i < subMeshes.Count; i++)
      {
        LayerSubMesh subMesh = subMeshes[i];

        if (subMesh.material == material && subMesh.verts.Count <= maxVertices - requiredVertices)
        {
          return subMesh;
        }
      }

      Mesh mesh = new Mesh();
      LayerSubMesh newSubMesh = new LayerSubMesh(mesh, material);

      subMeshes.Add(newSubMesh);

      return newSubMesh;
    }

    private static void AppendChunk(LayerSubMesh subMesh, StellarTrajectoryMeshData chunk)
    {
      int vertexOffset = subMesh.verts.Count;

      subMesh.verts.AddRange(chunk.Vertices);

      for (int i = 0; i < chunk.UVCount; i++)
      {
        Vector2 uv = chunk.UVs[i];

        subMesh.uvs.Add(new Vector3(uv.x, uv.y, 0f));
      }

      for (int i = 0; i < chunk.IndexCount; i++)
      {
        subMesh.tris.Add(vertexOffset + chunk.Triangles[i]);
      }
    }

    private void ClearTrajectoryResources()
    {
      trajectoryCache.Clear();
      uploadedGeometryRevision = 0L;

      Dispose();
    }
  }
}