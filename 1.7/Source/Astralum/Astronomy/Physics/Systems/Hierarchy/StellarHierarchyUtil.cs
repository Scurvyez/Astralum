using System;
using System.Collections.Generic;

namespace Astralum.Astronomy.Physics.Systems.Hierarchy
{
  /// <summary>
  /// Provides traversal and lookup operations for hierarchical stellar systems.
  /// </summary>
  public static class StellarHierarchyUtil
  {
    /// <summary>
    /// Enumerates all nodes in depth-first preorder: root, primary subtree, secondary subtree.
    /// </summary>
    public static IEnumerable<StellarNode> EnumerateNodes(StellarNode root)
    {
      return root == null 
        ? throw new ArgumentNullException(nameof(root)) 
        : EnumerateNodesInternal(root);
    }

    private static IEnumerable<StellarNode> EnumerateNodesInternal(StellarNode node)
    {
      yield return node;

      if (node is not StellarBinaryNode binary)
        yield break;

      foreach (StellarNode child in
               EnumerateNodesInternal(binary.Primary))
        yield return child;

      foreach (StellarNode child in
               EnumerateNodesInternal(binary.Secondary))
        yield return child;
    }

    public static IEnumerable<StellarBodyNode> EnumerateStars(StellarNode root)
    {
      foreach (StellarNode node in EnumerateNodes(root))
      {
        if (node is StellarBodyNode star)
          yield return star;
      }
    }

    public static IEnumerable<StellarBinaryNode> EnumerateBinaries(StellarNode root)
    {
      foreach (StellarNode node in EnumerateNodes(root))
      {
        if (node is StellarBinaryNode binary)
          yield return binary;
      }
    }

    public static StellarNode FindNode(StellarNode root, string nodeId)
    {
      if (root == null)
        throw new ArgumentNullException(nameof(root));

      if (string.IsNullOrWhiteSpace(nodeId))
        return null;

      foreach (StellarNode node in EnumerateNodes(root))
      {
        if (string.Equals(node.NodeId, nodeId, StringComparison.Ordinal))
          return node;
      }

      return null;
    }

    public static StellarBodyNode FindStar(StellarNode root, string starId)
    {
      if (root == null)
        throw new ArgumentNullException(nameof(root));

      if (string.IsNullOrWhiteSpace(starId))
        return null;

      foreach (StellarBodyNode star in EnumerateStars(root))
      {
        if (string.Equals(star.StarId, starId, StringComparison.Ordinal))
          return star;
      }

      return null;
    }

    public static StellarBinaryNode FindParent(StellarNode root, string nodeId)
    {
      if (root == null)
        throw new ArgumentNullException(nameof(root));

      if (string.IsNullOrWhiteSpace(nodeId))
        return null;

      foreach (StellarBinaryNode binary in EnumerateBinaries(root))
      {
        if (string.Equals(binary.Primary.NodeId, nodeId, StringComparison.Ordinal) ||
            string.Equals(binary.Secondary.NodeId, nodeId, StringComparison.Ordinal))
          return binary;
      }

      return null;
    }

    public static bool ContainsNode(StellarNode root, string nodeId)
    {
      return FindNode(root, nodeId) != null;
    }

    public static bool ContainsStar(StellarNode root, string starId)
    {
      return FindStar(root, starId) != null;
    }
  }
}