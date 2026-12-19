namespace Astralum.Astronomy.Physics.Systems.Validation
{
  public enum StellarSystemValidationCode
  {
    MissingRoot,
    MissingNode,
    MissingPlanet,
    InvalidNodeIdentity,
    InvalidStarIdentity,
    DuplicateNodeIdentity,
    DuplicateStarIdentity,
    ReusedNode,
    UnsupportedNodeType,
    InvalidMass,
    MassMismatch,
    InvalidStarCount,
    InvalidBinaryCount,
    InvalidNodeCount,
    InvalidDepth,
    InvalidBinaryTopology,
    MissingOrbit,
    InvalidOrbit,
    InvalidOrbitalPeriod,
    PlanetaryHostNotFound,
    PlanetaryHostReferenceMismatch,
    PlanetaryHostMassMismatch,
    UnsupportedConfiguration
  }
  
  public sealed class StellarSystemValidationIssue
  {
    public StellarSystemValidationCode Code { get; }
    public string NodeId { get; }
    public string Message { get; }

    public StellarSystemValidationIssue(StellarSystemValidationCode code, string nodeId, string message)
    {
      Code = code;
      NodeId = nodeId;
      Message = message;
    }

    public override string ToString()
    {
      string location = string.IsNullOrEmpty(NodeId) 
        ? "System" 
        : NodeId;

      return $"[{Code}] {location}: {Message}";
    }
  }
}