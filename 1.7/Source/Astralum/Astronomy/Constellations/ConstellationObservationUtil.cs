using Astralum.API.Coordinates;
using Astralum.Astronomy.Constellations.Data;
using Astralum.WorldComponents;
using UnityEngine;
using Verse;

namespace Astralum.Astronomy.Constellations
{
  public static class ConstellationObservationUtil
  {
    private const float ImmediateViewDot = 0.35f;
    
    public static SavedConstellation BestObservableConstellationFor(Pawn pawn)
    {
      WorldComponent_ConstellationDataCache dataCache = ConstellationDataUtil.Data;
      
      if (dataCache?.Constellations.NullOrEmpty() != false)
        return null;
      
      Vector3 observerDir = ObserverWorldDirection(pawn);
      Quaternion skyRotation = CelestialTransformUtil.GetCurrentObserverRotation();
      
      SavedConstellation bestVisible = null;
      float bestVisibleScore = float.MinValue;
      
      SavedConstellation bestFallback = null;
      float bestFallbackScore = float.MinValue;
      
      foreach (SavedConstellation constellation in dataCache.Constellations)
      {
        Vector3 constellationWorldDir = skyRotation * constellation.centerDir.normalized;
        float score = Vector3.Dot(observerDir, constellationWorldDir);
        
        if (score > bestFallbackScore)
        {
          bestFallbackScore = score;
          bestFallback = constellation;
        }
        
        if (score < ImmediateViewDot)
          continue;
        
        if (score > bestVisibleScore)
        {
          bestVisibleScore = score;
          bestVisible = constellation;
        }
      }
      
      return bestVisible ?? bestFallback;
    }
    
    private static Vector3 ObserverWorldDirection(Pawn pawn)
    {
      if (pawn?.Map != null)
        return Find.WorldGrid.GetTileCenter(pawn.Map.Tile).normalized;
      
      return Find.CurrentMap != null 
        ? Find.WorldGrid.GetTileCenter(Find.CurrentMap.Tile).normalized 
        : Vector3.up;
    }
  }
}