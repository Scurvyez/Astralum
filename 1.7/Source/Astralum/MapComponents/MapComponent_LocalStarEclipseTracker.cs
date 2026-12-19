using Astralum.API.Illumination;
using Astralum.API.Objects;
using Astralum.DefOfs;
using Astralum.Settings;
using RimWorld;
using Verse;

namespace Astralum.MapComponents
{
  public class MapComponent_LocalStarEclipseTracker : MapComponent
  {
    private const int CheckInterval = 15;
    private const float EclipseStartThreshold = 0.05f;
    private const float EclipseEndThreshold = 0.01f;

    public MapComponent_LocalStarEclipseTracker(Map map) : base(map)
    {
    }

    public override void MapComponentTick()
    {
      base.MapComponentTick();

      if (!map.IsHashIntervalTick(CheckInterval))
        return;

      if (!AstraSettings.OverrideVanillaSun)
      {
        EndEclipse(false);
        return;
      }

      UpdateEclipse();
    }

    private void UpdateEclipse()
    {
      bool conditionActive = map.gameConditionManager.ConditionIsActive(InternalDefOf.Astra_LocalStarEclipse);
      bool eclipseDetected = CelestialLightGetter.TryGetLocalStarEclipse(map, out LocalStarEclipseInfo eclipse);

      if (conditionActive)
      {
        if (!eclipseDetected || eclipse.EclipseStrength <= EclipseEndThreshold)
          EndEclipse();

        return;
      }

      if (eclipseDetected && eclipse.EclipseStrength >= EclipseStartThreshold)
        StartEclipse(eclipse);
    }

    private void StartEclipse(LocalStarEclipseInfo eclipse)
    {
      var condition = GameConditionMaker.MakeConditionPermanent(InternalDefOf.Astra_LocalStarEclipse);

      map.gameConditionManager.RegisterCondition(condition);

      string message = eclipse.IsTotalEclipse
        ? "Astra_GameCon_Eclipse_Total".Translate()
        : "Astra_GameCon_Eclipse".Translate();

      message += "\n" + "Astra_GameCon_Eclipse_PhotosphereObscured".Translate($"{eclipse.EclipseStrength:P0}");
      message += "\n" + "Astra_GameCon_Eclipse_StarsEclipsed".Translate(eclipse.EclipsedStarCount);

      for (int i = 0; i < eclipse.EclipsedStarCount; i++)
      {
        CelestialObjectInfo star = eclipse.EclipsedStars[i];
        message += $"\n  • {star.Name}";
      }

      Messages.Message(message, MessageTypeDefOf.NeutralEvent);
    }

    private void EndEclipse(bool sendMessage = true)
    {
      var condition = map.gameConditionManager.GetActiveCondition(InternalDefOf.Astra_LocalStarEclipse);

      if (condition == null)
        return;

      condition.End();

      if (sendMessage)
        Messages.Message("Astra_GameCon_Eclipse_Ended".Translate(), MessageTypeDefOf.NeutralEvent);
    }
  }
}