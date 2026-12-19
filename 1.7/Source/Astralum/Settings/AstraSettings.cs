using Astralum.UI.CameraControls;
using UnityEngine;
using Verse;

namespace Astralum.Settings
{
  public class AstraSettings : ModSettings
  {
    #region Window State

    private float starInfoWindowXPos = -1f;
    private float starInfoWindowYPos = -1f;
    private float celestialCatalogueWindowX = 32f;
    private float celestialCatalogueWindowY = 120f;
    private float celestialCatalogueWindowWidth = 420f;
    private float celestialCatalogueWindowHeight = 560f;

    public bool HasCelestialCatalogueWindowRect;

    public Rect CelestialCatalogueWindowRect
    {
      get => new(
        celestialCatalogueWindowX,
        celestialCatalogueWindowY,
        Mathf.Max(celestialCatalogueWindowWidth, 420f),
        Mathf.Max(celestialCatalogueWindowHeight, 300f)
      );

      set
      {
        celestialCatalogueWindowX = value.x;
        celestialCatalogueWindowY = value.y;
        celestialCatalogueWindowWidth = value.width;
        celestialCatalogueWindowHeight = value.height;
      }
    }

    #endregion

    #region Instance Initialization

    private static AstraSettings _instance;

    public AstraSettings()
    {
      _instance = this;
    }

    #endregion

    #region Celestial Rendering Settings

    public static bool RenderBackgroundStars => _instance._renderBackgroundsStars;
    public bool _renderBackgroundsStars = true;

    public static bool RenderNebulae => _instance._renderNebulae;
    public bool _renderNebulae = true;

    public static bool RenderDustlanes => _instance._renderDustlanes;
    public bool _renderDustlanes = true;

    public static bool RenderConstellations => _instance._renderConstellations;
    public bool _renderConstellations = true;

    public static bool RenderBlackholes => _instance._renderBlackholes;
    public bool _renderBlackholes = true;

    public static bool RenderPulsars => _instance._renderPulsars;
    public bool _renderPulsars = true;

    public static bool RenderComets => _instance._renderComets;
    public bool _renderComets = true;

    public static bool RenderShootingStars => _instance._renderShootingStars;
    public bool _renderShootingStars = true;

    public static bool RenderWorldAuroras => _instance._renderWorldAuroras;
    public bool _renderWorldAuroras = true;

    #endregion

    #region Local Star and Lighting Settings

    public const float DefaultStellarVisualScale = 10f;

    public static bool OverrideVanillaSun => _instance._overrideVanillaSun;
    public static bool UseLocalStarLighting => _instance._useLocalStarLighting;
    public static bool UseLocalStarLightForMapGlow => _instance._useLocalStarLightForMapGlow;
    public static float StellarVisualScale => _instance._stellarVisualScale;

    public bool _overrideVanillaSun = true;
    public bool _useLocalStarLighting = true;
    public bool _useLocalStarLightForMapGlow = true;
    public float _stellarVisualScale = DefaultStellarVisualScale;

    #endregion

    #region Camera Settings

    public static CameraPanEasing CameraPanEasing => _instance._cameraPanEasing;
    public static float CameraPanAnimationDuration => _instance._cameraPanAnimationDuration;

    public CameraPanEasing _cameraPanEasing = CameraPanEasing.Sine;
    public float _cameraPanAnimationDuration = 0.5f;

    #endregion

    #region Skybox Settings

    public static SkyboxColorPreset SkyboxColor => _instance._skyboxColor;
    public SkyboxColorPreset _skyboxColor = SkyboxColorPreset.DeepSpace;

    #endregion

    #region Serialization

    public override void ExposeData()
    {
      // window state
      Scribe_Values.Look(ref HasCelestialCatalogueWindowRect, "HasCelestialCatalogueWindowRect");

      Scribe_Values.Look(ref starInfoWindowXPos, "starInfoWindowXPos", -1f);
      Scribe_Values.Look(ref starInfoWindowYPos, "starInfoWindowYPos", -1f);
      Scribe_Values.Look(ref celestialCatalogueWindowX, "celestialCatalogueWindowX", 32f);
      Scribe_Values.Look(ref celestialCatalogueWindowY, "celestialCatalogueWindowY", 120f);
      Scribe_Values.Look(ref celestialCatalogueWindowWidth, "celestialCatalogueWindowWidth", 420f);
      Scribe_Values.Look(ref celestialCatalogueWindowHeight, "celestialCatalogueWindowHeight", 560f);

      // celestial rendering settings
      Scribe_Values.Look(ref _renderBackgroundsStars, "_renderBackgroundsStars", true);
      Scribe_Values.Look(ref _renderNebulae, "_renderNebulae", true);
      Scribe_Values.Look(ref _renderDustlanes, "_renderDustlanes", true);
      Scribe_Values.Look(ref _renderBlackholes, "_renderBlackholes", true);
      Scribe_Values.Look(ref _renderConstellations, "_renderConstellations", true);
      Scribe_Values.Look(ref _renderComets, "_renderComets", true);
      Scribe_Values.Look(ref _renderShootingStars, "_renderShootingStars", true);
      Scribe_Values.Look(ref _renderPulsars, "_renderPulsars", true);

      // local star and lighting settings
      Scribe_Values.Look(ref _overrideVanillaSun, "_overrideVanillaSun", true);
      Scribe_Values.Look(ref _useLocalStarLighting, "_useLocalStarLighting", true);
      Scribe_Values.Look(ref _useLocalStarLightForMapGlow, "_useLocalStarLightForMapGlow", true);
      Scribe_Values.Look(ref _stellarVisualScale, "_stellarVisualScale", DefaultStellarVisualScale);

      // camera settings
      Scribe_Values.Look(ref _cameraPanEasing, "cameraPanEasing", CameraPanEasing.Sine);
      Scribe_Values.Look(ref _cameraPanAnimationDuration, "cameraPanAnimationDuration", 0.5f);

      // aurora settings
      Scribe_Values.Look(ref _renderWorldAuroras, "renderWorldAuroras", true);

      // skybox settings
      Scribe_Values.Look(ref _skyboxColor, "skyboxColor", SkyboxColorPreset.DeepSpace);
    }

    #endregion
  }
}