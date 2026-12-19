using System.Collections.Generic;
using Astralum.Astronomy.CelestialObjects;
using Astralum.Astronomy.LocalStars.Data;
using Astralum.WorldComponents;
using UnityEngine;
using Verse;

namespace Astralum.Astronomy.Illumination.Legacy
{
  internal static class LegacyLocalStarOrbitUtil
  {
    private const float MinRenderSize = 4.5f;
    private const float MaxRenderSize = 12f;
    private const float PhotosphereRadiusFactor = 0.11f;

    private static Vector3 SystemCenter => Vector3.forward * CelestialObjectDataUtil.SkyDistance;

    public static Vector3 PositionFor(SavedLocalStar star)
    {
      if (star == null)
        return SystemCenter;

      WorldComponent_CelestialObjectDataCache data = LocalStarDataUtil.Data;

      if (data == null || data.LocalStars.NullOrEmpty())
        return SystemCenter;

      SavedLocalStarSystem system = data.LocalStarSystem;

      if (system == null)
        return ProjectToSkySphere(star.LocalSkyPosition);

      List<SavedLocalStar> stars = data.LocalStars;

      return stars.Count switch
      {
        2 => BinaryPosition(star, stars, system),
        3 => TriplePosition(star, stars, system),
        _ => SystemCenter
      };
    }

    private static Vector3 BinaryPosition(SavedLocalStar star, List<SavedLocalStar> stars, SavedLocalStarSystem system)
    {
      SavedLocalStar starA = stars[0];
      SavedLocalStar starB = stars[1];

      float totalMass = Mathf.Max(starA.mass + starB.mass, 0.0001f);

      float phase = CurrentPhase(system.innerInitialPhaseRadians, system.innerOrbitalPeriodTicks);

      float radiusA = system.innerSeparation * starB.mass / totalMass;
      float radiusB = system.innerSeparation * starA.mass / totalMass;

      return star.systemIndex == 0
        ? ProjectOrbitPosition(SystemCenter, radiusA, phase, system)
        : ProjectOrbitPosition(SystemCenter, radiusB, phase + Mathf.PI, system);
    }

    private static Vector3 TriplePosition(SavedLocalStar star, List<SavedLocalStar> stars, SavedLocalStarSystem system)
    {
      SavedLocalStar starA = stars[0];
      SavedLocalStar starB = stars[1];
      SavedLocalStar starC = stars[2];

      float massAB = starA.mass + starB.mass;
      float totalMass = Mathf.Max(massAB + starC.mass, 0.0001f);

      float outerPhase = CurrentPhase(system.outerInitialPhaseRadians, system.outerOrbitalPeriodTicks);

      float radiusAB = system.outerSeparation * starC.mass / totalMass;
      float radiusC = system.outerSeparation * massAB / totalMass;

      Vector3 abPosition = ProjectOrbitPosition(SystemCenter, radiusAB, outerPhase, system);

      if (star.systemIndex == 2)
      {
        return ProjectOrbitPosition(SystemCenter, radiusC, outerPhase + Mathf.PI, system);
      }

      float innerMass = Mathf.Max(massAB, 0.0001f);

      float innerPhase = CurrentPhase(system.innerInitialPhaseRadians, system.innerOrbitalPeriodTicks);

      float radiusA = system.innerSeparation * starB.mass / innerMass;
      float radiusB = system.innerSeparation * starA.mass / innerMass;

      Vector3 innerOffset = star.systemIndex == 0
        ? ProjectOrbitOffset(radiusA, innerPhase, system)
        : ProjectOrbitOffset(radiusB, innerPhase + Mathf.PI, system);

      return ProjectToSkySphere(abPosition + innerOffset);
    }

    private static float CurrentPhase(float initialPhase, int orbitalPeriodTicks)
    {
      if (orbitalPeriodTicks <= 0)
        return initialPhase;

      int ticks = Find.TickManager?.TicksGame ?? 0;
      float cycles = ticks / (float)orbitalPeriodTicks;

      return initialPhase + cycles * Mathf.PI * 2f;
    }

    private static Vector3 ProjectToSkySphere(Vector3 position)
    {
      if (position.sqrMagnitude <= 0.000001f)
        return SystemCenter;

      return position.normalized * CelestialObjectDataUtil.SkyDistance;
    }

    private static Vector3 ProjectOrbitPosition(Vector3 center, float radius, float phase, SavedLocalStarSystem system)
    {
      return ProjectToSkySphere(center + ProjectOrbitOffset(radius, phase, system));
    }

    private static Vector3 ProjectOrbitOffset(float radius, float phase, SavedLocalStarSystem system)
    {
      float orbitX = Mathf.Cos(phase) * radius;
      float orbitY = Mathf.Sin(phase) * radius;

      float projectedY = orbitY * Mathf.Cos(system.inclinationRadians);

      float cosAngle = Mathf.Cos(system.positionAngleRadians);
      float sinAngle = Mathf.Sin(system.positionAngleRadians);

      float rotatedX = orbitX * cosAngle - projectedY * sinAngle;
      float rotatedY = orbitX * sinAngle + projectedY * cosAngle;

      return Vector3.right * rotatedX + Vector3.up * rotatedY;
    }

    private static float RenderSizeFor(SavedLocalStar star)
    {
      if (star == null)
        return 7.5f;

      float radius = Mathf.Max(star.radius, 0.01f);
      float size = star.RenderSize * Mathf.Sqrt(radius);

      return Mathf.Clamp(size, MinRenderSize, MaxRenderSize);
    }

    public static float PhotosphereRadiusFor(SavedLocalStar star)
    {
      return RenderSizeFor(star) * 0.5f * PhotosphereRadiusFactor;
    }
  }
}