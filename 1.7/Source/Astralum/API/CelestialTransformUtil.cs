using Astralum.Astronomy.LocalStars;
using Astralum.Astronomy.Physics.Observation;
using Astralum.Astronomy.Physics.Observer;
using Astralum.Debugging;
using RimWorld;
using UnityEngine;
using Verse;

namespace Astralum.API
{
  public static class CelestialTransformUtil
  {
    /// <summary>
    /// The fixed north pole of Astralum's canonical galactic reference frame.
    /// </summary>
    public static Vector3 GalacticPole => CelestialBasis.NorthPole;
    
    public static Quaternion GetCurrentRotationForWorldSpace()
    {
      return Current.ProgramState == ProgramState.Entry 
        ? Quaternion.identity 
        : Quaternion.LookRotation(GenCelestial.CurSunPositionInWorldSpace());
    }
    
    /// <summary>
    /// Transforms a vector from canonical celestial space into planet-fixed world space.
    /// </summary>
    public static Vector3 CelestialToWorldSpace(Vector3 celestialVector)
    {
      return GetCurrentRotationForWorldSpace() * celestialVector;
    }

    /// <summary>
    /// Transforms a vector from planet-fixed world space into canonical celestial space.
    /// </summary>
    public static Vector3 WorldToCelestialSpace(Vector3 worldVector)
    {
      return Quaternion.Inverse(GetCurrentRotationForWorldSpace()) * worldVector;
    }
    
    public static Vector3 RandomGalacticPlaneDirection(FloatRange bounds = default)
    {
      if (bounds == default)
        bounds = new FloatRange(-0.2f, 0.2f);

      float angle = Rand.Range(0f, Mathf.PI * 2f);
      float height = Mathf.Clamp(bounds.RandomInRange, -1f, 1f);

      float radius = Mathf.Sqrt(1f - height * height);

      return (CelestialBasis.ZeroLongitude * (Mathf.Cos(angle) * radius) +
              CelestialBasis.NorthPole * height +
              CelestialBasis.PositiveLongitude90 * (Mathf.Sin(angle) * radius)
      ).normalized;
    }
    
    public static void DebugValidateGalacticPlane()
    {
      const int sampleCount = 10000;
      const float tolerance = 1e-6f;

      FloatRange bounds = new FloatRange(-0.2f, 0.2f);

      int failures = 0;

      float minHeight = float.PositiveInfinity;
      float maxHeight = float.NegativeInfinity;
      float maxMagnitudeError = 0f;
      float totalHeight = 0f;

      Rand.PushState(12345);

      try
      {
        for (int i = 0; i < sampleCount; i++)
        {
          Vector3 direction = RandomGalacticPlaneDirection(bounds);

          float height = Vector3.Dot(direction, GalacticPole);
          float magnitudeError = Mathf.Abs(direction.magnitude - 1f);

          minHeight = Mathf.Min(minHeight, height);
          maxHeight = Mathf.Max(maxHeight, height);
          maxMagnitudeError = Mathf.Max(
            maxMagnitudeError, magnitudeError
          );

          totalHeight += height;

          if (height < bounds.min - tolerance || height > bounds.max + tolerance || magnitudeError > tolerance)
            failures++;
        }
      }
      finally
      {
        Rand.PopState();
      }

      Log.Message(
        $"[Astralum] GALACTIC PLANE VALIDATION\n" +
        $"Galactic pole: {GalacticPole.ToString("F6")}\n" +
        $"Samples: {sampleCount}\n" +
        $"Passed: {sampleCount - failures}\n" +
        $"Failed: {failures}\n" +
        $"Minimum height: {minHeight:F6}\n" +
        $"Maximum height: {maxHeight:F6}\n" +
        $"Mean height: {totalHeight / sampleCount:F6}\n" +
        $"Maximum magnitude error: {maxMagnitudeError:E3}"
      );
    }
    
    public static void DebugValidateReferenceFrames()
    {
      const float tolerance = 1e-5f;

      Vector3[] vectors =
      [
        Vector3.zero,
        Vector3.right,
        Vector3.left,
        Vector3.up,
        Vector3.down,
        Vector3.forward,
        Vector3.back,
        new Vector3(1f, 1f, 1f).normalized,
        new Vector3(-1f, 2f, 3f).normalized,
        new (5f, 10f, -15f),
        new (0f, 0f, 20f)
      ];

      int failures = 0;

      float maxRoundTripError = 0f;
      float maxMagnitudeError = 0f;

      foreach (Vector3 original in vectors)
      {
        Vector3 worldVector = CelestialToWorldSpace(original);
        Vector3 reconstructed = WorldToCelestialSpace(worldVector);

        float roundTripError = Vector3.Distance(original, reconstructed);
        float magnitudeError = Mathf.Abs(original.magnitude - worldVector.magnitude);
        
        maxRoundTripError = Mathf.Max(maxRoundTripError, roundTripError);
        maxMagnitudeError = Mathf.Max(maxMagnitudeError, magnitudeError);

        bool passed = roundTripError <= tolerance && magnitudeError <= tolerance;

        if (!passed)
          failures++;

        AstraLog.Message(
          $"{(passed ? "PASS" : "FAIL")} | " +
          $"Original: {original.ToString("F6")} | " +
          $"World: {worldVector.ToString("F6")} | " +
          $"Reconstructed: {reconstructed.ToString("F6")} | " +
          $"Round-trip error: {roundTripError:E3} | " +
          $"Magnitude error: {magnitudeError:E3}"
        );
      }
      
      AstraLog.Message(
        $"REFERENCE FRAME VALIDATION\n" +
        $"Program state: {Current.ProgramState}\n" +
        $"Samples: {vectors.Length}\n" +
        $"Passed: {vectors.Length - failures}\n" +
        $"Failed: {failures}\n" +
        $"Maximum round-trip error: {maxRoundTripError:E3}\n" +
        $"Maximum magnitude error: {maxMagnitudeError:E3}"
      );
    }

    /// <summary>
    /// Converts an astronomical observer frame into an inertial-to-observer rendering quaternion.
    /// </summary>
    public static Quaternion ObserverRotationFor(ObserverFrameTransform observer)
    {
      Quaternion observerToInertial = Quaternion.LookRotation(
        observer.ZDirection.ToVector3(),
        observer.YDirection.ToVector3());

      return Quaternion.Inverse(observerToInertial);
    }
    
    /// <summary>
    /// Returns the current inertial-to-observer rotation used by physical celestial rendering.
    /// Returns identity when no physical system is available.
    /// </summary>
    public static Quaternion GetCurrentObserverRotation()
    {
      ObservedStellarSystemState observed = LocalStarDataUtil.Data?.GetCurrentObservedState();

      return observed == null
        ? Quaternion.identity
        : ObserverRotationFor(observed.PhysicalState.ObserverTransform);
    }
    
    public static Vector3 InertialToObserverSpace(Vector3 inertialVector)
    {
      return GetCurrentObserverRotation() * inertialVector;
    }

    public static Vector3 ObserverToInertialSpace(Vector3 observerVector)
    {
      return Quaternion.Inverse(GetCurrentObserverRotation()) * observerVector;
    }
  }
}