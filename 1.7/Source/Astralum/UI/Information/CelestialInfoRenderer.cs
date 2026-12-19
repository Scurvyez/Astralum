using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Astralum.UI.Information
{
  public class CelestialInfoRenderer
  {
    private const float PropertyGap = 24f;
    private const float SectionSpacing = 8f;
    private const float SeparatorHeight = 16f;
    private const float RowSpacing = 2f;

    private const float SwatchSize = 12f;
    private const float SwatchGap = 6f;

    private static readonly Color TitleColor = new(0.94f, 0.86f, 0.70f);
    private static readonly Color SectionColor = new(0.84f, 0.74f, 0.55f);
    private static readonly Color LabelColor = new(0.70f, 0.73f, 0.77f);
    private static readonly Color ValueColor = new(0.93f, 0.93f, 0.93f);
    private static readonly Color DividerColor = new(0.65f, 0.65f, 0.65f, 0.25f);

    public static void Draw(Rect rect, IReadOnlyList<CelestialInfoLine> lines)
    {
      if (lines.Count == 0)
        return;

      GameFont previousFont = Text.Font;
      TextAnchor previousAnchor = Text.Anchor;
      bool previousWordWrap = Text.WordWrap;
      Color previousColor = GUI.color;

      try
      {
        Text.Anchor = TextAnchor.UpperLeft;
        Text.WordWrap = true;
        GUI.color = Color.white;

        float labelWidth = MeasureLabelWidth(lines, rect.width);
        float y = rect.y;

        for (int i = 0; i < lines.Count; i++)
        {
          CelestialInfoLine line = lines[i];

          float lineHeight = MeasureLineHeight(line, rect.width, labelWidth);
          Rect lineRect = new(rect.x, y, rect.width, lineHeight);

          DrawLine(lineRect, line, labelWidth);

          y += lineHeight;
        }
      }
      finally
      {
        Text.Font = previousFont;
        Text.Anchor = previousAnchor;
        Text.WordWrap = previousWordWrap;
        GUI.color = previousColor;
      }
    }

    public static float MeasureWidth(IReadOnlyList<CelestialInfoLine> lines)
    {
      GameFont previousFont = Text.Font;

      try
      {
        float width = 0f;
        float propertyLabelWidth = 0f;
        float propertyValueWidth = 0f;

        for (int i = 0; i < lines.Count; i++)
        {
          CelestialInfoLine line = lines[i];

          if (line.Type == CelestialInfoLineType.Separator)
            continue;

          Text.Font = FontFor(line.Type);

          if (line.Type == CelestialInfoLineType.Property)
          {
            propertyLabelWidth = Mathf.Max(propertyLabelWidth, Text.CalcSize(line.Label).x);

            propertyValueWidth = Mathf.Max(propertyValueWidth, 
              Text.CalcSize(line.Value ?? string.Empty).x + SwatchWidthFor(line));

            continue;
          }

          width = Mathf.Max(width, Text.CalcSize(DisplayLabelFor(line)).x + SwatchWidthFor(line));
        }

        return Mathf.Max(width, propertyLabelWidth + PropertyGap + propertyValueWidth);
      }
      finally
      {
        Text.Font = previousFont;
      }
    }

    private static float MeasureLabelWidth(IReadOnlyList<CelestialInfoLine> lines, float contentWidth)
    {
      Text.Font = GameFont.Small;

      float width = 0f;

      for (int i = 0; i < lines.Count; i++)
      {
        if (lines[i].Type != CelestialInfoLineType.Property)
          continue;

        width = Mathf.Max(width, Text.CalcSize(lines[i].Label).x);
      }

      return Mathf.Min(width, contentWidth * 0.45f);
    }

    public static float MeasureHeight(IReadOnlyList<CelestialInfoLine> lines, float contentWidth)
    {
      GameFont previousFont = Text.Font;
      TextAnchor previousAnchor = Text.Anchor;
      bool previousWordWrap = Text.WordWrap;

      try
      {
        Text.Anchor = TextAnchor.UpperLeft;
        Text.WordWrap = true;

        float labelWidth = MeasureLabelWidth(lines, contentWidth);
        float height = 0f;

        for (int i = 0; i < lines.Count; i++)
        {
          height += MeasureLineHeight(lines[i], contentWidth, labelWidth);
        }

        return height;
      }
      finally
      {
        Text.Font = previousFont;
        Text.Anchor = previousAnchor;
        Text.WordWrap = previousWordWrap;
      }
    }

    private static float MeasureLineHeight(CelestialInfoLine line, float width, float labelWidth)
    {
      Text.Font = FontFor(line.Type);

      switch (line.Type)
      {
        case CelestialInfoLineType.Separator:
          return SeparatorHeight;
        
        case CelestialInfoLineType.Section:
          return SectionSpacing + Text.CalcHeight(DisplayLabelFor(line), width) + 5f;
        
        case CelestialInfoLineType.Property:
        {
          float valueWidth = width - labelWidth - PropertyGap - SwatchWidthFor(line);
          float labelHeight = Text.CalcHeight(line.Label, labelWidth);
          float valueHeight = Text.CalcHeight(line.Value ?? string.Empty, valueWidth);

          return Mathf.Max(Text.LineHeight, Mathf.Max(labelHeight, valueHeight)) + RowSpacing;
        }
        
        default:
          return Mathf.Max(Text.LineHeight, 
            Text.CalcHeight(DisplayLabelFor(line), width - SwatchWidthFor(line))) + RowSpacing;
      }
    }

    private static void DrawLine(Rect rect, CelestialInfoLine line, float labelWidth)
    {
      Text.Font = FontFor(line.Type);
      Text.Anchor = TextAnchor.UpperLeft;

      switch (line.Type)
      {
        case CelestialInfoLineType.Title:
          GUI.color = line.AccentColor ?? TitleColor;
          Widgets.Label(rect, line.Label);
          break;

        case CelestialInfoLineType.Subtitle:
          GUI.color = line.AccentColor ?? LabelColor;
          Widgets.Label(rect, line.Label);
          break;

        case CelestialInfoLineType.Section:
          DrawSection(rect, line);
          break;

        case CelestialInfoLineType.Property:
          DrawProperty(rect, line, labelWidth);
          break;

        case CelestialInfoLineType.Separator:
          DrawDivider(rect.x, rect.center.y, rect.width);
          break;

        default:
          DrawText(rect, line);
          break;
      }

      GUI.color = Color.white;
      Text.Anchor = TextAnchor.UpperLeft;
    }

    private static void DrawSection(Rect rect, CelestialInfoLine line)
    {
      Rect headingRect = new(rect.x, rect.y + SectionSpacing, rect.width, rect.height - SectionSpacing - 5f);

      GUI.color = line.AccentColor ?? SectionColor;
      Widgets.Label(headingRect, DisplayLabelFor(line));

      DrawDivider(rect.x, rect.yMax - 3f, rect.width);
    }

    private static void DrawProperty(Rect rect, CelestialInfoLine line, float labelWidth)
    {
      Rect labelRect = new(rect.x, rect.y, labelWidth, rect.height);

      Rect valueRect = new(labelRect.xMax + PropertyGap, rect.y, 
        rect.width - labelWidth - PropertyGap - SwatchWidthFor(line), rect.height);

      GUI.color = LabelColor;
      Widgets.Label(labelRect, line.Label);

      Text.Anchor = TextAnchor.UpperRight;
      GUI.color = line.AccentColor ?? ValueColor;
      Widgets.Label(valueRect, line.Value ?? string.Empty);

      DrawSwatch(rect, line);
    }

    private static void DrawText(Rect rect, CelestialInfoLine line)
    {
      Rect textRect = rect;
      textRect.width -= SwatchWidthFor(line);

      GUI.color = line.AccentColor ?? ValueColor;
      Widgets.Label(textRect, line.Label);

      DrawSwatch(rect, line);
    }

    private static void DrawSwatch(Rect rect, CelestialInfoLine line)
    {
      if (!line.SwatchColor.HasValue)
        return;

      Rect swatchRect = new(rect.xMax - SwatchSize, 
        rect.y + (Text.LineHeight - SwatchSize) * 0.5f, SwatchSize, SwatchSize);

      GUI.color = Color.white;
      Widgets.DrawBoxSolid(swatchRect, line.SwatchColor.Value);

      GUI.color = Color.black;
      Widgets.DrawBox(swatchRect);
    }

    private static void DrawDivider(float x, float y, float width)
    {
      GUI.color = Color.white;

      Widgets.DrawBoxSolid(new Rect(x, y, width, 1f), DividerColor);
    }

    private static GameFont FontFor(CelestialInfoLineType type)
    {
      return type switch
      {
        CelestialInfoLineType.Title => GameFont.Medium,
        CelestialInfoLineType.Section => GameFont.Tiny,
        CelestialInfoLineType.Subtitle => GameFont.Tiny,
        _ => GameFont.Small
      };
    }

    private static float SwatchWidthFor(CelestialInfoLine line)
    {
      return line.SwatchColor.HasValue 
        ? SwatchSize + SwatchGap
        : 0f;
    }

    private static string DisplayLabelFor(CelestialInfoLine line)
    {
      return line.Type == CelestialInfoLineType.Section
        ? line.Label.ToUpperInvariant()
        : line.Label;
    }
  }
}