using System.Collections.Generic;
using Astralum.UI.Information;
using UnityEngine;
using Verse;

namespace Astralum.UI.Hover
{
  public static class CelestialObjectHoverRenderer
  {
    private const float PaddingX = 12f;
    private const float PaddingY = 10f;

    private const float MinWidth = 280f;
    private const float MaxWidth = 520f;

    private const float MouseOffsetX = 32f;
    private const float MouseOffsetY = 16f;
    private const float ScreenMargin = 8f;

    public static void Draw(IReadOnlyList<CelestialObjectHoverInfoLine> lines, Vector2 mousePosition)
    {
      if (lines.Count == 0)
        return;

      float maxWidth = Mathf.Min(MaxWidth, Verse.UI.screenWidth - ScreenMargin * 2f);
      float width = Mathf.Clamp(CelestialInfoRenderer.MeasureWidth(lines) + PaddingX * 2f,
        Mathf.Min(MinWidth, maxWidth), maxWidth);

      float contentWidth = width - PaddingX * 2f;
      float contentHeight = CelestialInfoRenderer.MeasureHeight(lines, contentWidth);
      float height = contentHeight + PaddingY * 2f;

      Rect rect = CalculateRect(mousePosition, width, height);
      Color previousColor = GUI.color;

      try
      {
        GUI.color = Color.white;

        Widgets.DrawMenuSection(rect);

        GUI.BeginGroup(rect);

        try
        {
          Rect contentRect = new(PaddingX, PaddingY, contentWidth, contentHeight);

          CelestialInfoRenderer.Draw(contentRect, lines);
        }
        finally
        {
          GUI.EndGroup();
        }
      }
      finally
      {
        GUI.color = previousColor;
      }
    }

    private static Rect CalculateRect(Vector2 mousePosition, float width, float height)
    {
      float screenWidth = Verse.UI.screenWidth;
      float screenHeight = Verse.UI.screenHeight;

      float x = mousePosition.x + MouseOffsetX;
      float y = mousePosition.y + MouseOffsetY;

      if (x + width > screenWidth - ScreenMargin)
        x = mousePosition.x - width - MouseOffsetX;

      if (y + height > screenHeight - ScreenMargin)
        y = mousePosition.y - height - MouseOffsetY;

      x = Mathf.Clamp(x, ScreenMargin, Mathf.Max(ScreenMargin, screenWidth - width - ScreenMargin));
      y = Mathf.Clamp(y, ScreenMargin, Mathf.Max(ScreenMargin, screenHeight - height - ScreenMargin));

      height = Mathf.Min(height, screenHeight - ScreenMargin * 2f);

      return new Rect(x, y, width, height);
    }
  }
}