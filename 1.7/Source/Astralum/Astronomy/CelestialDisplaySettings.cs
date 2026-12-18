namespace Astralum.Astronomy
{
  public class CelestialDisplaySettings
  {
    public static bool DrawBlackHoleInfo;
    public static bool DrawConstellationLines;
    public static bool ShowLocalStarInfo;
    public static bool DrawPulsarInfo;
    public static bool DrawNebulaInfo;
    public static bool ShowCometInfo;
    public static bool DrawSkyCoordGrid;
    public static bool DrawLocalStarTrajectories;
    public static bool ShowCatalogueWindow;

    private static bool _lastDrawSkyCoordGrid;

    public static bool SkyCoordGridDirty => DrawSkyCoordGrid != _lastDrawSkyCoordGrid;

    public static void MarkSkyCoordGridClean()
    {
      _lastDrawSkyCoordGrid = DrawSkyCoordGrid;
    }
    
    public static void Reset()
    {
      DrawBlackHoleInfo = false;
      DrawConstellationLines = false;
      ShowLocalStarInfo = false;
      DrawPulsarInfo = false;
      DrawNebulaInfo = false;
      ShowCometInfo = false;
      DrawSkyCoordGrid = false;
      DrawLocalStarTrajectories = false;

      _lastDrawSkyCoordGrid = false;
    }
  }
}