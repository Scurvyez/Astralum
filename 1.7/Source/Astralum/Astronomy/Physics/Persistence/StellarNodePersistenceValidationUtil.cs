using System;
using System.Collections.Generic;
using Astralum.Astronomy.Physics.Orbits;
using Astralum.Astronomy.Physics.Systems;
using Astralum.Debugging;

namespace Astralum.Astronomy.Physics.Persistence
{
  public static class StellarNodePersistenceValidationUtil
  {
    public static void DebugValidateStellarNodePersistence()
    {
      int passed = 0;
      int failed = 0;

      void Check(bool success, string name)
      {
        if (success)
        {
          passed++;
        }
        else
        {
          failed++;
          AstraLog.Error($"FAIL: {name}");
        }
      }

      void CheckRejected<TException>(string name, Action action) where TException : Exception
      {
        try
        {
          action();
          Check(false, $"{name}: no exception thrown");
        }
        catch (TException)
        {
          Check(true, name);
        }
        catch (Exception exception)
        {
          Check(false, $"{name}: {exception.GetType().Name}");
        }
      }

      Dictionary<string, double> masses = new(StringComparer.Ordinal)
      {
        ["star_a"] = 1.2d,
        ["star_b"] = 0.8d,
        ["star_c"] = 0.5d
      };

      double ResolveMass(string starId) => masses[starId];

      KeplerianOrbitalElements innerOrbit = new(0.5d, 0.1d, 0.2d,
        0.3d, 0.4d, 0.5d);

      KeplerianOrbitalElements outerOrbit = new(12d, 0.2d, 0.3d, 
        0.4d, 0.5d, 0.6d);

      StellarBodyNode starA = new("node_a", "star_a", 1.2d);
      StellarBodyNode starB = new("node_b", "star_b", 0.8d);
      StellarBodyNode starC = new("node_c", "star_c", 0.5d);

      StellarBinaryNode inner = new("node_ab", starA, starB, innerOrbit);
      StellarBinaryNode root = new("node_abc", inner, starC, outerOrbit);

      // 1. stellar body capture and restoration
      SavedStellarNode savedStar = SavedStellarNode.Capture(starA);

      Check(savedStar.nodeType == SavedStellarNodeType.StellarBody &&
            savedStar.nodeId == starA.NodeId &&
            savedStar.starId == starA.StarId,
        "Stellar body capture");

      Check(savedStar.primary == null &&
            savedStar.secondary == null &&
            savedStar.relativeOrbit == null,
        "Stellar body contains no binary data");

      StellarBodyNode restoredStar = (StellarBodyNode)savedStar.Restore(ResolveMass);

      Check(restoredStar.NodeId == starA.NodeId &&
            restoredStar.StarId == starA.StarId &&
            restoredStar.MassSolar == starA.MassSolar,
        "Stellar body restoration");

      // 2. recursive hierarchy capture and restoration
      SavedStellarNode savedRoot = SavedStellarNode.Capture(root);

      Check(savedRoot.nodeType == SavedStellarNodeType.Binary &&
            savedRoot.starId == null &&
            savedRoot.primary.nodeId == inner.NodeId &&
            savedRoot.secondary.nodeId == starC.NodeId,
        "Recursive binary capture");

      StellarBinaryNode restoredRoot = (StellarBinaryNode)savedRoot.Restore(ResolveMass);

      Check(restoredRoot.NodeId == root.NodeId &&
            restoredRoot.StarCount == root.StarCount &&
            restoredRoot.BinaryCount == root.BinaryCount &&
            restoredRoot.TotalMassSolar == root.TotalMassSolar,
        "Triple hierarchy restoration");

      StellarBinaryNode restoredInner = (StellarBinaryNode)restoredRoot.Primary;

      Check(restoredInner.Primary.NodeId == starA.NodeId &&
            restoredInner.Secondary.NodeId == starB.NodeId &&
            restoredRoot.Secondary.NodeId == starC.NodeId,
        "Primary and secondary ordering preserved");

      Check(restoredInner.RelativeOrbit.SemiMajorAxisAU ==
            innerOrbit.SemiMajorAxisAU &&
            restoredInner.RelativeOrbit.MeanAnomalyAtEpochRadians ==
            innerOrbit.MeanAnomalyAtEpochRadians &&
            restoredRoot.RelativeOrbit.SemiMajorAxisAU ==
            outerOrbit.SemiMajorAxisAU &&
            restoredRoot.RelativeOrbit.MeanAnomalyAtEpochRadians ==
            outerOrbit.MeanAnomalyAtEpochRadians,
        "Inner and outer orbital elements preserved");

      Check(!ReferenceEquals(root, restoredRoot) &&
            !ReferenceEquals(inner, restoredInner) &&
            !ReferenceEquals(starA, restoredInner.Primary),
        "Restoration creates independent runtime nodes");

      // 3. authoritative stellar mass resolution
      masses["star_a"] = 1.5d;

      StellarBinaryNode updatedRoot = (StellarBinaryNode)savedRoot.Restore(ResolveMass);

      Check(updatedRoot.TotalMassSolar == 2.8d && root.TotalMassSolar == 2.5d,
        "Restoration uses authoritative stellar masses");

      masses["star_a"] = 1.2d;

      // 4. invalid persistence structures
      CheckRejected<InvalidOperationException>("Undefined node type rejected", () => 
        new SavedStellarNode().Restore(ResolveMass));

      SavedStellarNode invalidBody = SavedStellarNode.Capture(starA);
      invalidBody.primary = SavedStellarNode.Capture(starB);

      CheckRejected<InvalidOperationException>("Stellar body containing binary data rejected", () =>
        invalidBody.Restore(ResolveMass));

      SavedStellarNode missingChild = SavedStellarNode.Capture(inner);
      missingChild.secondary = null;

      CheckRejected<InvalidOperationException>("Binary with missing child rejected", () =>
        missingChild.Restore(ResolveMass));

      SavedStellarNode missingOrbit = SavedStellarNode.Capture(inner);
      missingOrbit.relativeOrbit = null;

      CheckRejected<InvalidOperationException>("Binary with missing orbit rejected", () => 
        missingOrbit.Restore(ResolveMass));

      SavedStellarNode invalidBinary = SavedStellarNode.Capture(inner);
      invalidBinary.starId = "star_a";

      CheckRejected<InvalidOperationException>("Binary containing stellar identity rejected", () => 
        invalidBinary.Restore(ResolveMass));

      SavedStellarNode missingStar = SavedStellarNode.Capture(starA);
      missingStar.starId = "star_missing";

      CheckRejected<KeyNotFoundException>("Unresolved stellar identity rejected", () => 
        missingStar.Restore(ResolveMass));

      // 5. invalid recursive references
      SavedStellarNode cyclic = SavedStellarNode.Capture(inner);
      cyclic.primary = cyclic;

      CheckRejected<InvalidOperationException>("Cyclic saved hierarchy rejected", () =>
        cyclic.Restore(ResolveMass));

      SavedStellarNode reused = SavedStellarNode.Capture(inner);
      reused.secondary = reused.primary;

      CheckRejected<InvalidOperationException>("Reused saved node rejected", () => 
        reused.Restore(ResolveMass));

      string summary =
        "STELLAR NODE PERSISTENCE VALIDATION\n" +
        $"Tests: {passed + failed}\n" +
        $"Passed: {passed}\n" +
        $"Failed: {failed}";

      if (failed == 0)
        AstraLog.Message(summary);
      else
        AstraLog.Error(summary);
    }
  }
}