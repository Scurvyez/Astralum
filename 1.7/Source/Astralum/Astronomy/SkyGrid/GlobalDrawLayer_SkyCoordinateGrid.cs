using System.Collections;
using Astralum.API.Coordinates;
using Astralum.DefOfs;
using Astralum.Settings;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Astralum.Astronomy.SkyGrid
{
  public class GlobalDrawLayer_SkyCoordinateGrid : WorldDrawLayerBase
  {
    private const float MajorWidth = 0.05f;
    private const float MediumWidth = 0.025f;
    private const float MinorWidth = 0.0125f;

    private bool _calculatedForDrawGrid;
    
    protected override int RenderLayer => WorldCameraManager.WorldSkyboxLayer;
    protected override Quaternion Rotation => CelestialTransformUtil.GetCurrentObserverRotation();
    
    public override bool ShouldRegenerate =>
      base.ShouldRegenerate || CelestialDisplaySettings.DrawSkyCoordGrid != _calculatedForDrawGrid;

    public override IEnumerable Regenerate()
    {
      foreach (object item in base.Regenerate())
        yield return item;

      if (!CelestialDisplaySettings.DrawSkyCoordGrid)
      {
        _calculatedForDrawGrid = CelestialDisplaySettings.DrawSkyCoordGrid;

        FinalizeMesh(MeshParts.All);
        yield break;
      }

      Material mat = MaterialPool.MatFrom(InternalDefOf.Astra_SkyCoordinateGrid01.Shader);
      LayerSubMesh subMesh = GetSubMesh(mat);

      Vector3 pole = CelestialBasis.NorthPole;

      // galactic plane
      SkyGridDrawUtil.PrintGreatCircle(subMesh, pole, MajorWidth);

      // hemisphere boundaries
      SkyGridDrawUtil.PrintLatitudeCircle(subMesh, pole, SkyCoordUtil.NorthernSkyThreshold, MediumWidth);
      SkyGridDrawUtil.PrintLatitudeCircle(subMesh, pole, SkyCoordUtil.SouthernSkyThreshold, MediumWidth);

      // latitude circles
      SkyGridDrawUtil.PrintLatitudeCircle(subMesh, pole, SkyCoordUtil.SkyLatitudeHeight(30f), MinorWidth);
      SkyGridDrawUtil.PrintLatitudeCircle(subMesh, pole, SkyCoordUtil.SkyLatitudeHeight(-30f), MinorWidth);
      SkyGridDrawUtil.PrintLatitudeCircle(subMesh, pole, SkyCoordUtil.SkyLatitudeHeight(60f), MinorWidth);
      SkyGridDrawUtil.PrintLatitudeCircle(subMesh, pole, SkyCoordUtil.SkyLatitudeHeight(-60f), MinorWidth);

      // 0h / 12h longitude meridian
      SkyGridDrawUtil.PrintMeridian(subMesh, pole, CelestialBasis.ZeroLongitude, MediumWidth);

      // 6h / 18h longitude meridian
      SkyGridDrawUtil.PrintMeridian(subMesh, pole, CelestialBasis.PositiveLongitude90, MediumWidth);

      // one tick per hour of celestial longitude
      SkyGridDrawUtil.PrintEquatorTicks(subMesh, 24, 0.045f, MajorWidth);

      _calculatedForDrawGrid = CelestialDisplaySettings.DrawSkyCoordGrid;

      FinalizeMesh(MeshParts.All);
    }
  }
}