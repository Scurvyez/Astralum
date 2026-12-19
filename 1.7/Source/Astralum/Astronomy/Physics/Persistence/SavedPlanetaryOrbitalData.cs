using System;
using Astralum.Astronomy.Physics.Systems.Hierarchy;
using Astralum.Astronomy.Physics.Systems.Planetary;
using Verse;

namespace Astralum.Astronomy.Physics.Persistence
{
  /// <summary>
  /// Serializable planetary orbit relative to a stellar hierarchy node.
  /// The host is resolved from the reconstructed stellar hierarchy.
  /// </summary>
  public sealed class SavedPlanetaryOrbitalData : IExposable
  {
    public string hostNodeId;
    public SavedKeplerianOrbitalElements orbit;

    public SavedPlanetaryOrbitalData()
    {
    }

    public static SavedPlanetaryOrbitalData Capture(PlanetaryOrbitalData planet)
    {
      if (planet == null)
        throw new ArgumentNullException(nameof(planet));

      return new SavedPlanetaryOrbitalData
      {
        hostNodeId = planet.HostNodeId,
        orbit = SavedKeplerianOrbitalElements.Capture(planet.Orbit)
      };
    }

    public PlanetaryOrbitalData Restore(StellarNode root)
    {
      if (root == null)
        throw new ArgumentNullException(nameof(root));

      if (orbit == null)
        throw new InvalidOperationException("Saved planetary orbital elements are missing.");

      return PlanetaryOrbitalData.FromHierarchy(root, hostNodeId, orbit.Restore());
    }

    public void ExposeData()
    {
      Scribe_Values.Look(ref hostNodeId, "hostNodeId");
      Scribe_Deep.Look(ref orbit, "orbit");
    }
  }
}