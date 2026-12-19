using Astralum.Settings;
using Astralum.UI;
using Astralum.UI.CameraControls;
using RimWorld;
using Verse;

namespace Astralum.Harmony
{
  public static partial class HarmonyPatchesUtil
  {
    public static void AddSkyGridToggle(WidgetRow row)
    {
      string tooltip = CelestialDisplaySettings.DrawSkyCoordGrid
        ? "Astra_DisableSkyGridToggleLabel".Translate()
        : "Astra_EnableSkyGridToggleLabel".Translate();
      
      row.ToggleableIcon(
        ref CelestialDisplaySettings.DrawSkyCoordGrid,
        UITextures.ShowSkyGridIcon,
        tooltip, 
        SoundDefOf.Mouseover_ButtonToggle
      );
    }
    
    public static void AddLocalStarTrajectoriesToggle(WidgetRow row)
    {
      if (!AstraSettings.OverrideVanillaSun)
        return;
      
      string tooltip = CelestialDisplaySettings.DrawLocalStarTrajectories
        ? "Astra_DisableLocalStarTrajectoriesToggleLabel".Translate()
        : "Astra_EnableLocalStarTrajectoriesToggleLabel".Translate();

      row.ToggleableIcon(
        ref CelestialDisplaySettings.DrawLocalStarTrajectories,
        UITextures.ShowLocalStarTrajectoriesIcon,
        tooltip,
        SoundDefOf.Mouseover_ButtonToggle
      );
    }
    
    public static void AddLocalStarInfoToggle(WidgetRow row)
    {
      if (!AstraSettings.OverrideVanillaSun)
        return;
      
      string localStarInfoTooltip = CelestialDisplaySettings.ShowLocalStarInfo
        ? "Astra_DisableLocalStarInfoToggleLabel".Translate()
        : "Astra_EnableLocalStarInfoToggleLabel".Translate();
      
      row.ToggleableIcon(
        ref CelestialDisplaySettings.ShowLocalStarInfo,
        UITextures.ShowLocalStarInfoIcon,
        localStarInfoTooltip,
        SoundDefOf.Mouseover_ButtonToggle
      );
    }
    
    public static void AddConstellationLinesToggle(WidgetRow row)
    {
      if (!AstraSettings.RenderConstellations)
        return;
      
      string constellationLinesTooltip = CelestialDisplaySettings.DrawConstellationLines
        ? "Astra_DisableConstellationLinesToggleLabel".Translate()
        : "Astra_EnableConstellationLinesToggleLabel".Translate();
      
      row.ToggleableIcon(
        ref CelestialDisplaySettings.DrawConstellationLines,
        UITextures.ShowConstellationLinesIcon,
        constellationLinesTooltip,
        SoundDefOf.Mouseover_ButtonToggle
      );
    }
    
    public static void AddBlackHoleInfoToggle(WidgetRow row)
    {
      if (!AstraSettings.RenderBlackholes)
        return;
      
      string blackHoleTooltip = CelestialDisplaySettings.DrawBlackHoleInfo
        ? "Astra_DisableBlackHoleInfoToggleLabel".Translate()
        : "Astra_EnableBlackHoleInfoToggleLabel".Translate();
      
      row.ToggleableIcon(
        ref CelestialDisplaySettings.DrawBlackHoleInfo,
        UITextures.ShowBlackHoleInfoIcon,
        blackHoleTooltip,
        SoundDefOf.Mouseover_ButtonToggle);
    }
    
    public static void AddPulsarInfoToggle(WidgetRow row)
    {
      if (!AstraSettings.RenderPulsars)
        return;
      
      string pulsarTooltip = CelestialDisplaySettings.DrawPulsarInfo
        ? "Astra_DisablePulsarInfoToggleLabel".Translate()
        : "Astra_EnablePulsarInfoToggleLabel".Translate();
      
      row.ToggleableIcon(
        ref CelestialDisplaySettings.DrawPulsarInfo,
        UITextures.ShowPulsarInfoIcon,
        pulsarTooltip,
        SoundDefOf.Mouseover_ButtonToggle
      );
    }
    
    public static void AddNebulaInfoToggle(WidgetRow row)
    {
      if (!AstraSettings.RenderNebulae)
        return;
      
      string nebulaTooltip = CelestialDisplaySettings.DrawNebulaInfo
        ? "Astra_DisableNebulaInfoToggleLabel".Translate()
        : "Astra_EnableNebulaInfoToggleLabel".Translate();

      row.ToggleableIcon(
        ref CelestialDisplaySettings.DrawNebulaInfo,
        UITextures.ShowNebulaInfoIcon,
        nebulaTooltip,
        SoundDefOf.Mouseover_ButtonToggle
      );
    }
    
    public static void AddCometInfoToggle(WidgetRow row)
    {
      if (!AstraSettings.RenderComets)
        return;

      string tooltip = CelestialDisplaySettings.ShowCometInfo
        ? "Astra_DisableCometInfoToggleLabel".Translate()
        : "Astra_EnableCometInfoToggleLabel".Translate();

      row.ToggleableIcon(
        ref CelestialDisplaySettings.ShowCometInfo,
        UITextures.ShowCometInfoIcon,
        tooltip,
        SoundDefOf.Mouseover_ButtonToggle);
    }
    
    public static void AddSiderealCameraToggle(WidgetRow row)
    {
      bool enabled = SiderealCameraUtil.Enabled;

      string siderealCameraTooltip = enabled
        ? "Astra_DisableSiderealCameraToggleLabel".Translate()
        : "Astra_EnableSiderealCameraToggleLabel".Translate();

      row.ToggleableIcon(
        ref enabled,
        UITextures.SiderealCameraIcon,
        siderealCameraTooltip,
        SoundDefOf.Mouseover_ButtonToggle
      );

      if (enabled != SiderealCameraUtil.Enabled)
        SiderealCameraUtil.SetEnabled(enabled);
    }
  }
}