using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Astralum.Astronomy.StellarTrajectories.Sampling
{
  /// <summary>
  /// Represents a synchronized, immutable collection of apparent trajectories for an entire local stellar system.
  /// Every trajectory shares the same chronological sampling timeline, with each corresponding sample representing the same physical instant.
  /// </summary>
  public sealed class StellarTrajectorySet
  {
    private readonly ReadOnlyCollection<StellarTrajectory> trajectories;

    private readonly Dictionary<string, StellarTrajectory> trajectoriesByStarId;

    public IReadOnlyList<StellarTrajectory> Trajectories => trajectories;

    public int StarCount => trajectories.Count;

    public int SamplesPerStar => trajectories[0].SampleCount;

    public int TotalSampleCount => StarCount * SamplesPerStar;

    public double StartPhysicalYears => trajectories[0].StartPhysicalYears;

    public double EndPhysicalYears => trajectories[0].EndPhysicalYears;

    public double DurationPhysicalYears => trajectories[0].DurationPhysicalYears;

    public StellarTrajectorySet(IEnumerable<StellarTrajectory> trajectories)
    {
      if (trajectories == null)
        throw new ArgumentNullException(nameof(trajectories));

      StellarTrajectory[] trajectoryArray = new List<StellarTrajectory>(trajectories).ToArray();

      if (trajectoryArray.Length is < 1 or > 3)
      {
        throw new ArgumentException(
          "A stellar trajectory set requires between one and three stellar trajectories.", nameof(trajectories));
      }

      trajectoriesByStarId = new Dictionary<string, StellarTrajectory>(trajectoryArray.Length, StringComparer.Ordinal);

      for (int i = 0; i < trajectoryArray.Length; i++)
      {
        StellarTrajectory trajectory = trajectoryArray[i];

        if (trajectory == null)
          throw new ArgumentException($"Stellar trajectory {i} is null.", nameof(trajectories));

        if (!trajectoriesByStarId.TryAdd(trajectory.StarId, trajectory))
        {
          throw new ArgumentException($"Duplicate stellar ID: '{trajectory.StarId}'.", nameof(trajectories));
        }
      }

      ValidateSynchronization(trajectoryArray);

      this.trajectories = Array.AsReadOnly(trajectoryArray);
    }

    /// <summary>
    /// Determines whether a trajectory exists for the specified stable stellar identifier.
    /// </summary>
    public bool ContainsStar(string starId)
    {
      return !string.IsNullOrWhiteSpace(starId) && trajectoriesByStarId.ContainsKey(starId);
    }

    /// <summary>
    /// Retrieves the trajectory associated with the specified stable stellar identifier.
    /// </summary>
    public StellarTrajectory GetTrajectory(string starId)
    {
      if (string.IsNullOrWhiteSpace(starId))
        throw new ArgumentException("The stellar ID must not be empty.", nameof(starId));

      if (!trajectoriesByStarId.TryGetValue(starId, out StellarTrajectory trajectory))
      {
        throw new KeyNotFoundException($"No trajectory exists for stellar ID '{starId}'.");
      }

      return trajectory;
    }

    /// <summary>
    /// Attempts to retrieve the trajectory associated with the specified stable stellar identifier.
    /// </summary>
    public bool TryGetTrajectory(string starId, out StellarTrajectory trajectory)
    {
      if (string.IsNullOrWhiteSpace(starId))
      {
        trajectory = null;
        return false;
      }

      return trajectoriesByStarId.TryGetValue(starId, out trajectory);
    }

    /// <summary>
    /// Returns the shared physical time associated with the specified sample index.
    /// </summary>
    public double GetSamplePhysicalYears(int sampleIndex)
    {
      if (sampleIndex < 0 || sampleIndex >= SamplesPerStar)
      {
        throw new ArgumentOutOfRangeException(nameof(sampleIndex));
      }

      return trajectories[0].Samples[sampleIndex].ElapsedPhysicalYears;
    }

    /// <summary>
    /// Determines whether the specified physical time lies within the shared sampling window.
    /// </summary>
    public bool ContainsPhysicalTime(double elapsedPhysicalYears)
    {
      return trajectories[0].ContainsPhysicalTime(elapsedPhysicalYears);
    }

    /// <summary>
    /// Ensures that every trajectory contains exactly the same number of samples at exactly the same physical times.
    /// </summary>
    private static void ValidateSynchronization(IReadOnlyList<StellarTrajectory> trajectories)
    {
      StellarTrajectory reference = trajectories[0];

      for (int i = 1; i < trajectories.Count; i++)
      {
        StellarTrajectory trajectory = trajectories[i];

        if (trajectory.SampleCount != reference.SampleCount)
        {
          throw new ArgumentException(
            $"Trajectory '{trajectory.StarId}' contains {trajectory.SampleCount} samples, but " 
            + $"{reference.SampleCount} were expected.", nameof(trajectories));
        }

        for (int j = 0; j < reference.SampleCount; j++)
        {
          double expectedTime =
            reference.Samples[j].ElapsedPhysicalYears;

          double actualTime =
            trajectory.Samples[j].ElapsedPhysicalYears;

          if (actualTime != expectedTime)
          {
            throw new ArgumentException(
              $"Trajectory '{trajectory.StarId}' is not " +
              $"synchronized at sample {j}. " +
              $"Expected {expectedTime:G17} physical years, " +
              $"but received {actualTime:G17}.",
              nameof(trajectories));
          }
        }
      }
    }

    public override string ToString()
    {
      return
        $"Stars: {StarCount} | " +
        $"Samples per star: {SamplesPerStar} | " +
        $"Total samples: {TotalSampleCount} | " +
        $"Start: {StartPhysicalYears:G10} yr | " +
        $"End: {EndPhysicalYears:G10} yr | " +
        $"Duration: {DurationPhysicalYears:G10} yr";
    }
  }
}