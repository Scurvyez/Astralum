using Astralum.API.Coordinates;
using Astralum.Astronomy.LocalStars.Data;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Astralum.UI.CameraControls
{
  public static class SiderealCameraUtil
  {
    public static bool Enabled { get; private set; }

    private static bool _hasPreviousRotation;
    private static Quaternion _previousObserverRotation;

    public static void SetEnabled(bool enabled)
    {
      Enabled = enabled;
      _hasPreviousRotation = false;

      if (enabled)
        Find.PlaySettings.lockNorthUp = false;
    }

    public static void Update(WorldCameraDriver driver)
    {
      if (!Enabled)
        return;

      if (Current.ProgramState != ProgramState.Playing ||
          Find.World == null ||
          !WorldRendererUtility.WorldSelected ||
          WorldRendererUtility.WorldBackgroundNow ||
          LongEventHandler.ShouldWaitForEvent ||
          LocalStarDataUtil.Data?.PhysicalSystem == null)
      {
        _hasPreviousRotation = false;
        return;
      }

      Quaternion currentObserverRotation = CelestialTransformUtil.GetCurrentObserverRotation();

      if (_hasPreviousRotation)
      {
        driver.sphereRotation =
          driver.sphereRotation * _previousObserverRotation * Quaternion.Inverse(currentObserverRotation);
      }

      _previousObserverRotation = currentObserverRotation;
      _hasPreviousRotation = true;
    }

    public static void Reset()
    {
      Enabled = false;
      _hasPreviousRotation = false;
      _previousObserverRotation = Quaternion.identity;
    }
  }
}