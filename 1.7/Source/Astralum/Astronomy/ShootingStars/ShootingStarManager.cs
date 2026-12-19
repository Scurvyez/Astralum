using System.Collections.Generic;
using Astralum.API.Coordinates;
using Astralum.Astronomy.CelestialObjects;
using UnityEngine;
using Verse;

namespace Astralum.Astronomy.ShootingStars
{
  public static class ShootingStarManager
  {
    private const float SecondsPerTick = 1f / GenTicks.TicksPerRealSecond;
    
    private static readonly List<ShootingStar> Active = [];

    public static IReadOnlyList<ShootingStar> ActiveStars => Active;
    public static bool Dirty { get; private set; }

    public static void Tick(ModExt_ShootingStars ext)
    {
      bool changed = false;

      for (int i = Active.Count - 1; i >= 0; i--)
      {
        Active[i].age += SecondsPerTick;
        changed = true;

        if (Active[i].Expired)
          Active.RemoveAt(i);
      }

      if (Rand.MTBEventOccurs(ext.mTBIntervalSeconds, 1f, SecondsPerTick))
      {
        SpawnRandom(ext);
        changed = true;
      }

      if (changed)
        Dirty = true;
    }
    
    public static void Clear()
    {
      Active.Clear();
      Dirty = true;
    }
    
    public static void ClearDirty()
    {
      Dirty = false;
    }
    
    private static void SpawnRandom(ModExt_ShootingStars ext)
    {
      Vector3 dir = CelestialTransformUtil.RandomGalacticPlaneDirection(ext.galacticPlaneBounds);
      Vector3 origin = dir * CelestialObjectDataUtil.SkyDistance;
      Vector3 tangent = Vector3.Cross(dir, Rand.UnitVector3);
      
      if (tangent.sqrMagnitude < 0.001f)
        tangent = Vector3.Cross(dir, Vector3.up);
      
      tangent.Normalize();
      
      if (Rand.Value < 0.5f)
        tangent = -tangent;
      
      Quaternion observerRotation = CelestialTransformUtil.GetCurrentObserverRotation();
      
      ShootingStar star = new()
      {
        origin = observerRotation * origin,
        travelDir = observerRotation * tangent,
        age = 0f,
        lifetime = ext.lifetime.RandomInRange,
        travelDistance = ext.travelDistance.RandomInRange,
        length = ext.length.RandomInRange,
        width = ext.width.RandomInRange
      };
      
      Active.Add(star);
    }
  }
}