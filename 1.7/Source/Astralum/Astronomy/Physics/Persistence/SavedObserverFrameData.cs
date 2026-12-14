using System;
using Astralum.Astronomy.Physics.Observer;
using Verse;

namespace Astralum.Astronomy.Physics.Persistence
{
  /// <summary>
  /// Persistent definition of the astronomical observer frame.
  /// </summary>
  public sealed class SavedObserverFrameData : IExposable
  {
    public double obliquityRadians = double.NaN;

    public double axialOrientationRadians = double.NaN;

    public double rotationalPhaseAtEpochRadians = double.NaN;

    public static SavedObserverFrameData Capture(ObserverFrameData observer)
    {
      if (observer == null)
        throw new ArgumentNullException(nameof(observer));

      return new SavedObserverFrameData
      {
        obliquityRadians = observer.ObliquityRadians,
        axialOrientationRadians = observer.AxialOrientationRadians,
        rotationalPhaseAtEpochRadians = observer.RotationalPhaseAtEpochRadians
      };
    }

    public ObserverFrameData Restore()
    {
      return new ObserverFrameData(obliquityRadians, axialOrientationRadians, rotationalPhaseAtEpochRadians);
    }

    public void ExposeData()
    {
      Scribe_Values.Look(ref obliquityRadians, "obliquityRadians", double.NaN);
      Scribe_Values.Look(ref axialOrientationRadians, "axialOrientationRadians", double.NaN);
      Scribe_Values.Look(ref rotationalPhaseAtEpochRadians, "rotationalPhaseAtEpochRadians", double.NaN);
    }
  }
}