using System;
using Astralum.Astronomy.Physics.Orbits;

namespace Astralum.Astronomy.Physics.Systems.Hierarchy
{
  /// <summary>
  /// Represents two stellar nodes orbiting their shared center of mass.
  /// The relative orbit describes the position of Secondary with respect to Primary.
  /// Both children may themselves be stellar binaries.
  /// </summary>
  public sealed class StellarBinaryNode : StellarNode
  {
    public StellarNode Primary { get; }
    public StellarNode Secondary { get; }
    public KeplerianOrbitalElements RelativeOrbit { get; }
    public override double TotalMassSolar { get; }
    public override int StarCount { get; }
    public override int BinaryCount { get; }
    public override int Depth { get; }

    // derived mass properties
    public double PrimaryMassFraction => Primary.TotalMassSolar / TotalMassSolar;
    public double SecondaryMassFraction => Secondary.TotalMassSolar / TotalMassSolar;

    // derived orbital properties
    public double OrbitalPeriodYears { get; }
    public double MeanMotionRadiansPerYear { get; }
    public double PrimarySemiMajorAxisAU => RelativeOrbit.SemiMajorAxisAU * SecondaryMassFraction;
    public double SecondarySemiMajorAxisAU => RelativeOrbit.SemiMajorAxisAU * PrimaryMassFraction;

    public StellarBinaryNode(string nodeId, StellarNode primary, StellarNode secondary, 
      KeplerianOrbitalElements relativeOrbit) : base(nodeId)
    {
      Primary = primary ?? throw new ArgumentNullException(nameof(primary));
      Secondary = secondary ?? throw new ArgumentNullException(nameof(secondary));
      RelativeOrbit = relativeOrbit ?? throw new ArgumentNullException(nameof(relativeOrbit));

      if (ReferenceEquals(Primary, Secondary))
        throw new ArgumentException("A binary cannot contain the same node twice.", nameof(secondary));

      if (string.Equals(Primary.NodeId, Secondary.NodeId, StringComparison.Ordinal))
        throw new ArgumentException("Binary children must have distinct node identities.", nameof(secondary));

      if (string.Equals(NodeId, Primary.NodeId, StringComparison.Ordinal) ||
          string.Equals(NodeId, Secondary.NodeId, StringComparison.Ordinal))
        throw new ArgumentException("A binary must have a distinct node identity.", nameof(nodeId));

      TotalMassSolar = Primary.TotalMassSolar + Secondary.TotalMassSolar;

      if (double.IsNaN(TotalMassSolar) || double.IsInfinity(TotalMassSolar) || TotalMassSolar <= 0d)
        throw new ArithmeticException("The combined binary mass is invalid.");

      StarCount = checked(Primary.StarCount + Secondary.StarCount);
      BinaryCount = checked(1 + Primary.BinaryCount + Secondary.BinaryCount);

      Depth = checked(1 + Math.Max(Primary.Depth, Secondary.Depth));

      MeanMotionRadiansPerYear = KeplerianOrbitUtil.MeanMotionRadiansPerYear(RelativeOrbit, TotalMassSolar);

      OrbitalPeriodYears = AstronomicalConstants.TwoPi / MeanMotionRadiansPerYear;

      if (double.IsNaN(OrbitalPeriodYears) || double.IsInfinity(OrbitalPeriodYears) || OrbitalPeriodYears <= 0d)
        throw new ArithmeticException("The calculated binary orbital period is invalid.");
    }
  }
}