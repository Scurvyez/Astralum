using System.Collections.Generic;
using Astralum.Astronomy.LocalStars.Data;
using Astralum.Astronomy.Physics.Systems;
using Astralum.UI.Information;
using Astralum.WorldComponents;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Astralum.UI
{
  public static class Dialog_CelestialWorldOverview
  {
    private const int VanillaButtonCount = 4;
    private const float VanillaButtonGap = 10f;

    private const float PanelGap = 5f;
    private const float Padding = 12f;
    private const float ColumnGap = 24f;
    private const float RowHeight = 24f;
    private const float SectionGap = 8f;
    private const float MinimumColumnWidth = 260f;

    private static readonly Vector2 VanillaButtonSize = 
      (Vector2)AccessTools.Field(typeof(Page), "BottomButSize").GetValue(null)!;

    public static void Draw()
    {
      var data = Find.World?.GetComponent<WorldComponent_CelestialObjectDataCache>();

      if (data == null)
        return;

      var constellationData = Find.World.GetComponent<WorldComponent_ConstellationDataCache>();

      Rect bottomButtonsRect = GetBottomButtonsRect();
      GameFont previousFont = Text.Font;
      TextAnchor previousAnchor = Text.Anchor;
      Color previousColor = GUI.color;
      bool previousWordWrap = Text.WordWrap;

      try
      {
        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.UpperLeft;
        Text.WordWrap = true;
        GUI.color = Color.white;

        float contentWidth = bottomButtonsRect.width - Padding * 2f;

        bool twoColumns = contentWidth >= MinimumColumnWidth * 2f + ColumnGap;

        float columnWidth = twoColumns
          ? (contentWidth - ColumnGap) * 0.5f
          : contentWidth;

        PhysicalStellarSystem system = data.PhysicalSystem;

        string title = "Astra_UI_CelestialOverview".Translate();

        if (!string.IsNullOrEmpty(data.LocalStarSystem?.systemName))
        {
          title += $" // {data.LocalStarSystem.systemName}";
        }

        string subtitle = system != null
          ? CelestialOrbitalInfoUtil.ConfigurationFor(system) 
            + " · " + CelestialOrbitalInfoUtil.OrbitTypeFor(system.Planet.OrbitType)
          : string.Empty;

        var stellarRows = BuildStellarRows(data, system);
        var populationRows = BuildPopulationRows(data, constellationData);

        string stellarHeading = "Astra_Info_StellarSystem".Translate();
        string populationHeading = "Astra_UI_CelestialOverview_Population".Translate();

        Text.Font = GameFont.Medium;

        float titleHeight = Mathf.Max(30f, Text.CalcHeight(title, contentWidth));

        Text.Font = GameFont.Small;

        float subtitleHeight = subtitle.NullOrEmpty()
          ? 0f
          : Mathf.Max(RowHeight, Text.CalcHeight(subtitle, contentWidth));

        float stellarHeight = SectionHeight(stellarHeading, stellarRows, columnWidth);
        float populationHeight = SectionHeight(populationHeading, populationRows, columnWidth);

        float sectionsHeight = twoColumns
          ? Mathf.Max(stellarHeight, populationHeight)
          : stellarHeight + SectionGap + populationHeight;

        float panelHeight = Padding * 2f + titleHeight + subtitleHeight + SectionGap + sectionsHeight;

        Rect panelRect = new(
          bottomButtonsRect.x,
          bottomButtonsRect.yMin - panelHeight - PanelGap,
          bottomButtonsRect.width,
          panelHeight);

        Widgets.DrawWindowBackground(panelRect);
        
        Rect contentRect = panelRect.ContractedBy(Padding);
        float y = contentRect.y;
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(contentRect.x, y, contentRect.width, titleHeight), title);
        y += titleHeight;
        Text.Font = GameFont.Small;

        if (subtitleHeight > 0f)
        {
          GUI.color = Color.gray;
          Widgets.Label(new Rect(contentRect.x, y, contentRect.width, subtitleHeight), subtitle);
          GUI.color = Color.white;

          y += subtitleHeight;
        }

        Widgets.DrawLineHorizontal(contentRect.x, y + SectionGap * 0.5f, contentRect.width);

        y += SectionGap;

        DrawSection(contentRect.x, y, columnWidth, stellarHeading, stellarRows);

        if (twoColumns)
        {
          DrawSection(contentRect.x + columnWidth + ColumnGap, y, columnWidth, populationHeading, populationRows);
        }
        else
        {
          DrawSection(contentRect.x, y + stellarHeight + SectionGap, columnWidth, populationHeading, populationRows);
        }

        GenUI.AbsorbClicksInRect(panelRect);
      }
      finally
      {
        Text.Font = previousFont;
        Text.Anchor = previousAnchor;
        Text.WordWrap = previousWordWrap;
        GUI.color = previousColor;
      }
    }

    private static Rect GetBottomButtonsRect()
    {
      Vector2 buttonSize = VanillaButtonSize;

      int rows = Verse.UI.screenWidth < 540f + VanillaButtonCount * (buttonSize.x + VanillaButtonGap)
          ? 2
          : 1;

      int buttonsPerRow = Mathf.CeilToInt(VanillaButtonCount / (float)rows);
      float width = buttonSize.x * buttonsPerRow + VanillaButtonGap * (buttonsPerRow + 1);
      float height = buttonSize.y * rows + VanillaButtonGap * (rows + 1);

      Rect rect = new(
        (Verse.UI.screenWidth - width) * 0.5f,
        Verse.UI.screenHeight - height - 4f,
        width,
        height);

      WorldInspectPane inspectPane = Find.WindowStack.WindowOfType<WorldInspectPane>();

      if (inspectPane != null)
      {
        rect.x = Mathf.Max(rect.x, InspectPaneUtility.PaneWidthFor(inspectPane) + 4f);
      }

      return rect;
    }

    private static List<(string Label, string Value)> BuildStellarRows(WorldComponent_CelestialObjectDataCache data,
        PhysicalStellarSystem system)
    {
      List<(string Label, string Value)> rows =
      [
        ("Astra_UI_CelestialNamingLocalStarsCategory".Translate(), (data.LocalStars?.Count ?? 0).ToString()), 
        ("Astra_UI_CelestialOverview_SpectralClasses".Translate(), LocalStarSpectralClasses(data))
      ];

      if (system != null)
      {
        rows.AddRange(
        [
          ("Astra_Info_TotalStellarMass".Translate(), $"{system.TotalMassSolar:G4} M☉"), 
          ("Astra_Info_PlanetaryHost".Translate(), CelestialOrbitalInfoUtil.NodeNameFor(system.Planet.Host)),
          ("Astra_UI_CelestialOverview_PlanetaryPeriod".Translate(), $"{system.PlanetaryPeriodYears:G4} yr")
        ]);
      }

      return rows;
    }

    private static List<(string Label, string Value)> BuildPopulationRows(WorldComponent_CelestialObjectDataCache data,
        WorldComponent_ConstellationDataCache constellationData)
    {
      int totalComets = data.Comets?.Count ?? 0;
      int activeComets = 0;

      if (totalComets > 0)
      {
        foreach (var comet in data.GetCurrentCometStates())
        {
          if (comet.Activity > 0d)
            activeComets++;
        }
      }
      
      return
      [
        ("Astra_UI_CelestialNamingConstellationsCategory".Translate(), (constellationData?.Constellations?.Count ?? 0).ToString()),
        ("Astra_UI_CelestialNamingNebulaeCategory".Translate(), (data.Nebulae?.Count ?? 0).ToString()),
        ("Astra_UI_CelestialNamingBlackHolesCategory".Translate(), (data.BlackHoles?.Count ?? 0).ToString()),
        ("Astra_UI_CelestialNamingPulsarsCategory".Translate(), (data.Pulsars?.Count ?? 0).ToString()),
        ("Astra_UI_CelestialNamingCometsCategory".Translate(), "Astra_UI_CelestialOverview_CometCount".Translate(activeComets, totalComets))
      ];
    }

    private static string LocalStarSpectralClasses(WorldComponent_CelestialObjectDataCache data)
    {
      if (data.LocalStars.NullOrEmpty())
        return "Astra_Hover_UnknownValue".Translate();

      List<string> classes = new(data.LocalStars.Count);

      foreach (SavedLocalStar star in data.LocalStars)
        classes.Add(star.spectralClass.ToString());

      return string.Join(", ", classes);
    }

    private static float SectionHeight(string heading, List<(string Label, string Value)> rows, float width)
    {
      float height = Mathf.Max(RowHeight, Text.CalcHeight(heading, width));

      foreach (var row in rows)
        height += PropertyHeight(row, width);

      return height;
    }

    private static float PropertyHeight((string Label, string Value) row, float width)
    {
      float labelWidth = width * 0.58f;
      float valueWidth = width - labelWidth - 8f;

      return Mathf.Max(RowHeight, Mathf.Max(
        Text.CalcHeight(row.Label, labelWidth), 
        Text.CalcHeight(row.Value, valueWidth)));
    }

    private static void DrawSection(float x, float y, float width, string heading,
      List<(string Label, string Value)> rows)
    {
      float headingHeight = Mathf.Max(RowHeight, Text.CalcHeight(heading, width));

      Widgets.Label(new Rect(x, y, width, headingHeight), heading);

      y += headingHeight;

      float labelWidth = width * 0.58f;
      float valueWidth = width - labelWidth - 8f;

      foreach (var row in rows)
      {
        float height = PropertyHeight(row, width);

        Text.Anchor = TextAnchor.UpperLeft;
        GUI.color = Color.gray;

        Widgets.Label(new Rect(x, y, labelWidth, height), row.Label);

        Text.Anchor = TextAnchor.UpperRight;
        GUI.color = Color.white;

        Widgets.Label(new Rect(x + labelWidth + 8f, y, valueWidth, height), row.Value);

        y += height;
      }

      Text.Anchor = TextAnchor.UpperLeft;
      GUI.color = Color.white;
    }
  }
}