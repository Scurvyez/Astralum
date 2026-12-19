namespace Astralum.Astronomy.Physics.Systems.Planetary
{
  /// <summary>
  /// Describes the type of stellar host around which a planet orbits.
  /// </summary>
  public enum PlanetaryOrbitType
  {
    /// <summary>
    /// The planet orbits an individual physical star.
    /// </summary>
    Circumstellar = 0,

    /// <summary>
    /// The planet orbits the barycenter of a stellar binary containing two physical stars.
    /// </summary>
    Circumbinary = 1,

    /// <summary>
    /// The planet orbits the barycenter of a stellar hierarchy containing three or more stars.
    /// </summary>
    Circummultiple = 2
  }
}