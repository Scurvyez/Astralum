using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Astralum.Astronomy.StellarTrajectories
{
  /// <summary>
  /// Represents a chronologically ordered collection of apparent stellar directions for an individual local star.
  /// All directions are expressed relative to the planetary observer along inertial axes.
  /// A trajectory does not imply a closed orbital path. Cause ya know... these ain't your lazy circular orbits! :)
  /// </summary>
  public sealed class StellarTrajectory
  {
    private readonly ReadOnlyCollection<StellarTrajectorySample> samples;

    public string StarId { get; }

    public IReadOnlyList<StellarTrajectorySample> Samples => samples;

    public int SampleCount => samples.Count;

    public StellarTrajectorySample FirstSample => samples[0];

    public StellarTrajectorySample LastSample => samples[samples.Count - 1];

    public double StartPhysicalYears => FirstSample.ElapsedPhysicalYears;

    public double EndPhysicalYears => LastSample.ElapsedPhysicalYears;

    public double DurationPhysicalYears => EndPhysicalYears - StartPhysicalYears;

    public StellarTrajectory(string starId, IEnumerable<StellarTrajectorySample> samples)
    {
      if (string.IsNullOrWhiteSpace(starId))
        throw new ArgumentException("The stellar ID must not be empty.", nameof(starId));

      if (samples == null)
        throw new ArgumentNullException(nameof(samples));

      StellarTrajectorySample[] sampleArray =
        new List<StellarTrajectorySample>(samples).ToArray();

      if (sampleArray.Length < 2)
        throw new ArgumentException("A stellar trajectory requires at least two samples.", nameof(samples));

      ValidateSamples(sampleArray);

      StarId = starId;
      this.samples = Array.AsReadOnly(sampleArray);
    }

    /// <summary>
    /// Determines whether the specified physical time lies within the sampled temporal boundaries.
    /// </summary>
    public bool ContainsPhysicalTime(double elapsedPhysicalYears)
    {
      return double.IsFinite(elapsedPhysicalYears) && 
             elapsedPhysicalYears >= StartPhysicalYears &&
             elapsedPhysicalYears <= EndPhysicalYears;
    }

    /// <summary>
    /// Validates the physical properties and chronological ordering of every trajectory sample.
    /// </summary>
    private static void ValidateSamples(IReadOnlyList<StellarTrajectorySample> samples)
    {
      for (int i = 0; i < samples.Count; i++)
      {
        StellarTrajectorySample sample = samples[i];

        if (!double.IsFinite(sample.ElapsedPhysicalYears))
          throw new ArgumentException($"Trajectory sample {i} has an invalid physical time.", nameof(samples));

        if (!sample.InertialDirection.IsFinite)
          throw new ArgumentException($"Trajectory sample {i} has a non-finite direction.", nameof(samples));

        double magnitude = sample.InertialDirection.Magnitude;

        if (!double.IsFinite(magnitude) || Math.Abs(magnitude - 1d) > 1e-10)
        {
          throw new ArgumentException($"Trajectory sample {i} has a non-normalized direction.", nameof(samples));
        }

        if (!double.IsFinite(sample.DistanceAU) || sample.DistanceAU <= 0d)
        {
          throw new ArgumentException($"Trajectory sample {i} has an invalid stellar distance.", nameof(samples));
        }

        if (i > 0 && sample.ElapsedPhysicalYears <= samples[i - 1].ElapsedPhysicalYears)
        {
          throw new ArgumentException($"Trajectory sample {i} is not strictly " + "chronologically ordered.",
            nameof(samples));
        }
      }

      double duration = samples[^1].ElapsedPhysicalYears - samples[0].ElapsedPhysicalYears;

      if (!double.IsFinite(duration) || duration <= 0d)
        throw new ArgumentException("The trajectory must have a finite, positive duration.", nameof(samples));
    }

    public override string ToString()
    {
      return
        $"Star: {StarId} | " +
        $"Samples: {SampleCount} | " +
        $"Start: {StartPhysicalYears:G10} yr | " +
        $"End: {EndPhysicalYears:G10} yr | " +
        $"Duration: {DurationPhysicalYears:G10} yr";
    }
  }
}