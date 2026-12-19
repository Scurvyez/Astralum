using System;

namespace Astralum.Astronomy.StellarTrajectories.Sampling
{
  /// <summary>
  /// Defines immutable configuration parameters for observer-relative stellar trajectory sampling.
  /// The initial sample count defines a uniform temporal sampling timeline. The evaluation budget provides an upper bound for future adaptive refinement.
  /// </summary>
  public sealed class StellarTrajectorySamplingOptions
  {
    public const int MinimumInitialSampleCount = 3;

    public const int DefaultInitialSampleCount = 1025;

    public const int DefaultMaxSolverEvaluations = 8193;

    public const int AbsoluteMaxSolverEvaluations = 65537;

    public static StellarTrajectorySamplingOptions Default { get; } = new StellarTrajectorySamplingOptions();

    public int InitialSampleCount { get; }

    public int MaxSolverEvaluations { get; }

    public int InitialIntervalCount => InitialSampleCount - 1;

    public int InitialCenterSampleIndex => InitialIntervalCount / 2;

    public int RemainingRefinementBudget => MaxSolverEvaluations - InitialSampleCount;

    public StellarTrajectorySamplingOptions(int initialSampleCount = DefaultInitialSampleCount, 
      int maxSolverEvaluations = DefaultMaxSolverEvaluations)
    {
      if (initialSampleCount < MinimumInitialSampleCount || initialSampleCount > AbsoluteMaxSolverEvaluations ||
          initialSampleCount % 2 == 0)
      {
        throw new ArgumentOutOfRangeException(nameof(initialSampleCount), 
          "The initial sample count must be odd and between {MinimumInitialSampleCount} and " +
          $"{AbsoluteMaxSolverEvaluations}.");
      }

      if (maxSolverEvaluations < initialSampleCount || maxSolverEvaluations > AbsoluteMaxSolverEvaluations)
      {
        throw new ArgumentOutOfRangeException(nameof(maxSolverEvaluations), 
          "The maximum solver evaluation count must be at least the initial sample count and must not exceed " +
          $"{AbsoluteMaxSolverEvaluations}.");
      }

      InitialSampleCount = initialSampleCount;
      MaxSolverEvaluations = maxSolverEvaluations;
    }

    public override string ToString()
    {
      return
        $"Initial samples: {InitialSampleCount} | " +
        $"Initial intervals: {InitialIntervalCount} | " +
        $"Center index: {InitialCenterSampleIndex} | " +
        $"Max evaluations: {MaxSolverEvaluations} | " +
        $"Refinement budget: {RemainingRefinementBudget}";
    }
  }
}