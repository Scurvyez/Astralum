using System.Collections.Generic;
using Astralum.API.Objects;

namespace Astralum.API.Illumination
{
  /// <summary>
  /// Informational state of a visual eclipse among local stars.
  /// </summary>
  public readonly struct LocalStarEclipseInfo
  {
    /// <summary>
    /// Maximum obscured photosphere fraction among eclipsed stars.
    /// </summary>
    public readonly float EclipseStrength;

    public readonly IReadOnlyList<CelestialObjectInfo> EclipsedStars;

    public bool IsEclipse => EclipseStrength > 0f;

    public bool IsTotalEclipse => EclipseStrength >= 1f;

    public int EclipsedStarCount => EclipsedStars?.Count ?? 0;

    public LocalStarEclipseInfo(float eclipseStrength, IReadOnlyList<CelestialObjectInfo> eclipsedStars)
    {
      EclipseStrength = eclipseStrength;
      EclipsedStars = eclipsedStars;
    }
  }
}