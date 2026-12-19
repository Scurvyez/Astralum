using System.Collections.Generic;
using Astralum.API.Illumination;
using Astralum.Astronomy.LocalStars.Data;
using Astralum.DefOfs;
using UnityEngine;
using Verse;

namespace Astralum.Materials
{
  [StaticConstructorOnStartup]
  public static class ConstellationStarMatsUtil
  {
    private static readonly Dictionary<SpectralClass, Material> Materials = new();
    
    static ConstellationStarMatsUtil()
    {
      CreateMaterial(SpectralClass.O);
      CreateMaterial(SpectralClass.B);
      CreateMaterial(SpectralClass.A);
      CreateMaterial(SpectralClass.F);
      CreateMaterial(SpectralClass.G);
      CreateMaterial(SpectralClass.K);
      CreateMaterial(SpectralClass.M);
    }
    
    public static Material For(SpectralClass spectralClass)
    {
      return Materials[spectralClass];
    }
    
    private static void CreateMaterial(SpectralClass spectralClass)
    {
      var shader = InternalDefOf.Astra_ConstellationStar01.Shader;
      var material = new Material(shader)
      {
        name = $"Astralum_ConstellationStar{spectralClass}"
      };
      
      material.SetColor(ShaderPropertyIDs.Color, CelestialColorGetter.TryGetStarColorFor(spectralClass));
      
      Object.DontDestroyOnLoad(material);
      
      Materials[spectralClass] = material;
    }
  }
}