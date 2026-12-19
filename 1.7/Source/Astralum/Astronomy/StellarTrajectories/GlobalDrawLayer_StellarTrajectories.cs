using System;
using System.Collections;
using Astralum.API.Coordinates;
using Astralum.Astronomy.CelestialObjects;
using Astralum.Astronomy.LocalStars.Data;
using Astralum.Astronomy.Physics;
using Astralum.Astronomy.Physics.Observation;
using Astralum.Astronomy.StellarTrajectories.Cache;
using Astralum.Astronomy.StellarTrajectories.Geometry;
using Astralum.Astronomy.StellarTrajectories.Sampling;
using Astralum.Materials;
using Astralum.Settings;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Astralum.Astronomy.StellarTrajectories
{
  public class GlobalDrawLayer_StellarTrajectories : WorldDrawLayerBase
  {
    private const float OpenTrajectoryEndpointFade = 0.15f;
    private const double MinimumClosureTangentDot = 0.984807753012208d;
    
    private readonly StellarTrajectoryCache trajectoryCache = new();

    private readonly StellarTrajectoryGeometryOptions geometryOptions =
      new(CelestialObjectDataUtil.SkyDistance);

    private Quaternion observerRotation = Quaternion.identity;

    private long uploadedGeometryRevision;

    protected override int RenderLayer => WorldCameraManager.WorldSkyboxLayer;

    protected override Quaternion Rotation => observerRotation;

    public override bool Visible => base.Visible && CelestialDisplaySettings.DrawLocalStarTrajectories;
    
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
        
        bool isClosed = IsTrajectoryClosed(stellarGeometry.SourceTrajectory,
          geometryOptions.RibbonWidthRadians * 0.5d);

        material.SetFloat(InternalShaderPropertyIds.EndpointFade, isClosed ? 0f : OpenTrajectoryEndpointFade);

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
    
    private static bool IsTrajectoryClosed(StellarTrajectory trajectory, double closureToleranceRadians)
    {
      if (trajectory.SampleCount < 3)
        return false;

      AstronomicalVector3 first = trajectory.FirstSample.InertialDirection;
      AstronomicalVector3 last = trajectory.LastSample.InertialDirection;

      double endpointSeparation = Math.Atan2(
        AstronomicalVector3.Cross(first, last).Magnitude,
        AstronomicalVector3.Dot(first, last));

      if (endpointSeparation > closureToleranceRadians)
        return false;

      AstronomicalVector3 next = trajectory.Samples[1].InertialDirection;
      AstronomicalVector3 previous = trajectory.Samples[trajectory.SampleCount - 2].InertialDirection;

      AstronomicalVector3 startTangent = next - first * AstronomicalVector3.Dot(next, first);
      AstronomicalVector3 endTangent = last * AstronomicalVector3.Dot(previous, last) - previous;

      // compare both tangents in the first endpoint's tangent plane
      endTangent -= first * AstronomicalVector3.Dot(endTangent, first);

      if (startTangent.SqrMagnitude <= 1e-24d || endTangent.SqrMagnitude <= 1e-24d)
      {
        return false;
      }

      double tangentAlignment = AstronomicalVector3.Dot(startTangent.Normalized, endTangent.Normalized);

      return tangentAlignment >= MinimumClosureTangentDot;
    }

    private void ClearTrajectoryResources()
    {
      trajectoryCache.Clear();
      uploadedGeometryRevision = 0L;

      Dispose();
    }
  }
}