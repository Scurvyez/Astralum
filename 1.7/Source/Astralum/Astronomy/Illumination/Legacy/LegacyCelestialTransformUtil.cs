using RimWorld;
using UnityEngine;
using Verse;

namespace Astralum.Astronomy.Illumination.Legacy
{
  internal static class LegacyCelestialTransformUtil
  {
    public static Vector3 CelestialToWorldSpace(Vector3 celestialVector)
    {
      Quaternion rotation = Current.ProgramState == ProgramState.Entry
          ? Quaternion.identity
          : Quaternion.LookRotation(GenCelestial.CurSunPositionInWorldSpace());

      return rotation * celestialVector;
    }
  }
}