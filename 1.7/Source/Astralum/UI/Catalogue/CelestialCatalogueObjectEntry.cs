using Astralum.Astronomy.CelestialObjects;
using Verse;

namespace Astralum.UI.Catalogue
{
  public readonly struct CelestialCatalogueObjectEntry
  {
    public readonly string CategoryLabel;
    public readonly string Id;
    public readonly IPlayerNameableCelestialObject Object;
    public readonly string ParentId;

    public string DisplayName => Object?.DisplayName;
    public string GeneratedName => Object?.GeneratedName;
    public bool HasPlayerName => Object?.HasPlayerSetName == true;
    public bool HasParent => !ParentId.NullOrEmpty();

    public CelestialCatalogueObjectEntry(string categoryLabel, string id, IPlayerNameableCelestialObject obj,
      string parentId = null)
    {
      CategoryLabel = categoryLabel;
      Id = id;
      Object = obj;
      ParentId = parentId;
    }

    public bool TryResolveSpatialState(out CelestialSpatialState state)
    {
      return CelestialSpatialUtil.TryResolve(Object as ICelestialObject, out state);
    }
  }
}