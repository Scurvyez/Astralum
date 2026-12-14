using Astralum.Astronomy.Physics.Observation;
using System;
using Astralum.Astronomy.Physics;
using Astralum.Settings;
using UnityEngine;

namespace Astralum.Astronomy.LocalStars
{
  public static class LocalStarRenderUtil
  {
    private const float MinRenderSize = 4.5f;
    private const float MaxRenderSize = 12f;
    
    // must match photosphereRadiusFactor in Astra_LocalStar01.frag.glsl
    private const float PhotosphereRadiusFactor = 0.11f;
    
    private const double AngularExaggeration = 4d;
    private const double MinVisualAngularDiameterDegrees = 0.08d;
    private const double MaxVisualAngularDiameterDegrees = 3.5d;
    
    public static float RenderSizeFor(SavedLocalStar star)
    {
      if (star == null)
        return 7.5f;
      
      float radius = Mathf.Max(star.radius, 0.01f);
      float size = star.RenderSize * Mathf.Sqrt(radius);
      
      return Mathf.Clamp(size, MinRenderSize, MaxRenderSize);
    }
    
    public static float RenderSizeFor(ObservedStellarState star)
    {
      return PhotosphereRadiusFor(star) * 2f / PhotosphereRadiusFactor;
    }
    
    public static float PhotosphereRadiusFor(SavedLocalStar star)
    {
      return RenderSizeFor(star) * 0.5f * PhotosphereRadiusFactor;
    }
    
    public static float PhotosphereRadiusFor(ObservedStellarState star)
    {
      double angularRadius = VisualAngularRadiusFor(star);

      return (float)(CelestialObjectDataUtil.SkyDistance * Math.Tan(angularRadius));
    }
    
    public static Vector3 PositionFor(ObservedStellarState star)
    {
      return star.ObserverDirection.ToVector3() * CelestialObjectDataUtil.SkyDistance;
    }
    
    public static Quaternion RotationFor(Vector3 position, float rotationDegrees = 0f)
    {
      Vector3 direction = position.normalized;

      Vector3 up = Mathf.Abs(Vector3.Dot(direction, Vector3.up)) > 0.9999f
        ? Vector3.forward
        : Vector3.up;

      Quaternion tangentRotation = Quaternion.LookRotation(direction, up);

      return tangentRotation * Quaternion.AngleAxis(rotationDegrees, Vector3.forward);
    }
    
    public static double VisualAngularRadiusFor(ObservedStellarState star)
    {
      double minRadius = MinVisualAngularDiameterDegrees * 0.5d * AstronomicalConstants.DegreesToRadians;
      double maxRadius = MaxVisualAngularDiameterDegrees * 0.5d * AstronomicalConstants.DegreesToRadians;

      double radius = star.AngularRadiusRadians * AngularExaggeration;

      radius = Math.Max(minRadius, Math.Min(maxRadius, radius));

      return Math.Atan(Math.Tan(radius) * AstraSettings.StellarVisualScale);
    }
  }
}