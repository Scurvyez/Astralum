using Astralum.Settings;
using Astralum.UI.CameraControls;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Astralum.UI.Catalogue
{
  public static class CelestialCatalogueCameraUtil
  { 
    private const float TargetViewportXFromEdge = 0.005f;
    
    private static bool _isAnimating;
    private static Quaternion _startSphereRotation;
    private static CelestialCatalogueObjectEntry _targetEntry;
    private static CameraPanEasing _animationEasing;
    private static float _animationStartTime;
    private static float _animationDuration;
    
    public static void FocusObject(CelestialCatalogueObjectEntry entry)
    {
      StopAnimation();

      WorldCameraDriver driver = Find.WorldCameraDriver;

      if (driver == null)
        return;

      Camera camera = driver.GetComponent<Camera>();

      if (camera == null)
        return;

      StartAnimation(driver.sphereRotation, entry);
    }
    
    public static void Update(Rect namingWindowRect)
    {
      if (!_isAnimating)
        return;

      WorldCameraDriver driver = Find.WorldCameraDriver;

      if (driver == null)
      {
        StopAnimation();
        return;
      }

      Camera camera = driver.GetComponent<Camera>();

      if (camera == null || !_targetEntry.TryResolveSpatialState(out var spatial))
      {
        StopAnimation();
        return;
      }

      Quaternion targetSphereRotation = CalculateTargetSphereRotation(camera, spatial.ObserverPosition, namingWindowRect);

      float t = _animationDuration > 0f
        ? (Time.realtimeSinceStartup - _animationStartTime) / _animationDuration
        : 1f;

      if (t >= 1f)
      {
        driver.sphereRotation = targetSphereRotation;
        StopAnimation();
        return;
      }

      t = EasingUtil.Evaluate(_animationEasing, t);

      driver.sphereRotation = Quaternion.Slerp(_startSphereRotation, targetSphereRotation, t);
    }
    
    private static void StartAnimation(Quaternion startSphereRotation, CelestialCatalogueObjectEntry targetEntry)
    {
      _startSphereRotation = startSphereRotation;
      _targetEntry = targetEntry;

      _animationEasing = AstraSettings.CameraPanEasing;
      _animationDuration = AstraSettings.CameraPanAnimationDuration;
      _animationStartTime = Time.realtimeSinceStartup;

      _isAnimating = true;
    }
    
    public static void StopAnimation()
    {
      _isAnimating = false;
      _targetEntry = default;
    }
    
    private static Quaternion CalculateTargetSphereRotation(Camera camera, Vector3 observerPosition, Rect namingWindowRect)
    {
      Vector3 worldDir = observerPosition.normalized;
      bool windowOnLeft = namingWindowRect.center.x < Verse.UI.screenWidth * 0.5f;
      
      float targetViewportX = windowOnLeft 
        ? 1f - TargetViewportXFromEdge 
        : TargetViewportXFromEdge;
      
      float halfViewWidth = camera.orthographicSize * camera.aspect;
      float desiredCameraX = (targetViewportX - 0.5f) * 2f * halfViewWidth;
      float skyDistance = observerPosition.magnitude;
      
      if (skyDistance <= 0.001f)
        return Find.WorldCameraDriver.sphereRotation;
      
      float normalizedX = Mathf.Clamp(desiredCameraX / skyDistance, -0.95f, 0.95f);
      float normalizedZ = Mathf.Sqrt(1f - normalizedX * normalizedX);
      
      // construct an "up" direction that is perpendicular to the celestial object's world direction...
      Vector3 cameraUp = Vector3.ProjectOnPlane(Vector3.up, worldDir);
      
      // near the poles, Vector3.up can become parallel to worldDir, so use the current camera's up as fallback....
      if (cameraUp.sqrMagnitude < 0.001f)
      {
        cameraUp = Vector3.ProjectOnPlane(camera.transform.up, worldDir);
      }
      
      cameraUp.Normalize();

      Vector3 tangent = Vector3.Cross(cameraUp, worldDir).normalized;
      Vector3 cameraRight = tangent * normalizedZ + worldDir * normalizedX;
      Vector3 cameraForward = -tangent * normalizedX + worldDir * normalizedZ;
      
      cameraRight.Normalize();
      cameraForward.Normalize();
      
      Quaternion desiredCameraRotation = Quaternion.LookRotation(cameraForward, cameraUp);
      
      return Quaternion.Inverse(desiredCameraRotation);
    }
  }
}