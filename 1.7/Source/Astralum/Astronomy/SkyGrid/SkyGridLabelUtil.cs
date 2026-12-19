using System.Collections.Generic;
using Astralum.API.Coordinates;
using Astralum.Astronomy.CelestialObjects;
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
  }
}