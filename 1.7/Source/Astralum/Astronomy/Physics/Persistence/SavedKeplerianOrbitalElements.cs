using System;
using Astralum.Astronomy.Physics.Orbits;
using Verse;

namespace Astralum.Astronomy.Physics.Persistence
{
  /// <summary>
  /// Serializable representation of the six classical Keplerian orbital elements.
  /// Distances are expressed in astronomical units. Angles are expressed in radians.
  /// Missing values are represented by NaN and must be rejected during runtime reconstruction.
  /// </summary>
  public sealed class SavedKeplerianOrbitalElements :  IExposable
  {
    public double semiMajorAxisAU = double.NaN;
    public double eccentricity = double.NaN;
    public double inclinationRadians = double.NaN;
    public double longitudeOfAscendingNodeRadians = double.NaN;
    public double argumentOfPeriapsisRadians = double.NaN;
    public double meanAnomalyAtEpochRadians = double.NaN;

    public SavedKeplerianOrbitalElements()
    {
    }

    /// <summary>
    /// Captures the fundamental elements of an immutable runtime orbit.
    /// </summary>
    public static SavedKeplerianOrbitalElements Capture(KeplerianOrbitalElements elements)
    {
      if (elements == null)
        throw new ArgumentNullException(nameof(elements));

      return new SavedKeplerianOrbitalElements
      {
        semiMajorAxisAU = elements.SemiMajorAxisAU,
        eccentricity = elements.Eccentricity,
        inclinationRadians = elements.InclinationRadians,
        longitudeOfAscendingNodeRadians = elements.LongitudeOfAscendingNodeRadians,
        argumentOfPeriapsisRadians = elements.ArgumentOfPeriapsisRadians,
        meanAnomalyAtEpochRadians = elements.MeanAnomalyAtEpochRadians
      };
    }

    /// <summary>
    /// Reconstructs an immutable runtime orbit from the saved elements.
    /// </summary>
    public KeplerianOrbitalElements Restore()
    {
      ValidateCanonicalAngle(longitudeOfAscendingNodeRadians, nameof(longitudeOfAscendingNodeRadians));
      ValidateCanonicalAngle(argumentOfPeriapsisRadians, nameof(argumentOfPeriapsisRadians));
      ValidateCanonicalAngle(meanAnomalyAtEpochRadians, nameof(meanAnomalyAtEpochRadians));

      return new KeplerianOrbitalElements(
        semiMajorAxisAU,
        eccentricity,
        inclinationRadians,
        longitudeOfAscendingNodeRadians,
        argumentOfPeriapsisRadians,
        meanAnomalyAtEpochRadians
      );
    }

    private static void ValidateCanonicalAngle(double radians, string fieldName)
    {
      if (double.IsNaN(radians) || double.IsInfinity(radians) || radians < 0d || radians >= AstronomicalConstants.TwoPi)
      {
        throw new ArgumentOutOfRangeException(fieldName, radians, "A saved orbital angle must be finite and within [0, 2π).");
      }
    }

    public void ExposeData()
    {
      Scribe_Values.Look(ref semiMajorAxisAU, "semiMajorAxisAU", double.NaN, true);
      Scribe_Values.Look(ref eccentricity, "eccentricity", double.NaN, true);
      Scribe_Values.Look(ref inclinationRadians, "inclinationRadians", double.NaN, true);
      Scribe_Values.Look(ref longitudeOfAscendingNodeRadians, "longitudeOfAscendingNodeRadians", double.NaN, true);
      Scribe_Values.Look(ref argumentOfPeriapsisRadians, "argumentOfPeriapsisRadians", double.NaN, true);
      Scribe_Values.Look(ref meanAnomalyAtEpochRadians, "meanAnomalyAtEpochRadians", double.NaN, true);
    }
  }
}