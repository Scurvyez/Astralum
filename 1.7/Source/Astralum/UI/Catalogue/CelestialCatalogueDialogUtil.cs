using Astralum.Astronomy;
using RimWorld.Planet;
using Verse;

namespace Astralum.UI.Catalogue
{
  public static class CelestialCatalogueDialogUtil
  {
    private static Dialog_CelestialCatalogue _window;
    
    public static void Update(bool requirePlaying)
    {
      if (!ShouldShow(requirePlaying) || !CelestialDisplaySettings.ShowCatalogueWindow)
      {
        Close();
        return;
      }
      
      if (_window != null && Find.WindowStack.IsOpen(_window)) 
        return;
      
      _window = new Dialog_CelestialCatalogue();
      Find.WindowStack.Add(_window);
    }
    
    public static void Close()
    {
      Dialog_CelestialCatalogue window = _window;
      _window = null;

      window?.Close(false);
    }
    
    private static bool ShouldShow(bool requirePlaying)
    {
      if (requirePlaying && Current.ProgramState != ProgramState.Playing)
        return false;
      
      if (Find.World == null)
        return false;
      
      if (Find.WorldCamera == null || !Find.WorldCamera.gameObject.activeInHierarchy)
        return false;
      
      if (!WorldRendererUtility.WorldSelected)
        return false;
      
      if (Find.UIRoot?.screenshotMode?.FiltersCurrentEvent == true)
        return false;
      
      return true;
    }
  }
}