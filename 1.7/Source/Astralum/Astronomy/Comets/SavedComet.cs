using Astralum.Astronomy.CelestialObjects;
using Astralum.Astronomy.Physics.Persistence;
using Verse;

namespace Astralum.Astronomy.Comets
{
  /// <summary>
  /// Represents a persistent periodic comet orbiting a node within the physical stellar hierarchy.
  /// </summary>
  public sealed class SavedComet : SavedPlayerNameableCelestialObject
  {
    public string hostNodeId;

    public SavedKeplerianOrbitalElements orbitalElements;

    public float nucleusRadiusKm;
    public float activityCoefficient = 1f;
    public int visualSeed;

    public override void ExposeData()
    {
      base.ExposeData();

      Scribe_Values.Look(ref hostNodeId, "hostNodeId");
      Scribe_Deep.Look(ref orbitalElements, "orbitalElements");

      Scribe_Values.Look(ref nucleusRadiusKm, "nucleusRadiusKm");
      Scribe_Values.Look(ref activityCoefficient, "activityCoefficient", 1f);
      Scribe_Values.Look(ref visualSeed, "visualSeed");
    }
  }
}