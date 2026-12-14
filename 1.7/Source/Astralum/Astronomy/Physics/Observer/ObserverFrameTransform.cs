using System;
using Astralum.Astronomy.Physics.Orbits;

namespace Astralum.Astronomy.Physics.Observer
{
  /// <summary>
  /// Represents a time-dependent astronomical observer basis and transforms vectors between inertial and observer coordinates.
  /// </summary>
  public readonly struct ObserverFrameTransform
  {
    public AstronomicalVector3 XDirection { get; }

    public AstronomicalVector3 YDirection { get; }

    public AstronomicalVector3 ZDirection { get; }

    public double RotationalPhaseRadians { get; }

    public ObserverFrameTransform(ObserverFrameOrientation orientation, double rotationalPhaseRadians)
    {
      RotationalPhaseRadians = KeplerianOrbitUtil.NormalizeAngleRadians(rotationalPhaseRadians);

      double cosPhase = Math.Cos(RotationalPhaseRadians);
      double sinPhase = Math.Sin(RotationalPhaseRadians);

      XDirection =
        orientation.ReferenceXDirection * cosPhase +
        orientation.ReferenceZDirection * sinPhase;

      YDirection =
        orientation.NorthDirection;

      ZDirection =
        orientation.ReferenceXDirection * -sinPhase +
        orientation.ReferenceZDirection * cosPhase;
    }

    public AstronomicalVector3 ToObserver(AstronomicalVector3 inertialVector)
    {
      return new AstronomicalVector3(
        AstronomicalVector3.Dot(inertialVector, XDirection),
        AstronomicalVector3.Dot(inertialVector, YDirection),
        AstronomicalVector3.Dot(inertialVector, ZDirection));
    }

    public AstronomicalVector3 ToInertial(AstronomicalVector3 observerVector)
    {
      return
        XDirection * observerVector.X +
        YDirection * observerVector.Y +
        ZDirection * observerVector.Z;
    }
  }
}