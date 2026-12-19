using System;

namespace Astralum.Astronomy.Physics.Systems.Hierarchy
{
  /// <summary>
  /// Represents a node within a hierarchical stellar system.
  /// A node is either an individual physical star or a binary system containing two stellar nodes.
  /// </summary>
  public abstract class StellarNode
  {
    public string NodeId { get; }
    public abstract double TotalMassSolar { get; }
    public abstract int StarCount { get; }
    public abstract int BinaryCount { get; }
    public int NodeCount => checked(StarCount + BinaryCount);
    public abstract int Depth { get; }
    public bool IsStellarBody => this is StellarBodyNode;
    public bool IsBinary => this is StellarBinaryNode;

    internal StellarNode(string nodeId)
    {
      if (string.IsNullOrWhiteSpace(nodeId))
        throw new ArgumentException("A stellar node must have a valid identity.", nameof(nodeId));

      NodeId = nodeId;
    }

    public override string ToString()
    {
      return
        $"{NodeId} | " +
        $"Mass: {TotalMassSolar:G8} M☉ | " +
        $"Stars: {StarCount} | " +
        $"Binaries: {BinaryCount}";
    }
  }
}