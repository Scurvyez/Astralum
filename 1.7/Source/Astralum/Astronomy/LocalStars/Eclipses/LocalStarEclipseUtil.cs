using System;
using Astralum.Astronomy.LocalStars.Rendering;
using Astralum.Astronomy.Physics;
using Astralum.Astronomy.Physics.Observation;

namespace Astralum.Astronomy.LocalStars.Eclipses
{
  public static class LocalStarEclipseUtil
  {
    private const int RadialSamples = 32;
    private const int AngularSamples = 64;
    private const int TotalSamples = RadialSamples * AngularSamples;

    private static readonly AstronomicalVector3[] DiscSamples = CreateDiscSamples();

    /// <summary>
    /// Returns the fraction of a rendered stellar photosphere obscured by foreground local stars.
    /// </summary>
    public static double CoveredFractionFor(ObservedStellarState background, ObservedStellarSystemState observed)
    {
      double backgroundRadius = LocalStarRenderUtil.VisualAngularRadiusFor(background);

      AstronomicalVector3 direction = background.ObserverDirection;

      // reject non-overlapping stars before sampling
      bool hasOverlap = false;

      for (int i = 0; i < observed.StarCount; i++)
      {
        ObservedStellarState foreground = observed.Stars[i];

        if (!IsInFrontOf(foreground, background))
          continue;

        double foregroundRadius = LocalStarRenderUtil.VisualAngularRadiusFor(foreground);
        double separation = AngularSeparation(direction, foreground.ObserverDirection);

        if (separation >= backgroundRadius + foregroundRadius)
          continue;

        // a single foreground photosphere completely covers the background photosphere
        if (foregroundRadius >= backgroundRadius + separation)
          return 1d;

        hasOverlap = true;
      }

      if (!hasOverlap)
        return 0d;

      return SampleCoveredFraction(background, observed, backgroundRadius);
    }

    private static bool IsInFrontOf(ObservedStellarState candidate, ObservedStellarState background)
    {
      if (candidate.StarId == background.StarId)
        return false;

      int comparison = candidate.DistanceAU.CompareTo(background.DistanceAU);

      return comparison < 0 || (comparison == 0 && string.CompareOrdinal(candidate.StarId, background.StarId) > 0);
    }

    private static double AngularSeparation(AstronomicalVector3 a, AstronomicalVector3 b)
    {
      return Math.Atan2(
        AstronomicalVector3.Cross(a, b).Magnitude, 
        AstronomicalVector3.Dot(a, b));
    }

    private static double SampleCoveredFraction(ObservedStellarState background, ObservedStellarSystemState observed,
      double backgroundRadius)
    {
      AstronomicalVector3 direction = background.ObserverDirection;

      AstronomicalVector3 reference = Math.Abs(direction.Y) > 0.9999d
          ? AstronomicalVector3.Forward
          : AstronomicalVector3.Up;

      AstronomicalVector3 right = AstronomicalVector3.Cross(reference, direction).Normalized;
      AstronomicalVector3 up = AstronomicalVector3.Cross(direction, right);

      double radius = Math.Tan(backgroundRadius);

      int coveredSamples = 0;

      for (int i = 0; i < DiscSamples.Length; i++)
      {
        AstronomicalVector3 sample = DiscSamples[i];

        AstronomicalVector3 ray = 
          direction +
          right * (sample.X * radius) +
          up * (sample.Y * radius);

        if (IsRayCovered(ray.Normalized, background, observed))
          coveredSamples++;
      }

      return (double)coveredSamples / TotalSamples;
    }

    private static bool IsRayCovered(AstronomicalVector3 ray, ObservedStellarState background,
      ObservedStellarSystemState observed)
    {
      for (int i = 0; i < observed.StarCount; i++)
      {
        ObservedStellarState foreground = observed.Stars[i];

        if (!IsInFrontOf(foreground, background))
          continue;

        double radius = LocalStarRenderUtil.VisualAngularRadiusFor(foreground);
        double alignment = AstronomicalVector3.Dot(ray, foreground.ObserverDirection);

        if (alignment >= Math.Cos(radius))
          return true;
      }

      return false;
    }

    private static AstronomicalVector3[] CreateDiscSamples()
    {
      AstronomicalVector3[] samples = new AstronomicalVector3[TotalSamples];

      int index = 0;

      for (int r = 0; r < RadialSamples; r++)
      {
        double radius = Math.Sqrt((r + 0.5d) / RadialSamples);

        for (int a = 0; a < AngularSamples; a++)
        {
          double angle = 2d * Math.PI * (a + 0.5d * (r % 2)) / AngularSamples;

          samples[index++] = new AstronomicalVector3(
            radius * Math.Cos(angle),
            radius * Math.Sin(angle),
            0d);
        }
      }

      return samples;
    }
  }
}