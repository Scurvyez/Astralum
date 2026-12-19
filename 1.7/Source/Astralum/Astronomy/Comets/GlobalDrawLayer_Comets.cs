using System.Collections;
using System.Collections.Generic;
using Astralum.API.Objects;
using Astralum.Astronomy.Physics.Systems;
using Astralum.DefOfs;
using Astralum.Settings;
using Astralum.UI.Hover;
using Astralum.WorldComponents;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Astralum.Astronomy.Comets
{
  public class GlobalDrawLayer_Comets : WorldDrawLayerBase
  {
    private IReadOnlyList<ObservedCometState> currentStates;
    private PhysicalStellarSystemState uploadedPhysicalState;
    private WorldComponent_CelestialObjectDataCache uploadedData;

    protected override int RenderLayer => WorldCameraManager.WorldSkyboxLayer;
    
    public override bool Visible => base.Visible && AstraSettings.RenderComets;

    public override void Render()
    {
      if (!Visible)
        return;

      WorldComponent_CelestialObjectDataCache data = CometDataUtil.Data;

      currentStates = data?.GetCurrentCometStates();

      PhysicalStellarSystemState physical = currentStates is { Count: > 0 }
          ? currentStates[0].PhysicalState
          : null;

      if (!ReferenceEquals(uploadedData, data))
      {
        CelestialObjectInteractionRegistry.Clear(CelestialObjectType.Comet);

        if (data?.Comets != null)
        {
          foreach (SavedComet comet in data.Comets)
          {
            CelestialObjectInteractionRegistry.Register(
              CelestialObjectType.Comet,
              comet.Id,
              comet.DisplayName,
              Vector3.zero,
              0f,
              null,
              null,
              null);
          }
        }
      }
      
      if (ShouldRegenerate || !ReferenceEquals(uploadedData, data) || !ReferenceEquals(uploadedPhysicalState, physical))
      {
        RegenerateNow();

        uploadedData = data;
        uploadedPhysicalState = physical;
      }

      if (currentStates == null || currentStates.Count == 0)
        return;

      base.Render();
    }

    public override IEnumerable Regenerate()
    {
      foreach (object item in base.Regenerate())
        yield return item;

      if (currentStates == null || currentStates.Count == 0)
        yield break;

      Material material = MaterialPool.MatFrom(InternalDefOf.Astra_Comet01.Shader);
      LayerSubMesh subMesh = GetSubMesh(material);

      for (int i = 0; i < currentStates.Count; i++)
      {
        CometRenderUtil.PrintComet(currentStates[i], subMesh);
      }

      FinalizeMesh(MeshParts.All);
    }
  }
}