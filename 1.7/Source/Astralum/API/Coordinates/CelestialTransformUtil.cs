using Astralum.Astronomy.LocalStars.Data;
using Astralum.Astronomy.Physics.Observation;
using Astralum.Astronomy.Physics.Observer;
using UnityEngine;
using Verse;

namespace Astralum.API.Coordinates
{
  public static class CelestialTransformUtil
  {
    /// <summary>
    /// The fixed north pole of Astralum's canonical galactic reference frame.
    /// </summary>
    public static Vector3 GalacticPole => CelestialBasis.NorthPole;
    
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