using UnityEngine;

namespace Astralum.API.Coordinates
{
  /// <summary>
  /// Defines the canonical inertial coordinate basis
  /// used by Astralum's galactic reference frame.
  /// </summary>
  public static class CelestialBasis
  {
    public static Vector3 NorthPole => Vector3.up;
    public static Vector3 SouthPole => Vector3.down;
    public static Vector3 ZeroLongitude => Vector3.right;
    public static Vector3 PositiveLongitude90 => Vector3.forward;
    public static Vector3 Longitude180 => Vector3.left;
    public static Vector3 Longitude270 => Vector3.back;
  }
}