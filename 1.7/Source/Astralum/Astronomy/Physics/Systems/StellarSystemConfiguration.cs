namespace Astralum.Astronomy.Physics.Systems
{
  /// <summary>
  /// Describes the complete stellar configuration and its planetary orbital arrangement.
  /// Classification does not imply orbital stability or procedural generation support.
  /// </summary>
  public enum StellarSystemConfiguration
  {
    Other = 0,
    SingleCircumstellar = 1,
    BinaryCircumstellar = 2,
    BinaryCircumbinary = 3,
    TripleCircumstellar = 4,
    TripleCircumbinary = 5,
    TripleCircumtriple = 6
  }
}