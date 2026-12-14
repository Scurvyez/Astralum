using System;
using Astralum.Astronomy.Physics.Orbits;

namespace Astralum.Astronomy.Physics.Observer
{
  /// <summary>
  /// Defines the mathematical orientation of the astronomical observer frame.
  /// </summary>
  public sealed class ObserverFrameData
  {
    public double ObliquityRadians { get; }

    public double AxialOrientationRadians { get; }

    public double RotationalPhaseAtEpochRadians { get; }

    public ObserverFrameData(double obliquityRadians, double axialOrientationRadians,
      double rotationalPhaseAtEpochRadians)
    {
      if (double.IsNaN(obliquityRadians) || double.IsInfinity(obliquityRadians) || obliquityRadians < 0d ||
          obliquityRadians > Math.PI)
      {
        throw new ArgumentOutOfRangeException(nameof(obliquityRadians));
      }

      ObliquityRadians = obliquityRadians;

      AxialOrientationRadians = KeplerianOrbitUtil.NormalizeAngleRadians(axialOrientationRadians);
      RotationalPhaseAtEpochRadians = KeplerianOrbitUtil.NormalizeAngleRadians(rotationalPhaseAtEpochRadians);
    }
  }
}