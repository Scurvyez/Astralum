using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Astralum.Astronomy.ShootingStars;
using Astralum.DefOfs;
using Astralum.Materials;
using Astralum.Settings;
using Astralum.UI;
using Astralum.UI.CameraControls;
using Astralum.UI.Catalogue;
using Astralum.UI.Hover;
using Astralum.UI.Information;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;
using Verse.Profile;

namespace Astralum.Harmony
{
  [StaticConstructorOnStartup]
  public static class HarmonyPatches
  {
    static HarmonyPatches()
    {
      HarmonyLib.Harmony harmony = new("scurvyez.astralum.rimworld");

      PatchWorldInterfaceOnGUI(harmony);
      PatchPlaySettings(harmony);
      PatchWorldGridGizmos(harmony);
      PatchSelectStartingSiteExtraOnGUI(harmony);
      PatchJobDriverGetReport(harmony);
      PatchSkygazeMakeNewToils(harmony);
      PatchMemoryUtility(harmony);
      PatchGlobalDrawLayerSun(harmony);
      PatchGlobalDrawLayerStars(harmony);
      PatchWorldCameraDriver(harmony);
    }
    
    private static void PatchWorldInterfaceOnGUI(HarmonyLib.Harmony harmony)
    {
      MethodInfo worldInterfaceOnGui = HarmonyPatchesUtil.Method(typeof(WorldInterface),
        "WorldInterfaceOnGUI", "World interface GUI patch");

      harmony.Patch(worldInterfaceOnGui,
        postfix: new HarmonyMethod(typeof(HarmonyPatches), nameof(WorldInterface_WorldInterfaceOnGUI_Postfix)));
    }
    
    private static void PatchPlaySettings(HarmonyLib.Harmony harmony)
    {
      MethodInfo globalControls = HarmonyPatchesUtil.Method(typeof(PlaySettings), 
        "DoPlaySettingsGlobalControls", "Play settings patch");

      if (HarmonyPatchesUtil.Missing(globalControls))
        return;

      harmony.Patch(globalControls,
        postfix: new HarmonyMethod(typeof(HarmonyPatches), nameof(PlaySettings_DoPlaySettingsGlobalControls_Postfix)));
    }

    private static void PatchWorldGridGizmos(HarmonyLib.Harmony harmony)
    {
      MethodInfo worldGridGizmos = HarmonyPatchesUtil.Method(typeof(WorldGrid),
        "GetGizmos", "Get gizmos patch");

      if (HarmonyPatchesUtil.Missing(worldGridGizmos))
        return;
      
      harmony.Patch(worldGridGizmos,
        postfix: new HarmonyMethod(typeof(HarmonyPatches), nameof(WorldGrid_GetGizmos_Postfix)));
    }

    private static void PatchSelectStartingSiteExtraOnGUI(HarmonyLib.Harmony harmony)
    {
      MethodInfo extraOnGUI = HarmonyPatchesUtil.Method(typeof(Page_SelectStartingSite),
        nameof(Page_SelectStartingSite.ExtraOnGUI), "Settlement selection screen celestial overview patch");

      if (HarmonyPatchesUtil.Missing(extraOnGUI))
        return;

      harmony.Patch(extraOnGUI,
        postfix: new HarmonyMethod(typeof(HarmonyPatches), nameof(Page_SelectStartingSite_ExtraOnGUI_Postfix)));
    }
    
    private static void PatchJobDriverGetReport(HarmonyLib.Harmony harmony)
    {
      MethodInfo getReport = HarmonyPatchesUtil.Method(typeof(JobDriver),
        "GetReport", "Get report patch");

      if (HarmonyPatchesUtil.Missing(getReport))
        return;

      harmony.Patch(getReport, 
        postfix: new HarmonyMethod(typeof(HarmonyPatches), nameof(JobDriver_GetReport_Postfix)));
    }
    
    private static void PatchSkygazeMakeNewToils(HarmonyLib.Harmony harmony)
    {
      MethodInfo makeNewToils = HarmonyPatchesUtil.Method(typeof(JobDriver_Skygaze), 
        "MakeNewToils", "Skygaze observation hook patch");
      
      if (HarmonyPatchesUtil.Missing(makeNewToils))
        return;
      
      harmony.Patch(makeNewToils,
        postfix: new HarmonyMethod(typeof(HarmonyPatches), nameof(JobDriver_Skygaze_MakeNewToils_Postfix)));
    }
    
    private static void PatchMemoryUtility(HarmonyLib.Harmony harmony)
    {
      MethodInfo clearAllMapsAndWorld = HarmonyPatchesUtil.Method(typeof(MemoryUtility), 
        "ClearAllMapsAndWorld", "Clear Astralum world resources patch");
      
      if (HarmonyPatchesUtil.Missing(clearAllMapsAndWorld))
        return;
      
      harmony.Patch(clearAllMapsAndWorld,
        postfix: new HarmonyMethod(typeof(HarmonyPatches), nameof(MemoryUtility_ClearAllMapsAndWorld_Postfix)));
    }
    
    private static void PatchGlobalDrawLayerSun(HarmonyLib.Harmony harmony)
    {
      MethodInfo regenerate = HarmonyPatchesUtil.Method(typeof(GlobalDrawLayer_Sun), 
        "Regenerate", "Regenerate cancellation patch");
      
      if (HarmonyPatchesUtil.Missing(regenerate))
        return;
      
      harmony.Patch(regenerate,
        prefix: new HarmonyMethod(typeof(HarmonyPatches), nameof(GlobalDrawLayer_Sun_Regenerate_Prefix)));
    }
    
    private static void PatchGlobalDrawLayerStars(HarmonyLib.Harmony harmony)
    {
      MethodInfo regenerate = HarmonyPatchesUtil.Method(typeof(GlobalDrawLayer_Stars),
        "Regenerate", "Regenerate cancellation patch");
      
      if (HarmonyPatchesUtil.Missing(regenerate))
        return;
      
      harmony.Patch(regenerate,
        prefix: new HarmonyMethod(typeof(HarmonyPatches), nameof(GlobalDrawLayer_Stars_Regenerate_Prefix)));
    }
    
    private static void PatchWorldCameraDriver(HarmonyLib.Harmony harmony)
    {
      MethodInfo update = HarmonyPatchesUtil.Method(typeof(WorldCameraDriver),
        "Update", "Sidereal camera tracking patch");

      if (HarmonyPatchesUtil.Missing(update))
        return;

      harmony.Patch(update, prefix: new HarmonyMethod(typeof(HarmonyPatches), nameof(WorldCameraDriver_Update_Prefix)));
    }

    public static void WorldInterface_WorldInterfaceOnGUI_Postfix()
    {
      CelestialCatalogueDialogUtil.Update(true);
    }
    
    public static void PlaySettings_DoPlaySettingsGlobalControls_Postfix(WidgetRow row, bool worldView)
    {
      if (!worldView || Current.ProgramState != ProgramState.Playing) 
        return;
      
      // displayed sequentially in order of addition
      HarmonyPatchesUtil.AddSkyGridToggle(row);
      HarmonyPatchesUtil.AddLocalStarTrajectoriesToggle(row);
      HarmonyPatchesUtil.AddLocalStarInfoToggle(row);
      HarmonyPatchesUtil.AddConstellationLinesToggle(row);
      HarmonyPatchesUtil.AddBlackHoleInfoToggle(row);
      HarmonyPatchesUtil.AddPulsarInfoToggle(row);
      HarmonyPatchesUtil.AddNebulaInfoToggle(row);
      HarmonyPatchesUtil.AddCometInfoToggle(row);
      HarmonyPatchesUtil.AddSiderealCameraToggle(row);
    }
    
    public static IEnumerable<Gizmo> WorldGrid_GetGizmos_Postfix(IEnumerable<Gizmo> __result)
    {
      foreach (Gizmo gizmo in __result)
        yield return gizmo;
      
      if (Current.ProgramState != ProgramState.Playing)
        yield break;
      
      yield return new Command_Action
      {
        defaultLabel = "Astra_UI_CelestialCatalogueLabel".Translate(),
        defaultDesc = "Astra_UI_CelestialCatalogueDesc".Translate(),
        icon = UITextures.CelestialCatalogueCommandIcon,
        action = () =>
        {
          var window = Find.WindowStack.WindowOfType<Dialog_CelestialCatalogue>();
          
          if (window != null)
          {
            window.Close();
            return;
          }
          
          Find.WindowStack.Add(new Dialog_CelestialCatalogue());
        }
      };
    }

    public static void Page_SelectStartingSite_ExtraOnGUI_Postfix(Page_SelectStartingSite __instance)
    {
      if (Find.World == null || !Find.WindowStack.IsOpen<Page_SelectStartingSite>())
        return;

      Dialog_CelestialWorldOverview.Draw();
    }
    
    public static void JobDriver_GetReport_Postfix(JobDriver __instance, ref string __result)
    {
      Job job = __instance?.job;
      
      if (job?.def != InternalDefOf.UseTelescope)
        return;
      
      if (job == null) 
        return;
      
      TelescopeReportData reportData = HarmonyPatchesUtil.TelescopeReports.GetValue(
        job, _ => HarmonyPatchesUtil.CreateTelescopeReportData(__instance.pawn));
      
      if (reportData is not { UseConstellationReport: true } || reportData.Report.NullOrEmpty())
        return;
      
      __result = reportData.Report;
    }
    
    public static IEnumerable<Toil> JobDriver_Skygaze_MakeNewToils_Postfix(IEnumerable<Toil> __result, 
      JobDriver_Skygaze __instance)
    {
      int index = 0;
      
      foreach (Toil toil in __result)
      {
        if (index == 1)
        {
          Action oldInitAction = toil.initAction;
          toil.initAction = delegate
          {
            oldInitAction?.Invoke();
            
            HarmonyPatchesUtil.NotifySkygazeObservation(__instance.pawn);
          };
        }
        
        index++;
        yield return toil;
      }
    }
    
    public static void MemoryUtility_ClearAllMapsAndWorld_Postfix()
    {
      // release world-specific UI state before destroying materials
      CelestialCatalogueInspectorUtil.Close();
      CelestialCatalogueDialogUtil.Close();
      CelestialCatalogueCameraUtil.StopAnimation();
      CelestialCatalogueFocusVisualUtil.Clear();
      SiderealCameraUtil.Reset();

      // clear transient celestial data
      CelestialObjectInteractionRegistry.Clear();
      CelestialInfoLineCache.Clear();
      ShootingStarManager.Clear();

      // destroy world-specific materials
      LocalStarsMatsUtil.Clear();
      BlackHoleMatsUtil.Clear();
      ConstellationsMatsUtil.Clear();
      NebulaeMatsUtil.Clear();
      PulsarMatsUtil.Clear();
    }
    
    public static bool GlobalDrawLayer_Sun_Regenerate_Prefix(ref IEnumerable __result)
    {
      if (!AstraSettings.OverrideVanillaSun)
        return true;
      
      __result = Array.Empty<object>();
      return false;
    }
    
    public static bool GlobalDrawLayer_Stars_Regenerate_Prefix(ref IEnumerable __result)
    {
      if (!AstraSettings.RenderBackgroundStars)
        return true;
      
      __result = Array.Empty<object>();
      return false;
    }
    
    public static void WorldCameraDriver_Update_Prefix(WorldCameraDriver __instance)
    {
      SiderealCameraUtil.Update(__instance);
    }
  }
}