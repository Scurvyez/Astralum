using UnityEngine;
using Verse;

namespace Astralum.Materials
{
  [StaticConstructorOnStartup]
  public static class UIMatsUtil
  {
    // gizmos/commands
    public static readonly Texture2D CelestialCatalogueCommandIcon = ContentFinder<Texture2D>.Get("UI/Icons/CelestialCatalogueCommand");
    
    // play setting icons
    public static readonly Texture2D ShowBlackHoleInfoIcon = ContentFinder<Texture2D>.Get("UI/Icons/ShowBlackHoleInfo");
    public static readonly Texture2D ShowLocalStarInfoIcon = ContentFinder<Texture2D>.Get("UI/Icons/ShowLocalStarInfo");
    public static readonly Texture2D ShowPulsarInfoIcon = ContentFinder<Texture2D>.Get("UI/Icons/ShowPulsarInfo");
    public static readonly Texture2D ShowNebulaInfoIcon = ContentFinder<Texture2D>.Get("UI/Icons/ShowNebulaInfo");
    public static readonly Texture2D ShowConstellationLinesIcon = ContentFinder<Texture2D>.Get("UI/Icons/ShowConstellationLines");
    public static readonly Texture2D ShowCometInfoIcon = ContentFinder<Texture2D>.Get("UI/Icons/ShowCometInfo");
    public static readonly Texture2D ShowSkyGridIcon = ContentFinder<Texture2D>.Get("UI/Icons/ShowSkyGrid");
    public static readonly Texture2D SiderealCameraIcon = ContentFinder<Texture2D>.Get("UI/Icons/SiderealCamera");
    public static readonly Texture2D ShowLocalStarTrajectoriesIcon = ContentFinder<Texture2D>.Get("UI/Icons/ShowLocalStarTrajectories");
  }
}