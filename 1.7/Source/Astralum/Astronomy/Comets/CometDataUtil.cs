using Astralum.Astronomy.CelestialObjects;
using Astralum.WorldComponents;
using Verse;

namespace Astralum.Astronomy.Comets
{
  public static class CometDataUtil
  {
    public static WorldComponent_CelestialObjectDataCache Data =>
      Find.World?.GetComponent<WorldComponent_CelestialObjectDataCache>();

    public static SavedComet GetById(string id)
    {
      return Data?.Comets.GetById(id);
    }
  }
}