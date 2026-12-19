using System;

namespace Astralum.Astronomy.Physics.Systems.Hierarchy
{
  /// <summary>
  /// Represents an individual physical star within a hierarchical stellar system.
  /// StarId references the corresponding celestial object in Astralum's existing stellar data model.
  /// </summary>
  public sealed class StellarBodyNode : StellarNode
  {
    public string StarId { get; }
    public double MassSolar { get; }
    public override double TotalMassSolar => MassSolar;
    public override int StarCount => 1;
    public override int BinaryCount => 0;
    public override int Depth => 0;

    public StellarBodyNode(string nodeId, string starId, double massSolar) : base(nodeId)
    {
      if (string.IsNullOrWhiteSpace(starId))
        throw new ArgumentException("A stellar body must reference a valid star identity.", nameof(starId));

      if (double.IsNaN(massSolar) || double.IsInfinity(massSolar) || massSolar <= 0d)
        throw new ArgumentOutOfRangeException(nameof(massSolar), "Stellar mass must be finite and positive.");

      StarId = starId;
      MassSolar = massSolar;
    }
  }
}