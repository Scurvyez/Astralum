using System.Collections.Generic;
using Astralum.Astronomy.CelestialObjects;
using Astralum.WorldComponents;
using UnityEngine;
using Verse;

namespace Astralum.Astronomy.Nebulae
{
  public static class NebulaDataUtil
  {
    public static WorldComponent_CelestialObjectDataCache Data => Find.World.GetComponent<WorldComponent_CelestialObjectDataCache>();

    public static SavedNebula Create(string id, Vector3 dir, float size, float rotationDegrees, 
      HashSet<string> usedNames, ModExt_Nebulae ext)
    {
      NebulaeColorPalette palette = ext.colorPalettes.RandomElementByWeight(p => Mathf.Max(0f, p.weight));
      float colorStopB = Rand.Range(0.18f, 0.48f);
      float colorStopC = Rand.Range(colorStopB + 0.15f, 1f);
      string generatedName = NebulaNamingUtil.GenerateUniqueName(usedNames, id, dir);
      
      return CelestialObjectDataUtil.CreateNameable<SavedNebula>(id, dir, size, generatedName, rotationDegrees,
        nebula =>
        {
          nebula.rotationDegrees = rotationDegrees;
          nebula.colorA = palette.colorA;
          nebula.colorB = palette.colorB;
          nebula.colorC = palette.colorC;
          nebula.colorD = palette.colorD;
          nebula.colorStopB = colorStopB;
          nebula.colorStopC = colorStopC;
          nebula.colorBandSharpness = Rand.Range(0.05f, 8f);
          
          nebula.seedOffset = new Vector4(
            Rand.Range(-1000f, 1000f),
            Rand.Range(-1000f, 1000f),
            Rand.Range(-1000f, 1000f),
            Rand.Range(-1000f, 1000f));
          
          nebula.seed = Rand.Value * 1000f;
          nebula.intensity = Rand.Range(1.25f, 3f);
          nebula.alpha = Rand.Range(0.7f, 1f);
          nebula.noiseScale = Rand.Range(3.25f, 7.5f);
          nebula.noiseStrength = Rand.Range(0.8f, 1.35f);
          nebula.cloudThreshold = Rand.Range(0.34f, 0.52f);
          nebula.edgeSoftness = Rand.Range(0.32f, 0.62f);
          nebula.warpScale = Rand.Range(1.5f, 4.5f);
          nebula.warpStrength = Rand.Range(0.18f, 0.65f);
          nebula.shapePower = Rand.Range(1.2f, 2.4f);
          
          nebula.coreOffset = new Vector4(
            Rand.Range(-0.12f, 0.12f),
            Rand.Range(-0.12f, 0.12f),
            0f, 0f);
          
          nebula.stretchX = 1f;
          nebula.stretchY = 1f;
          nebula.shaderRotation = Rand.Range(0f, Mathf.PI * 2f);
        }
      );
    }
    
    public static SavedNebula GetById(string id)
    {
      return Data?.Nebulae.GetById(id);
    }
  }
}