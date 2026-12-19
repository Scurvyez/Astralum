using System.Collections;
using System.Collections.Generic;
using Astralum.API.Coordinates;
using Astralum.API.Objects;
using Astralum.Astronomy.CelestialObjects;
using Astralum.Astronomy.LocalStars.Data;
using Astralum.Astronomy.LocalStars.Generation;
using Astralum.Astronomy.Physics.Observation;
using Astralum.Materials;
using Astralum.Settings;
using Astralum.UI.Hover;
using Astralum.WorldComponents;
using RimWorld.Planet;
using UnityEngine;
using UnityEngine.Rendering;
using Verse;

namespace Astralum.Astronomy.LocalStars.Rendering
{
  public class GlobalDrawLayer_LocalStars : WorldDrawLayerBase
  {
    private const int BaseRenderQueue = 1020;
    
    private LayerSubMesh stellarQuad;

    private Matrix4x4 stellarQuadBasisCorrection = Matrix4x4.identity;

    private readonly List<(SavedLocalStar Star, Material Material)> stellarDraws = new(3);
    private readonly List<(SavedLocalStar Star, ObservedStellarState Observed, Material Material)> orderedStellarDraws = new(3);

    protected override int RenderLayer => WorldCameraManager.WorldSkyboxLayer;

    public override IEnumerable Regenerate()
    {
      foreach (object item in base.Regenerate())
        yield return item;

      stellarDraws.Clear();
      orderedStellarDraws.Clear();

      CelestialObjectInteractionRegistry.Clear(CelestialObjectType.LocalStar);

      if (!AstraSettings.OverrideVanillaSun)
        yield break;

      LocalStarGenerationUtil.EnsureGenerated();

      WorldComponent_CelestialObjectDataCache data = LocalStarDataUtil.Data;

      if (data?.LocalStars.NullOrEmpty() != false)
        yield break;

      PrepareSavedLocalStars(data.LocalStars);
    }

    public override void Render()
    {
      if (!Visible)
        return;

      if (ShouldRegenerate)
        RegenerateNow();

      if (!AstraSettings.OverrideVanillaSun || stellarQuad == null || !stellarQuad.finalized)
        return;

      ObservedStellarSystemState observed = LocalStarDataUtil.Data?.GetCurrentObservedState();

      if (observed == null)
        return;

      PrepareOrderedStellarDraws(observed);

      int renderLayer = RenderLayer;
      Vector3 layerPosition = Position;

      for (int i = 0; i < orderedStellarDraws.Count; i++)
      {
        var draw = orderedStellarDraws[i];

        Vector3 position = LocalStarRenderUtil.PositionFor(draw.Observed);
        Quaternion rotation = LocalStarRenderUtil.RotationFor(position, draw.Star.Rotation);
        float size = LocalStarRenderUtil.RenderSizeFor(draw.Observed);
        Matrix4x4 matrix = Matrix4x4.TRS(layerPosition + position, rotation, new Vector3(size, size, 1f));

        Graphics.DrawMesh(stellarQuad.mesh, matrix * stellarQuadBasisCorrection, draw.Material, renderLayer, 
          null, 0, null, ShadowCastingMode.On,
          true, renderQueue: BaseRenderQueue + i);
      }
    }

    private void PrepareStellarQuad(Material material)
    {
      stellarQuad ??= GetSubMesh(material);

      if (stellarQuad.finalized)
        return;

      WorldRendererUtility.PrintQuadTangentialToPlanet(Vector3.zero, Vector3.forward, 1f,
        0f, stellarQuad, true);

      stellarQuad.FinalizeMesh(MeshParts.Verts | MeshParts.Tris | MeshParts.UVs1);

      WorldRendererUtility.GetTangentsToPlanet(Vector3.forward, out Vector3 sourceX, 
        out Vector3 sourceY, 0f);

      Matrix4x4 source = Matrix4x4.identity;

      source.SetColumn(0, sourceX);
      source.SetColumn(1, sourceY);
      source.SetColumn(2, Vector3.Cross(sourceX, sourceY));

      stellarQuadBasisCorrection = source.transpose;
    }
    
    private void PrepareOrderedStellarDraws(ObservedStellarSystemState observed)
    {
      orderedStellarDraws.Clear();

      for (int i = 0; i < stellarDraws.Count; i++)
      {
        var draw = stellarDraws[i];

        orderedStellarDraws.Add((draw.Star, observed.GetStarState(draw.Star.Id), draw.Material));
      }

      orderedStellarDraws.Sort(static (a, b) =>
      {
        int comparison = b.Observed.DistanceAU.CompareTo(a.Observed.DistanceAU);

        return comparison != 0
          ? comparison
          : string.CompareOrdinal(a.Star.Id, b.Star.Id);
      });
    }

    private void PrepareSavedLocalStars(List<SavedLocalStar> stars)
    {
      for (int i = 0; i < stars.Count; i++)
      {
        SavedLocalStar star = stars[i];

        Material material = LocalStarsMatsUtil.For(star);

        if (material == null)
          continue;

        PrepareStellarQuad(material);

        stellarDraws.Add((star, material));
        
        RegisterLocalStarForInteraction(star);
      }
    }
    
    private static void RegisterLocalStarForInteraction(SavedLocalStar star)
    {
      if (!CelestialSpatialUtil.TryResolveLocalStar(star.Id, out var spatial))
        return;

      Vector3 direction = spatial.InertialPosition.normalized;
      SkyCoord coord = SkyCoordUtil.DirectionToSkyCoord(direction);

      CelestialObjectInteractionRegistry.Register(
        CelestialObjectType.LocalStar,
        star.Id,
        star.DisplayName,
        spatial.InertialPosition,
        spatial.RenderSize,
        SkyCoordUtil.SkyHemisphere(direction),
        SkyCoordUtil.FormatRightAscension(coord.RightAscensionHours),
        SkyCoordUtil.FormatDeclination(coord.DeclinationDegrees));
    }
  }
}