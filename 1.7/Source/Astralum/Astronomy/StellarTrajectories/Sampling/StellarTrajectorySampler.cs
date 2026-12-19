using System;
using Astralum.Astronomy.Physics;
using Astralum.Astronomy.Physics.Systems;

namespace Astralum.Astronomy.StellarTrajectories.Sampling
{
  /// <summary>
  /// Samples the apparent trajectories of local stars relative to the planetary observer.
  /// All stellar and planetary positions are evaluated synchronously using the existing physical stellar system solver.
  /// Resulting directions are expressed along inertial axes and do not include observer axial rotation, world-space transformations or rendering data.
  /// </summary>
  public static class StellarTrajectorySampler
  {
    /// <summary>
    /// Samples a complete planetary orbital period, centered on the specified physical observation time.
    /// </summary>
    public static StellarTrajectorySet Sample(PhysicalStellarSystem system, double centerPhysicalYears,
      StellarTrajectorySamplingOptions options = null)
    {
      if (system == null)
        throw new ArgumentNullException(nameof(system));

      StellarTrajectoryWindow window =
        StellarTrajectoryWindow.ForPlanetaryPeriod(centerPhysicalYears, system.PlanetaryPeriodYears);

      return Sample(system, window, options);
    }

    /// <summary>
    /// Samples all local stellar trajectories across an explicitly supplied physical time window.
    /// </summary>
    public static StellarTrajectorySet Sample(PhysicalStellarSystem system, StellarTrajectoryWindow window,
      StellarTrajectorySamplingOptions options = null)
    {
      if (system == null)
        throw new ArgumentNullException(nameof(system));

      if (window == null)
        throw new ArgumentNullException(nameof(window));

      options ??= StellarTrajectorySamplingOptions.Default;

      int starCount = system.StarCount;
      int sampleCount = options.InitialSampleCount;

      if (starCount < 1 || starCount > 3)
      {
        throw new ArgumentException(
          "Trajectory sampling requires a physical system containing between one and three stars.", nameof(system));
      }

      // construct and validate the entire timeline before performing any physical system evaluations
      double[] sampleTimes = BuildUniformTimeline(window, sampleCount);

      // allocate one sample array for each local star
      StellarTrajectorySample[][] samplesByStar = new StellarTrajectorySample[starCount][];

      string[] starIds = new string[starCount];

      for (int i = 0; i < starCount; i++)
      {
        starIds[i] = system.Stars[i].StarId;

        samplesByStar[i] = new StellarTrajectorySample[sampleCount];
      }

      // evaluate the entire physical system exactly once per sample time
      for (int sampleIndex = 0; sampleIndex < sampleCount; sampleIndex++)
      {
        double sampleTime = sampleTimes[sampleIndex];

        PhysicalStellarSystemState physicalState = PhysicalStellarSystemSolver.SolveAtPhysicalTime(system, sampleTime);

        // extract each star's planet-relative physical state from the same synchronized snapshot
        for (int starIndex = 0; starIndex < starCount; starIndex++)
        {
          CartesianState relativeState = physicalState.GetPlanetRelativeStarState(starIds[starIndex]);

          samplesByStar[starIndex][sampleIndex] = StellarTrajectorySample.FromRelativeState(sampleTime, relativeState);
        }
      }

      // assemble the completed immutable trajectories
      StellarTrajectory[] trajectories = new StellarTrajectory[starCount];

      for (int i = 0; i < starCount; i++)
      {
        trajectories[i] = new StellarTrajectory(starIds[i], samplesByStar[i]);
      }

      // the set constructor verifies exact synchronization across every individual stellar trajectory
      return new StellarTrajectorySet(trajectories);
    }

    /// <summary>
    /// Constructs a strictly increasing uniform timeline with explicit start, center and end samples.
    /// Rejects timelines whose requested temporal resolution cannot be represented using doubles.
    /// </summary>
    private static double[] BuildUniformTimeline(StellarTrajectoryWindow window, int sampleCount)
    {
      double[] sampleTimes = new double[sampleCount];

      for (int i = 0; i < sampleCount; i++)
      {
        double sampleTime = window.GetUniformSamplePhysicalYears(i, sampleCount);

        if (!double.IsFinite(sampleTime))
        {
          throw new InvalidOperationException($"Trajectory sample time {i} is not finite.");
        }

        if (!window.ContainsPhysicalTime(sampleTime))
        {
          throw new InvalidOperationException($"Trajectory sample time {i} lies outside the requested sampling window.");
        }

        if (i > 0 && sampleTime <= sampleTimes[i - 1])
        {
          throw new InvalidOperationException(
            "The requested trajectory sampling resolution " +
            "cannot be represented at the specified " +
            $"physical time. Sample index: {i}. " +
            $"Previous time: {sampleTimes[i - 1]:G17} yr. " +
            $"Current time: {sampleTime:G17} yr.");
        }

        sampleTimes[i] = sampleTime;
      }

      return sampleTimes;
    }
  }
}