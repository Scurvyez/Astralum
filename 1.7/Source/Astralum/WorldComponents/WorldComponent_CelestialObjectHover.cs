using System.Collections.Generic;
using Astralum.API;
using Astralum.Astronomy;
using Astralum.Astronomy.Comets;
using Astralum.Settings;
using Astralum.UI.Hover;
using RimWorld.Planet;
using UnityEngine;
using Verse;

using HoverLine = Astralum.UI.Hover.CelestialObjectHoverInfoLine;

namespace Astralum.WorldComponents
{
  public class WorldComponent_CelestialObjectHover : WorldComponent
  {
    private readonly List<HoveredCelestialObject> _hoveredObjects = [];
    private readonly List<CelestialObjectHoverInfoLine> _tooltipLines = new(32);
    
    public WorldComponent_CelestialObjectHover(World world) : base(world)
    {
    }
    
    public override void WorldComponentOnGUI()
    {
      if (!WorldUtils.ShouldDrawGui())
      {
        ClearHoverState();
        return;
      }
      
      Camera skyboxCamera = WorldCameraManager.WorldSkyboxCamera;
      
      if (skyboxCamera == null)
      {
        ClearHoverState();
        return;
      }
      
      IReadOnlyList<CelestialObjectInteractionRegistry.HoverCelestialObject> objects =
        CelestialObjectInteractionRegistry.HoverObjects;
      
      if (objects.Count == 0)
      {
        ClearHoverState();
        return;
      }
      
      Ray ray = skyboxCamera.ScreenPointToRay(Verse.UI.MousePositionOnUI * Prefs.UIScale);
      
      if (!WorldUtils.TryRaySphereIntersectionForHoverInfo(ray, skyboxCamera.transform.position,
            CelestialObjectDataUtil.SkyDistance, out Vector3 hitWorld))
      {
        ClearHoverState();
        return;
      }
      
      Vector3 observerHit = hitWorld - skyboxCamera.transform.position;
      Quaternion observerRotation = CelestialTransformUtil.GetCurrentObserverRotation();

      FindHoveredObjects(objects, observerHit, observerRotation);
      
      if (_hoveredObjects.Count == 0 || WorldUtils.MouseIsOverPlanetDisk())
      {
        ClearHoverState();
        return;
      }
      
      _hoveredObjects.Sort(static (a, b) 
        => a.DistanceSquared.CompareTo(b.DistanceSquared));
      
      DrawTooltip();
    }
    
    private void FindHoveredObjects(IReadOnlyList<CelestialObjectInteractionRegistry.HoverCelestialObject> objects,
      Vector3 observerHit, Quaternion observerRotation)
    {
      _hoveredObjects.Clear();

      Vector3 inertialHit = Quaternion.Inverse(observerRotation) * observerHit;

      for (int i = 0; i < objects.Count; i++)
      {
        CelestialObjectInteractionRegistry.HoverCelestialObject obj = objects[i];

        if (!ShouldShowInfo(obj.Type))
          continue;

        Vector3 offset;
        float renderSize;

        if (obj.Type == CelestialObjectType.LocalStar)
        {
          if (!CelestialSpatialUtil.TryResolveLocalStar(obj.ID, out var spatial))
            continue;

          offset = observerHit - spatial.ObserverPosition;
          renderSize = spatial.RenderSize;
        }
        else if (obj.Type == CelestialObjectType.Comet)
        {
          if (!CelestialSpatialUtil.TryGetCometObservation(obj.ID, out var comet))
            continue;

          if (!CometRenderUtil.IsVisible(comet))
            continue;

          Vector3 observerPosition = comet.ObserverDirection.ToVector3() * CelestialObjectDataUtil.SkyDistance;
          offset = observerHit - observerPosition;
          renderSize = CometRenderUtil.RenderSizeFor(comet);
        }
        else
        {
          offset = inertialHit - obj.LocalSkyPos;
          renderSize = obj.Size;
        }

        float hoverRadius = Mathf.Max(MinHoverRadiusFor(obj.Type), renderSize * HoverRadiusMultiplierFor(obj.Type));
        float distanceSquared = offset.sqrMagnitude;

        if (distanceSquared > hoverRadius * hoverRadius)
          continue;

        _hoveredObjects.Add(new HoveredCelestialObject(obj, distanceSquared));
      }
    }
    
    private static bool ShouldShowInfo(CelestialObjectType type)
    {
      return type switch
      {
        CelestialObjectType.LocalStar => AstraSettings.OverrideVanillaSun && CelestialDisplaySettings.ShowLocalStarInfo,
        CelestialObjectType.BlackHole => AstraSettings.RenderBlackholes && CelestialDisplaySettings.DrawBlackHoleInfo,
        CelestialObjectType.Pulsar => AstraSettings.RenderPulsars && CelestialDisplaySettings.DrawPulsarInfo,
        CelestialObjectType.ConstellationStar or CelestialObjectType.Constellation =>
          AstraSettings.RenderConstellations && CelestialDisplaySettings.DrawConstellationLines,
        CelestialObjectType.Nebulae => AstraSettings.RenderNebulae && CelestialDisplaySettings.DrawNebulaInfo,
        CelestialObjectType.Comet => AstraSettings.RenderComets && CelestialDisplaySettings.ShowCometInfo,
        _ => false
      };
    }
    
    private static float HoverRadiusMultiplierFor(CelestialObjectType type)
    {
      return type switch
      {
        CelestialObjectType.LocalStar => 0.1f,
        CelestialObjectType.BlackHole => 0.2f,
        CelestialObjectType.Pulsar => 0.35f,
        CelestialObjectType.ConstellationStar => 0.35f,
        CelestialObjectType.Constellation => 0.1f,
        CelestialObjectType.Nebulae => 0.05f,
        CelestialObjectType.Comet => 0.65f,
        _ => 0.25f
      };
    }
    
    private static float MinHoverRadiusFor(CelestialObjectType type)
    {
      return type switch
      {
        CelestialObjectType.LocalStar => 0.05f,
        CelestialObjectType.BlackHole => 0.25f,
        CelestialObjectType.Pulsar => 0.3f,
        CelestialObjectType.ConstellationStar => 0.3f,
        CelestialObjectType.Constellation => 0.3f,
        CelestialObjectType.Nebulae => 0.4f,
        CelestialObjectType.Comet => 0.08f,
        _ => 0.2f
      };
    }
    
    private void DrawTooltip()
    {
      _tooltipLines.Clear();

      CelestialObjectInteractionRegistry.HoverCelestialObject? closestConstellation = null;
      CelestialObjectInteractionRegistry.HoverCelestialObject? closestNebula = null;

      for (int i = 0; i < _hoveredObjects.Count; i++)
      {
        CelestialObjectInteractionRegistry.HoverCelestialObject obj = _hoveredObjects[i].HoverObject;

        switch (obj.Type)
        {
          case CelestialObjectType.Constellation:
            closestConstellation ??= obj;
            break;
          
          case CelestialObjectType.Nebulae:
            closestNebula ??= obj;
            break;
          
          default:
            AddHoverLines(obj, _tooltipLines);
            break;
        }
      }

      if (_tooltipLines.Count == 0)
      {
        if (closestConstellation.HasValue)
          AddHoverLines(closestConstellation.Value, _tooltipLines);

        if (_tooltipLines.Count == 0 && closestNebula.HasValue)
          AddHoverLines(closestNebula.Value, _tooltipLines);
      }

      CelestialObjectHoverRenderer.Draw(_tooltipLines, Event.current.mousePosition);
    }
    
    private static void AddHoverLines(CelestialObjectInteractionRegistry.HoverCelestialObject obj,
      List<CelestialObjectHoverInfoLine> lines)
    {
      List<CelestialObjectHoverInfoLine> objectLines = CelestialObjectHoverInfoLineCache.GetLines(obj);

      if (objectLines.NullOrEmpty())
        return;

      if (lines.Count > 0)
        lines.Add(HoverLine.Separator());

      lines.AddRange(objectLines);

      if (obj.Type == CelestialObjectType.LocalStar)
      {
        CelestialObjectHoverDynamicInfoUtil.AddLocalStarLines(
          obj.ID, lines);
      }
      else if (obj.Type == CelestialObjectType.Comet)
      {
        CelestialObjectHoverDynamicInfoUtil.AddCometLines(
          obj.ID, lines);
      }
    }
    
    private void ClearHoverState()
    {
      _hoveredObjects.Clear();
      _tooltipLines.Clear();
    }
    
    private readonly struct HoveredCelestialObject
    {
      public readonly CelestialObjectInteractionRegistry.HoverCelestialObject HoverObject;
      public readonly float DistanceSquared;

      public HoveredCelestialObject(CelestialObjectInteractionRegistry.HoverCelestialObject hoverObject,
        float distanceSquared)
      {
        HoverObject = hoverObject;
        DistanceSquared = distanceSquared;
      }
    }
  }
}