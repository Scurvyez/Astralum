
using System.Collections.Generic;
using Astralum.API;
using Astralum.Debugging;
using UnityEngine;
using Verse;

namespace Astralum.Astronomy.SkyGrid
{
  public static class SkyGridLabelUtil
  {
    private static readonly Vector2 DefaultOffset = new(24f, -24f);
    private static readonly Vector2 EquatorDeclinationOffset = new(24f, 24f);
    private static readonly Vector2 NorthSkyOffset = new(24f, 24f);

    public static List<SkyGridLabel> BuildLabels()
    {
      List<SkyGridLabel> labels = [];

      // RA hour labels around the canonical celestial equator
      for (int hour = 0; hour < 24; hour++)
      {
        Vector3 dir = SkyCoordUtil.SkyCoordToDirection(new SkyCoord(hour, 0f));

        labels.Add(new SkyGridLabel($"{hour:00}h", 
          dir * CelestialObjectDataUtil.SkyDistance, DefaultOffset, 1.5f));
      }

      // Declination labels
      AddDeclinationLabels(labels, 60f, DefaultOffset);
      AddDeclinationLabels(labels, 30f, DefaultOffset);
      AddDeclinationLabels(labels, 0f, EquatorDeclinationOffset);
      AddDeclinationLabels(labels, -30f, DefaultOffset);
      AddDeclinationLabels(labels, -60f, DefaultOffset);

      // Celestial hemisphere labels
      labels.Add(new SkyGridLabel("Astra_Hemisphere_NorthernSky".Translate(),
        CelestialBasis.NorthPole * CelestialObjectDataUtil.SkyDistance, NorthSkyOffset, 1.85f));

      labels.Add(new SkyGridLabel("Astra_Hemisphere_SouthernSky".Translate(),
        CelestialBasis.SouthPole * CelestialObjectDataUtil.SkyDistance, DefaultOffset, 1.85f));

      return labels;
    }

    private static void AddDeclinationLabels(List<SkyGridLabel> labels, float degrees, Vector2 offset)
    {
      string text = FormatDeclinationLabel(degrees);

      for (int i = 0; i < 4; i++)
      {
        float raHours = i * 6f;

        Vector3 dir = SkyCoordUtil.SkyCoordToDirection(new SkyCoord(raHours, degrees));

        labels.Add(new SkyGridLabel(text,
          dir * CelestialObjectDataUtil.SkyDistance, offset, 1.5f));
      }
    }

    private static string FormatDeclinationLabel(float degrees)
    {
      if (Mathf.Approximately(degrees, 0f))
        return "0°";

      return degrees > 0f
        ? $"+{Mathf.RoundToInt(degrees)}°"
        : $"{Mathf.RoundToInt(degrees)}°";
    }
    
    public static void DebugValidateLabels()
    {
      const float tolerance = 1e-4f;

      List<SkyGridLabel> labels = BuildLabels();

      float[] declinations = { 60f, 30f, 0f, -30f, -60f };

      int expectedCount = 24 + declinations.Length * 4 + 2;

      if (labels.Count != expectedCount)
      {
        AstraLog.Error($"Unexpected sky grid label count. " + $"Expected: {expectedCount}, Actual: {labels.Count}");
        return;
      }

      int failures = 0;
      float maxRaError = 0f;
      float maxDecError = 0f;
      float maxRadiusError = 0f;

      for (int i = 0; i < labels.Count; i++)
      {
        SkyGridLabel label = labels[i];

        float expectedRa;
        float expectedDec;
        string expectedText;

        if (i < 24)
        {
          expectedRa = i;
          expectedDec = 0f;
          expectedText = $"{i:00}h";
        }
        else if (i < 44)
        {
          int declinationIndex = (i - 24) / 4;
          int longitudeIndex = (i - 24) % 4;

          expectedRa = longitudeIndex * 6f;
          expectedDec = declinations[declinationIndex];
          expectedText = FormatDeclinationLabel(expectedDec);
        }
        else
        {
          expectedRa = 0f;
          expectedDec = i == 44 ? 90f : -90f;

          expectedText = i == 44
            ? "Astra_Hemisphere_NorthernSky".Translate().ToString()
            : "Astra_Hemisphere_SouthernSky".Translate().ToString();
        }

        SkyCoord coord = SkyCoordUtil.DirectionToSkyCoord(label.localSkyPos);

        float raError = Mathf.Abs(Mathf.DeltaAngle(expectedRa * 15f, coord.RightAscensionHours * 15f)) / 15f;

        // Longitude is undefined at the celestial poles.
        if (Mathf.Abs(expectedDec) == 90f)
          raError = 0f;

        float decError = Mathf.Abs(expectedDec - coord.DeclinationDegrees);
        float radiusError = Mathf.Abs(label.localSkyPos.magnitude - CelestialObjectDataUtil.SkyDistance);

        maxRaError = Mathf.Max(maxRaError, raError);
        maxDecError = Mathf.Max(maxDecError, decError);
        maxRadiusError = Mathf.Max(maxRadiusError, radiusError);

        bool passed =
          raError <= tolerance &&
          decError <= tolerance &&
          radiusError <= tolerance &&
          label.text == expectedText;

        if (!passed)
        {
          failures++;

          AstraLog.Warning(
            $"FAIL | Label: {label.text} | " +
            $"Expected: {expectedText} | " +
            $"RA: {coord.RightAscensionHours:F6}h | " +
            $"Dec: {coord.DeclinationDegrees:F6}° | " +
            $"RA error: {raError:E3} | " +
            $"Dec error: {decError:E3} | " +
            $"Radius error: {radiusError:E3}"
          );
        }
      }

      AstraLog.Message(
        $"SKY GRID LABEL VALIDATION\n" +
        $"Labels: {labels.Count}\n" +
        $"Passed: {labels.Count - failures}\n" +
        $"Failed: {failures}\n" +
        $"Maximum RA error: {maxRaError:E3}h\n" +
        $"Maximum declination error: {maxDecError:E3}°\n" +
        $"Maximum radius error: {maxRadiusError:E3}"
      );
    }
  }
}