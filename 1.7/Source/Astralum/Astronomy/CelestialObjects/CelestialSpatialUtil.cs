using Astralum.API.Coordinates;
using Astralum.API.Objects;
using Astralum.Astronomy.Comets;
using Astralum.Astronomy.LocalStars.Data;
using Astralum.Astronomy.LocalStars.Rendering;
using Astralum.Astronomy.Physics.Observation;
using UnityEngine;

namespace Astralum.Astronomy.CelestialObjects
{
  /// <summary>
  /// Resolves celestial spatial properties using the same reference frames and visual sizing as celestial rendering.
  /// </summary>
  public static class CelestialSpatialUtil
  {
    public static bool TryResolveLocalStar(string starId, out CelestialSpatialState state)
    {
      if (!TryGetLocalStarObservation(starId, out var star))
      {
        state = default;
        return false;
      }

      state = new CelestialSpatialState(
        star.InertialDirection.ToVector3() * CelestialObjectDataUtil.SkyDistance,
        LocalStarRenderUtil.PositionFor(star),
        LocalStarRenderUtil.RenderSizeFor(star));

      return true;
    }

    public static CelestialSpatialState ResolveFixed(Vector3 inertialPosition, float renderSize,
      Quaternion observerRotation)
    {
      return new CelestialSpatialState(
        inertialPosition, 
        observerRotation * inertialPosition,
        renderSize);
    }

    public static bool TryResolve(CelestialObjectType type, string id, Vector3 inertialPosition, float renderSize,
      Quaternion observerRotation, out CelestialSpatialState state)
    {
      if (type == CelestialObjectType.LocalStar)
        return TryResolveLocalStar(id, out state);
      
      if (type == CelestialObjectType.Comet)
        return TryResolveComet(id, out state);

      state = ResolveFixed(inertialPosition, renderSize, observerRotation);

      return true;
    }
    
    /// <summary>
    /// Resolves the current physical spatial state of a celestial object.
    /// Positions are expressed in sky-dome units, and render size includes any applicable visual scaling.
    /// </summary>
    public static bool TryResolve(ICelestialObject celestialObject, out CelestialSpatialState state)
    {
      if (celestialObject == null)
      {
        state = default;
        return false;
      }

      if (celestialObject is SavedLocalStar localStar)
        return TryResolveLocalStar(localStar.Id, out state);
      
      if (celestialObject is SavedComet comet)
        return TryResolveComet(comet.Id, out state);

      state = ResolveFixed(celestialObject.LocalSkyPosition, celestialObject.RenderSize,
        CelestialTransformUtil.GetCurrentObserverRotation());

      return true;
    }
    
    /// <summary>
    /// Resolves the current physical observation of a local star.
    /// Distances and radii are expressed in astronomical units (AU), and angular measurements are expressed in radians.
    /// </summary>
    public static bool TryGetLocalStarObservation(string starId, out ObservedStellarState state)
    {
      ObservedStellarSystemState observed = LocalStarDataUtil.Data?.GetCurrentObservedState();

      if (observed != null)
        return observed.TryGetStarState(starId, out state);

      state = null;
      return false;
    }
    
    public static bool TryGetCometObservation(string cometId, out ObservedCometState state)
    {
      var data = CometDataUtil.Data;

      if (data != null)
        return data.TryGetObservedCometState(cometId, out state);

      state = null;
      return false;
    }
    
    public static bool TryResolveComet(string cometId, out CelestialSpatialState state)
    {
      if (!TryGetCometObservation(cometId, out var comet))
      {
        state = default;
        return false;
      }

      float radius = CelestialObjectDataUtil.SkyDistance;

      state = new CelestialSpatialState(
        comet.InertialDirection.ToVector3() * radius,
        comet.ObserverDirection.ToVector3() * radius,
        CometRenderUtil.RenderSizeFor(comet));

      return true;
    }
  }
}