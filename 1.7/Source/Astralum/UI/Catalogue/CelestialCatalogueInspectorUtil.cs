using Astralum.Astronomy.LocalStars.Data;
using Astralum.Debugging;
using Astralum.Settings;
using UnityEngine;
using Verse;

namespace Astralum.UI.Catalogue
{
  public static class CelestialCatalogueInspectorUtil
  {
    private static Dialog_CelestialCatalogueInspector _window;

    public static bool IsOpen => _window != null && Find.WindowStack.IsOpen(_window);

    public static void OpenLocalStar(string starId, Rect catalogueRect)
    {
      if (!AstraSettings.OverrideVanillaSun)
      {
        AstraLog.Warning("Inspector blocked: local stars disabled.");
        return;
      }

      if (LocalStarDataUtil.GetById(starId) == null)
      {
        AstraLog.Warning($"Inspector blocked: star {starId} not found.");
        return;
      }

      if (IsOpen)
      {
        _window.SetLocalStar(starId);
        return;
      }

      _window = new Dialog_CelestialCatalogueInspector(starId, catalogueRect);

      Find.WindowStack.Add(_window);
    }

    public static void Close()
    {
      Dialog_CelestialCatalogueInspector window = _window;
      _window = null;

      window?.Close(false);
    }

    internal static void NotifyClosed(Dialog_CelestialCatalogueInspector window)
    {
      if (ReferenceEquals(_window, window))
        _window = null;
    }
  }
}