using UnityEngine;

namespace Astralum.Astronomy.CelestialObjects
{
  /// <summary>
  /// Represents the current spatial state of a celestial object in inertial and observer space.
  /// </summary>
  public readonly struct CelestialSpatialState
  {
    public Vector3 InertialPosition { get; }
    public Vector3 ObserverPosition { get; }
    public float RenderSize { get; }

    public CelestialSpatialState(Vector3 inertialPosition, Vector3 observerPosition, float renderSize)
    {
      InertialPosition = inertialPosition;
      ObserverPosition = observerPosition;
      RenderSize = renderSize;
    }
  }
}