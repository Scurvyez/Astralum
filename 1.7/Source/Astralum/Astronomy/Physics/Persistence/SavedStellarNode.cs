using System;
using System.Collections.Generic;
using Astralum.Astronomy.Physics.Systems.Hierarchy;
using Verse;

namespace Astralum.Astronomy.Physics.Persistence
{
  /// <summary>
  /// Serializable representation of a stellar hierarchy node.
  /// Stellar bodies reference persistent stellar identities, while binary nodes contain two children and a relative orbit.
  /// </summary>
  public sealed class SavedStellarNode : IExposable
  {
    public SavedStellarNodeType nodeType;

    public string nodeId;
    public string starId;

    public SavedStellarNode primary;
    public SavedStellarNode secondary;

    public SavedKeplerianOrbitalElements relativeOrbit;

    public SavedStellarNode()
    {
    }

    public static SavedStellarNode Capture(StellarNode node)
    {
      if (node == null)
        throw new ArgumentNullException(nameof(node));

      return node switch
      {
        StellarBodyNode body => new SavedStellarNode
        {
          nodeType = SavedStellarNodeType.StellarBody,
          nodeId = body.NodeId,
          starId = body.StarId
        },

        StellarBinaryNode binary => new SavedStellarNode
        {
          nodeType = SavedStellarNodeType.Binary,
          nodeId = binary.NodeId,
          primary = Capture(binary.Primary),
          secondary = Capture(binary.Secondary),
          relativeOrbit = SavedKeplerianOrbitalElements.Capture(binary.RelativeOrbit)
        },

        _ => throw new ArgumentException($"Unsupported stellar node type: {node.GetType().Name}", nameof(node))
      };
    }

    public StellarNode Restore(Func<string, double> resolveStellarMass)
    {
      if (resolveStellarMass == null)
        throw new ArgumentNullException(nameof(resolveStellarMass));

      return RestoreInternal(resolveStellarMass, new HashSet<SavedStellarNode>());
    }

    private StellarNode RestoreInternal(Func<string, double> resolveStellarMass, HashSet<SavedStellarNode> visited)
    {
      if (!visited.Add(this))
      {
        throw new InvalidOperationException($"Reused or cyclic saved stellar node: '{nodeId}'.");
      }

      switch (nodeType)
      {
        case SavedStellarNodeType.StellarBody:
        {
          if (primary != null || secondary != null || relativeOrbit != null)
          {
            throw new InvalidOperationException($"Stellar body '{nodeId}' contains binary data.");
          }

          if (string.IsNullOrWhiteSpace(starId))
          {
            throw new InvalidOperationException($"Stellar body '{nodeId}' has no stellar identity.");
          }

          return new StellarBodyNode(nodeId, starId, resolveStellarMass(starId));
        }

        case SavedStellarNodeType.Binary:
        {
          if (starId != null || primary == null || secondary == null || relativeOrbit == null)
          {
            throw new InvalidOperationException($"Binary node '{nodeId}' has an invalid saved structure.");
          }

          return new StellarBinaryNode(nodeId,
            primary.RestoreInternal(resolveStellarMass, visited),
            secondary.RestoreInternal(resolveStellarMass, visited),
            relativeOrbit.Restore());
        }

        default:
          throw new InvalidOperationException($"Stellar node '{nodeId}' has an invalid node type: {nodeType}.");
      }
    }

    public void ExposeData()
    {
      Scribe_Values.Look(ref nodeType, "nodeType", SavedStellarNodeType.Undefined);

      Scribe_Values.Look(ref nodeId, "nodeId");
      Scribe_Values.Look(ref starId, "starId");

      Scribe_Deep.Look(ref primary, "primary");
      Scribe_Deep.Look(ref secondary, "secondary");
      Scribe_Deep.Look(ref relativeOrbit, "relativeOrbit");
    }
  }
}