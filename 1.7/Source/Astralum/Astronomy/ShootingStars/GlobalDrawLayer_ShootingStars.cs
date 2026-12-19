using System.Collections;
using Astralum.Astronomy.CelestialObjects;
using Astralum.DefOfs;
using Astralum.Settings;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Astralum.Astronomy.ShootingStars
{
  public class GlobalDrawLayer_ShootingStars : WorldDrawLayerBase
  {
    protected override int RenderLayer => WorldCameraManager.WorldSkyboxLayer;
    
    public override bool ShouldRegenerate => Visible && (base.ShouldRegenerate || ShootingStarManager.Dirty);
    
    public override bool Visible => base.Visible && AstraSettings.RenderShootingStars;
    
    public override IEnumerable Regenerate()
    {
      foreach (object item in base.Regenerate())
        yield return item;

      ShootingStarManager.ClearDirty();

      if (!AstraSettings.RenderShootingStars || ShootingStarManager.ActiveStars.Count == 0)
        yield break;

      Material mat = MaterialPool.MatFrom(InternalDefOf.Astra_ShootingStar01.Shader);
      LayerSubMesh subMesh = GetSubMesh(mat);

      foreach (ShootingStar star in ShootingStarManager.ActiveStars)
        PrintShootingStar(star, subMesh);

      FinalizeMesh(MeshParts.All);
    }

    private static void PrintShootingStar(ShootingStar star, LayerSubMesh subMesh)
    {
      float progress = star.Progress;
      float radius = CelestialObjectDataUtil.SkyDistance;

      Vector3 originDirection = star.origin.normalized;
      Vector3 travelDirection = star.travelDir;

      float travelAngle = Mathf.Atan(star.travelDistance / radius);
      float headAngle = travelAngle * progress;
      float tailAngle = headAngle - star.length / radius;

      Vector3 headDirection =
        originDirection * Mathf.Cos(headAngle) +
        travelDirection * Mathf.Sin(headAngle);

      Vector3 tailDirection =
        originDirection * Mathf.Cos(tailAngle) +
        travelDirection * Mathf.Sin(tailAngle);

      Vector3 head = headDirection * radius;
      Vector3 tail = tailDirection * radius;

      Vector3 side = Vector3.Cross(
        originDirection,
        travelDirection).normalized;

      float halfWidth = star.width * 0.5f;

      Vector3 v0 = (tail - side * halfWidth).normalized * radius;
      Vector3 v1 = (tail + side * halfWidth).normalized * radius;
      Vector3 v2 = (head + side * halfWidth).normalized * radius;
      Vector3 v3 = (head - side * halfWidth).normalized * radius;

      int baseIndex = subMesh.verts.Count;

      subMesh.verts.Add(v0);
      subMesh.verts.Add(v1);
      subMesh.verts.Add(v2);
      subMesh.verts.Add(v3);

      subMesh.uvs.Add(new Vector3(0f, 0f, progress));
      subMesh.uvs.Add(new Vector3(0f, 1f, progress));
      subMesh.uvs.Add(new Vector3(1f, 1f, progress));
      subMesh.uvs.Add(new Vector3(1f, 0f, progress));

      subMesh.tris.Add(baseIndex + 0);
      subMesh.tris.Add(baseIndex + 1);
      subMesh.tris.Add(baseIndex + 2);

      subMesh.tris.Add(baseIndex + 0);
      subMesh.tris.Add(baseIndex + 2);
      subMesh.tris.Add(baseIndex + 3);
    }
  }
}