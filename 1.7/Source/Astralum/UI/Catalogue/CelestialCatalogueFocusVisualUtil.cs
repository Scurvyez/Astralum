using Astralum.Astronomy.BlackHoles;
using Astralum.Astronomy.CelestialObjects;
using Astralum.Astronomy.Constellations.Data;
using Astralum.Astronomy.LocalStars.Data;
using Astralum.Astronomy.Nebulae;
using Astralum.Astronomy.Pulsars;
using Astralum.Materials;

namespace Astralum.UI.Catalogue
{
  public static class CelestialCatalogueFocusVisualUtil
  {
    private static IPlayerNameableCelestialObject _focusedObject;

    public static void Focus(IPlayerNameableCelestialObject celestialObject)
    {
      Clear();
      
      _focusedObject = celestialObject;
      
      switch (celestialObject)
      {
        case SavedLocalStar localStar: LocalStarsMatsUtil.SetFocused(localStar, true);
          break;
        case SavedBlackHole blackHole: BlackHoleMatsUtil.SetFocused(blackHole, true);
          break;
        case SavedPulsar pulsar: PulsarMatsUtil.SetFocused(pulsar, true);
          break;
        case SavedNebula nebula: NebulaeMatsUtil.SetFocused(nebula, true);
          break;
        case SavedConstellation constellation: ConstellationsMatsUtil.SetFocused(constellation, true);
          break;
      }
    }
    
    public static void Clear()
    {
      switch (_focusedObject)
      {
        case SavedLocalStar localStar: LocalStarsMatsUtil.SetFocused(localStar, false);
          break;
        case SavedBlackHole blackHole: BlackHoleMatsUtil.SetFocused(blackHole, false);
          break;
        case SavedPulsar pulsar: PulsarMatsUtil.SetFocused(pulsar, false);
          break;
        case SavedNebula nebula: NebulaeMatsUtil.SetFocused(nebula, false);
          break;
        case SavedConstellation constellation: ConstellationsMatsUtil.SetFocused(constellation, false);
          break;
      }
      
      _focusedObject = null;
    }
  }
}