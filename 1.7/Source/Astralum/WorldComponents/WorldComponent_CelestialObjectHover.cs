using System.Collections.Generic;
using Astralum.API;
using Astralum.Astronomy;
using Astralum.Settings;
using Astralum.UI;
using Astralum.UI.Hover;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Astralum.WorldComponents
{
  public class WorldComponent_CelestialObjectHover : WorldComponent
  {
    private const float TooltipPaddingX = 12f;
    private const float TooltipPaddingY = 8f;
    private const float TooltipMinWidth = 48f;
    private const float TooltipMinHeight = 24f;
    private const float TooltipMousePosOffsetX = 32f;
    private const float TooltipMousePosOffsetY = 16f;
    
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
        CelestialObjectType.BlackHole => CelestialDisplaySettings.DrawBlackHoleInfo,
        CelestialObjectType.Pulsar => CelestialDisplaySettings.DrawPulsarInfo,
        CelestialObjectType.ConstellationStar => CelestialDisplaySettings.DrawConstellationLines,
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
        _ => 0.2f
      };
    }
    
    private void DrawTooltip()
    {
      List<CelestialObjectHoverInfoLine> lines = _tooltipLines;
      lines.Clear();
      
      for (int i = 0; i < _hoveredObjects.Count; i++)
      {
        CelestialObjectInteractionRegistry.HoverCelestialObject obj = _hoveredObjects[i].HoverObject;
        AddHoverLines(obj, lines);
      }
      
      if (lines.NullOrEmpty())
        return;
      
      Vector2 mousePos = Event.current.mousePosition;
      Vector2 tooltipPos = mousePos + new Vector2(TooltipMousePosOffsetX, TooltipMousePosOffsetY);
      Text.Font = GameFont.Small;
      Text.Anchor = TextAnchor.UpperLeft;
      float lineHeight = Text.LineHeight;
      float width = TooltipMinWidth;
      
      for (int i = 0; i < lines.Count; i++)
      {
        Vector2 textSize = Text.CalcSize(lines[i].Text);
        width = Mathf.Max(width, textSize.x + TooltipPaddingX * 2f);
      }
      
      float height = Mathf.Max(TooltipMinHeight, lines.Count * lineHeight + TooltipPaddingY * 2f);
      Rect rect = new(tooltipPos.x, tooltipPos.y, width, height);
      Widgets.DrawMenuSection(rect);
      float y = rect.y + TooltipPaddingY;
      
      for (int i = 0; i < lines.Count; i++)
      {
        Rect lineRect = new(rect.x + TooltipPaddingX, y, rect.width - TooltipPaddingX * 2f, lineHeight);
        DrawTooltipLine(lineRect, lines[i]);
        y += lineHeight;
      }
      
      Text.Anchor = TextAnchor.UpperLeft;
      GUI.color = Color.white;
    }
    
    private static void AddHoverLines(CelestialObjectInteractionRegistry.HoverCelestialObject obj,
      List<CelestialObjectHoverInfoLine> lines)
    {
      List<CelestialObjectHoverInfoLine> objectLines = CelestialObjectHoverInfoLineCache.GetLines(obj);

      if (objectLines.NullOrEmpty())
        return;

      if (lines.Count > 0)
        lines.Add(new CelestialObjectHoverInfoLine(string.Empty));

      lines.AddRange(objectLines);

      if (obj.Type == CelestialObjectType.LocalStar)
        AddDynamicLocalStarLines(obj.ID, lines);
    }
    
    private static void AddDynamicLocalStarLines(string starId, List<CelestialObjectHoverInfoLine> lines)
    {
      if (!CelestialSpatialUtil.TryResolveLocalStar(starId, out var spatial))
        return;

      Vector3 direction = spatial.InertialPosition.normalized;
      SkyCoord coord = SkyCoordUtil.DirectionToSkyCoord(direction);

      lines.Add(new CelestialObjectHoverInfoLine("Astra_Objects_Region".Translate() + $" {SkyCoordUtil.SkyHemisphere(direction)}"));
      lines.Add(new CelestialObjectHoverInfoLine("Astra_Objects_RightAscension".Translate() + $" {SkyCoordUtil.FormatRightAscension(coord.RightAscensionHours)}"));
      lines.Add(new CelestialObjectHoverInfoLine("Astra_Objects_Declination".Translate() + $" {SkyCoordUtil.FormatDeclination(coord.DeclinationDegrees)}"));
    }
    
    private static void DrawTooltipLine(Rect rect, CelestialObjectHoverInfoLine line)
    {
      if (line.SwatchColor == null)
      {
        Widgets.Label(rect, line.Text);
        return;
      }
      
      const float swatchSize = 12f;
      const float swatchGap = 6f;
      
      Rect labelRect = new(rect.x, rect.y, rect.width - swatchSize - swatchGap, rect.height);
      Rect swatchRect = new(rect.xMax - swatchSize, rect.y + (rect.height - swatchSize) 
        / 2f, swatchSize, swatchSize);
      
      Widgets.Label(labelRect, line.Text);
      Widgets.DrawBoxSolid(swatchRect, line.SwatchColor.Value);
      Widgets.DrawBox(swatchRect);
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