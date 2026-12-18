using Astralum.Astronomy.Physics;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Astralum.Astronomy.Comets
{
  internal static class CometRenderUtil
  {
    private const float MinimumBrightness = 0.0001f;

    private const float MinimumComaDiameter = 0.08f;
    private const float MaximumComaDiameter = 0.65f;

    private const float MaximumIonTailLength = 12f;
    private const float MaximumDustTailLength = 9f;

    private const float MaximumIonTailWidth = 0.45f;
    private const float MaximumDustTailWidth = 1.6f;

    private const int IonTailSegments = 24;
    private const int DustTailSegments = 32;

    private const float ComaComponent = 0f;
    private const float IonTailComponent = 1f;
    private const float DustTailComponent = 2f;

    private const double VisualCyclesPerPlanetaryYear = 240d;

    public static void PrintComet(ObservedCometState comet, LayerSubMesh subMesh)
    {
      float brightness = Mathf.Clamp01((float)comet.ApparentBrightness);
      float activity = Mathf.Clamp01((float)comet.Activity);

      // TODO: dev values, REPLACE
      /*float brightness = 0.65f;
      float activity = 0.85f;*/
      
      if (!IsVisible(comet))
        return;

      int seed = comet.Comet.visualSeed;
      float visualSeed = SampleVisual(seed, 1u);
      
      float ionLengthScale = Mathf.Lerp(0.75f, 1.25f, SampleVisual(seed, 3u));
      float ionWidthScale = Mathf.Lerp(0.8f, 1.2f, SampleVisual(seed, 4u));
      float dustLengthScale = Mathf.Lerp(0.75f, 1.25f, SampleVisual(seed, 5u));
      float dustWidthScale = Mathf.Lerp(0.75f, 1.25f, SampleVisual(seed, 6u));

      double elapsedPlanetaryYears =
        comet.PhysicalState.ElapsedPhysicalYears / comet.PhysicalState.System.PlanetaryPeriodYears;

      double cycles = elapsedPlanetaryYears * VisualCyclesPerPlanetaryYear + SampleVisual(seed, 7u);
      float phase = (float)(cycles - System.Math.Floor(cycles));

      Vector3 direction = comet.ObserverDirection.ToVector3().normalized;

      var transform = comet.PhysicalState.ObserverTransform;

      Vector3 ionDirection = transform.ToObserver(comet.IonTailDirection).ToVector3();
      Vector3 dustDirection = transform.ToObserver(comet.DustTailDirection).ToVector3();

      float development = Mathf.Sqrt(activity) * Mathf.Pow(brightness, 0.25f);

      float comaDiameter = ComaDiameterDegreesFor(comet);

      Color visualData = new(0f, visualSeed, phase, activity);

      PrintTail(subMesh, direction, ionDirection, ionDirection, MaximumIonTailLength * development * ionLengthScale,
        MaximumIonTailWidth * development * ionWidthScale, comaDiameter, brightness, IonTailComponent,
        IonTailSegments, visualData);

      PrintTail(subMesh, direction, ionDirection, dustDirection, MaximumDustTailLength * development * dustLengthScale,
        MaximumDustTailWidth * development * dustWidthScale, comaDiameter, brightness, DustTailComponent,
        DustTailSegments, visualData);

      PrintComa(subMesh, direction, comaDiameter, brightness, visualData);
    }

    private static void PrintComa(LayerSubMesh subMesh, Vector3 direction, float diameterDegrees, float brightness,
      Color visualData)
    {
      float radius = CelestialObjectDataUtil.SkyDistance;

      WorldRendererUtility.GetTangentsToPlanet(direction, out Vector3 tangentX, out Vector3 tangentY);

      float halfSize = Mathf.Tan(diameterDegrees * 0.5f * Mathf.Deg2Rad);

      Vector3 x = tangentX * halfSize;
      Vector3 y = tangentY * halfSize;

      int index = subMesh.verts.Count;

      AddVertex(subMesh, (direction - x - y).normalized * radius, 0f, 0f, brightness, ComaComponent, visualData);
      AddVertex(subMesh, (direction - x + y).normalized * radius, 0f, 1f, brightness, ComaComponent, visualData);
      AddVertex(subMesh, (direction + x + y).normalized * radius, 1f, 1f, brightness, ComaComponent, visualData);
      AddVertex(subMesh, (direction + x - y).normalized * radius, 1f, 0f, brightness, ComaComponent, visualData);

      subMesh.tris.Add(index);
      subMesh.tris.Add(index + 1);
      subMesh.tris.Add(index + 2);

      subMesh.tris.Add(index);
      subMesh.tris.Add(index + 2);
      subMesh.tris.Add(index + 3);
    }

    private static void PrintTail(LayerSubMesh subMesh, Vector3 direction, Vector3 initialTailDirection,
      Vector3 finalTailDirection, float lengthDegrees, float widthDegrees, float comaDiameter, float brightness,
      float component, int segments, Color visualData)
    {
      float radius = CelestialObjectDataUtil.SkyDistance;
      float length = Mathf.Tan(lengthDegrees * Mathf.Deg2Rad);
      float width = Mathf.Tan(widthDegrees * 0.5f * Mathf.Deg2Rad);
      float baseWidth = Mathf.Tan(comaDiameter * 0.15f * Mathf.Deg2Rad);

      Vector3 initial = initialTailDirection;
      Vector3 final = finalTailDirection;

      Vector3 projectedInitial = Vector3.ProjectOnPlane(initial, direction);
      Vector3 projectedFinal = Vector3.ProjectOnPlane(final, direction);

      // a tail viewed directly end-on has no meaningful ribbon centerline in the sky
      if (projectedInitial.sqrMagnitude < 1e-8f && projectedFinal.sqrMagnitude < 1e-8f)
        return;

      int startIndex = subMesh.verts.Count;

      for (int i = 0; i <= segments; i++)
      {
        float t = (float)i / segments;

        Vector3 center = TailCenter(direction, initial, final, length, t);

        float before = Mathf.Max(0f, t - 1f / segments);
        float after = Mathf.Min(1f, t + 1f / segments);

        Vector3 previous = TailCenter(direction, initial, final, length, before);
        Vector3 next = TailCenter(direction, initial, final, length, after);

        Vector3 tangent = next - previous;
        Vector3 side = Vector3.Cross(center, tangent);

        if (side.sqrMagnitude < 1e-12f)
        {
          Vector3 fallback = projectedFinal.sqrMagnitude > projectedInitial.sqrMagnitude
            ? projectedFinal
            : projectedInitial;

          side = Vector3.Cross(center, fallback);
        }

        side.Normalize();

        float spread = Mathf.Lerp(baseWidth, Mathf.Max(baseWidth, width), Mathf.Pow(t, 0.7f));

        Vector3 left = (center - side * spread).normalized * radius;
        Vector3 right = (center + side * spread).normalized * radius;

        AddVertex(subMesh, left, t, 0f, brightness, component, visualData);
        AddVertex(subMesh, right, t, 1f, brightness, component, visualData);

        if (i == 0)
          continue;

        int index = startIndex + i * 2;

        subMesh.tris.Add(index - 2);
        subMesh.tris.Add(index - 1);
        subMesh.tris.Add(index);

        subMesh.tris.Add(index - 1);
        subMesh.tris.Add(index + 1);
        subMesh.tris.Add(index);
      }
    }

    private static Vector3 TailCenter(Vector3 direction, Vector3 initial, Vector3 final, float length, float t)
    {
      Vector3 displacement = initial * t + (final - initial) * (0.5f * t * t);

      return (direction + displacement * length).normalized;
    }

    private static void AddVertex(LayerSubMesh subMesh, Vector3 position, float u, float v, float brightness,
      float component, Color visualData)
    {
      subMesh.verts.Add(position);
      subMesh.uvs.Add(new Vector3(u, v, brightness));

      visualData.r = component * 0.5f;

      subMesh.colors.Add(visualData);
    }

    private static float SampleVisual(int seed, uint salt)
    {
      unchecked
      {
        uint hash = (uint)seed ^ (salt * 0x9E3779B9u);

        hash ^= hash >> 16;
        hash *= 0x7FEB352Du;
        hash ^= hash >> 15;
        hash *= 0x846CA68Bu;
        hash ^= hash >> 16;

        return (hash & 0x00FFFFFFu) / 16777216f;
      }
    }
    
    public static bool IsVisible(ObservedCometState comet)
    {
      return comet is { ApparentBrightness: > MinimumBrightness, Activity: > 0d };
    }

    public static float ComaDiameterDegreesFor(ObservedCometState comet)
    {
      float activity = Mathf.Clamp01((float)comet.Activity);
      float brightness = Mathf.Clamp01((float)comet.ApparentBrightness);
      float development = Mathf.Sqrt(activity) * Mathf.Pow(brightness, 0.25f);
      float comaScale = Mathf.Lerp(0.8f, 1.2f, SampleVisual(comet.Comet.visualSeed, 2u));

      return Mathf.Lerp(MinimumComaDiameter, MaximumComaDiameter, development) * comaScale;
    }
    
    public static float RenderSizeFor(ObservedCometState comet)
    {
      float halfAngle = ComaDiameterDegreesFor(comet) * 0.5f * Mathf.Deg2Rad;

      return 2f * CelestialObjectDataUtil.SkyDistance * Mathf.Sin(halfAngle);
    }
  }
}