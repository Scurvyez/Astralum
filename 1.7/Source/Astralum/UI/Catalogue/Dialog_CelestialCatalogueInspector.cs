using System.Collections.Generic;
using Astralum.Astronomy.LocalStars;
using Astralum.Astronomy.Physics.Systems;
using Astralum.Debugging;
using Astralum.UI.Hover;
using Astralum.UI.Information;
using UnityEngine;
using Verse;

namespace Astralum.UI.Catalogue
{
  public class Dialog_CelestialCatalogueInspector : Window
  {
    private const float WindowWidth = 440f;
    private const float WindowHeight = 560f;

    private const float HeaderHeight = 32f;
    private const float HeaderSpacing = 8f;
    private const float ScrollbarWidth = 16f;
    private const float ContentPadding = 6f;
    private const float ScreenMargin = 8f;
    private const float WindowGap = 12f;
    
    private const float TabHeight = 30f;
    private const float TabSpacing = 8f;
    private const float TabGap = 4f;

    private InspectorTab _selectedTab = InspectorTab.Star;

    private string _starId;
    private Rect _catalogueRect;
    private Vector2 _scrollPos;

    private readonly List<CelestialObjectHoverInfoLine> _lines = new(48);

    public override Vector2 InitialSize => new(WindowWidth, WindowHeight);

    private enum InspectorTab
    {
      Star,
      System,
      Orbits
    }
    
    public Dialog_CelestialCatalogueInspector(string starId, Rect catalogueRect)
    {
      _starId = starId;
      _catalogueRect = catalogueRect;

      layer = WindowLayer.Super;

      draggable = true;
      resizeable = true;

      doCloseX = true;
      doCloseButton = false;

      closeOnAccept = false;
      closeOnCancel = false;
      closeOnClickedOutside = false;

      focusWhenOpened = false;
      absorbInputAroundWindow = false;
      preventCameraMotion = false;
      forcePause = false;

      drawShadow = true;
    }

    public override void PreOpen()
    {
      base.PreOpen();

      windowRect = CalculateInitialRect(_catalogueRect);
    }

    public override void PostClose()
    {
      base.PostClose();

      AstraLog.Message("Inspector PostClose invoked.");

      CelestialCatalogueInspectorUtil.NotifyClosed(this);
    }

    public void SetLocalStar(string starId)
    {
      if (_starId == starId)
        return;

      _starId = starId;
      _scrollPos = Vector2.zero;
    }

    public override void DoWindowContents(Rect inRect)
    {
      DrawHeader(inRect);

      float tabY = HeaderHeight + HeaderSpacing;

      Rect tabRect = new(0f, tabY, inRect.width, TabHeight);

      DrawTabs(tabRect);

      float contentY = tabRect.yMax + TabSpacing;

      Rect viewport = new(0f, contentY, inRect.width, inRect.height - contentY);

      BuildInformation();
      DrawInformation(viewport);
    }

    private void DrawHeader(Rect rect)
    {
      Text.Font = GameFont.Medium;
      Text.Anchor = TextAnchor.UpperLeft;
      GUI.color = Color.white;

      Widgets.Label(new Rect(0f, 0f, rect.width, HeaderHeight), "Astra_UI_CelestialInspector_Title".Translate());

      Text.Font = GameFont.Small;
    }

    private void BuildInformation()
    {
      _lines.Clear();

      if (_selectedTab == InspectorTab.Star)
      {
        _lines.AddRange(CelestialObjectHoverInfoLineCache.GetLocalStarLines(_starId));

        CelestialObjectHoverDynamicInfoUtil.AddLocalStarLines(_starId, _lines);

        return;
      }

      SavedLocalStar star = LocalStarDataUtil.GetById(_starId);

      if (star == null)
        return;

      Color titleColor = Color.Lerp(star.chromaticity, Color.white, 0.35f);

      _lines.AddRange(
      [
        CelestialObjectHoverInfoLine.Title(star.DisplayName, titleColor),
        CelestialObjectHoverInfoLine.Subtitle("Astra_Hover_LocalStarSubtitle".Translate(star.spectralClass.ToString()))
      ]);

      if (!star.systemName.NullOrEmpty())
      {
        _lines.Add(CelestialObjectHoverInfoLine.Subtitle("Astra_Hover_StellarSystemName".Translate(star.systemName)));
      }

      PhysicalStellarSystem system = LocalStarDataUtil.Data?.PhysicalSystem;

      if (system == null)
      {
        _lines.Add(CelestialObjectHoverInfoLine.Property("Astra_Info_StellarSystem".Translate(), "Astra_Info_Unavailable".Translate()));

        return;
      }

      switch (_selectedTab)
      {
        case InspectorTab.System: CelestialOrbitalInfoUtil.AddSystemLines(system, _starId, _lines);
          break;
        case InspectorTab.Orbits: CelestialOrbitalInfoUtil.AddOrbitLines(system, _lines);
          break;
      }
    }

    private void DrawInformation(Rect viewport)
    {
      float contentWidth = viewport.width - ScrollbarWidth - ContentPadding * 2f;
      float contentHeight = CelestialInfoRenderer.MeasureHeight(_lines, contentWidth);

      Rect viewRect = new(0f, 0f, 
        viewport.width - ScrollbarWidth,
        Mathf.Max(viewport.height, contentHeight + ContentPadding * 2f));

      Widgets.BeginScrollView(viewport, ref _scrollPos, viewRect);

      try
      {
        Rect contentRect = new(ContentPadding, ContentPadding, contentWidth, contentHeight);

        CelestialInfoRenderer.Draw(contentRect, _lines);
      }
      finally
      {
        Widgets.EndScrollView();
      }
    }

    private static Rect CalculateInitialRect(Rect catalogueRect)
    {
      float screenWidth = Verse.UI.screenWidth;
      float screenHeight = Verse.UI.screenHeight;

      float width = Mathf.Min(WindowWidth, screenWidth - ScreenMargin * 2f);
      float height = Mathf.Min(WindowHeight, screenHeight - ScreenMargin * 2f);

      float x = catalogueRect.xMax + WindowGap;
      float y = catalogueRect.y;

      if (x + width > screenWidth - ScreenMargin)
        x = catalogueRect.xMin - width - WindowGap;

      x = Mathf.Clamp(x, ScreenMargin, screenWidth - width - ScreenMargin);
      y = Mathf.Clamp(y, ScreenMargin, screenHeight - height - ScreenMargin);

      return new Rect(x, y, width, height);
    }
    
    private void DrawTabs(Rect rect)
    {
      float buttonWidth = (rect.width - TabGap * 2f) / 3f;

      DrawTab(new Rect(rect.x, rect.y, buttonWidth, rect.height), InspectorTab.Star, 
        "Astra_Info_TabStar".Translate());

      DrawTab(new Rect(rect.x + buttonWidth + TabGap, rect.y, buttonWidth, rect.height), InspectorTab.System, 
        "Astra_Info_TabSystem".Translate());

      DrawTab(new Rect(rect.x + (buttonWidth + TabGap) * 2f, rect.y, buttonWidth, rect.height), InspectorTab.Orbits,
        "Astra_Info_TabOrbits".Translate());
    }

    private void DrawTab(Rect rect, InspectorTab tab, string label)
    {
      bool selected = _selectedTab == tab;
      Color previousColor = GUI.color;

      try
      {
        if (selected)
          GUI.color = new Color(0.94f, 0.86f, 0.70f);

        if (Widgets.ButtonText(rect, label) && !selected)
        {
          _selectedTab = tab;
          _scrollPos = Vector2.zero;
        }
      }
      finally
      {
        GUI.color = previousColor;
      }
    }
  }
}