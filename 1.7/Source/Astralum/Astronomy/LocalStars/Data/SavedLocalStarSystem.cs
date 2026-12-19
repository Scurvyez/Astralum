using Astralum.Astronomy.Physics.Persistence;
using Verse;

namespace Astralum.Astronomy.LocalStars.Data
{
  public sealed class SavedLocalStarSystem : IExposable
  {
    public string systemName;
    public SavedPhysicalStellarSystem physicalSystem;

    // legacy illumination: orbital plane orientation
    public float inclinationRadians;
    public float positionAngleRadians;

    // legacy illumination: inner A/B orbit
    public int innerOrbitalPeriodTicks;
    public float innerInitialPhaseRadians;
    public float innerSeparation;

    // legacy illumination: outer AB/C orbit
    public int outerOrbitalPeriodTicks;
    public float outerInitialPhaseRadians;
    public float outerSeparation;

    public void ExposeData()
    {
      Scribe_Values.Look(ref systemName, "systemName");
      Scribe_Deep.Look(ref physicalSystem, "physicalSystem");

      Scribe_Values.Look(ref inclinationRadians, "inclinationRadians");
      Scribe_Values.Look(ref positionAngleRadians, "positionAngleRadians");

      Scribe_Values.Look(ref innerOrbitalPeriodTicks, "innerOrbitalPeriodTicks");
      Scribe_Values.Look(ref innerInitialPhaseRadians, "innerInitialPhaseRadians");
      Scribe_Values.Look(ref innerSeparation, "innerSeparation");

      Scribe_Values.Look(ref outerOrbitalPeriodTicks, "outerOrbitalPeriodTicks");
      Scribe_Values.Look(ref outerInitialPhaseRadians, "outerInitialPhaseRadians");
      Scribe_Values.Look(ref outerSeparation, "outerSeparation");
    }
  }
}